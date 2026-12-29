using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Netto.Core;

namespace Netto.Views
{
    /// <summary>‹ December 2026 › month picker.</summary>
    public sealed class MonthPicker : StackPanel
    {
        private readonly TextBlock _name = new TextBlock { TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        public event Action Changed;

        public MonthPicker()
        {
            Orientation = Orientation.Horizontal;
            _name.SetResourceReference(WidthProperty, "MonthWidth");
            Children.Add(Arrow("‹", Strings.PreviousMonth, -1));
            Children.Add(_name);
            Children.Add(Arrow("›", Strings.NextMonth, 1));
            Refresh();
        }

        private Button Arrow(string text, string tip, int step)
        {
            var b = new Button { Content = text, ToolTip = tip };
            AutomationProperties.SetName(b, tip);
            b.Click += (_, __) => { Session.Month = Session.Month.AddMonths(step); Refresh(); Changed?.Invoke(); };
            return b;
        }

        private void Refresh() => _name.Text = DateText.MonthName(Session.Month);
    }

    /// <summary>
    /// Money input: previews "= 1.234,00 ₺" while typing so dot/comma cannot be misread,
    /// and shows an error below for invalid or negative input.
    /// </summary>
    public sealed class MoneyBox : StackPanel
    {
        private readonly TextBlock _note = new TextBlock { TextAlignment = TextAlignment.Right };
        public TextBox Box { get; } = new TextBox { TextAlignment = TextAlignment.Right, MaxLength = 20 };
        public event Action Changed;

        /// <summary>Empty counts as zero.</summary>
        public bool Optional { get; set; }

        public MoneyBox()
        {
            Children.Add(Box);
            Children.Add(_note);
            _note.SetResourceReference(StyleProperty, "FieldNote");
            Box.TextChanged += (_, __) => { Preview(); Changed?.Invoke(); };
            Box.LostKeyboardFocus += (_, __) =>
            {
                if (Box.Text.Trim().Length == 0) return;
                if (Money.TryParse(Box.Text, out var k, out var error)) Box.Text = Money.Plain(k);
                else ShowError(error);
            };
        }

        public long Value { set => Box.Text = value == 0 && Optional ? "" : Money.Plain(value); }

        private void Preview()
        {
            _note.SetResourceReference(StyleProperty, "FieldNote");
            _note.Text = Money.TryParse(Box.Text, out var k, out _) ? "= " + Money.Lira(k) : "";
        }

        public void ShowError(string text)
        {
            _note.SetResourceReference(StyleProperty, "FieldError");
            _note.Text = text;
        }

        /// <summary>Reads without showing errors (live calculation).</summary>
        public bool TryPeek(out long kurus)
        {
            kurus = 0;
            return (Optional && Box.Text.Trim().Length == 0) || Money.TryParse(Box.Text, out kurus, out _);
        }

        /// <summary>Reads before saving; shows the error below the field.</summary>
        public bool TryRead(out long kurus)
        {
            if (TryPeek(out kurus)) return true;
            Money.TryParse(Box.Text, out _, out var error);
            ShowError(error);
            return false;
        }
    }

    /// <summary>Calendar date input; unreadable text does not silently fall back to the old date.</summary>
    public sealed class DateBox : StackPanel
    {
        private readonly TextBlock _error = new TextBlock();
        private bool _reverted;
        public DatePicker Picker { get; } = new DatePicker();

        public DateBox()
        {
            Children.Add(Picker);
            Children.Add(_error);
            _error.Text = "";
            _error.SetResourceReference(StyleProperty, "FieldError");
            Picker.DateValidationError += (_, e) =>
            {
                _reverted = true;
                _error.Text = string.Format(Strings.DateRevertedFormat, e.Text);
            };
            Picker.SelectedDateChanged += (_, __) => { _reverted = false; _error.Text = ""; };
        }

        public DateTime Value { set => Picker.SelectedDate = value; }

        public bool TryRead(out DateTime date)
        {
            date = default(DateTime);
            if (_reverted) { _reverted = false; return false; }
            if (DateText.TryParse(Picker.Text, out date)) { _error.Text = ""; return true; }
            _error.Text = string.Format(Strings.BadDateFormat, DateText.Short(DateTime.Today));
            return false;
        }
    }

    /// <summary>"Spread over months" option of an expense: start month, count and a live summary.</summary>
    public sealed class SpreadBox : StackPanel
    {
        private readonly CheckBox _on = new CheckBox { Content = Strings.SpreadAccess };
        private readonly ComboBox _month = new ComboBox();
        private readonly ComboBox _year = new ComboBox();
        private readonly TextBox _count = new TextBox { MaxLength = 3, Text = "12", TextAlignment = TextAlignment.Right };
        private readonly TextBlock _summary = new TextBlock();
        private readonly TextBlock _error = new TextBlock { Text = "" };
        private readonly StackPanel _details = new StackPanel();
        private readonly Func<long?> _amount;
        private bool _startChosen;
        private bool _setting;

        /// <param name="amount">Current amount of the form, null while it is not readable.</param>
        public SpreadBox(Func<long?> amount, DateTime paymentDate)
        {
            _amount = amount;
            _month.ItemsSource = Enumerable.Range(0, 12).Select(i => Money.Tr.DateTimeFormat.MonthNames[i]).ToList();
            _year.ItemsSource = Enumerable.Range(paymentDate.Year - 10, 21).ToList();
            SetStart(paymentDate);
            Resource(_on, MarginProperty, "GapTop");
            Resource(_summary, StyleProperty, "Note");
            Resource(_error, StyleProperty, "FieldError");

            var row = new StackPanel { Orientation = Orientation.Horizontal };
            _month.SetResourceReference(WidthProperty, "ChoiceWidth");
            _year.SetResourceReference(WidthProperty, "YearWidth");
            _count.SetResourceReference(WidthProperty, "CountWidth");
            var start = new StackPanel { Orientation = Orientation.Horizontal };
            Resource(_month, MarginProperty, "GapRight");
            start.Children.Add(_month);
            start.Children.Add(_year);
            var first = Dialog.Field(Strings.SpreadStartAccess, start, "SpreadMonth", _month);
            Resource(first, MarginProperty, "FieldGap");
            AutomationProperties.SetAutomationId(_year, "SpreadYear");
            AutomationProperties.SetName(_year, Strings.SpreadStartYear);
            row.Children.Add(first);
            row.Children.Add(Dialog.Field(Strings.SpreadCountAccess, _count, "SpreadCount"));
            _details.Children.Add(row);
            _details.Children.Add(_summary);
            _details.Children.Add(_error);
            Children.Add(_on);
            Children.Add(_details);
            AutomationProperties.SetAutomationId(_on, "Spread");
            AutomationProperties.SetAutomationId(_summary, "SpreadSummary");

            _on.Checked += (_, __) => Preview();
            _on.Unchecked += (_, __) => Preview();
            _month.SelectionChanged += (_, __) => { if (!_setting) _startChosen = true; Preview(); };
            _year.SelectionChanged += (_, __) => { if (!_setting) _startChosen = true; Preview(); };
            _count.TextChanged += (_, __) => Preview();
            Preview();
        }

        private static void Resource(FrameworkElement element, DependencyProperty property, string key) =>
            element.SetResourceReference(property, key);

        /// <summary>Until the user picks a start month it follows the payment date.</summary>
        public void FollowPaymentDate(DateTime date)
        {
            if (!_startChosen) SetStart(date);
        }

        private void SetStart(DateTime month)
        {
            _setting = true;
            var years = (List<int>)_year.ItemsSource;
            if (!years.Contains(month.Year)) _year.ItemsSource = years = years.Concat(new[] { month.Year }).OrderBy(y => y).ToList();
            _year.SelectedItem = month.Year;
            _month.SelectedIndex = month.Month - 1;
            _setting = false;
        }

        public void Load(Entry entry)
        {
            if (entry.SpreadMonths == 0 || entry.SpreadStart == null) return;
            SetStart(entry.SpreadStart.Value);
            _startChosen = true;
            _count.Text = entry.SpreadMonths.ToString();
            _on.IsChecked = true;
        }

        private DateTime Start => new DateTime((int)_year.SelectedItem, _month.SelectedIndex + 1, 1);

        private bool TryCount(out int months) =>
            int.TryParse(_count.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out months) &&
            months >= Calculator.MinSpreadMonths && months <= Calculator.MaxSpreadMonths;

        public void Preview()
        {
            _details.Visibility = _on.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            _error.Text = "";
            if (_year.SelectedItem == null || _month.SelectedIndex < 0 || !TryCount(out var months))
            {
                _summary.Text = "";
                return;
            }
            var from = DateText.MonthName(Start);
            var to = DateText.MonthName(Start.AddMonths(months - 1));
            var amount = _amount();
            if (amount == null) { _summary.Text = from + " – " + to; return; }
            var rest = amount.Value % months;
            var monthly = Money.Lira(Calculator.MonthShare(amount.Value, months, months - 1));
            _summary.Text = (rest == 0
                    ? string.Format(Strings.SpreadSummaryFormat, from, to, monthly)
                    : string.Format(Strings.SpreadUnevenFormat, from, to, monthly, rest, Money.Lira(Calculator.MonthShare(amount.Value, months, 0))))
                + Environment.NewLine + Strings.SpreadCashNote;
        }

        /// <summary>Puts the choice on the entry; false with a message if the month count is invalid.</summary>
        public bool TryRead(Entry entry)
        {
            entry.SpreadStart = null;
            entry.SpreadMonths = 0;
            if (_on.IsChecked != true) return true;
            if (!TryCount(out var months)) { _error.Text = Strings.SpreadCountRange; return false; }
            entry.SpreadStart = Start;
            entry.SpreadMonths = months;
            return true;
        }
    }
}
