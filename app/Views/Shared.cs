using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Netto.Core;

namespace Netto.Views
{
    /// <summary>A screen that opens a new record with Ctrl+N.</summary>
    public interface ICanAddNew { void AddNew(); }

    /// <summary>Selections kept while moving between screens.</summary>
    public static class Session
    {
        public static DateTime Month { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        /// <summary>Today in the current month, otherwise the first day of the selected month.</summary>
        public static DateTime NewRecordDate =>
            Month.Year == DateTime.Today.Year && Month.Month == DateTime.Today.Month ? DateTime.Today : Month;
    }

    public abstract class OneWayConverter : IValueConverter
    {
        public abstract object Convert(object value, Type targetType, object parameter, CultureInfo culture);
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    public sealed class MoneyConverter : OneWayConverter
    {
        public override object Convert(object v, Type t, object p, CultureInfo c) => v is long k ? Money.Lira(k) : "";
    }

    public sealed class PercentConverter : OneWayConverter
    {
        public override object Convert(object v, Type t, object p, CultureInfo c) => v is int bp ? Percent.Plain(bp) : "";
    }

    /// <summary>Grams shown as kilos.</summary>
    public sealed class KilosConverter : OneWayConverter
    {
        public override object Convert(object v, Type t, object p, CultureInfo c) => v is long g ? Weight.Plain(g) : "";
    }

    public sealed class KindConverter : OneWayConverter
    {
        public override object Convert(object v, Type t, object p, CultureInfo c) =>
            v is EntryKind k ? (k == EntryKind.Income ? Strings.Income : Strings.Expense) : "";
    }

    /// <summary>"12 aya yayılı" mark of an entry row.</summary>
    public sealed class SpreadMarkConverter : OneWayConverter
    {
        public override object Convert(object v, Type t, object p, CultureInfo c) =>
            v is Entry e && e.SpreadMonths > 0 ? string.Format(Strings.SpreadMarkFormat, e.SpreadMonths) : "";
    }

    public static class Grids
    {
        /// <summary>Double click / Enter edits, Delete deletes.</summary>
        public static void Wire(DataGrid grid, Action edit, Action delete)
        {
            grid.MouseDoubleClick += (_, e) =>
            {
                if (ItemsControl.ContainerFromElement(grid, e.OriginalSource as DependencyObject) is DataGridRow) edit();
            };
            grid.PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; edit(); }
                else if (e.Key == Key.Delete && delete != null) { e.Handled = true; delete(); }
            };
        }

        public static bool Contains(string text, string part) =>
            Money.Tr.CompareInfo.IndexOf(text ?? "", part, CompareOptions.IgnoreCase) >= 0;
    }

    /// <summary>Drop-down item; the first one in a filter means "all".</summary>
    public sealed class Choice<T>
    {
        public T Value { get; }
        public string Label { get; }
        public Choice(T value, string label) { Value = value; Label = label; }
        public override string ToString() => Label;

        public static List<Choice<T>> List(string all, IEnumerable<T> items, Func<T, string> label) =>
            new[] { new Choice<T>(default(T), all) }.Concat(items.Select(i => new Choice<T>(i, label(i)))).ToList();
    }
}
