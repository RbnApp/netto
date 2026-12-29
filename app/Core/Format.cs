using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Netto.Core
{
    // The ONLY place where money, percent and date text is read and written.

    /// <summary>
    /// Comma separates kurus; a dot is a thousands separator only in groups of three ("1.234" = one thousand...).
    /// Without a comma, 1-2 digits after a dot are kurus ("12.50" = 12,50). Everything else is rejected, so a dot
    /// is never silently dropped to make an amount 100 times larger.
    /// </summary>
    public static class Money
    {
        public static readonly CultureInfo Tr = new CultureInfo("tr-TR", false);
        public const long Max = 99_999_999_999L; // 999.999.999,99

        private static readonly Regex WithComma = new Regex(@"^([0-9]+|[1-9][0-9]{0,2}(\.[0-9]{3})+),[0-9]{1,2}$");
        private static readonly Regex Grouped = new Regex(@"^[1-9][0-9]{0,2}(\.[0-9]{3})+$");
        private static readonly Regex DotDecimal = new Regex(@"^[0-9]+\.[0-9]{1,2}$");
        private static readonly Regex Digits = new Regex(@"^[0-9]+$");

        public static bool TryParse(string text, out long kurus, out string error)
        {
            kurus = 0;
            var t = (text ?? "").Trim();
            if (t.EndsWith("₺")) t = t.Substring(0, t.Length - 1).Trim();
            else if (t.EndsWith("TL", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 2).Trim();

            if (t.Length == 0) { error = Strings.EnterAmount; return false; }
            if (t.StartsWith("-")) { error = Strings.NegativeAmount; return false; }

            string plain;
            if (WithComma.IsMatch(t)) plain = t.Replace(".", "").Replace(',', '.');
            else if (Grouped.IsMatch(t)) plain = t.Replace(".", "");
            else if (DotDecimal.IsMatch(t) || Digits.IsMatch(t)) plain = t;
            else { error = Strings.BadAmount; return false; }

            if (!decimal.TryParse(plain, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d)
                || d > Max / 100m)
            {
                error = Strings.AmountTooLarge; return false;
            }
            kurus = (long)(d * 100);
            error = null;
            return true;
        }

        /// <summary>"1.234,56" without currency sign.</summary>
        public static string Plain(long kurus) => (kurus / 100m).ToString("N2", Tr);

        /// <summary>"1.234,56 ₺".</summary>
        public static string Lira(long kurus) => Plain(kurus) + " ₺";

        public static string Count(long n) => n.ToString("N0", Tr);
    }

    public static class Percent
    {
        /// <summary>"12,5" → 1250 basis points; empty = 0; comma or dot is the decimal separator.</summary>
        public static bool TryParse(string text, out int bp, out string error)
        {
            bp = 0;
            var t = (text ?? "").Trim().Trim('%').Trim().Replace(',', '.');
            if (t.Length == 0) { error = null; return true; }
            if (!Regex.IsMatch(t, @"^[0-9]{1,3}(\.[0-9]{1,2})?$")) { error = Strings.BadRate; return false; }
            var d = decimal.Parse(t, CultureInfo.InvariantCulture);
            if (d > 100) { error = Strings.RateRange; return false; }
            bp = (int)(d * 100);
            error = null;
            return true;
        }

        public static string Plain(int bp) => (bp / 100m).ToString("0.##", Money.Tr);
    }

    /// <summary>Spool weight: typed in kilos, kept in grams.</summary>
    public static class Weight
    {
        public const int MaxGrams = 100_000;

        /// <summary>"1", "0,5" or "0.75" kilos; at most three decimals (one gram).</summary>
        public static bool TryParse(string text, out int grams)
        {
            grams = 0;
            var t = (text ?? "").Trim().Replace(',', '.');
            if (!Regex.IsMatch(t, @"^[0-9]{1,3}(\.[0-9]{1,3})?$")) return false;
            var g = decimal.Parse(t, CultureInfo.InvariantCulture) * 1000;
            if (g < 1 || g > MaxGrams) return false;
            grams = (int)g;
            return true;
        }

        /// <summary>Grams as kilos without a unit: "1", "0,75".</summary>
        public static string Plain(long grams) => (grams / 1000m).ToString("#,0.###", Money.Tr);
    }

    public static class DateText
    {
        private static readonly string[] Inputs = { "d.M.yyyy", "d/M/yyyy", "d-M-yyyy", "yyyy-M-d" };

        /// <summary>User input, day first. Two-digit years and years before 2000 are rejected.</summary>
        public static bool TryParse(string text, out DateTime date) =>
            DateTime.TryParseExact((text ?? "").Trim(), Inputs, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
            && date.Year >= 2000 && date.Year <= 2100;

        public static string Short(DateTime d) => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        public static string MonthName(DateTime d) => d.ToString("MMMM yyyy", Money.Tr);

        /// <summary>Database format yyyy-MM-dd.</summary>
        public static string Iso(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        public static DateTime FromIso(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>Inclusive date range.</summary>
    public struct Period
    {
        public DateTime From;
        public DateTime To;

        public Period(DateTime from, DateTime to) { From = from.Date; To = to.Date; }

        public static Period Month(DateTime d)
        {
            var first = new DateTime(d.Year, d.Month, 1);
            return new Period(first, first.AddMonths(1).AddDays(-1));
        }

        public static Period Year(int year) => new Period(new DateTime(year, 1, 1), new DateTime(year, 12, 31));

        public static Period All => new Period(new DateTime(1, 1, 1), new DateTime(9999, 12, 31));
    }
}
