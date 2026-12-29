using System;
using System.Linq;
using System.Windows.Controls;
using Netto.Core;

namespace Netto.Views
{
    /// <summary>Add or edit an income or expense.</summary>
    public sealed class EntryDialog
    {
        private readonly Entry _entry;
        private readonly DateBox _date = new DateBox();
        private readonly ComboBox _category = new ComboBox { DisplayMemberPath = "Name" };
        private readonly MoneyBox _amount = new MoneyBox();
        private readonly TextBox _description = new TextBox { MaxLength = 500 };
        private readonly TextBlock _error = Dialog.ErrorText();
        private readonly SpreadBox _spread; // expenses only

        public Dialog Window { get; }

        public EntryDialog(Entry entry)
        {
            _entry = entry;
            var income = entry.Kind == EntryKind.Income;
            var body = new StackPanel();
            body.Children.Add(Dialog.Field(Strings.DateAccess, _date, "Date", _date.Picker));
            body.Children.Add(Dialog.Field(Strings.CategoryAccess, _category, "Category"));
            body.Children.Add(Dialog.Field(Strings.AmountLira, _amount, "Amount", _amount.Box));
            body.Children.Add(Dialog.Field(Strings.DescriptionAccess, _description, "Description"));
            if (!income)
            {
                _spread = new SpreadBox(() => _amount.TryPeek(out var k) ? k : (long?)null, entry.Date);
                body.Children.Add(_spread);
                _amount.Changed += _spread.Preview;
                _date.Picker.SelectedDateChanged += (_, __) =>
                {
                    if (_date.Picker.SelectedDate is DateTime picked) _spread.FollowPaymentDate(picked);
                };
            }
            body.Children.Add(Dialog.Hint(income ? Strings.IncomeFormHint : Strings.ExpenseFormHint));
            if (!income) body.Children.Add(Dialog.Hint(Strings.ExpenseFilamentHint));
            body.Children.Add(_error);

            // A passive category is listed only when this record already uses it.
            _category.ItemsSource = App.Db.Categories().Where(c => c.Kind == entry.Kind && (c.Active || c.Id == entry.CategoryId)).ToList();
            _category.SelectedItem = _category.Items.Cast<Category>().FirstOrDefault(c => c.Id == entry.CategoryId);
            _date.Value = entry.Date;
            if (entry.Id != 0) _amount.Value = entry.Amount;
            _description.Text = entry.Description;
            _spread?.Load(entry);

            var title = entry.Id == 0
                ? (income ? Strings.NewIncomeTitle : Strings.NewExpenseTitle)
                : (income ? Strings.EditIncomeTitle : Strings.EditExpenseTitle);
            Window = new Dialog(title, body, Save);
            Window.Loaded += (_, __) => _amount.Box.Focus();
        }

        private bool Save()
        {
            _error.Text = "";
            var dateOk = _date.TryRead(out var date);
            var amountOk = _amount.TryRead(out var amount);
            if (amountOk && amount == 0) { _amount.ShowError(Strings.AmountAboveZero); amountOk = false; }
            var category = _category.SelectedItem as Category;
            if (category == null) _error.Text = Strings.ChooseCategory;
            var spreadOk = _spread == null || _spread.TryRead(_entry);
            if (!dateOk || !amountOk || category == null || !spreadOk) return false;

            _entry.Date = date;
            _entry.CategoryId = category.Id;
            _entry.Amount = amount;
            _entry.Description = _description.Text;
            App.Db.Save(_entry);
            return true;
        }
    }
}
