using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Netto.Core;

namespace Netto.Views
{
    public partial class SettingsView : UserControl
    {
        private static readonly string BackupFilter = string.Format(Strings.BackupFilterFormat, Product.Name);

        public SettingsView()
        {
            InitializeComponent();
            DataPath.Text = App.Db.Folder;

            AddCategoryButton.Click += (_, __) => Open(TermDialog.ForCategory(new Category { Kind = EntryKind.Expense }));
            EditCategoryButton.Click += (_, __) => WithSelected<Category>(CategoryList, c => Open(TermDialog.ForCategory(c)));
            ToggleCategoryButton.Click += (_, __) => WithSelected<Category>(CategoryList, c => { c.Active = !c.Active; App.Db.Save(c); });
            DeleteCategoryButton.Click += (_, __) => WithSelected<Category>(CategoryList, c =>
            {
                if (Messages.Confirm(string.Format(Strings.ConfirmDeleteCategoryFormat, c.Name), Strings.Delete)) App.Db.DeleteCategory(c.Id);
            });
            Grids.Wire(CategoryList, () => WithSelected<Category>(CategoryList, c => Open(TermDialog.ForCategory(c))), null);

            AddMarketplaceButton.Click += (_, __) => Open(TermDialog.ForMarketplace(new Marketplace()));
            EditMarketplaceButton.Click += (_, __) => WithSelected<Marketplace>(MarketplaceList, m => Open(TermDialog.ForMarketplace(m)));
            ToggleMarketplaceButton.Click += (_, __) => WithSelected<Marketplace>(MarketplaceList, m => { m.Active = !m.Active; App.Db.Save(m); });
            DeleteMarketplaceButton.Click += (_, __) => WithSelected<Marketplace>(MarketplaceList, m =>
            {
                if (Messages.Confirm(string.Format(Strings.ConfirmDeleteMarketplaceFormat, m.Name), Strings.Delete)) App.Db.DeleteMarketplace(m.Id);
            });
            Grids.Wire(MarketplaceList, () => WithSelected<Marketplace>(MarketplaceList, m => Open(TermDialog.ForMarketplace(m))), null);

            BackupButton.Click += (_, __) => CreateBackup();
            RestoreButton.Click += (_, __) => RestoreBackup();
            OpenFolderButton.Click += (_, __) => Messages.Try(() => Process.Start("explorer.exe", "\"" + App.Db.Folder + "\""));
            InstalledVersion.Text = string.Format(Strings.InstalledVersionFormat, Product.Version);
            CheckUpdateButton.Click += async (_, __) =>
            {
                CheckUpdateButton.IsEnabled = false;
                await App.Updater.Check(manual: true);
                CheckUpdateButton.IsEnabled = true;
            };
            InstallUpdateButton.Click += async (_, __) => await App.Updater.Install();
            // The updater outlives this screen, so listen only while it is shown.
            Loaded += (_, __) => { App.Updater.Changed -= ShowUpdate; App.Updater.Changed += ShowUpdate; ShowUpdate(); };
            Unloaded += (_, __) => App.Updater.Changed -= ShowUpdate;
            Messages.Try(Refresh);
        }

        private void ShowUpdate()
        {
            var updater = App.Updater;
            var release = updater.Available;
            UpdateResult.Text = updater.LastResult.Length > 0 ? updater.LastResult : Strings.UpdateNotChecked;
            InstallUpdateButton.Visibility = release == null ? Visibility.Collapsed : Visibility.Visible;
            InstallUpdateButton.IsEnabled = !updater.Downloading;
            NotesCard.Visibility = release == null || release.Notes.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (release == null) return;
            NotesTitle.Text = string.Format(Strings.ReleaseNotesFormat, release.Version.ToString(3));
            NotesText.Text = release.Notes;
        }

        private void Refresh()
        {
            CategoryList.ItemsSource = App.Db.Categories();
            MarketplaceList.ItemsSource = App.Db.Marketplaces();
        }

        private void WithSelected<T>(DataGrid list, Action<T> action) where T : class
        {
            if (!(list.SelectedItem is T item)) { Messages.Info(Strings.SelectRowFirst); return; }
            Messages.Try(() => action(item));
            Messages.Try(Refresh);
        }

        private void Open(Dialog dialog) => Messages.Try(() =>
        {
            if (dialog.ShowDialog() == true) Refresh();
        });

        private void CreateBackup()
        {
            var dialog = new SaveFileDialog
            {
                Title = Strings.BackupTitle, Filter = BackupFilter, DefaultExt = ".db",
                FileName = Product.Name + "-" + Strings.BackupFileWord + "-" + DateTime.Now.ToString("yyyy-MM-dd") + ".db"
            };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            if (Messages.Try(() => Backup.Create(App.Db, dialog.FileName)))
                Messages.Info(string.Format(Strings.BackupDoneFormat, dialog.FileName));
        }

        private void RestoreBackup()
        {
            var dialog = new OpenFileDialog { Title = Strings.RestoreTitle, Filter = BackupFilter + Strings.AllFilesFilter };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            if (!Messages.Try(() => Backup.Validate(App.Db, dialog.FileName))) return;
            if (!Messages.Confirm(string.Format(Strings.ConfirmRestoreFormat, dialog.FileName), Strings.RestoreConfirmButton)) return;
            string previous = null;
            if (Messages.Try(() => previous = Backup.Restore(App.Db, dialog.FileName)))
                Messages.Info(string.Format(Strings.RestoreDoneFormat, previous));
            Messages.Try(Refresh);
        }
    }
}
