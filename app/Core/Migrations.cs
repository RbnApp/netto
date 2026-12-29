using System;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Netto.Core
{
    /// <summary>
    /// The ONLY list of schema changes. For a new table or column append a step at the END of Steps;
    /// never edit a released step. PRAGMA user_version = number of applied steps.
    /// Money columns are integers in kurus.
    /// </summary>
    internal static class Migrations
    {
        internal static readonly string[] Steps =
        {
            // 1
            @"CREATE TABLE category(
                id INTEGER PRIMARY KEY, name TEXT NOT NULL, kind TEXT NOT NULL CHECK(kind IN ('income','expense')),
                active INTEGER NOT NULL DEFAULT 1);
              CREATE TABLE marketplace(
                id INTEGER PRIMARY KEY, name TEXT NOT NULL, commission_bp INTEGER NOT NULL DEFAULT 0,
                active INTEGER NOT NULL DEFAULT 1);
              CREATE TABLE entry(
                id INTEGER PRIMARY KEY, date TEXT NOT NULL, kind TEXT NOT NULL CHECK(kind IN ('income','expense')),
                category_id INTEGER NOT NULL REFERENCES category(id),
                amount INTEGER NOT NULL CHECK(amount >= 0), description TEXT NOT NULL DEFAULT '');
              CREATE TABLE sale(
                id INTEGER PRIMARY KEY, date TEXT NOT NULL, marketplace_id INTEGER NOT NULL REFERENCES marketplace(id),
                product_name TEXT NOT NULL, order_no TEXT NOT NULL DEFAULT '', quantity INTEGER NOT NULL CHECK(quantity > 0),
                unit_price INTEGER NOT NULL, commission_bp INTEGER NOT NULL, shipping INTEGER NOT NULL,
                other_deduction INTEGER NOT NULL, unit_cost INTEGER NOT NULL,
                status TEXT NOT NULL CHECK(status IN ('completed','returned')));
              CREATE INDEX ix_entry_date ON entry(date);
              CREATE INDEX ix_sale_date ON sale(date);" +
            Seed("category(name, kind)", Strings.DefaultIncomeCategories.Select(n => Quote(n) + ",'income'")
                .Concat(Strings.DefaultExpenseCategories.Select(n => Quote(n) + ",'expense'")).ToArray()) +
            Seed("marketplace(name)", Strings.DefaultMarketplaces.Select(Quote).ToArray()),
            // 2: spreading an expense over months (cash unchanged) and the per-category shop profit switch.
            // Existing entries stay unspread. Filament is already inside each sale's product cost.
            @"ALTER TABLE entry ADD COLUMN spread_start TEXT;
              ALTER TABLE entry ADD COLUMN spread_months INTEGER NOT NULL DEFAULT 0;
              ALTER TABLE category ADD COLUMN in_profit INTEGER NOT NULL DEFAULT 1;
              UPDATE category SET in_profit = 0 WHERE kind = 'expense' AND name = " + Quote(Strings.MaterialCategory),
            // 3: equipment, shop setup and product material expense categories; the machine parts one is renamed.
            // A category the user renamed, or already added under one of these names, is left alone.
            RenameExpenseCategory(Strings.OldPartsCategory, Strings.PartsCategory) +
            AddExpenseCategory(Strings.EquipmentCategory, true) +
            AddExpenseCategory(Strings.SetupCategory, true) +
            AddExpenseCategory(Strings.ProductMaterialCategory, false),
            // 4: filament purchases and stock. A purchase has no date or amount of its own: both are its expense entry's.
            // category.filament marks where those expenses go, so renaming or deactivating the category changes nothing.
            // It is set on the category carrying the seeded name, else on the one seeded by the first release (id 3).
            @"ALTER TABLE category ADD COLUMN filament INTEGER NOT NULL DEFAULT 0;
              UPDATE category SET filament = 1 WHERE id = COALESCE(
                (SELECT id FROM category WHERE kind = 'expense' AND name = " + Quote(Strings.MaterialCategory) +
                    " COLLATE " + Database.TextCollation + @" ORDER BY id LIMIT 1),
                (SELECT id FROM category WHERE id = 3 AND kind = 'expense'));
              CREATE TABLE filament_purchase(
                id INTEGER PRIMARY KEY, entry_id INTEGER NOT NULL UNIQUE REFERENCES entry(id),
                owns_entry INTEGER NOT NULL);
              CREATE TABLE filament_item(
                id INTEGER PRIMARY KEY, purchase_id INTEGER NOT NULL REFERENCES filament_purchase(id) ON DELETE CASCADE,
                brand TEXT NOT NULL, type TEXT NOT NULL, color TEXT NOT NULL,
                spools INTEGER NOT NULL CHECK(spools > 0), spool_grams INTEGER NOT NULL CHECK(spool_grams > 0),
                given_amount INTEGER CHECK(given_amount >= 0));
              CREATE TABLE filament_move(
                id INTEGER PRIMARY KEY, date TEXT NOT NULL, brand TEXT NOT NULL, type TEXT NOT NULL, color TEXT NOT NULL,
                spools INTEGER NOT NULL CHECK(spools <> 0), kind TEXT NOT NULL CHECK(kind IN ('used','count')));
              CREATE INDEX ix_filament_item_purchase ON filament_item(purchase_id)",
            // 5: stock is one spool count. A purchase keeps one row (spools, weight per spool, note) instead of
            // brand/type/color rows; rows of different weights become their average. Moves keep date and count.
            @"CREATE TABLE filament_purchase_new(
                id INTEGER PRIMARY KEY, entry_id INTEGER NOT NULL UNIQUE REFERENCES entry(id),
                owns_entry INTEGER NOT NULL, spools INTEGER NOT NULL CHECK(spools > 0),
                spool_grams INTEGER NOT NULL CHECK(spool_grams > 0), note TEXT NOT NULL DEFAULT '');
              INSERT INTO filament_purchase_new(id, entry_id, owns_entry, spools, spool_grams)
                SELECT p.id, p.entry_id, p.owns_entry, SUM(i.spools),
                       CAST(ROUND(SUM(i.spools * i.spool_grams) * 1.0 / SUM(i.spools)) AS INTEGER)
                FROM filament_purchase p JOIN filament_item i ON i.purchase_id = p.id GROUP BY p.id;
              DROP TABLE filament_item;
              DROP TABLE filament_purchase;
              ALTER TABLE filament_purchase_new RENAME TO filament_purchase;
              CREATE TABLE filament_move_new(
                id INTEGER PRIMARY KEY, date TEXT NOT NULL, spools INTEGER NOT NULL CHECK(spools <> 0),
                kind TEXT NOT NULL CHECK(kind IN ('used','count')));
              INSERT INTO filament_move_new SELECT id, date, spools, kind FROM filament_move;
              DROP TABLE filament_move;
              ALTER TABLE filament_move_new RENAME TO filament_move"
        };

        private static string Quote(string s) => "'" + s.Replace("'", "''") + "'";

        private static string Seed(string target, string[] rows) =>
            "INSERT INTO " + target + " VALUES " + string.Join(",", rows.Select(r => "(" + r + ")")) + ";";

        // TextCollation compares names the way the program does (Turkish, case-insensitive).
        private static string HasExpenseCategory(string name) =>
            "EXISTS(SELECT 1 FROM category WHERE kind = 'expense' AND name = " + Quote(name) +
            " COLLATE " + Database.TextCollation + ")";

        private static string RenameExpenseCategory(string from, string to) =>
            "UPDATE category SET name = " + Quote(to) + " WHERE kind = 'expense' AND name = " + Quote(from) +
            " AND NOT " + HasExpenseCategory(to) + ";";

        private static string AddExpenseCategory(string name, bool inProfit) =>
            "INSERT INTO category(name, kind, in_profit) SELECT " + Quote(name) + ", 'expense', " + (inProfit ? 1 : 0) +
            " WHERE NOT " + HasExpenseCategory(name) + ";";

        internal static int Current => Steps.Length;

        internal static int Version(SqliteConnection c)
        {
            using (var cmd = Database.Command(c, "PRAGMA user_version")) return Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <summary>Each step runs in its own transaction; a failing step is rolled back completely.</summary>
        internal static void Apply(SqliteConnection c, string[] steps)
        {
            var version = Version(c);
            if (version > steps.Length)
                throw new UserError(string.Format(Strings.NewerSchemaFormat, Product.Name, version, steps.Length));
            for (var i = version; i < steps.Length; i++)
            {
                using (var t = c.BeginTransaction())
                {
                    using (var cmd = c.CreateCommand())
                    {
                        cmd.Transaction = t;
                        cmd.CommandText = steps[i] + ";\nPRAGMA user_version = " + (i + 1) + ";";
                        cmd.ExecuteNonQuery();
                    }
                    t.Commit();
                }
            }
        }
    }
}
