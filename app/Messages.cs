using System;
using System.Windows;
using System.Windows.Controls;
using Netto.Core;

namespace Netto
{
    /// <summary>All info, error and confirmation windows, and error trapping.</summary>
    public static class Messages
    {
        public static void Info(string text) => Show(text, Strings.Ok, false);

        /// <summary>Enter and Esc both mean cancel, so nothing is deleted by accident.</summary>
        public static bool Confirm(string text, string yes) => Show(text, yes, true);

        public static void Error(Exception ex)
        {
            if (!(ex is UserError)) Log.Write(ex);
            Show(ex is UserError ? ex.Message : Strings.OperationFailed + Environment.NewLine + ex.Message, Strings.Ok, false);
        }

        /// <summary>Runs the action and shows any error. True on success.</summary>
        public static bool Try(Action action)
        {
            try { action(); return true; }
            catch (Exception ex) { Error(ex); return false; }
        }

        private static bool Show(string text, string yes, bool canCancel)
        {
            var app = Application.Current;
            var window = new Window
            {
                Title = Product.Name, Style = (Style)app.FindResource("WindowStyle"),
                Width = (double)app.FindResource("DialogWidth"), SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false
            };
            var owner = app.MainWindow;
            if (owner != null && owner != window && owner.IsVisible) window.Owner = owner;
            window.WindowStartupLocation = window.Owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                Margin = (Thickness)app.FindResource("GapTop")
            };
            var ok = new Button { Content = yes, Style = (Style)app.FindResource("Primary"), IsDefault = !canCancel, IsCancel = !canCancel };
            ok.Click += (_, __) => window.DialogResult = true;
            var focus = ok;
            if (canCancel)
            {
                focus = new Button { Content = Strings.Cancel, IsCancel = true, IsDefault = true, Margin = (Thickness)app.FindResource("GapRight") };
                buttons.Children.Add(focus);
            }
            buttons.Children.Add(ok);
            window.Loaded += (_, __) => focus.Focus();

            var body = new StackPanel { Margin = (Thickness)app.FindResource("DialogPadding") };
            body.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
            body.Children.Add(buttons);
            window.Content = body;
            return window.ShowDialog() == true;
        }
    }
}
