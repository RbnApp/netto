using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Netto.Core;

namespace Netto.Views
{
    /// <summary>Add or edit a filament purchase: how many spools and what was paid.</summary>
    public sealed class FilamentDialog
    {
        private readonly FilamentPurchase _purchase;
        private readonly DateBox _date = new DateBox();
        private readonly TextBox _spools = new TextBox { MaxLength = 6, TextAlignment = TextAlignment.Right };
        private readonly TextBox _kg = new TextBox { MaxLength = 7, TextAlignment = TextAlignment.Right };
        private readonly MoneyBox _amount = new MoneyBox();
        private readonly TextBox _note = new TextBox { MaxLength = 200 };
        private readonly CheckBox _link = new CheckBox { Content = Strings.LinkExpense };
        private readonly ComboBox _expense = new ComboBox();
        private readonly TextBlock _summary = new TextBlock();
        private readonly TextBlock _error = Dialog.ErrorText();

        public Dialog Window { get; }

        public FilamentDialog(FilamentPurchase purchase)
        {
            _purchase = purchase;
            var isNew = purchase.Id == 0;
            var linked = !isNew && !purchase.OwnsEntry;
            var note = Dialog.Hint(linked ? Strings.LinkedPurchaseHint : Strings.PurchaseExpenseHint);

            var body = new StackPanel();
            if (isNew)
            {
                var expenseField = Dialog.Field(Strings.ExpenseToLink, _expense, "Expense");
                var unlinked = App.Db.UnlinkedFilamentExpenses();
                _expense.ItemsSource = unlinked.Select(e => new Choice<Entry>(e, string.Format(Strings.ExpenseChoiceFormat,
                    DateText.Short(e.Date), Money.Lira(e.Amount), e.Description.Length == 0 ? e.CategoryName : e.Description))).ToList();
                _link.IsEnabled = unlinked.Count > 0;
                if (unlinked.Count == 0) _link.ToolTip = Strings.LinkExpenseNone;
                ToolTipService.SetShowOnDisabled(_link, true);
                AutomationProperties.SetAutomationId(_link, "Link");
                body.Children.Add(_link);
                body.Children.Add(expenseField);
                expenseField.Visibility = Visibility.Collapsed;
                RoutedEventHandler toggled = (_, __) =>
                {
                    var on = _link.IsChecked == true;
                    expenseField.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
                    note.Text = on ? Strings.LinkedPurchaseHint : Strings.PurchaseExpenseHint;
                    Lock(on);
                    if (on && _expense.SelectedIndex < 0) _expense.SelectedIndex = 0;
                    else if (on) TakeExpense();
                };
                _link.Checked += toggled;
                _link.Unchecked += toggled;
                _expense.SelectionChanged += (_, __) => TakeExpense();
            }

            body.Children.Add(Dialog.Field(Strings.DateAccess, _date, "Date", _date.Picker));
            body.Children.Add(Dialog.Field(Strings.SpoolsAccess, _spools, "Spools"));
            body.Children.Add(Dialog.Field(Strings.SpoolKgAccess, _kg, "Kg"));
            body.Children.Add(Dialog.Field(Strings.TotalPaid, _amount, "Amount", _amount.Box));
            body.Children.Add(Dialog.Field(Strings.NoteAccess, _note, "Note"));

            _summary.SetResourceReference(FrameworkElement.StyleProperty, "Section");
            _summary.Margin = (Thickness)Application.Current.FindResource("GapTop");
            _summary.TextWrapping = TextWrapping.Wrap;
            AutomationProperties.SetAutomationId(_summary, "PurchaseSummary");
            body.Children.Add(_summary);
            body.Children.Add(note);
            body.Children.Add(_error);

            _date.Value = purchase.Date;
            if (!isNew)
            {
                _amount.Value = purchase.Amount;
                _spools.Text = purchase.Spools.ToString(CultureInfo.InvariantCulture);
                _note.Text = purchase.Note;
            }
            _kg.Text = Weight.Plain(purchase.SpoolGrams);
            Lock(linked);
            _spools.TextChanged += (_, __) => ShowSummary();
            _kg.TextChanged += (_, __) => ShowSummary();
            _amount.Changed += ShowSummary;
            ShowSummary();

            Window = new Dialog(isNew ? Strings.NewPurchaseTitle : Strings.EditPurchaseTitle, body, Save);
            Window.Loaded += (_, __) => _spools.Focus();
        }

        /// <summary>A linked expense decides date and amount.</summary>
        private void Lock(bool on)
        {
            _date.IsEnabled = !on;
            _amount.IsEnabled = !on;
        }

        private void TakeExpense()
        {
            if (!(_expense.SelectedItem is Choice<Entry> choice) || _link.IsChecked != true) return;
            _date.Value = choice.Value.Date;
            _amount.Value = choice.Value.Amount;
        }

        private bool ReadSpools(out int spools) =>
            int.TryParse(_spools.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out spools)
            && spools >= 1 && spools <= Database.MaxQuantity;

        /// <summary>Count, weight and cost per kilo while typing.</summary>
        private void ShowSummary()
        {
            _summary.Text = "";
            if (!ReadSpools(out var spools) || !Weight.TryParse(_kg.Text, out var grams)) return;
            var total = (long)spools * grams;
            _summary.Text = string.Format(Strings.PurchaseSummaryFormat, Money.Count(spools), Weight.Plain(total),
                _amount.TryPeek(out var paid) && paid > 0 ? Money.Lira(Calculator.KgCost(paid, total)) : "—");
        }

        private bool Save()
        {
            _error.Text = "";
            var dateOk = _date.TryRead(out var date);
            var amountOk = _amount.TryRead(out var amount);
            if (amountOk && amount == 0) { _amount.ShowError(Strings.AmountAboveZero); amountOk = false; }

            var link = _link.IsChecked == true;
            var expense = (_expense.SelectedItem as Choice<Entry>)?.Value;
            if (link && expense == null) { _error.Text = Strings.ChooseExpense; return false; }
            if (!ReadSpools(out var spools)) { _error.Text = Strings.QuantityRange; return false; }
            if (!Weight.TryParse(_kg.Text, out var grams)) { _error.Text = Strings.FilamentBadWeight; return false; }
            if (!dateOk || !amountOk) return false;

            if (_purchase.Id == 0)
            {
                _purchase.OwnsEntry = !link;
                _purchase.EntryId = link ? expense.Id : 0;
            }
            _purchase.Date = date;
            _purchase.Amount = amount;
            _purchase.Spools = spools;
            _purchase.SpoolGrams = grams;
            _purchase.Note = _note.Text;
            try { App.Db.Save(_purchase); }
            catch (UserError ex) { _error.Text = ex.Message; return false; }
            return true;
        }
    }
}
