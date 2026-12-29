using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.Data.Sqlite;
using Netto.Core;
using Xunit;

namespace Netto.Tests
{
    public class FilamentTests
    {
        private static readonly DateTime Day = new DateTime(2026, 12, 29);

        private static FilamentPurchase Buy(Database db, long amount, int spools, int grams = 1000, DateTime? date = null)
        {
            var p = new FilamentPurchase { Date = date ?? Day, Amount = amount, Spools = spools, SpoolGrams = grams };
            db.Save(p);
            return p;
        }

        private static long FilamentCategoryId(Database db) => db.Categories().Single(c => c.Name == Strings.MaterialCategory).Id;

        private static Entry HandExpense(Database db, long amount)
        {
            db.Save(new Entry
            {
                Date = Day, Kind = EntryKind.Expense, CategoryId = FilamentCategoryId(db),
                Amount = amount, Description = "deneme filamenti"
            });
            return db.Entries(Period.All).OrderByDescending(x => x.Id).First();
        }

        private static long Cash(Database db) => db.Summarize(Period.All).CashBalance;

        [Fact]
        public void Average_kilo_cost_is_total_money_over_total_weight()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                Buy(db, 100_000, 1, date: Day.AddDays(-10));
                Buy(db, 400_000, 18, 500);
                var s = db.Filament();
                // 5.000,00 TL for 10 kg, not the mean of the two purchase prices.
                Assert.Equal(50_000, s.AverageKgCost);
                Assert.Equal(Calculator.KgCost(400_000, 9000), s.LastKgCost);
                Assert.Equal(19, s.Spools);
            }
        }

        [Fact]
        public void Purchase_writes_one_expense_and_keeps_it_up_to_date()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var p = Buy(db, 90_000, 3);
                var e = db.Entries(Period.All).Single();
                Assert.Equal(90_000, e.Amount);
                Assert.Equal(Strings.MaterialCategory, e.CategoryName);
                Assert.False(e.CategoryInProfit);
                Assert.Equal(-90_000, Cash(db));
                Assert.Equal(0, db.Summarize(Period.All).Shop.Total);

                p.Amount = 120_000;
                p.Date = Day.AddDays(-1);
                p.Spools = 4;
                p.Note = "  kargo dahil  ";
                db.Save(p);
                e = db.Entries(Period.All).Single();
                Assert.Equal(120_000, e.Amount);
                Assert.Equal(Day.AddDays(-1), e.Date);
                Assert.Equal(4, db.Filament().Spools);
                Assert.Equal("kargo dahil", db.FilamentPurchases().Single().Note);

                db.DeleteFilamentPurchase(p.Id);
                Assert.Empty(db.Entries(Period.All));
                Assert.Equal(0, db.Filament().Spools);
            }
        }

        [Fact]
        public void Filament_expense_cannot_be_changed_or_deleted_from_the_entry_list()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                Buy(db, 90_000, 3);
                var e = db.Entries(Period.All).Single();
                e.Amount = 1;
                Assert.Equal(Strings.FilamentEntryLocked, Assert.Throws<UserError>(() => db.Save(e)).Message);
                Assert.Throws<UserError>(() => db.DeleteEntry(e.Id));
                Assert.Equal(90_000, db.Entries(Period.All).Single().Amount);
            }
        }

        [Fact]
        public void Linking_an_existing_expense_adds_none_and_deleting_keeps_it()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var mine = HandExpense(db, 1_230_000);
                var cash = Cash(db);
                Assert.Equal(mine.Id, db.UnlinkedFilamentExpenses().Single().Id);

                // Date and amount of the form are ignored: the expense decides them.
                var p = new FilamentPurchase { OwnsEntry = false, EntryId = mine.Id, Date = Day.AddDays(5), Amount = 1, Spools = 12 };
                db.Save(p);
                Assert.Equal(Day, p.Date);
                Assert.Equal(1_230_000, p.Amount);
                Assert.Equal("deneme filamenti", db.Entries(Period.All).Single().Description);
                Assert.Equal(cash, Cash(db));
                Assert.Equal(102_500, db.Filament().AverageKgCost);
                Assert.Equal(12, db.Filament().Spools);
                Assert.Empty(db.UnlinkedFilamentExpenses());
                Assert.Throws<UserError>(() => db.DeleteEntry(mine.Id));

                // The same expense cannot pay for two purchases.
                Assert.Throws<UserError>(() => db.Save(new FilamentPurchase { OwnsEntry = false, EntryId = mine.Id }));

                db.UseSpool(Day);
                Assert.Equal(11, db.Filament().Spools);
                Assert.Equal(cash, Cash(db));
                Assert.Single(db.Entries(Period.All));

                // Editing keeps it linked even if the object says otherwise.
                p.OwnsEntry = true;
                p.Amount = 5;
                db.Save(p);
                Assert.Equal(1_230_000, db.Entries(Period.All).Single().Amount);

                db.DeleteFilamentMove(db.FilamentMoves().Single().Id);
                db.DeleteFilamentPurchase(p.Id);
                Assert.Equal(1_230_000, db.Entries(Period.All).Single().Amount);
                Assert.Equal(cash, Cash(db));
                Assert.Single(db.UnlinkedFilamentExpenses());
                db.DeleteEntry(mine.Id); // an ordinary entry again
            }
        }

        [Fact]
        public void Category_is_found_by_its_marker_after_rename_and_deactivation()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var c = db.Categories().Single(x => x.Name == Strings.MaterialCategory);
                HandExpense(db, 10_000);
                c.Name = "Hammadde";
                c.Active = false;
                db.Save(c);

                Buy(db, 20_000, 1);
                Assert.All(db.Entries(Period.All), e => Assert.Equal(c.Id, e.CategoryId));
                Assert.Single(db.UnlinkedFilamentExpenses());
            }
        }

        [Fact]
        public void Category_is_made_again_after_it_was_deleted()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                db.DeleteCategory(FilamentCategoryId(db));
                Buy(db, 20_000, 1);
                var e = db.Entries(Period.All).Single();
                Assert.Equal(Strings.MaterialCategory, e.CategoryName);
                Assert.False(e.CategoryInProfit);
                // And it cannot be deleted while a purchase's expense is in it.
                Assert.Throws<UserError>(() => db.DeleteCategory(e.CategoryId));
            }
        }

        [Fact]
        public void Stock_never_goes_below_zero()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var p = Buy(db, 60_000, 2);
                db.UseSpool(Day);
                db.UseSpool(Day);
                Assert.Throws<UserError>(() => db.UseSpool(Day));
                Assert.Equal(2, db.FilamentMoves().Count);

                Assert.Throws<UserError>(() => db.DeleteFilamentPurchase(p.Id));
                p.Spools = 1;
                Assert.Throws<UserError>(() => db.Save(p));

                // Nothing of the refused changes was saved.
                Assert.Equal(0, db.Filament().Spools);
                Assert.Equal(2, db.FilamentPurchases().Single().Spools);
                Assert.Equal(60_000, db.Entries(Period.All).Single().Amount);
            }
        }

        [Fact]
        public void Count_correction_records_the_difference_and_can_be_undone()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                Assert.Throws<UserError>(() => db.CountSpools(1, Day));
                Buy(db, 100_000, 5);
                var cash = Cash(db);

                db.CountSpools(2, Day);
                Assert.Equal(-3, db.FilamentMoves().Single().Spools);
                Assert.Equal(2, db.Filament().Spools);
                db.CountSpools(2, Day); // no difference, no record
                Assert.Single(db.FilamentMoves());

                db.CountSpools(7, Day);
                Assert.Equal(7, db.Filament().Spools);
                Assert.Throws<UserError>(() => db.CountSpools(-1, Day));

                Assert.Equal(cash, Cash(db));
                Assert.Equal(20_000, db.Filament().AverageKgCost);

                foreach (var m in db.FilamentMoves().OrderByDescending(m => m.Id)) db.DeleteFilamentMove(m.Id);
                Assert.Equal(5, db.Filament().Spools);
            }
        }

        [Theory]
        [InlineData("1", 1000)]
        [InlineData("0,75", 750)]
        [InlineData("2.5", 2500)]
        [InlineData("0", 0)]
        [InlineData("1,2345", 0)]
        [InlineData("-1", 0)]
        [InlineData("bir", 0)]
        public void Spool_weight_is_read_in_kilos(string text, int grams)
        {
            Assert.Equal(grams > 0, Weight.TryParse(text, out var g));
            Assert.Equal(grams, g);
        }

        private static string WriteSchema(string folder, int steps, string sql)
        {
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, Database.FileName);
            using (var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                c.Open();
                c.CreateCollation(Database.TextCollation, (a, b) => string.Compare(a, b, Money.Tr, System.Globalization.CompareOptions.IgnoreCase));
                Migrations.Apply(c, Migrations.Steps.Take(steps).ToArray());
                if (sql.Length > 0)
                    using (var cmd = c.CreateCommand())
                    {
                        cmd.CommandText = sql;
                        cmd.ExecuteNonQuery();
                    }
            }
            return path;
        }

        [Theory]
        [InlineData("")]
        [InlineData("UPDATE category SET name = 'Malzemem', active = 0 WHERE id = 3;")]
        public void Third_step_ledger_upgrades_with_the_same_records(string change)
        {
            using (var t = new TempFolder())
            {
                WriteSchema(t.Path, 3, change +
                    "INSERT INTO entry(date, kind, category_id, amount, description) VALUES('2026-12-29','expense',3,1230000,'deneme filamenti');" +
                    "INSERT INTO entry(date, kind, category_id, amount) VALUES('2026-12-20','income',1,500000);");
                var db = Database.Open(t.Path);

                Assert.Single(Directory.GetFiles(Path.Combine(t.Path, "backups"), "*before-update-v3*"));
                Assert.Equal(2, db.Entries(Period.All).Count);
                Assert.Equal(500_000 - 1_230_000, Cash(db));
                Assert.Equal(500_000, db.Summarize(Period.All).Shop.Total);
                Assert.Equal(1_230_000, db.UnlinkedFilamentExpenses().Single().Amount);
                Assert.Empty(db.FilamentPurchases());

                Database.Open(t.Path); // a second start changes nothing
                Assert.Equal(2, db.Entries(Period.All).Count);
            }
        }

        // Two purchases in the fourth step's shape: one linked with mixed rows, one that wrote its expense.
        private const string FourthStepRecords =
            "INSERT INTO entry(id, date, kind, category_id, amount, description) VALUES" +
            "(1,'2026-12-29','expense',3,1230000,'deneme filamenti'),(2,'2026-12-30','expense',3,90000,'Filament');" +
            "INSERT INTO filament_purchase(id, entry_id, owns_entry) VALUES(1,1,0),(2,2,1);" +
            "INSERT INTO filament_item(purchase_id, brand, type, color, spools, spool_grams) VALUES" +
            "(1,'Marka','PLA','Siyah',8,1000),(1,'Marka','PLA','Beyaz',4,1000),(2,'Marka','PETG','Gri',4,500);" +
            "INSERT INTO filament_move(date, brand, type, color, spools, kind) VALUES" +
            "('2026-12-30','Marka','PLA','Siyah',-1,'used'),('2026-12-30','Marka','PETG','Gri',2,'count');";

        [Fact]
        public void Fourth_step_ledger_keeps_counts_weight_money_and_links()
        {
            using (var t = new TempFolder())
            {
                WriteSchema(t.Path, 4, FourthStepRecords);
                var db = Database.Open(t.Path);

                Assert.Single(Directory.GetFiles(Path.Combine(t.Path, "backups"), "*before-update-v4*"));
                var p = db.FilamentPurchases().OrderBy(x => x.Id).ToArray();
                Assert.Equal(new[] { 12, 4 }, p.Select(x => x.Spools).ToArray());
                Assert.Equal(new long[] { 12_000, 2_000 }, p.Select(x => x.Grams).ToArray());
                Assert.Equal(new long[] { 1_230_000, 90_000 }, p.Select(x => x.Amount).ToArray());
                Assert.Equal(new[] { Day, Day.AddDays(1) }, p.Select(x => x.Date).ToArray());
                Assert.Equal(new long[] { 1, 2 }, p.Select(x => x.EntryId).ToArray());
                Assert.Equal(new[] { false, true }, p.Select(x => x.OwnsEntry).ToArray());
                Assert.Equal(17, db.Filament().Spools);
                Assert.Equal(2, db.FilamentMoves().Count);
                Assert.Equal(-1_320_000, Cash(db));
                Assert.Throws<UserError>(() => db.DeleteEntry(1));

                Database.Open(t.Path);
                Assert.Equal(17, db.Filament().Spools);
            }
        }

        [Fact]
        public void Backup_and_restore_carry_filament_records()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(Path.Combine(t.Path, "data"));
                Buy(db, 90_000, 3);
                db.UseSpool(Day);
                var copy = Path.Combine(t.Path, "copy.db");
                Backup.Create(db, copy);

                db.DeleteFilamentMove(db.FilamentMoves().Single().Id);
                db.DeleteFilamentPurchase(db.FilamentPurchases().Single().Id);
                Backup.Restore(db, copy);

                Assert.Equal(2, db.Filament().Spools);
                Assert.Single(db.FilamentMoves());
                Assert.Equal(90_000, db.Entries(Period.All).Single().Amount);
            }
        }

        [Theory]
        [InlineData(3, "INSERT INTO entry(date, kind, category_id, amount) VALUES('2026-12-29','expense',3,1230000);", 0)]
        [InlineData(4, FourthStepRecords, 17)]
        public void Older_backup_restores_and_is_upgraded(int steps, string records, int spools)
        {
            using (var t = new TempFolder())
            {
                var old = WriteSchema(Path.Combine(t.Path, "old"), steps, records);
                var db = Database.Open(Path.Combine(t.Path, "data"));
                Buy(db, 90_000, 3);
                Backup.Restore(db, old);

                Assert.Equal(spools, db.Filament().Spools);
            }
        }

        [Fact]
        public void Excel_export_has_filament_purchases()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(Path.Combine(t.Path, "data"));
                var p = Buy(db, 90_000, 3, 750);
                p.Note = "deneme notu";
                db.Save(p);
                var file = Path.Combine(t.Path, "out.xlsx");
                ExcelExport.Export(db, Period.All, "Tümü", file);

                using (var zip = ZipFile.OpenRead(file))
                {
                    string Read(string name)
                    {
                        using (var r = new StreamReader(zip.GetEntry(name).Open())) return r.ReadToEnd();
                    }
                    Assert.Contains(Strings.PurchaseSheet, Read("xl/workbook.xml"));
                    var sheet = Read("xl/worksheets/sheet4.xml");
                    Assert.Contains("deneme notu", sheet);
                    Assert.Contains(">2.25<", sheet);
                    Assert.Contains(Strings.StockSpools, sheet);
                    Assert.Null(zip.GetEntry("xl/worksheets/sheet5.xml"));
                }
            }
        }
    }
}
