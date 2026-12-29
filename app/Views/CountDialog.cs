using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Netto.Core;

namespace Netto.Views
{
    /// <summary>Stock count correction: the user types how many spools are really there.</summary>
    public sealed class CountDialog
    {
        private readonly TextBox _count = new TextBox { MaxLength = 6, TextAlignment = TextAlignment.Right };
        private readonly TextBlock _error = Dialog.ErrorText();

        public Dialog Window { get; }

        public CountDialog(int stock)
        {
            var body = new StackPanel();
            body.Children.Add(new TextBlock { Text = string.Format(Strings.CountFormat, Money.Count(stock)), TextWrapping = TextWrapping.Wrap });
            body.Children.Add(Dialog.Field(Strings.CountedSpools, _count, "Counted"));
            body.Children.Add(Dialog.Hint(Strings.CountHint));
            body.Children.Add(_error);
            _count.Text = stock.ToString(CultureInfo.InvariantCulture);
            Window = new Dialog(Strings.CountStock, body, Save);
            Window.Loaded += (_, __) => { _count.Focus(); _count.SelectAll(); };
        }

        private bool Save()
        {
            if (!int.TryParse(_count.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var counted))
            {
                _error.Text = Strings.FilamentCountRange;
                return false;
            }
            App.Db.CountSpools(counted, DateTime.Today);
            return true;
        }
    }
}
