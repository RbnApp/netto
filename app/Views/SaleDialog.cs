using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Netto.Core;

namespace Netto.Views
{
    /// <summary>Add or edit a sale, with a live calculation on the right.</summary>
    public sealed class SaleDialog
    {
        private readonly Sale _sale;
        private readonly DateBox _date = new DateBox();
        private readonly ComboBox _marketplace = new ComboBox { DisplayMemberPath = "Name" };
        private readonly ComboBox _status = new ComboBox();
        private readonly TextBox _product = new TextBox { MaxLength = 200 };
        private readonly TextBox _orderNo = new TextBox { MaxLength = 60 };
        private readonly TextBox _quantity = new TextBox { MaxLength = 6, TextAlignment = TextAlignment.Right };
        private readonly MoneyBox _price = new MoneyBox();
        private readonly TextBox _rate = new TextBox { MaxLength = 6, TextAlignment = TextAlignment.Right };
        private readonly MoneyBox _shipping = new MoneyBox { Optional = true };
        private readonly MoneyBox _other = new MoneyBox { Optional = true };
        private readonly MoneyBox _cost = new MoneyBox { Optional = true };
        private readonly TextBlock _rateNote = Dialog.ErrorText();
        private readonly TextBlock _error = Dialog.ErrorText();
        private readonly TextBlock _revenue = Figure("CalcRevenue"), _commission = Figure("CalcCommission"),
            _payout = Figure("CalcPayout"), _profit = Figure("CalcNetProfit"), _margin = Figure("CalcMargin");

        public Dialog Window { get; }

        public SaleDialog(Sale sale)
        {
            _sale = sale;
            var rate = Dialog.Field(Strings.CommissionAccess, _rate, "Commission");
            rate.Children.Add(_rateNote);
            var fields = Grid3(
                Dialog.Field(Strings.DateAccess, _date, "Date", _date.Picker),
                Dialog.Field(Strings.MarketplaceAccess, _marketplace, "Marketplace"),
                Dialog.Field(Strings.StatusAccess, _status, "Status"),
                Dialog.Field(Strings.ProductNameAccess, _product, "Product"),
                Dialog.Field(Strings.OrderNoAccess, _orderNo, "OrderNo"),
                Dialog.Field(Strings.QuantityAccess, _quantity, "Quantity"),
                Dialog.Field(Strings.UnitPriceAccess, _price, "UnitPrice", _price.Box),
                rate,
                Dialog.Field(Strings.ShippingAccess, _shipping, "Shipping", _shipping.Box),
                Dialog.Field(Strings.OtherDeductionAccess, _other, "OtherDeduction", _other.Box),
                Dialog.Field(Strings.UnitCostAccess, _cost, "UnitCost", _cost.Box));

            var calculation = new StackPanel();
            calculation.Children.Add(new TextBlock { Text = Strings.Calculation, Style = (Style)Resource("Section") });
            Line(calculation, Strings.Revenue, _revenue);
            Line(calculation, Strings.Commission, _commission);
            Line(calculation, Strings.PayoutLabel, _payout);
            Line(calculation, Strings.NetProfit, _profit);
            Line(calculation, Strings.Margin, _margin);
            calculation.Children.Add(Dialog.Hint(Strings.CalculationHint));
            var card = new Border
            {
                Style = (Style)Resource("Card"), Child = calculation, VerticalAlignment = VerticalAlignment.Top,
                Width = (double)Resource("CalculationWidth"), Margin = (Thickness)Resource("PanelGap")
            };

            var body = new DockPanel();
            DockPanel.SetDock(card, Dock.Right);
            body.Children.Add(card);
            var left = new StackPanel();
            left.Children.Add(fields);
            left.Children.Add(_error);
            body.Children.Add(left);

            Fill();
            Window = new Dialog(sale.Id == 0 ? Strings.NewSale : Strings.EditSaleTitle, body, Save, wide: true);
            Window.Loaded += (_, __) => (sale.Id == 0 ? (IInputElement)_product : _price.Box).Focus();
        }

        private void Fill()
        {
            var isNew = _sale.Id == 0;
            var marketplaces = App.Db.Marketplaces().Where(m => m.Active || m.Id == _sale.MarketplaceId).ToList();
            _marketplace.ItemsSource = marketplaces;
            _marketplace.SelectedItem = marketplaces.FirstOrDefault(m => m.Id == _sale.MarketplaceId) ?? (isNew ? marketplaces.FirstOrDefault() : null);
            _status.ItemsSource = new[]
            {
                new Choice<SaleStatus>(SaleStatus.Completed, Strings.Completed),
                new Choice<SaleStatus>(SaleStatus.Returned, Strings.Returned)
            };
            _status.SelectedIndex = _sale.Status == SaleStatus.Returned ? 1 : 0;
            _date.Value = _sale.Date;
            _product.Text = _sale.ProductName;
            _orderNo.Text = _sale.OrderNo;
            _quantity.Text = _sale.Quantity.ToString();
            _rate.Text = Percent.Plain(isNew ? (_marketplace.SelectedItem as Marketplace)?.CommissionBp ?? 0 : _sale.CommissionBp);
            if (!isNew)
            {
                _price.Value = _sale.UnitPrice;
                _shipping.Value = _sale.Shipping;
                _other.Value = _sale.OtherDeduction;
                _cost.Value = _sale.UnitCost;
            }

            // Changing the marketplace copies its rate; opening a saved sale leaves the stored rate alone.
            _marketplace.SelectionChanged += (_, __) =>
            {
                if (_marketplace.SelectedItem is Marketplace m) _rate.Text = Percent.Plain(m.CommissionBp);
                Recalculate();
            };
            _status.SelectionChanged += (_, __) => Recalculate();
            _quantity.TextChanged += (_, __) => Recalculate();
            _rate.TextChanged += (_, __) => Recalculate();
            foreach (var box in new[] { _price, _shipping, _other, _cost }) box.Changed += Recalculate;
            Recalculate();
        }

        private bool TryQuantity(out int quantity) =>
            int.TryParse(_quantity.Text.Trim(), out quantity) && quantity >= 1 && quantity <= Database.MaxQuantity;

        private SaleStatus Status => ((Choice<SaleStatus>)_status.SelectedItem).Value;

        private void Recalculate()
        {
            var m = _marketplace.SelectedItem as Marketplace;
            var rateOk = Percent.TryParse(_rate.Text, out var rate, out var rateError);
            _rateNote.Text = !rateOk ? rateError : rate == 0 && m != null && m.CommissionBp == 0 ? Strings.NoRateHint : "";

            foreach (var t in new[] { _revenue, _commission, _payout, _profit, _margin }) t.Text = "—";
            if (!rateOk || !TryQuantity(out var quantity) || !_price.TryPeek(out var price) || !_shipping.TryPeek(out var shipping)
                || !_other.TryPeek(out var other) || !_cost.TryPeek(out var cost)) return;

            SaleResult r;
            try { r = Calculator.Sale(quantity, price, rate, shipping, other, cost, Status); }
            catch (OverflowException) { return; }
            _revenue.Text = Money.Lira(r.Revenue);
            _commission.Text = Money.Lira(r.Commission);
            _payout.Text = Money.Lira(r.Payout);
            _profit.Text = Money.Lira(r.NetProfit);
            _profit.SetResourceReference(TextBlock.ForegroundProperty, r.NetProfit < 0 ? "Danger" : "Ink");
            _margin.Text = r.Margin == null ? "—" : "%" + r.Margin.Value.ToString("0.#", Money.Tr);
        }

        private bool Save()
        {
            var errors = "";
            var dateOk = _date.TryRead(out var date);
            var m = _marketplace.SelectedItem as Marketplace;
            if (m == null) errors += Strings.ChooseMarketplace + "\n";
            if (_product.Text.Trim().Length == 0) errors += Strings.EnterProductName + "\n";
            if (!TryQuantity(out var quantity)) errors += Strings.QuantityRange + "\n";
            if (!Percent.TryParse(_rate.Text, out var rate, out var rateError)) errors += rateError + "\n";
            var amountsOk = _price.TryRead(out var price) & _shipping.TryRead(out var shipping)
                            & _other.TryRead(out var other) & _cost.TryRead(out var cost);
            _error.Text = errors.TrimEnd();
            if (!dateOk || !amountsOk || errors.Length > 0) return false;

            _sale.Date = date;
            _sale.MarketplaceId = m.Id;
            _sale.ProductName = _product.Text;
            _sale.OrderNo = _orderNo.Text;
            _sale.Quantity = quantity;
            _sale.UnitPrice = price;
            _sale.CommissionBp = rate;
            _sale.Shipping = shipping;
            _sale.OtherDeduction = other;
            _sale.UnitCost = cost;
            _sale.Status = Status;
            App.Db.Save(_sale);
            return true;
        }

        private static object Resource(string key) => Application.Current.FindResource(key);

        /// <summary>Three equal columns filled row by row, so Tab moves left to right.</summary>
        private static Grid Grid3(params FrameworkElement[] cells)
        {
            var grid = new Grid();
            for (var c = 0; c < 3; c++) grid.ColumnDefinitions.Add(new ColumnDefinition());
            for (var i = 0; i < cells.Length; i++)
            {
                if (i % 3 == 0) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                if (i % 3 < 2) cells[i].Margin = (Thickness)Resource("FieldGap");
                Grid.SetRow(cells[i], i / 3);
                Grid.SetColumn(cells[i], i % 3);
                grid.Children.Add(cells[i]);
            }
            return grid;
        }

        private static TextBlock Figure(string id)
        {
            var t = new TextBlock { TextAlignment = TextAlignment.Right, FontFamily = (FontFamily)Resource("FontStrong") };
            AutomationProperties.SetAutomationId(t, id);
            return t;
        }

        private static void Line(Panel panel, string label, TextBlock value)
        {
            var row = new DockPanel { Margin = (Thickness)Resource("RowPadding") };
            DockPanel.SetDock(value, Dock.Right);
            row.Children.Add(value);
            row.Children.Add(new TextBlock { Text = label });
            panel.Children.Add(row);
        }
    }
}
