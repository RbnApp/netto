using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using Netto;
using Netto.Core;
using Xunit;

namespace Netto.Tests
{
    /// <summary>A throwaway data folder under NETTO_TEST_DIR (or %TEMP%).</summary>
    public sealed class TempFolder : IDisposable
    {
        public string Path { get; }

        public TempFolder()
        {
            var root = Environment.GetEnvironmentVariable("NETTO_TEST_DIR") ?? System.IO.Path.GetTempPath();
            Path = System.IO.Path.Combine(root, "netto-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string File(string name) => System.IO.Path.Combine(Path, name);
        public void Dispose() => Directory.Delete(Path, true);
    }

    public class CalculatorTests
    {
        [Fact]
        public void Completed_sale()
        {
            // 3 x 249,90; commission 21,5 %; shipping 45; other 5; unit cost 60
            var r = Calculator.Sale(3, 24990, 2150, 4500, 500, 6000, SaleStatus.Completed);
            Assert.Equal(74970, r.Revenue);
            Assert.Equal(16119, r.Commission);          // 161,1855 -> 161,19
            Assert.Equal(74970 - 16119 - 4500 - 500, r.Payout);
            Assert.Equal(18000, r.ProductCost);
            Assert.Equal(r.Payout - 18000, r.NetProfit);
            Assert.Equal(47.8m, r.Margin);
        }

        [Fact]
        public void Returned_sale_keeps_only_shipping_and_deductions_as_loss()
        {
            var r = Calculator.Sale(3, 24990, 2150, 4500, 500, 6000, SaleStatus.Returned);
            Assert.Equal(0, r.Revenue);
            Assert.Equal(0, r.Commission);
            Assert.Equal(0, r.ProductCost);
            Assert.Equal(-5000, r.Payout);
            Assert.Equal(-5000, r.NetProfit);
            Assert.Null(r.Margin);
        }

        [Theory]
        [InlineData(50, 100, 1)]     // 0,5 kurus -> up (banker's rounding would give 0)
        [InlineData(250, 100, 3)]    // 2,5 -> 3
        [InlineData(150, 100, 2)]
        [InlineData(10050, 1000, 1005)]
        [InlineData(49, 100, 0)]
        public void Commission_rounds_half_away_from_zero(long revenue, int bp, long expected) =>
            Assert.Equal(expected, Calculator.Commission(revenue, bp));

        [Fact]
        public void Cash_does_not_count_anything_twice()
        {
            var entries = new[]
            {
                new Entry { Kind = EntryKind.Expense, CategoryName = "Filament", Amount = 30000 },
                new Entry { Kind = EntryKind.Income, CategoryName = "Elden", Amount = 1000 }
            };
            var sales = new[]
            {
                new Sale { MarketplaceName = "A", Quantity = 2, UnitPrice = 10000, CommissionBp = 1000, Shipping = 1000, UnitCost = 3000 },
                new Sale { MarketplaceName = "A", Quantity = 1, UnitPrice = 10000, CommissionBp = 1000, Shipping = 2000, UnitCost = 3000, Status = SaleStatus.Returned }
            };
            var s = Calculator.Summarize(entries, sales);
            Assert.Equal(17000 - 2000, s.SalesPayout);
            Assert.Equal(16000, s.CashIncome);
            Assert.Equal(30000, s.Expense);              // product cost is NOT added again
            Assert.Equal(-14000, s.CashBalance);
            Assert.Equal(20000, s.Revenue);
            Assert.Equal(17000 - 6000 - 2000, s.NetProfit);
            Assert.Equal(2, s.SoldQuantity);
            Assert.Equal(1, s.ReturnedQuantity);
            Assert.Single(s.ByMarketplace);
            Assert.Equal(30000, Assert.Single(s.ExpenseByCategory).Amount);
        }
    }

    public class FormatTests
    {
        [Theory]
        [InlineData("1.234,56", 123456)]
        [InlineData("1234,5", 123450)]
        [InlineData("1234,56", 123456)]
        [InlineData("12.50", 1250)]        // dot decimal, never 1250,00
        [InlineData("12.5", 1250)]
        [InlineData("1.234", 123400)]      // grouped thousands
        [InlineData("1.234.567", 123456700)]
        [InlineData("1234.56", 123456)]
        [InlineData("0,05", 5)]
        [InlineData("0", 0)]
        [InlineData(" 250 ₺ ", 25000)]
        [InlineData("250 TL", 25000)]
        [InlineData("999.999.999,99", 99999999999)]
        public void Money_is_read(string text, long expected)
        {
            Assert.True(Money.TryParse(text, out var kurus, out var error), error);
            Assert.Equal(expected, kurus);
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("-5")]
        [InlineData("-1.234,56")]
        [InlineData("1,234.56")]
        [InlineData("12.3456")]
        [InlineData("1.23,45")]
        [InlineData("1.2.3")]
        [InlineData("0.500")]
        [InlineData("12,345")]
        [InlineData("12,")]
        [InlineData(",5")]
        [InlineData("1 234")]
        [InlineData("1e5")]
        [InlineData("1000000000")]
        [InlineData("99999999999999999999999999999999")]
        public void Bad_money_is_rejected(string text)
        {
            Assert.False(Money.TryParse(text, out _, out var error));
            Assert.False(string.IsNullOrEmpty(error));
        }

        [Fact]
        public void Money_round_trips()
        {
            foreach (var k in new long[] { 0, 1, 99, 100, 123456, 100000, 99999999999 })
            {
                Assert.True(Money.TryParse(Money.Plain(k), out var back, out _));
                Assert.Equal(k, back);
            }
            Assert.Equal("-1.234,50 ₺", Money.Lira(-123450));
        }

        [Fact]
        public void Percent_and_date()
        {
            Assert.True(Percent.TryParse("21,5", out var bp, out _));
            Assert.Equal(2150, bp);
            Assert.True(Percent.TryParse("", out bp, out _));
            Assert.Equal(0, bp);
            Assert.False(Percent.TryParse("101", out _, out _));
            Assert.False(Percent.TryParse("-1", out _, out _));
            Assert.True(DateText.TryParse("5.3.2026", out var d));
            Assert.Equal(new DateTime(2026, 3, 5), d);
            Assert.False(DateText.TryParse("31.02.2026", out _));
            Assert.False(DateText.TryParse("5.3.26", out _));
        }
    }

    public class DatabaseTests
    {
        private static Entry AddExpense(Database db, long amount, DateTime date)
        {
            var category = db.Categories().First(c => c.Kind == EntryKind.Expense);
            var entry = new Entry { Date = date, Kind = EntryKind.Expense, CategoryId = category.Id, Amount = amount, Description = "PLA" };
            db.Save(entry);
            return entry;
        }

        private static Sale AddSale(Database db, DateTime date)
        {
            var sale = new Sale
            {
                Date = date, MarketplaceId = db.Marketplaces()[0].Id, ProductName = "Vazo", OrderNo = "A-1",
                Quantity = 2, UnitPrice = 15000, CommissionBp = 1800, Shipping = 3000, UnitCost = 2500
            };
            db.Save(sale);
            return sale;
        }

        [Fact]
        public void New_ledger_has_seed_data_and_zero_rates()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                Assert.True(File.Exists(t.File("netto.db")));
                Assert.Equal(Strings.DefaultMarketplaces, db.Marketplaces().Select(m => m.Name));
                Assert.All(db.Marketplaces(), m => Assert.Equal(0, m.CommissionBp));
                Assert.Equal(2, db.Categories().Count(c => c.Kind == EntryKind.Income));
                Assert.Equal(11, db.Categories().Count(c => c.Kind == EntryKind.Expense));
            }
        }

        [Fact]
        public void Records_survive_reopening_and_can_be_edited_and_deleted()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var date = new DateTime(2026, 12, 24);
                var entry = AddExpense(db, 12345, date);
                var sale = AddSale(db, date);

                db = Database.Open(t.Path);
                var month = Period.Month(date);
                Assert.Equal(12345, Assert.Single(db.Entries(month)).Amount);
                var read = Assert.Single(db.Sales(month));
                Assert.Equal(30000 - 5400 - 3000 - 5000, read.Calculate().NetProfit);
                Assert.Equal("Trendyol", read.MarketplaceName);
                Assert.Empty(db.Sales(Period.Month(date.AddMonths(1))));

                // A later rate change must not rewrite the sale.
                var marketplace = db.Marketplaces()[0];
                marketplace.CommissionBp = 2500;
                db.Save(marketplace);
                Assert.Equal(1800, db.Sales(month)[0].CommissionBp);

                read.Status = SaleStatus.Returned;
                db.Save(read);
                Assert.Equal(SaleStatus.Returned, db.Sales(month)[0].Status);

                db.DeleteEntry(entry.Id);
                db.DeleteSale(sale.Id);
                Assert.Empty(db.Entries(Period.All));
                Assert.Empty(db.Sales(Period.All));
            }
        }

        [Fact]
        public void Used_terms_cannot_be_deleted_and_names_are_unique()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var entry = AddExpense(db, 100, DateTime.Today);
                AddSale(db, DateTime.Today);
                Assert.Throws<UserError>(() => db.DeleteCategory(entry.CategoryId));
                Assert.Throws<UserError>(() => db.DeleteMarketplace(db.Marketplaces()[0].Id));
                db.DeleteMarketplace(db.Marketplaces()[1].Id);
                Assert.Throws<UserError>(() => db.Save(new Marketplace { Name = "TRENDYOL" }));
                Assert.Throws<UserError>(() => db.Save(new Category { Name = "  ", Kind = EntryKind.Expense }));
                Assert.Throws<UserError>(() => db.Save(new Entry { Kind = EntryKind.Income, CategoryId = entry.CategoryId, Amount = 5, Date = DateTime.Today }));
            }
        }

        [Fact]
        public void Migration_backs_up_first_and_keeps_data()
        {
            using (var t = new TempFolder())
            {
                AddExpense(Database.Open(t.Path), 777, DateTime.Today);
                var steps = Migrations.Steps.Concat(new[] { "CREATE TABLE note(id INTEGER PRIMARY KEY, text TEXT)" }).ToArray();
                var db = Database.Open(t.Path, steps);
                using (var c = db.Connect()) Assert.Equal(steps.Length, Migrations.Version(c));
                Assert.Equal(777, Assert.Single(db.Entries(Period.All)).Amount);
                var backup = Assert.Single(Directory.GetFiles(t.File("backups"), "before-update-v" + Migrations.Current + "-*.db"));
                using (var c = Database.Connect(backup, Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly))
                    Assert.Equal(Migrations.Current, Migrations.Version(c));
                // Opening again: nothing to do, no second backup.
                Database.Open(t.Path, steps);
                Assert.Single(Directory.GetFiles(t.File("backups")));
            }
        }

        [Fact]
        public void Failing_migration_is_rolled_back()
        {
            using (var t = new TempFolder())
            {
                Database.Open(t.Path);
                var steps = Migrations.Steps.Concat(new[] { "CREATE TABLE half(id INTEGER); CREATE TABLE category(id INTEGER)" }).ToArray();
                Assert.Throws<UserError>(() => Database.Open(t.Path, steps));
                var db = Database.Open(t.Path);
                using (var c = db.Connect())
                {
                    Assert.Equal(Migrations.Current, Migrations.Version(c));
                    using (var cmd = Database.Command(c, "SELECT COUNT(*) FROM sqlite_master WHERE name='half'"))
                        Assert.Equal(0L, cmd.ExecuteScalar());
                }
            }
        }

        [Fact]
        public void Newer_schema_is_refused_and_left_untouched()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                using (var c = db.Connect())
                using (var cmd = Database.Command(c, "PRAGMA user_version = 99")) cmd.ExecuteNonQuery();
                var before = File.ReadAllBytes(db.FilePath);
                var error = Assert.Throws<UserError>(() => Database.Open(t.Path));
                Assert.Contains("yeni bir sürümüyle", error.Message);
                Assert.Equal(before, File.ReadAllBytes(db.FilePath));
            }
        }

        [Fact]
        public void Backup_and_restore()
        {
            using (var t = new TempFolder())
            using (var other = new TempFolder())
            {
                var db = Database.Open(t.Path);
                AddExpense(db, 111, DateTime.Today);
                var backup = other.File("yedek.db");
                Backup.Create(db, backup);
                Backup.Create(db, backup);   // overwriting works
                Assert.Equal(new[] { "yedek.db" }, Directory.GetFiles(other.Path).Select(Path.GetFileName));

                AddExpense(db, 222, DateTime.Today);
                var bytes = File.ReadAllBytes(backup);
                var previous = Backup.Restore(db, backup);
                Assert.Equal(111, Assert.Single(db.Entries(Period.All)).Amount);
                Assert.Equal(bytes, File.ReadAllBytes(backup));
                Assert.Empty(Directory.GetDirectories(t.Path, "temp-*"));

                // The automatic copy brings back what was there before.
                Backup.Restore(db, previous);
                Assert.Equal(2, db.Entries(Period.All).Count);
            }
        }

        [Fact]
        public void Restore_reads_uncheckpointed_wal_content()
        {
            using (var t = new TempFolder())
            using (var other = new TempFolder())
            {
                var source = Database.Open(other.Path);
                using (var c = source.Connect())
                {
                    using (var cmd = Database.Command(c, "PRAGMA journal_mode=WAL; PRAGMA wal_autocheckpoint=0")) cmd.ExecuteNonQuery();
                    // The observer connection must have read the WAL, or closing the writer checkpoints it.
                    using (var cmd = Database.Command(c, "SELECT COUNT(*) FROM entry")) cmd.ExecuteScalar();
                    AddExpense(source, 333, DateTime.Today);
                    Assert.True(new FileInfo(source.FilePath + "-wal").Length > 0);
                    var db = Database.Open(t.Path);
                    // Copy the pair while the writer is still open, as a user copying files would.
                    var copy = other.File("kopya.db");
                    File.Copy(source.FilePath, copy);
                    File.Copy(source.FilePath + "-wal", copy + "-wal");
                    Backup.Restore(db, copy);
                    Assert.Equal(333, Assert.Single(db.Entries(Period.All)).Amount);
                    Assert.False(File.Exists(db.FilePath + "-wal"));
                }
            }
        }

        [Fact]
        public void Invalid_backup_is_refused_and_ledger_unchanged()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                AddExpense(db, 444, DateTime.Today);
                File.WriteAllText(t.File("junk.db"), "this is not a database, only some text that is long enough to be read as a header");
                Assert.Throws<UserError>(() => Backup.Restore(db, t.File("junk.db")));
                File.WriteAllBytes(t.File("empty.db"), new byte[0]);
                Assert.Throws<UserError>(() => Backup.Restore(db, t.File("empty.db")));
                Assert.Throws<UserError>(() => Backup.Restore(db, t.File("missing.db")));
                Assert.Throws<UserError>(() => Backup.Restore(db, db.FilePath));
                Assert.Throws<UserError>(() => Backup.Create(db, db.FilePath));
                Assert.Equal(444, Assert.Single(db.Entries(Period.All)).Amount);
                Assert.False(Directory.Exists(t.File("backups")));
            }
        }

        [Fact]
        public void Excel_export_has_numbers_dates_and_no_formulas()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var date = new DateTime(2026, 12, 24);
                var category = db.Categories().First(c => c.Kind == EntryKind.Expense);
                db.Save(new Entry { Date = date, Kind = EntryKind.Expense, CategoryId = category.Id, Amount = 123456, Description = "=1+1 <&> \"x\"\u0001" });
                AddSale(db, date);
                var file = t.File("out.xlsx");
                ExcelExport.Export(db, Period.Month(date), "Aralık 2026", file);
                var keep = Environment.GetEnvironmentVariable("NETTO_KEEP_XLSX");
                if (keep != null) File.Copy(file, keep, true);

                XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                using (var zip = ZipFile.OpenRead(file))
                {
                    Dictionary<string, XElement> Cells(int sheet)
                    {
                        using (var s = zip.GetEntry("xl/worksheets/sheet" + sheet + ".xml").Open())
                            return XDocument.Load(s).Descendants(ns + "c").ToDictionary(c => (string)c.Attribute("r"));
                    }
                    var entries = Cells(1);
                    Assert.Equal("Tarih", entries["A1"].Value);
                    Assert.Equal(date.ToOADate().ToString(), entries["A2"].Value);
                    Assert.Equal("3", (string)entries["A2"].Attribute("s"));
                    Assert.Equal("1234.56", entries["D2"].Value);
                    Assert.Null(entries["D2"].Attribute("t"));
                    Assert.Equal("=1+1 <&> \"x\"", entries["E2"].Value);
                    Assert.Equal("inlineStr", (string)entries["E2"].Attribute("t"));

                    var sales = Cells(2);
                    Assert.Equal("Net Kâr".ToLower(Money.Tr), sales["N1"].Value.ToLower(Money.Tr));
                    Assert.Equal("300", sales["G2"].Value);
                    Assert.Equal("0.18", sales["H2"].Value);
                    Assert.Equal("166", sales["N2"].Value);
                    Assert.Equal("Tamamlandı", sales["O2"].Value);

                    var overview = Cells(3);
                    Assert.Equal("Aralık 2026", overview["B1"].Value);

                    foreach (var part in zip.Entries)
                        using (var s = part.Open()) Assert.Empty(XDocument.Load(s).Descendants(ns + "f"));
                }
            }
        }
    }

    public class CategoryStepTests
    {
        private static string[] ExpenseNames(Database db) =>
            db.Categories().Where(c => c.Kind == EntryKind.Expense).Select(c => c.Name).ToArray();

        /// <summary>A ledger as the second schema step left it, then the given statements.</summary>
        private static Database WriteSecondSchema(string folder, string sql)
        {
            var db = Database.Open(folder, Migrations.Steps.Take(2).ToArray());
            using (var c = db.Connect())
            using (var cmd = Database.Command(c, sql))
                cmd.ExecuteNonQuery();
            return db;
        }

        [Fact]
        public void New_ledger_lists_the_new_categories_above_other_expense()
        {
            using (var t = new TempFolder())
                Assert.Equal(new[]
                {
                    "Filament / Reçine", "Paketleme", "Kargo (satış dışı)", "Kira", "Fatura (elektrik, su, internet)",
                    "Yedek parça / Bakım", "Reklam", "Demirbaş", "Tadilat / Kurulum", "Ürün malzemesi", "Diğer gider"
                }, ExpenseNames(Database.Open(t.Path)));
        }

        [Fact]
        public void Upgrade_keeps_entries_cash_and_shop_profit()
        {
            using (var t = new TempFolder())
            {
                var old = WriteSecondSchema(t.Path, @"
                    INSERT INTO entry(date, kind, category_id, amount, description, spread_start, spread_months)
                      SELECT '2026-12-05', 'expense', id, 850000, 'kira', '2026-12-01', 12 FROM category WHERE name = 'Kira';
                    INSERT INTO entry(date, kind, category_id, amount, description)
                      SELECT '2026-12-06', 'expense', id, 90000, 'nozul' FROM category WHERE name = 'Makine / Yedek parça';
                    INSERT INTO sale(date, marketplace_id, product_name, order_no, quantity, unit_price, commission_bp,
                                     shipping, other_deduction, unit_cost, status)
                      VALUES('2026-12-07', 1, 'Vazo', '', 2, 15000, 1800, 3000, 0, 2500, 'completed');");
                var month = Period.Month(new DateTime(2026, 12, 1));
                // The old schema has the same columns, so the same queries read it before the upgrade.
                var before = old.Summarize(month);
                var rows = old.Entries(Period.All)
                    .Select(e => (e.Id, e.Date, e.CategoryId, e.Amount, e.Description, e.SpreadStart, e.SpreadMonths)).ToList();

                var db = Database.Open(t.Path);

                var after = db.Summarize(month);
                Assert.Equal(rows, db.Entries(Period.All)
                    .Select(e => (e.Id, e.Date, e.CategoryId, e.Amount, e.Description, e.SpreadStart, e.SpreadMonths)).ToList());
                Assert.Equal(before.Expense, after.Expense);
                Assert.Equal(before.CashBalance, after.CashBalance);
                Assert.Equal(before.Shop.Expense, after.Shop.Expense);
                Assert.Equal(before.Shop.Total, after.Shop.Total);
                Assert.Equal("Yedek parça / Bakım", db.Entries(Period.All).Single(e => e.Description == "nozul").CategoryName);
                Assert.Single(Directory.GetFiles(t.File("backups"), "before-update-v2-*.db"));
            }
        }

        [Fact]
        public void Renamed_category_and_already_added_names_are_left_alone()
        {
            using (var t = new TempFolder())
            {
                WriteSecondSchema(t.Path, @"
                    UPDATE category SET name = 'Yazıcı parçası' WHERE name = 'Makine / Yedek parça';
                    INSERT INTO category(name, kind, active, in_profit) VALUES('DEMİRBAŞ', 'expense', 0, 0);
                    INSERT INTO category(name, kind) VALUES('Ürün malzemesi', 'income');");
                var db = Database.Open(t.Path);
                var expenses = db.Categories().Where(c => c.Kind == EntryKind.Expense).ToList();

                Assert.Contains(expenses, c => c.Name == "Yazıcı parçası");
                Assert.DoesNotContain(expenses, c => c.Name == Strings.PartsCategory);
                var own = Assert.Single(expenses, c => c.Name == "DEMİRBAŞ");
                Assert.False(own.Active);
                Assert.False(own.InProfit);
                Assert.DoesNotContain(expenses, c => c.Name == Strings.EquipmentCategory);
                // An income category with the same name does not count.
                Assert.Single(expenses, c => c.Name == Strings.ProductMaterialCategory);
                Assert.Equal(Strings.OtherExpenseCategory, expenses.Last().Name);
            }
        }

        [Fact]
        public void Rename_is_skipped_when_the_new_name_already_exists()
        {
            using (var t = new TempFolder())
            {
                WriteSecondSchema(t.Path, "INSERT INTO category(name, kind) VALUES('yedek parça / bakım', 'expense')");
                var names = ExpenseNames(Database.Open(t.Path));
                Assert.Contains(Strings.OldPartsCategory, names);
                Assert.Contains("yedek parça / bakım", names);
                Assert.DoesNotContain(Strings.PartsCategory, names);
            }
        }
    }

    public class DialogKeyboardTests
    {
        [Fact]
        public void Enter_in_a_date_field_commits_the_date_and_saves_once()
        {
            var saves = 0;
            DateTime? picked = null;
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    Thread.CurrentThread.CurrentCulture = Money.Tr;
                    var picker = new DatePicker();
                    var other = new TextBox();
                    var panel = new StackPanel();
                    panel.Children.Add(picker);
                    panel.Children.Add(other);
                    var window = new Window
                    {
                        Content = panel, Width = 200, Height = 100, Left = -20000, Top = 0,
                        WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false, ShowInTaskbar = false
                    };
                    Netto.Views.Dialog.SaveOnEnterInDateFields(window, () => { saves++; picked = picker.SelectedDate; });
                    window.Show();
                    window.UpdateLayout();

                    var box = (TextBox)picker.Template.FindName("PART_TextBox", picker);
                    box.Text = "03.12.2026";
                    PressEnter(box);
                    PressEnter(other); // elsewhere Enter belongs to the default button, not to this handler
                    window.Close();
                }
                catch (Exception ex) { failure = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            Assert.Null(failure);
            Assert.Equal(1, saves);
            Assert.Equal(new DateTime(2026, 12, 3), picked);
        }

        private static void PressEnter(UIElement target) => target.RaiseEvent(
            new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(target), 0, Key.Enter)
            {
                RoutedEvent = Keyboard.KeyDownEvent
            });
    }

    public class WindowPlacementTests
    {
        private static readonly WindowPlacement.Bounds[] OneScreen = { new WindowPlacement.Bounds(0, 0, 1920, 1032) };

        private static WindowPlacement.Bounds B(int left, int top, int width, int height) =>
            new WindowPlacement.Bounds(left, top, width, height);

        [Theory]
        [InlineData(100, 80, 1234, 777, false)]
        [InlineData(-1920, -7, 960, 1047, true)]
        public void Saved_text_reads_back_the_same(int left, int top, int width, int height, bool maximized)
        {
            var state = new WindowPlacement.State { Bounds = B(left, top, width, height), Maximized = maximized };
            var read = WindowPlacement.Parse(WindowPlacement.Format(state));
            Assert.Equal(state, read.Value);
        }

        [Theory]
        [InlineData("")]
        [InlineData("garbage")]
        [InlineData("1;10;10;abc;500;0")]
        [InlineData("1;10;10;0;500;0")]
        [InlineData("1;10;10;800;-5;0")]
        [InlineData("1;-2147483648;10;800;500;0")]
        [InlineData("2;10;10;800;500;0")]
        [InlineData("1;10;10;800;500")]
        public void Damaged_text_is_ignored(string text) => Assert.Null(WindowPlacement.Parse(text));

        [Fact]
        public void Missing_or_damaged_file_means_no_saved_placement()
        {
            using (var temp = new TempFolder())
            {
                var file = Path.Combine(temp.Path, WindowPlacement.FileName);
                Assert.Null(WindowPlacement.Load(file));
                File.WriteAllBytes(file, new byte[] { 0, 1, 2, 250, 251 });
                Assert.Null(WindowPlacement.Load(file));
                File.WriteAllText(file, new string('9', 100000));
                Assert.Null(WindowPlacement.Load(file));
            }
        }

        [Theory]
        [InlineData(100, 80, 1200, 720)]   // ordinary
        [InlineData(-7, 0, 974, 1039)]     // snapped to the left half
        [InlineData(1500, 600, 900, 600)]  // hanging over the right and bottom edge, title bar reachable
        public void Visible_window_is_left_exactly_where_it_was(int left, int top, int width, int height) =>
            Assert.Equal(B(left, top, width, height), WindowPlacement.Fit(B(left, top, width, height), OneScreen));

        [Fact]
        public void Second_screen_is_kept_while_it_exists_and_left_when_removed()
        {
            var two = new[] { OneScreen[0], B(-2560, 0, 2560, 1400) };
            var onSecond = B(-2000, 100, 1600, 900);
            Assert.Equal(onSecond, WindowPlacement.Fit(onSecond, two));
            Assert.Equal(B(0, 100, 1600, 900), WindowPlacement.Fit(onSecond, OneScreen));
        }

        [Fact]
        public void Lost_or_oversized_window_is_brought_onto_the_screen()
        {
            Assert.Equal(B(720, 312, 1200, 720), WindowPlacement.Fit(B(5000, 4000, 1200, 720), OneScreen));
            Assert.Equal(B(100, 0, 1200, 720), WindowPlacement.Fit(B(100, -900, 1200, 720), OneScreen)); // title bar above the screen
            Assert.Equal(B(0, 0, 1920, 1032), WindowPlacement.Fit(B(10, 10, 3000, 2000), OneScreen));
        }
    }

    public class SpreadTests
    {
        private static Entry Rent(long amount, DateTime paid, DateTime start, int months, bool inProfit = true) => new Entry
        {
            Kind = EntryKind.Expense, Amount = amount, Date = paid, SpreadStart = start, SpreadMonths = months,
            CategoryInProfit = inProfit, CategoryName = "Kira"
        };

        private static DateTime M(int year, int month) => new DateTime(year, month, 1);

        [Fact]
        public void Yearly_rent_is_charged_monthly_from_its_start_month()
        {
            var rent = Rent(12_000_000, new DateTime(2026, 12, 24), M(2027, 1), 12);
            Assert.Equal(0, Calculator.AmountIn(rent, Period.Month(M(2026, 12)))); // paid then, not charged then
            for (var i = 0; i < 12; i++) Assert.Equal(1_000_000, Calculator.AmountIn(rent, Period.Month(M(2027, 1).AddMonths(i))));
            Assert.Equal(0, Calculator.AmountIn(rent, Period.Month(M(2028, 1))));
            Assert.Equal(12_000_000, Calculator.AmountIn(rent, Period.Year(2027)));
            Assert.Equal(0, Calculator.AmountIn(rent, Period.Year(2026)));
            Assert.Equal(12_000_000, Calculator.AmountIn(rent, Period.All));
        }

        [Theory]
        [InlineData(10_000, 3)]
        [InlineData(100, 7)]
        [InlineData(5, 12)]
        [InlineData(99_999_999_999L, 120)]
        public void Shares_add_up_to_the_amount_and_leftover_kurus_go_to_the_first_months(long amount, int months)
        {
            var shares = Enumerable.Range(0, months).Select(i => Calculator.MonthShare(amount, months, i)).ToList();
            Assert.Equal(amount, shares.Sum());
            Assert.InRange(shares.Max() - shares.Min(), 0, 1);
            Assert.Equal(shares.OrderByDescending(x => x), shares);
            Assert.Equal(0, Calculator.MonthShare(amount, months, months));
            Assert.Equal(0, Calculator.MonthShare(amount, months, -1));
        }

        [Fact]
        public void Spread_crosses_the_year_and_may_start_before_the_payment()
        {
            var bill = Rent(10_000, new DateTime(2027, 2, 15), M(2026, 11), 3);
            Assert.Equal(3_334, Calculator.AmountIn(bill, Period.Month(M(2026, 11))));
            Assert.Equal(3_333, Calculator.AmountIn(bill, Period.Month(M(2027, 1))));
            Assert.Equal(0, Calculator.AmountIn(bill, Period.Month(M(2027, 2))));
            Assert.Equal(6_667, Calculator.AmountIn(bill, Period.Year(2026)));
            Assert.Equal(3_333, Calculator.AmountIn(bill, Period.Year(2027)));
        }

        [Fact]
        public void Shop_profit_counts_only_categories_that_take_part()
        {
            var january = Period.Month(M(2027, 1));
            var entries = new[]
            {
                Rent(12_000, new DateTime(2026, 12, 1), M(2027, 1), 12),
                Rent(500, new DateTime(2027, 1, 5), M(2027, 1), 0),
                Rent(9_999, new DateTime(2027, 1, 6), M(2027, 1), 0, inProfit: false),
                new Entry { Kind = EntryKind.Income, Amount = 700, Date = new DateTime(2027, 1, 7) },
                new Entry { Kind = EntryKind.Income, Amount = 8_888, Date = new DateTime(2027, 1, 8), CategoryInProfit = false }
            };
            var shop = Calculator.Profit(january, entries, 5_000);
            Assert.Equal(700, shop.OtherIncome);
            Assert.Equal(1_500, shop.Expense);
            Assert.Equal(1_000, shop.SpreadExpense);
            Assert.Equal(5_000 + 700 - 1_500, shop.Total);
        }

        [Fact]
        public void Database_keeps_cash_on_the_payment_date_and_spreads_only_the_shop_profit()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var rentCategory = db.Categories().First(c => c.Name == "Kira");
                var entry = new Entry
                {
                    Kind = EntryKind.Expense, CategoryId = rentCategory.Id, Amount = 12_000_000,
                    Date = new DateTime(2026, 12, 24), SpreadStart = new DateTime(2027, 1, 15), SpreadMonths = 12
                };
                db.Save(entry);
                db = Database.Open(t.Path);

                var read = Assert.Single(db.Entries(Period.All));
                Assert.Equal(M(2027, 1), read.SpreadStart); // stored as the month
                Assert.Equal(12, read.SpreadMonths);

                var december = db.Summarize(Period.Month(M(2026, 12)));
                Assert.Equal(12_000_000, december.Expense);
                Assert.Equal(0, december.Shop.Expense);
                foreach (var month in new[] { M(2027, 1), M(2027, 12) })
                {
                    var s = db.Summarize(Period.Month(month));
                    Assert.Equal(0, s.Expense); // no payment in this month
                    Assert.Equal(1_000_000, s.Shop.Expense);
                    Assert.Equal(-1_000_000, s.Shop.Total);
                }
                Assert.Equal(0, db.Summarize(Period.Month(M(2028, 1))).Shop.Expense);
                Assert.Equal(12_000_000, db.LastMonths(M(2027, 5))[0].Value.Expense); // the chart stays cash

                // Switching the category off removes it from the shop profit, not from cash.
                rentCategory.InProfit = false;
                db.Save(rentCategory);
                Assert.Equal(0, db.Summarize(Period.Month(M(2027, 1))).Shop.Expense);
                Assert.Equal(12_000_000, db.Summarize(Period.Month(M(2026, 12))).Expense);
                rentCategory.InProfit = true;
                db.Save(rentCategory);

                // Editing the record and turning spreading off puts it back into its payment month.
                read = db.Entries(Period.All)[0];
                read.SpreadMonths = 0;
                db.Save(read);
                Assert.Null(db.Entries(Period.All)[0].SpreadStart);
                Assert.Equal(12_000_000, db.Summarize(Period.Month(M(2026, 12))).Shop.Expense);
                Assert.Equal(0, db.Summarize(Period.Month(M(2027, 1))).Shop.Expense);
            }
        }

        [Fact]
        public void Invalid_spreading_is_refused()
        {
            using (var t = new TempFolder())
            {
                var db = Database.Open(t.Path);
                var expense = db.Categories().First(c => c.Kind == EntryKind.Expense);
                var income = db.Categories().First(c => c.Kind == EntryKind.Income);
                foreach (var months in new[] { 1, 121, -3 })
                    Assert.Throws<UserError>(() => db.Save(new Entry
                    {
                        Kind = EntryKind.Expense, CategoryId = expense.Id, Amount = 100, Date = DateTime.Today,
                        SpreadStart = DateTime.Today, SpreadMonths = months
                    }));
                Assert.Throws<UserError>(() => db.Save(new Entry
                {
                    Kind = EntryKind.Income, CategoryId = income.Id, Amount = 100, Date = DateTime.Today,
                    SpreadStart = DateTime.Today, SpreadMonths = 12
                }));
                Assert.Empty(db.Entries(Period.All));
            }
        }

        [Fact]
        public void Only_filament_and_product_material_are_left_out_by_default()
        {
            using (var t = new TempFolder())
                Assert.Equal(new[] { Strings.MaterialCategory, Strings.ProductMaterialCategory },
                    Database.Open(t.Path).Categories().Where(c => !c.InProfit).Select(c => c.Name));
        }

        /// <summary>A ledger exactly as the first release wrote it, with a sale and two entries.</summary>
        private static void WriteFirstSchema(string folder)
        {
            var db = Database.Open(folder, Migrations.Steps.Take(1).ToArray());
            using (var c = db.Connect())
            using (var cmd = Database.Command(c, @"
                INSERT INTO entry(date, kind, category_id, amount, description)
                  SELECT '2026-12-05', 'expense', id, 850000, 'kira' FROM category WHERE name = 'Kira';
                INSERT INTO entry(date, kind, category_id, amount, description)
                  SELECT '2026-12-06', 'expense', id, 420000, 'pla' FROM category WHERE name = 'Filament / Reçine';
                INSERT INTO sale(date, marketplace_id, product_name, order_no, quantity, unit_price, commission_bp,
                                 shipping, other_deduction, unit_cost, status)
                  VALUES('2026-12-07', 1, 'Vazo', '', 2, 15000, 1800, 3000, 0, 2500, 'completed');"))
                cmd.ExecuteNonQuery();
        }

        private static void AssertSameFigures(Database db)
        {
            var s = db.Summarize(Period.Month(M(2026, 12)));
            Assert.Equal(1_270_000, s.Expense);
            Assert.Equal(30000 - 5400 - 3000, s.CashIncome);
            Assert.Equal(30000 - 5400 - 3000 - 5000, s.NetProfit);
            Assert.All(db.Entries(Period.All), e => Assert.Equal(0, e.SpreadMonths));
            Assert.Equal(850_000, s.Shop.Expense); // rent counts, filament is already in the sale's cost
        }

        [Fact]
        public void First_release_ledger_is_backed_up_and_keeps_its_figures()
        {
            using (var t = new TempFolder())
            {
                WriteFirstSchema(t.Path);
                var db = Database.Open(t.Path);
                using (var c = db.Connect()) Assert.Equal(Migrations.Current, Migrations.Version(c));
                AssertSameFigures(db);
                var copy = Assert.Single(Directory.GetFiles(System.IO.Path.Combine(t.Path, "backups"), "before-update-v1-*.db"));
                using (var c = Database.Connect(copy, Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly))
                    Assert.Equal(1, Migrations.Version(c));
            }
        }

        [Fact]
        public void First_release_backup_can_be_restored()
        {
            using (var old = new TempFolder())
            using (var t = new TempFolder())
            {
                WriteFirstSchema(old.Path);
                var db = Database.Open(t.Path);
                Backup.Restore(db, old.File("netto.db"));
                using (var c = db.Connect()) Assert.Equal(Migrations.Current, Migrations.Version(c));
                AssertSameFigures(db);
            }
        }
    }
}
