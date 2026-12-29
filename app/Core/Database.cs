using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Netto.Core
{
    /// <summary>
    /// Data layer: SQL lives only here, in Migrations.cs and in Backup.cs.
    /// One SQLite file; every operation opens and closes its own connection.
    /// </summary>
    public sealed class Database
    {
        public const string FileName = "netto.db";
        public const int MaxQuantity = 100_000;
        internal const string TextCollation = "TEXT_TR";

        public string Folder { get; }
        public string FilePath { get; }

        private Database(string folder)
        {
            Folder = Path.GetFullPath(folder);
            FilePath = Path.Combine(Folder, FileName);
        }

        public static string DefaultFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Product.Name);

        /// <summary>Creates folder and file when needed and brings the schema up to date.</summary>
        public static Database Open(string folder) => Open(folder, Migrations.Steps);

        internal static Database Open(string folder, string[] steps)
        {
            var db = new Database(folder);
            Directory.CreateDirectory(db.Folder);
            try
            {
                using (var c = db.Connect())
                {
                    // An existing ledger is backed up before its schema changes.
                    var version = Migrations.Version(c);
                    if (version > 0 && version < steps.Length)
                        Backup.Create(db, Backup.AutomaticPath(db, "before-update-v" + version));
                    Migrations.Apply(c, steps);
                }
            }
            catch (SqliteException ex)
            {
                throw new UserError(string.Format(Strings.CannotOpenFormat, db.FilePath, ex.Message), ex);
            }
            return db;
        }

        internal SqliteConnection Connect() => Connect(FilePath, SqliteOpenMode.ReadWriteCreate);

        internal static SqliteConnection Connect(string file, SqliteOpenMode mode)
        {
            // No pooling: the file must be released as soon as the work is done (backup/restore).
            var c = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = file, Mode = mode, Pooling = false, ForeignKeys = true
            }.ToString());
            c.Open();
            c.CreateCollation(TextCollation, (a, b) => string.Compare(a, b, Money.Tr, CompareOptions.IgnoreCase));
            return c;
        }

        internal static SqliteCommand Command(SqliteConnection c, string sql, params object[] values)
        {
            var cmd = c.CreateCommand();
            cmd.CommandText = sql;
            for (var i = 0; i < values.Length; i++)
                cmd.Parameters.AddWithValue("$p" + i, values[i] ?? DBNull.Value);
            return cmd;
        }

        private void Execute(string sql, params object[] p)
        {
            using (var c = Connect())
            using (var cmd = Command(c, sql, p)) cmd.ExecuteNonQuery();
        }

        private long Insert(string sql, params object[] p)
        {
            using (var c = Connect())
            using (var cmd = Command(c, sql + "; SELECT last_insert_rowid();", p)) return (long)cmd.ExecuteScalar();
        }

        private List<T> Query<T>(Func<SqliteDataReader, T> map, string sql, params object[] p)
        {
            using (var c = Connect()) return Query(c, map, sql, p);
        }

        private static List<T> Query<T>(SqliteConnection c, Func<SqliteDataReader, T> map, string sql, params object[] p)
        {
            var list = new List<T>();
            using (var cmd = Command(c, sql, p))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) list.Add(map(r));
            return list;
        }

        private static void Run(SqliteConnection c, string sql, params object[] p)
        {
            using (var cmd = Command(c, sql, p)) cmd.ExecuteNonQuery();
        }

        private static long Add(SqliteConnection c, string sql, params object[] p)
        {
            using (var cmd = Command(c, sql + "; SELECT last_insert_rowid();", p)) return (long)cmd.ExecuteScalar();
        }

        /// <summary>All of the work is saved, or none of it. Commands of the connection join the transaction.</summary>
        private void InTransaction(Action<SqliteConnection> work)
        {
            using (var c = Connect())
            using (var t = c.BeginTransaction())
            {
                work(c);
                t.Commit();
            }
        }

        private bool Exists(string sql, long id) => Query(r => r.GetInt64(0), sql, id)[0] > 0;

        // Stored codes for enum values; the Turkish labels come from Strings.
        private static string Code(EntryKind k) => k == EntryKind.Income ? "income" : "expense";
        private static EntryKind Kind(string s) => s == "income" ? EntryKind.Income : EntryKind.Expense;
        private static string Code(SaleStatus s) => s == SaleStatus.Completed ? "completed" : "returned";
        private static SaleStatus Status(string s) => s == "returned" ? SaleStatus.Returned : SaleStatus.Completed;

        // ---- Categories ----

        public List<Category> Categories() => Query(r => new Category
        {
            Id = r.GetInt64(0), Name = r.GetString(1), Kind = Kind(r.GetString(2)), Active = r.GetInt32(3) == 1,
            InProfit = r.GetInt32(4) == 1
        }, "SELECT id, name, kind, active, in_profit FROM category ORDER BY kind DESC, name = $p0, id",
            Strings.OtherExpenseCategory);

        /// <summary>The kind is written on insert only, so old entries keep their meaning.</summary>
        public void Save(Category x)
        {
            x.Name = CheckName(x.Name, Categories().Where(o => o.Kind == x.Kind && o.Id != x.Id).Select(o => o.Name));
            if (x.Id == 0) x.Id = Insert("INSERT INTO category(name, kind, active, in_profit) VALUES($p0,$p1,$p2,$p3)",
                x.Name, Code(x.Kind), x.Active ? 1 : 0, x.InProfit ? 1 : 0);
            else Execute("UPDATE category SET name=$p1, active=$p2, in_profit=$p3 WHERE id=$p0", x.Id, x.Name, x.Active ? 1 : 0, x.InProfit ? 1 : 0);
        }

        public void DeleteCategory(long id)
        {
            if (Exists("SELECT COUNT(*) FROM entry WHERE category_id=$p0", id)) throw new UserError(Strings.CategoryInUse);
            Execute("DELETE FROM category WHERE id=$p0", id);
        }

        // ---- Marketplaces ----

        public List<Marketplace> Marketplaces() => Query(r => new Marketplace
        {
            Id = r.GetInt64(0), Name = r.GetString(1), CommissionBp = r.GetInt32(2), Active = r.GetInt32(3) == 1
        }, "SELECT id, name, commission_bp, active FROM marketplace ORDER BY id");

        public void Save(Marketplace x)
        {
            x.Name = CheckName(x.Name, Marketplaces().Where(o => o.Id != x.Id).Select(o => o.Name));
            CheckRate(x.CommissionBp);
            if (x.Id == 0) x.Id = Insert("INSERT INTO marketplace(name, commission_bp, active) VALUES($p0,$p1,$p2)", x.Name, x.CommissionBp, x.Active ? 1 : 0);
            else Execute("UPDATE marketplace SET name=$p1, commission_bp=$p2, active=$p3 WHERE id=$p0", x.Id, x.Name, x.CommissionBp, x.Active ? 1 : 0);
        }

        public void DeleteMarketplace(long id)
        {
            if (Exists("SELECT COUNT(*) FROM sale WHERE marketplace_id=$p0", id)) throw new UserError(Strings.MarketplaceInUse);
            Execute("DELETE FROM marketplace WHERE id=$p0", id);
        }

        private static string CheckName(string name, IEnumerable<string> others)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) throw new UserError(Strings.NameRequired);
            if (others.Any(o => string.Compare(o, name, Money.Tr, CompareOptions.IgnoreCase) == 0))
                throw new UserError(Strings.NameExists);
            return name;
        }

        private static void CheckRate(int bp)
        {
            if (bp < 0 || bp > 10000) throw new UserError(Strings.RateRange);
        }

        // ---- Entries ----

        private const string EntrySelect = @"SELECT e.id, e.date, e.kind, e.category_id, c.name, e.amount, e.description,
                    c.in_profit, e.spread_start, e.spread_months
             FROM entry e JOIN category c ON c.id = e.category_id ";

        private List<Entry> ReadEntries(string where, Period period) => Query(r => new Entry
        {
            Id = r.GetInt64(0), Date = DateText.FromIso(r.GetString(1)), Kind = Kind(r.GetString(2)),
            CategoryId = r.GetInt64(3), CategoryName = r.GetString(4), Amount = r.GetInt64(5), Description = r.GetString(6),
            CategoryInProfit = r.GetInt32(7) == 1,
            SpreadStart = r.IsDBNull(8) ? (DateTime?)null : DateText.FromIso(r.GetString(8)), SpreadMonths = r.GetInt32(9)
        }, EntrySelect + where + " ORDER BY e.date DESC, e.id DESC", DateText.Iso(period.From), DateText.Iso(period.To));

        /// <summary>Entries paid in the period (cash).</summary>
        public List<Entry> Entries(Period period) => ReadEntries("WHERE e.date BETWEEN $p0 AND $p1", period);

        /// <summary>Entries that may count in the period's shop profit, also spread ones paid outside it.</summary>
        private List<Entry> ProfitEntries(Period period) => ReadEntries(
            "WHERE (e.spread_months = 0 AND e.date BETWEEN $p0 AND $p1) OR (e.spread_months > 0 AND e.spread_start <= $p1)", period);

        public void Save(Entry x)
        {
            if (x.Amount <= 0) throw new UserError(Strings.AmountAboveZero);
            if (x.Id != 0) CheckNotFilament(x.Id);
            var category = Categories().FirstOrDefault(o => o.Id == x.CategoryId);
            if (category == null || category.Kind != x.Kind) throw new UserError(Strings.CategoryKindMismatch);
            if (x.SpreadMonths != 0)
            {
                if (x.Kind != EntryKind.Expense) throw new UserError(Strings.SpreadOnlyExpense);
                if (x.SpreadMonths < Calculator.MinSpreadMonths || x.SpreadMonths > Calculator.MaxSpreadMonths || x.SpreadStart == null)
                    throw new UserError(Strings.SpreadCountRange);
                x.SpreadStart = Period.Month(x.SpreadStart.Value).From;
            }
            else x.SpreadStart = null;
            object[] p =
            {
                x.Id, DateText.Iso(x.Date), Code(x.Kind), x.CategoryId, x.Amount, (x.Description ?? "").Trim(),
                x.SpreadStart == null ? null : DateText.Iso(x.SpreadStart.Value), x.SpreadMonths
            };
            if (x.Id == 0)
                x.Id = Insert(@"INSERT INTO entry(date, kind, category_id, amount, description, spread_start, spread_months)
                                VALUES($p1,$p2,$p3,$p4,$p5,$p6,$p7)", p);
            else
                Execute(@"UPDATE entry SET date=$p1, kind=$p2, category_id=$p3, amount=$p4, description=$p5,
                          spread_start=$p6, spread_months=$p7 WHERE id=$p0", p);
        }

        public void DeleteEntry(long id)
        {
            CheckNotFilament(id);
            Execute("DELETE FROM entry WHERE id=$p0", id);
        }

        /// <summary>The expense of a filament purchase is changed only through that purchase.</summary>
        private void CheckNotFilament(long entryId)
        {
            if (Exists("SELECT COUNT(*) FROM filament_purchase WHERE entry_id=$p0", entryId))
                throw new UserError(Strings.FilamentEntryLocked);
        }

        // ---- Sales ----

        public List<Sale> Sales(Period period) => Query(r => new Sale
        {
            Id = r.GetInt64(0), Date = DateText.FromIso(r.GetString(1)), MarketplaceId = r.GetInt64(2), MarketplaceName = r.GetString(3),
            ProductName = r.GetString(4), OrderNo = r.GetString(5), Quantity = r.GetInt32(6), UnitPrice = r.GetInt64(7),
            CommissionBp = r.GetInt32(8), Shipping = r.GetInt64(9), OtherDeduction = r.GetInt64(10),
            UnitCost = r.GetInt64(11), Status = Status(r.GetString(12))
        }, @"SELECT s.id, s.date, s.marketplace_id, m.name, s.product_name, s.order_no, s.quantity, s.unit_price,
                    s.commission_bp, s.shipping, s.other_deduction, s.unit_cost, s.status
             FROM sale s JOIN marketplace m ON m.id = s.marketplace_id
             WHERE s.date BETWEEN $p0 AND $p1 ORDER BY s.date DESC, s.id DESC",
            DateText.Iso(period.From), DateText.Iso(period.To));

        public void Save(Sale x)
        {
            x.ProductName = (x.ProductName ?? "").Trim();
            if (x.ProductName.Length == 0) throw new UserError(Strings.ProductNameRequired);
            if (x.Quantity < 1 || x.Quantity > MaxQuantity) throw new UserError(Strings.QuantityRange);
            if (x.UnitPrice < 0 || x.Shipping < 0 || x.OtherDeduction < 0 || x.UnitCost < 0) throw new UserError(Strings.NegativeValues);
            CheckRate(x.CommissionBp);
            object[] p =
            {
                x.Id, DateText.Iso(x.Date), x.MarketplaceId, x.ProductName, (x.OrderNo ?? "").Trim(), x.Quantity, x.UnitPrice,
                x.CommissionBp, x.Shipping, x.OtherDeduction, x.UnitCost, Code(x.Status)
            };
            if (x.Id == 0)
                x.Id = Insert(@"INSERT INTO sale(date, marketplace_id, product_name, order_no, quantity, unit_price, commission_bp,
                                shipping, other_deduction, unit_cost, status) VALUES($p1,$p2,$p3,$p4,$p5,$p6,$p7,$p8,$p9,$p10,$p11)", p);
            else
                Execute(@"UPDATE sale SET date=$p1, marketplace_id=$p2, product_name=$p3, order_no=$p4, quantity=$p5, unit_price=$p6,
                          commission_bp=$p7, shipping=$p8, other_deduction=$p9, unit_cost=$p10, status=$p11 WHERE id=$p0", p);
        }

        public void DeleteSale(long id) => Execute("DELETE FROM sale WHERE id=$p0", id);

        // ---- Filament ----

        /// <summary>Newest first.</summary>
        public List<FilamentPurchase> FilamentPurchases()
        {
            using (var c = Connect()) return ReadPurchases(c);
        }

        private static List<FilamentPurchase> ReadPurchases(SqliteConnection c) => Query(c, r => new FilamentPurchase
        {
            Id = r.GetInt64(0), EntryId = r.GetInt64(1), OwnsEntry = r.GetInt32(2) == 1,
            Date = DateText.FromIso(r.GetString(3)), Amount = r.GetInt64(4),
            Spools = r.GetInt32(5), SpoolGrams = r.GetInt32(6), Note = r.GetString(7)
        }, @"SELECT p.id, p.entry_id, p.owns_entry, e.date, e.amount, p.spools, p.spool_grams, p.note FROM filament_purchase p
             JOIN entry e ON e.id = p.entry_id ORDER BY e.date DESC, p.id DESC");

        /// <summary>Spools used up and stock count corrections, newest first.</summary>
        public List<FilamentMove> FilamentMoves()
        {
            using (var c = Connect()) return ReadMoves(c);
        }

        private static List<FilamentMove> ReadMoves(SqliteConnection c) => Query(c, r => new FilamentMove
        {
            Id = r.GetInt64(0), Date = DateText.FromIso(r.GetString(1)), Spools = r.GetInt32(2), IsCount = r.GetString(3) == "count"
        }, "SELECT id, date, spools, kind FROM filament_move ORDER BY date DESC, id DESC");

        public FilamentSummary Filament() => Calculator.Filament(FilamentPurchases(), FilamentMoves());

        /// <summary>Filament expenses entered by hand that no purchase is linked to yet.</summary>
        public List<Entry> UnlinkedFilamentExpenses()
        {
            var free = new HashSet<long>(Query(r => r.GetInt64(0),
                @"SELECT e.id FROM entry e JOIN category c ON c.id = e.category_id
                  WHERE c.filament = 1 AND e.kind = 'expense' AND e.amount > 0
                    AND e.id NOT IN (SELECT entry_id FROM filament_purchase)"));
            return Entries(Period.All).Where(e => free.Contains(e.Id)).ToList();
        }

        /// <summary>Entries that belong to a filament purchase.</summary>
        public HashSet<long> FilamentEntryIds() =>
            new HashSet<long>(Query(r => r.GetInt64(0), "SELECT entry_id FROM filament_purchase"));

        /// <summary>
        /// A new purchase writes its expense, or (OwnsEntry off) links the given existing one and takes date and
        /// amount from it. Editing keeps that choice. Everything is one transaction.
        /// </summary>
        public void Save(FilamentPurchase x)
        {
            x.Note = (x.Note ?? "").Trim();
            if (x.Spools < 1 || x.Spools > MaxQuantity) throw new UserError(Strings.QuantityRange);
            if (x.SpoolGrams < 1 || x.SpoolGrams > Weight.MaxGrams) throw new UserError(Strings.FilamentBadWeight);

            long id = 0, entryId = 0;
            InTransaction(c =>
            {
                var owns = x.OwnsEntry;
                id = x.Id;
                entryId = x.EntryId;
                if (id != 0)
                {
                    var stored = Query(c, r => new { Entry = r.GetInt64(0), Owns = r.GetInt32(1) == 1 },
                        "SELECT entry_id, owns_entry FROM filament_purchase WHERE id=$p0", id).Single();
                    entryId = stored.Entry;
                    owns = stored.Owns;
                }

                if (owns)
                {
                    if (x.Amount <= 0) throw new UserError(Strings.AmountAboveZero);
                }
                else
                {
                    var existing = Query(c, r => new { Date = DateText.FromIso(r.GetString(0)), Amount = r.GetInt64(1) },
                        @"SELECT e.date, e.amount FROM entry e JOIN category k ON k.id = e.category_id
                          WHERE e.id=$p0 AND k.filament = 1 AND e.kind = 'expense'
                            AND e.id NOT IN (SELECT entry_id FROM filament_purchase WHERE id <> $p1)", entryId, id).SingleOrDefault();
                    if (existing == null || existing.Amount <= 0) throw new UserError(Strings.FilamentExpenseUnavailable);
                    x.Date = existing.Date;
                    x.Amount = existing.Amount;
                }

                if (owns)
                {
                    var description = string.Format(Strings.FilamentExpenseFormat, Money.Count(x.Spools), Weight.Plain(x.Grams));
                    if (id == 0)
                        entryId = Add(c, "INSERT INTO entry(date, kind, category_id, amount, description) VALUES($p0,'expense',$p1,$p2,$p3)",
                            DateText.Iso(x.Date), FilamentCategory(c), x.Amount, description);
                    else Run(c, "UPDATE entry SET date=$p1, amount=$p2, description=$p3 WHERE id=$p0", entryId, DateText.Iso(x.Date), x.Amount, description);
                }
                if (id == 0)
                    id = Add(c, "INSERT INTO filament_purchase(entry_id, owns_entry, spools, spool_grams, note) VALUES($p0,$p1,$p2,$p3,$p4)",
                        entryId, owns ? 1 : 0, x.Spools, x.SpoolGrams, x.Note);
                else Run(c, "UPDATE filament_purchase SET spools=$p1, spool_grams=$p2, note=$p3 WHERE id=$p0", id, x.Spools, x.SpoolGrams, x.Note);
                CheckStock(c);
            });
            x.Id = id;
            x.EntryId = entryId;
        }

        /// <summary>Also deletes the expense the purchase wrote; a linked one is the user's own and stays.</summary>
        public void DeleteFilamentPurchase(long id) => InTransaction(c =>
        {
            var stored = Query(c, r => new { Entry = r.GetInt64(0), Owns = r.GetInt32(1) == 1 },
                "SELECT entry_id, owns_entry FROM filament_purchase WHERE id=$p0", id).SingleOrDefault();
            if (stored == null) return;
            Run(c, "DELETE FROM filament_purchase WHERE id=$p0", id);
            if (stored.Owns) Run(c, "DELETE FROM entry WHERE id=$p0", stored.Entry);
            CheckStock(c);
        });

        /// <summary>One spool used up. Cash, expenses and profit are not touched.</summary>
        public void UseSpool(DateTime date) => InTransaction(c =>
        {
            AddMove(c, date, -1, "used");
            CheckStock(c);
        });

        /// <summary>Records the difference between the counted spools and the recorded stock.</summary>
        public void CountSpools(int counted, DateTime date)
        {
            if (counted < 0 || counted > MaxQuantity) throw new UserError(Strings.FilamentCountRange);
            InTransaction(c =>
            {
                var purchases = ReadPurchases(c);
                if (purchases.Count == 0) throw new UserError(Strings.FilamentNothingBought);
                var stock = Calculator.Filament(purchases, ReadMoves(c)).Spools;
                if (counted != stock) AddMove(c, date, counted - stock, "count");
            });
        }

        /// <summary>Takes back a used spool or a count correction.</summary>
        public void DeleteFilamentMove(long id) => InTransaction(c =>
        {
            Run(c, "DELETE FROM filament_move WHERE id=$p0", id);
            CheckStock(c);
        });

        private static void AddMove(SqliteConnection c, DateTime date, int spools, string kind) =>
            Add(c, "INSERT INTO filament_move(date, spools, kind) VALUES($p0,$p1,$p2)", DateText.Iso(date), spools, kind);

        /// <summary>Stock never goes below zero. With no purchase left there is nothing to move, so the moves go too.</summary>
        private static void CheckStock(SqliteConnection c)
        {
            var purchases = ReadPurchases(c);
            if (Calculator.Filament(purchases, ReadMoves(c)).Spools < 0) throw new UserError(Strings.FilamentStockNegative);
            if (purchases.Count == 0) Run(c, "DELETE FROM filament_move");
        }

        /// <summary>The marked category; made again if it was deleted.</summary>
        private static long FilamentCategory(SqliteConnection c)
        {
            var marked = Query(c, r => r.GetInt64(0), "SELECT id FROM category WHERE filament = 1 AND kind = 'expense' ORDER BY id");
            if (marked.Count > 0) return marked[0];
            var named = Query(c, r => r.GetInt64(0), "SELECT id FROM category WHERE kind = 'expense' AND name = $p0 COLLATE " + TextCollation,
                Strings.MaterialCategory);
            if (named.Count == 0)
                return Add(c, "INSERT INTO category(name, kind, in_profit, filament) VALUES($p0,'expense',0,1)", Strings.MaterialCategory);
            Run(c, "UPDATE category SET filament = 1 WHERE id=$p0", named[0]);
            return named[0];
        }

        // ---- Reports (the arithmetic is in Calculator) ----

        public Summary Summarize(Period period)
        {
            var summary = Calculator.Summarize(Entries(period), Sales(period));
            summary.Shop = Calculator.Profit(period, ProfitEntries(period), summary.NetProfit);
            return summary;
        }

        /// <summary>The given month and those before it, oldest first.</summary>
        public List<KeyValuePair<DateTime, Summary>> LastMonths(DateTime month, int count = 6)
        {
            var first = new DateTime(month.Year, month.Month, 1);
            return Enumerable.Range(1 - count, count).Select(i => first.AddMonths(i))
                .Select(m => new KeyValuePair<DateTime, Summary>(m, Summarize(Period.Month(m)))).ToList();
        }
    }
}
