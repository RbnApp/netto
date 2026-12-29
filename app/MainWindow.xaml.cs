using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Netto.Core;
using Netto.Views;

namespace Netto
{
    public partial class MainWindow : Window
    {
        /// <summary>The ONLY screen/menu list: a new screen is one file under Views\ plus one line here.</summary>
        private static readonly (string Title, Func<UserControl> Create)[] Screens =
        {
            (Strings.Overview, () => new OverviewView()),
            (Strings.Entries, () => new EntriesView()),
            (Strings.Sales, () => new SalesView()),
            (Strings.Filament, () => new FilamentView()),
            (Strings.Settings, () => new SettingsView()),
        };

        private readonly List<RadioButton> _buttons = new List<RadioButton>();

        public MainWindow()
        {
            InitializeComponent();
            Title = Product.Name + " — " + Product.Subtitle;
            BrandName.Text = Product.Name;
            BrandSubtitle.Text = Product.Subtitle;
            VersionText.Text = string.Format(Strings.VersionFormat, Product.Version);

            for (var i = 0; i < Screens.Length; i++)
            {
                var screen = Screens[i];
                var button = new RadioButton { Content = screen.Title, Style = (Style)FindResource("NavButton"), ToolTip = "Ctrl+" + (i + 1) };
                button.Checked += (_, __) => Messages.Try(() => Page.Content = screen.Create());
                _buttons.Add(button);
                Navigation.Children.Add(button);
            }
            _buttons[0].IsChecked = true;

            var area = SystemParameters.WorkArea;
            if (!WindowPlacement.Attach(this, App.Db.Folder) && (Width > area.Width || Height > area.Height))
                WindowState = WindowState.Maximized;

            PreviewKeyDown += Shortcut;

            UpdateButton.Click += async (_, __) => await App.Updater.Install();
            CancelUpdateButton.Click += (_, __) => App.Updater.CancelDownload();
            App.Updater.Changed += ShowUpdate;
            ShowUpdate();
        }

        /// <summary>One quiet line above the screen while a newer release exists.</summary>
        private void ShowUpdate()
        {
            var updater = App.Updater;
            var release = updater.Available;
            UpdateBar.Visibility = release == null ? Visibility.Collapsed : Visibility.Visible;
            if (release == null) return;
            var busy = updater.Downloading;
            UpdateText.Text = busy
                ? string.Format(Strings.UpdateDownloadingFormat, release.Version.ToString(3), updater.Percent)
                : string.Format(Strings.UpdateFoundFormat, release.Version.ToString(3));
            UpdateProgress.Value = updater.Percent;
            UpdateProgress.Visibility = CancelUpdateButton.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            UpdateButton.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Shortcut(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            var index = e.Key - Key.D1;
            if (index >= 0 && index < _buttons.Count) { _buttons[index].IsChecked = true; e.Handled = true; }
            else if (e.Key == Key.N && Page.Content is ICanAddNew view) { view.AddNew(); e.Handled = true; }
        }
    }
}
