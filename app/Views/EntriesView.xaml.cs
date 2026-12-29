using System.Linq;
using System.Windows.Controls;
using Netto.Core;

namespace Netto.Views
{
    public partial class EntriesView : UserControl, ICanAddNew
    {
        private System.Collections.Generic.HashSet<long> _filament; // expenses owned by the Filament screen

        public EntriesView()
        {
            InitializeComponent();
            KindFilter.ItemsSource = new[]
            {
                new Choice<EntryKind?>(null, Strings.IncomeAndExpense),
                new Choice<EntryKind?>(EntryKind.Income, Strings.OnlyIncome),
                new Choice<EntryKind?>(EntryKind.Expense, Strings.OnlyExpense)
            };
            KindFilter.SelectedIndex = 0;
            CategoryFilter.ItemsSource = Choice<Category>.List(Strings.AllCategories, App.Db.Categories(),
                c => c.Name + (c.Kind == EntryKind.Income ? Strings.IncomeSuffix : ""));
            CategoryFilter.SelectedIndex = 0;

            Months.Changed += Refresh;
            AllMonths.Click += (_, __) => { Months.IsEnabled = AllMonths.IsChecked != true; Refresh(); };
            KindFilter.SelectionChanged += (_, __) => Refresh();
            CategoryFilter.SelectionChanged += (_, __) => Refresh();
            Search.TextChanged += (_, __) => Refresh();
            NewExpenseButton.Click += (_, __) => Create(EntryKind.Expense);
            NewIncomeButton.Click += (_, __) => Create(EntryKind.Income);
            EditButton.Click += (_, __) => EditSelected();
            DeleteButton.Click += (_, __) => DeleteSelected();
            List.SelectionChanged += (_, __) => EditButton.IsEnabled = DeleteButton.IsEnabled = List.SelectedItem != null;
            Grids.Wire(List, EditSelected, DeleteSelected);
            Refresh();
        }

        public void AddNew() => Create(EntryKind.Expense);

        private void Refresh() => Messages.Try(() =>
        {
            var kind = ((Choice<EntryKind?>)KindFilter.SelectedItem).Value;
            var category = ((Choice<Category>)CategoryFilter.SelectedItem).Value;
            var part = Search.Text.Trim();
            var entries = App.Db.Entries(AllMonths.IsChecked == true ? Period.All : Period.Month(Session.Month))
                .Where(e => kind == null || e.Kind == kind)
                .Where(e => category == null || e.CategoryId == category.Id)
                .Where(e => part.Length == 0 || Grids.Contains(e.Description, part) || Grids.Contains(e.CategoryName, part)
                            || Grids.Contains(Money.Plain(e.Amount), part))
                .ToList();
            _filament = App.Db.FilamentEntryIds();
            List.ItemsSource = entries;
            var s = Calculator.Summarize(entries, new Sale[0]);
            Totals.Text = string.Format(Strings.EntriesTotalFormat, entries.Count,
                Money.Lira(s.OtherIncome), Money.Lira(s.Expense), Money.Lira(s.CashBalance));
            Empty.Text = entries.Count > 0 ? "" : Strings.NoEntries;
            EditButton.IsEnabled = DeleteButton.IsEnabled = false;
        });

        private void Create(EntryKind kind) => Open(new Entry { Kind = kind, Date = Session.NewRecordDate });

        private void EditSelected()
        {
            if (List.SelectedItem is Entry e && !Locked(e)) Open(e);
        }

        private bool Locked(Entry e)
        {
            if (!_filament.Contains(e.Id)) return false;
            Messages.Info(Strings.FilamentEntryLocked);
            return true;
        }

        private void Open(Entry entry)
        {
            if (Messages.Try(() => { if (new EntryDialog(entry).Window.ShowDialog() == true) Refresh(); })) List.Focus();
        }

        private void DeleteSelected()
        {
            if (!(List.SelectedItem is Entry e) || Locked(e)) return;
            if (!Messages.Confirm(string.Format(Strings.ConfirmDeleteEntryFormat,
                    DateText.Short(e.Date), e.CategoryName, Money.Lira(e.Amount)), Strings.Delete)) return;
            Messages.Try(() => App.Db.DeleteEntry(e.Id));
            Refresh();
        }
    }
}
