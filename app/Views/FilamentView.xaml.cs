using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Netto.Core;

namespace Netto.Views
{
    public partial class FilamentView : UserControl, ICanAddNew
    {
        /// <summary>A stock movement row.</summary>
        public sealed class MoveRow
        {
            public FilamentMove Move { get; set; }
            public string Name => Move.IsCount ? Strings.MoveCount : Strings.MoveUsed;
            public string Spools => (Move.Spools > 0 ? "+" : "") + Money.Count(Move.Spools);
        }

        private FilamentSummary _summary;

        public FilamentView()
        {
            InitializeComponent();
            BuyButton.Click += (_, __) => AddNew();
            UseButton.Click += (_, __) => UseSpool();
            CountButton.Click += (_, __) => Count();
            EditButton.Click += (_, __) => EditSelected();
            DeleteButton.Click += (_, __) => DeleteSelected();
            UndoButton.Click += (_, __) => UndoSelected();
            PurchaseList.SelectionChanged += (_, __) => EnableButtons();
            MoveList.SelectionChanged += (_, __) => EnableButtons();
            Grids.Wire(PurchaseList, EditSelected, DeleteSelected);
            Grids.Wire(MoveList, () => { }, UndoSelected);
            Refresh();
        }

        public void AddNew() => Open(new FilamentPurchase { Date = DateTime.Today });

        private void Refresh() => Messages.Try(() =>
        {
            var purchases = App.Db.FilamentPurchases();
            var moves = App.Db.FilamentMoves();
            _summary = Calculator.Filament(purchases, moves);

            var empty = purchases.Count == 0;
            NoFilament.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            Body.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;

            AverageCost.Text = Money.Lira(_summary.AverageKgCost);
            LastCost.Text = Money.Lira(_summary.LastKgCost);
            LastNote.Text = empty ? "" : string.Format(Strings.LastKgCostNoteFormat, DateText.Short(purchases[0].Date));
            StockSpools.Text = string.Format(Strings.SpoolsFormat, Money.Count(_summary.Spools));

            PurchaseList.ItemsSource = purchases;
            MoveList.ItemsSource = moves.Select(m => new MoveRow { Move = m }).ToList();
            NoMoves.Visibility = moves.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            EnableButtons();
        });

        private void EnableButtons()
        {
            UseButton.IsEnabled = _summary != null && _summary.Spools > 0;
            EditButton.IsEnabled = DeleteButton.IsEnabled = PurchaseList.SelectedItem != null;
            UndoButton.IsEnabled = MoveList.SelectedItem != null;
        }

        private void UseSpool()
        {
            Messages.Try(() => App.Db.UseSpool(DateTime.Today));
            Refresh();
        }

        private void Count() =>
            Messages.Try(() => { if (new CountDialog(_summary.Spools).Window.ShowDialog() == true) Refresh(); });

        private void EditSelected()
        {
            if (PurchaseList.SelectedItem is FilamentPurchase p) Open(p);
        }

        private void Open(FilamentPurchase purchase) =>
            Messages.Try(() => { if (new FilamentDialog(purchase).Window.ShowDialog() == true) Refresh(); });

        private void DeleteSelected()
        {
            if (!(PurchaseList.SelectedItem is FilamentPurchase p)) return;
            var format = p.OwnsEntry ? Strings.ConfirmDeletePurchaseFormat : Strings.ConfirmDeleteLinkedPurchaseFormat;
            if (!Messages.Confirm(string.Format(format, DateText.Short(p.Date),
                    string.Format(Strings.SpoolsFormat, Money.Count(p.Spools)), Money.Lira(p.Amount)), Strings.Delete)) return;
            Messages.Try(() => App.Db.DeleteFilamentPurchase(p.Id));
            Refresh();
        }

        private void UndoSelected()
        {
            if (!(MoveList.SelectedItem is MoveRow r)) return;
            if (!Messages.Confirm(string.Format(Strings.ConfirmUndoMoveFormat,
                    DateText.Short(r.Move.Date), r.Name + " " + r.Spools), Strings.UndoMove)) return;
            Messages.Try(() => App.Db.DeleteFilamentMove(r.Move.Id));
            Refresh();
        }
    }
}
