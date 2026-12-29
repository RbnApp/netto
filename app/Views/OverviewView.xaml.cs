using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Netto.Core;

namespace Netto.Views
{
    public partial class OverviewView : UserControl
    {
        public OverviewView()
        {
            InitializeComponent();
            Months.Changed += () => Messages.Try(Refresh);
            Refresh();
        }

        private void Refresh()
        {
            var s = App.Db.Summarize(Period.Month(Session.Month));
            CashIncome.Text = Money.Lira(s.CashIncome);
            IncomeNote.Text = string.Format(Strings.IncomeBreakdownFormat, Money.Lira(s.SalesPayout), Money.Lira(s.OtherIncome));
            Expense.Text = Money.Lira(s.Expense);
            ShowSigned(CashBalance, s.CashBalance);
            SoldQuantity.Text = Money.Count(s.SoldQuantity);
            ReturnNote.Text = s.ReturnedQuantity == 0 ? Strings.NoReturns : string.Format(Strings.ReturnsFormat, Money.Count(s.ReturnedQuantity));
            Revenue.Text = Money.Lira(s.Revenue);
            ShowSigned(NetProfit, s.NetProfit);
            ShowSigned(ShopTotal, s.Shop.Total);
            ShopSales.Text = Money.Lira(s.Shop.SalesProfit);
            ShopIncome.Text = Money.Lira(s.Shop.OtherIncome);
            ShopExpense.Text = Money.Lira(s.Shop.Expense);
            ShopSpread.Text = Money.Lira(s.Shop.SpreadExpense);
            DrawCategories(s);
            DrawMarketplaces(s);
            DrawChart();
        }

        private static void ShowSigned(TextBlock block, long value)
        {
            block.Text = Money.Lira(value);
            block.SetResourceReference(TextBlock.ForegroundProperty, value < 0 ? "Danger" : "Ink");
        }

        private TextBlock Text(string text, bool right = false, string style = null)
        {
            var t = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, Text = text };
            if (style != null) t.Style = (Style)FindResource(style);
            t.Margin = (Thickness)FindResource("RowPadding");
            if (right) { t.TextAlignment = TextAlignment.Right; t.Padding = new Thickness(10, 0, 0, 0); }
            return t;
        }

        private void DrawCategories(Summary s)
        {
            CategoryRows.Children.Clear();
            if (s.ExpenseByCategory.Count == 0)
            {
                CategoryRows.Children.Add(Text(Strings.NoExpenseThisMonth, style: "Note"));
                return;
            }
            foreach (var c in s.ExpenseByCategory)
            {
                var row = new DockPanel();
                var amount = Text(Money.Lira(c.Amount), true);
                DockPanel.SetDock(amount, Dock.Right);
                row.Children.Add(amount);
                row.Children.Add(Text(c.Name));
                CategoryRows.Children.Add(row);
                // Share of total expense
                var share = new Grid { Height = 3 };
                share.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(c.Amount, GridUnitType.Star) });
                share.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, s.Expense - c.Amount), GridUnitType.Star) });
                var bar = new Border();
                bar.SetResourceReference(Border.BackgroundProperty, "Gold");
                share.Children.Add(bar);
                CategoryRows.Children.Add(share);
            }
        }

        private void DrawMarketplaces(Summary s)
        {
            var grid = MarketplaceGrid;
            grid.Children.Clear();
            grid.RowDefinitions.Clear();
            grid.ColumnDefinitions.Clear();
            if (s.ByMarketplace.Count == 0)
            {
                grid.Children.Add(Text(Strings.NoSaleThisMonth, style: "Note"));
                return;
            }
            for (var i = 0; i < 4; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 0 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });

            void Row(string style, params string[] cells)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                for (var i = 0; i < cells.Length; i++)
                {
                    var t = Text(cells[i], i > 0, style);
                    Grid.SetRow(t, grid.RowDefinitions.Count - 1);
                    Grid.SetColumn(t, i);
                    grid.Children.Add(t);
                }
            }

            Row("Note", Strings.Marketplace, Strings.Quantity, Strings.Revenue, Strings.NetProfit);
            foreach (var m in s.ByMarketplace)
                Row(null, m.Name, Money.Count(m.Quantity), Money.Lira(m.Revenue), Money.Lira(m.NetProfit));
        }

        private void DrawChart()
        {
            var months = App.Db.LastMonths(Session.Month);
            var max = Math.Max(1, months.Max(m => Math.Max(m.Value.CashIncome, m.Value.Expense)));
            var height = (double)FindResource("ChartHeight");
            var width = (double)FindResource("BarWidth");
            Chart.Children.Clear();
            foreach (var month in months)
            {
                var bars = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = height };
                var values = new[]
                {
                    (Label: Strings.CashIncome, Value: month.Value.CashIncome, Brush: "Petrol"),
                    (Label: Strings.Expense, Value: month.Value.Expense, Brush: "Gold")
                };
                foreach (var v in values)
                {
                    var bar = new Border
                    {
                        Width = width, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(1, 0, 1, 0),
                        // A negative income (only returns) draws no bar; the figure below shows it.
                        Height = v.Value <= 0 ? 0 : Math.Max(2, height * v.Value / max),
                        ToolTip = v.Label + ": " + Money.Lira(v.Value)
                    };
                    bar.SetResourceReference(Border.BackgroundProperty, v.Brush);
                    bars.Children.Add(bar);
                }
                var baseline = new Border { BorderThickness = new Thickness(0, 0, 0, 1), Child = bars };
                baseline.SetResourceReference(Border.BorderBrushProperty, "Line");

                var column = new StackPanel();
                column.Children.Add(baseline);
                var name = Text(month.Key.ToString("MMM yy", Money.Tr));
                name.TextAlignment = TextAlignment.Center;
                column.Children.Add(name);
                foreach (var v in values)
                {
                    var figure = Text(Money.Lira(v.Value), style: "Note");
                    figure.TextAlignment = TextAlignment.Center;
                    figure.Margin = new Thickness(0);
                    column.Children.Add(figure);
                }
                Chart.Children.Add(column);
            }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var month = Session.Month;
            var period = Period.Month(month);
            var name = DateText.MonthName(month);
            var suffix = month.ToString("yyyy-MM");
            if (Scope.SelectedIndex == 1)
            {
                period = Period.Year(month.Year);
                name = string.Format(Strings.YearFormat, month.Year);
                suffix = month.Year.ToString();
            }
            else if (Scope.SelectedIndex == 2)
            {
                period = Period.All;
                name = Strings.ScopeAll;
                suffix = "all";
            }
            var dialog = new SaveFileDialog
            {
                Title = Strings.ExportExcel, Filter = Strings.ExcelFilter,
                FileName = Product.Name + "-" + suffix + ".xlsx", DefaultExt = ".xlsx"
            };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            if (Messages.Try(() => ExcelExport.Export(App.Db, period, name, dialog.FileName)))
                Messages.Info(string.Format(Strings.ExcelSavedFormat, dialog.FileName));
        }
    }
}
