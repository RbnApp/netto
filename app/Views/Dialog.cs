using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Netto.Core;

namespace Netto.Views
{
    /// <summary>Shared frame of the record windows: Enter saves, Esc cancels, scrolls on small screens.</summary>
    public sealed class Dialog : Window
    {
        public Dialog(string title, UIElement body, Func<bool> save, bool wide = false)
        {
            Title = title;
            Style = (Style)Resource("WindowStyle");
            Width = (double)Resource(wide ? "WideDialogWidth" : "DialogWidth");
            SizeToContent = SizeToContent.Height;
            MaxHeight = SystemParameters.WorkArea.Height;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Owner = Application.Current.MainWindow;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var padding = (Thickness)Resource("DialogPadding");
            var ok = new Button { Content = Strings.Save, IsDefault = true, Style = (Style)Resource("Primary") };
            var cancel = new Button { Content = Strings.Cancel, IsCancel = true, Margin = (Thickness)Resource("GapRight") };
            AutomationProperties.SetAutomationId(ok, "Save");
            Action trySave = () => Messages.Try(() => { if (save()) DialogResult = true; });
            ok.Click += (_, __) => trySave();
            SaveOnEnterInDateFields(this, trySave);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(padding.Left, padding.Top, padding.Right, padding.Bottom)
            };
            buttons.Children.Add(cancel);
            buttons.Children.Add(ok);

            var frame = new DockPanel();
            DockPanel.SetDock(buttons, Dock.Bottom);
            frame.Children.Add(buttons);
            frame.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false,
                Content = new Border { Padding = new Thickness(padding.Left, 4, padding.Right, 0), Child = body }
            });
            Content = frame;
        }

        /// <summary>A DatePicker keeps Enter for itself (it only commits the typed date), so the default
        /// button never fires there. Listen to the handled key too and save after the date is committed.</summary>
        internal static void SaveOnEnterInDateFields(UIElement window, Action save)
        {
            window.AddHandler(Keyboard.KeyDownEvent, new KeyEventHandler((_, e) =>
            {
                if (e.Key == Key.Enter && e.OriginalSource is DatePickerTextBox) save();
            }), true);
        }

        private static object Resource(string key) => Application.Current.FindResource(key);

        /// <summary>A labelled field; "_" in the label marks the Alt shortcut. <paramref name="id"/> is for automation.</summary>
        public static StackPanel Field(string label, FrameworkElement control, string id, UIElement target = null)
        {
            var focus = target ?? control;
            var panel = new StackPanel();
            panel.Children.Add(new Label { Content = label, Target = focus, Style = (Style)Resource("FieldLabel") });
            AutomationProperties.SetAutomationId(focus, id);
            AutomationProperties.SetName(focus, label.Replace("_", ""));
            panel.Children.Add(control);
            return panel;
        }

        public static TextBlock Hint(string text) => new TextBlock
        {
            Text = text, Style = (Style)Resource("Note"), Margin = (Thickness)Resource("GapTop")
        };

        public static TextBlock ErrorText() => new TextBlock { Text = "", Style = (Style)Resource("FieldError") };
    }
}
