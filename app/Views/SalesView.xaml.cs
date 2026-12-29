using System.Linq;
using System.Windows.Controls;
using Netto.Core;

namespace Netto.Views
{
    public partial class SalesView : UserControl, ICanAddNew
    {
        /// <summary>A list row: the sale and its calculation.</summary>
        public sealed class Row
        {
            public Sale Sale { get; set; }
            public SaleResult Result { get; set; }
            public string StatusName => Sale.Status == SaleStatus.Returned ? Strings.Returned : Strings.Completed;
        }

        public SalesView()
        {
            InitializeComponent();
            MarketplaceFilter.ItemsSource = Choice<Marketplace>.List(Strings.AllMarketplaces, App.Db.Marketplaces(), m => m.Name);
            MarketplaceFilter.SelectedIndex = 0;

            Months.Changed += Refresh;
            AllMonths.Click += (_, __) => { Months.IsEnabled = AllMonths.IsChecked != true; Refresh(); };
            MarketplaceFilter.SelectionChanged += (_, __) => Refresh();
            Search.TextChanged += (_, __) => Refresh();
            NewSaleButton.Click += (_, __) => AddNew();
            EditButton.Click += (_, __) => EditSelected();
            DeleteButton.Click += (_, __) => DeleteSelected();
            List.SelectionChanged += (_, __) => EditButton.IsEnabled = DeleteButton.IsEnabled = List.SelectedItem != null;
            Grids.Wire(List, EditSelected, DeleteSelected);
            Refresh();
        }

        public void AddNew() => Open(new Sale { Date = Session.NewRecordDate });

        private void Refresh() => Messages.Try(() =>
        {
            var marketplace = ((Choice<Marketplace>)MarketplaceFilter.SelectedItem).Value;
            var part = Search.Text.Trim();
            var sales = App.Db.Sales(AllMonths.IsChecked == true ? Period.All : Period.Month(Session.Month))
                .Where(s => marketplace == null || s.MarketplaceId == marketplace.Id)
                .Where(s => part.Length == 0 || Grids.Contains(s.ProductName, part) || Grids.Contains(s.OrderNo, part))
                .ToList();
            List.ItemsSource = sales.Select(s => new Row { Sale = s, Result = s.Calculate() }).ToList();
            var sum = Calculator.Summarize(new Entry[0], sales);
            Totals.Text = string.Format(Strings.SalesTotalFormat, sales.Count,
                Money.Lira(sum.Revenue), Money.Lira(sum.SalesPayout), Money.Lira(sum.NetProfit));
            Empty.Text = sales.Count > 0 ? "" : Strings.NoSales;
            EditButton.IsEnabled = DeleteButton.IsEnabled = false;
        });

        private void EditSelected()
        {
            if (List.SelectedItem is Row r) Open(r.Sale);
        }

        private void Open(Sale sale)
        {
            if (Messages.Try(() => { if (new SaleDialog(sale).Window.ShowDialog() == true) Refresh(); })) List.Focus();
        }

        private void DeleteSelected()
        {
            if (!(List.SelectedItem is Row r)) return;
            if (!Messages.Confirm(string.Format(Strings.ConfirmDeleteSaleFormat,
                    DateText.Short(r.Sale.Date), r.Sale.MarketplaceName, r.Sale.ProductName), Strings.Delete)) return;
            Messages.Try(() => App.Db.DeleteSale(r.Sale.Id));
            Refresh();
        }
    }
}
