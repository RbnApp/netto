using System;
using System.Collections.Generic;
using System.Linq;

namespace Netto.Core
{
    // The ONLY place where sale, profit and cash figures are computed. Screens and Excel read from here.

    public struct SaleResult
    {
        public long Revenue { get; set; }
        public long Commission { get; set; }
        public long Payout { get; set; }
        public long ProductCost { get; set; }
        public long NetProfit { get; set; }
        /// <summary>Net profit as a percentage of revenue; null without revenue.</summary>
        public decimal? Margin => Revenue == 0 ? (decimal?)null
            : Math.Round(NetProfit * 100m / Revenue, 1, MidpointRounding.AwayFromZero);
    }

    public sealed class MarketplaceTotal
    {
        public string Name { get; set; }
        public int Quantity { get; set; }
        public long Revenue { get; set; }
        public long Payout { get; set; }
        public long NetProfit { get; set; }
    }

    public sealed class CategoryTotal
    {
        public string Name { get; set; }
        public long Amount { get; set; }
    }

    public sealed class Summary
    {
        public long OtherIncome { get; set; }
        /// <summary>Sum of sale payouts, return losses included.</summary>
        public long SalesPayout { get; set; }
        public long CashIncome => OtherIncome + SalesPayout;
        public long Expense { get; set; }
        public long CashBalance => CashIncome - Expense;

        /// <summary>Items in completed sales.</summary>
        public int SoldQuantity { get; set; }
        public int ReturnedQuantity { get; set; }
        public long Revenue { get; set; }
        public long NetProfit { get; set; }

        /// <summary>Only filled for a period summary (the database knows which entries touch the period).</summary>
        public ShopProfit Shop { get; set; }

        public List<CategoryTotal> ExpenseByCategory { get; set; }
        public List<MarketplaceTotal> ByMarketplace { get; set; }
    }

    /// <summary>What the shop earned in a period: sales profit plus other income minus the expenses that belong to it.</summary>
    public sealed class ShopProfit
    {
        public long SalesProfit { get; set; }
        public long OtherIncome { get; set; }
        public long Expense { get; set; }
        /// <summary>The part of <see cref="Expense"/> that comes from spread payments.</summary>
        public long SpreadExpense { get; set; }
        public long Total => SalesProfit + OtherIncome - Expense;
    }

    public sealed class FilamentSummary
    {
        /// <summary>All money paid for filament divided by all kilos bought.</summary>
        public long AverageKgCost { get; set; }
        public long LastKgCost { get; set; }
        /// <summary>Spools in stock.</summary>
        public int Spools { get; set; }
    }

    public static class Calculator
    {
        public static long KgCost(long amount, long grams) =>
            grams <= 0 ? 0 : (long)Math.Round(amount * 1000m / grams, 0, MidpointRounding.AwayFromZero);

        public static FilamentSummary Filament(IReadOnlyCollection<FilamentPurchase> purchases, IReadOnlyCollection<FilamentMove> moves)
        {
            var last = purchases.OrderBy(p => p.Date).ThenBy(p => p.Id).LastOrDefault();
            return new FilamentSummary
            {
                AverageKgCost = KgCost(purchases.Sum(p => p.Amount), purchases.Sum(p => p.Grams)),
                LastKgCost = last?.KgCost ?? 0,
                Spools = purchases.Sum(p => p.Spools) + moves.Sum(m => m.Spools)
            };
        }

        public const int MinSpreadMonths = 2, MaxSpreadMonths = 120;

        /// <summary>Share of one month (0 = first). Leftover kurus go one each to the first months,
        /// so the shares always add up to the amount exactly.</summary>
        public static long MonthShare(long amount, int months, int index) =>
            index < 0 || index >= months ? 0 : amount / months + (index < amount % months ? 1 : 0);

        /// <summary>How much of an entry belongs to a period of whole months.</summary>
        public static long AmountIn(Entry e, Period period)
        {
            if (e.SpreadMonths == 0 || e.SpreadStart == null)
                return e.Date >= period.From && e.Date <= period.To ? e.Amount : 0;

            var start = e.SpreadStart.Value;
            var firstMonth = period.From.Year * 12 + period.From.Month;
            var lastMonth = period.To.Year * 12 + period.To.Month;
            var startMonth = start.Year * 12 + start.Month;
            long sum = 0;
            for (var i = 0; i < e.SpreadMonths; i++)
                if (startMonth + i >= firstMonth && startMonth + i <= lastMonth) sum += MonthShare(e.Amount, e.SpreadMonths, i);
            return sum;
        }

        /// <param name="entries">Every entry that may touch the period, also those paid outside it.</param>
        public static ShopProfit Profit(Period period, IReadOnlyCollection<Entry> entries, long salesProfit)
        {
            var counted = entries.Where(e => e.CategoryInProfit).ToList();
            return new ShopProfit
            {
                SalesProfit = salesProfit,
                OtherIncome = counted.Where(e => e.Kind == EntryKind.Income).Sum(e => AmountIn(e, period)),
                Expense = counted.Where(e => e.Kind == EntryKind.Expense).Sum(e => AmountIn(e, period)),
                SpreadExpense = counted.Where(e => e.Kind == EntryKind.Expense && e.SpreadMonths > 0).Sum(e => AmountIn(e, period))
            };
        }

        public static SaleResult Sale(int quantity, long unitPrice, int commissionBp,
            long shipping, long other, long unitCost, SaleStatus status)
        {
            var r = new SaleResult();
            // A returned item comes back: no revenue, commission or cost; shipping and deductions remain a loss.
            if (status == SaleStatus.Completed)
            {
                r.Revenue = checked(quantity * unitPrice);
                r.Commission = Commission(r.Revenue, commissionBp);
                r.ProductCost = checked(quantity * unitCost);
            }
            r.Payout = checked(r.Revenue - r.Commission - shipping - other);
            // Product cost lowers profit only; cash already has filament etc. as expenses.
            r.NetProfit = checked(r.Payout - r.ProductCost);
            return r;
        }

        public static long Commission(long revenue, int bp) =>
            (long)Math.Round((decimal)revenue * bp / 10000m, 0, MidpointRounding.AwayFromZero);

        public static Summary Summarize(IReadOnlyCollection<Entry> entries, IReadOnlyCollection<Sale> sales)
        {
            var rows = sales.Select(s => new { s, r = s.Calculate() }).ToList();
            return new Summary
            {
                OtherIncome = entries.Where(e => e.Kind == EntryKind.Income).Sum(e => e.Amount),
                Expense = entries.Where(e => e.Kind == EntryKind.Expense).Sum(e => e.Amount),
                SalesPayout = rows.Sum(x => x.r.Payout),
                SoldQuantity = sales.Where(s => s.Status == SaleStatus.Completed).Sum(s => s.Quantity),
                ReturnedQuantity = sales.Where(s => s.Status == SaleStatus.Returned).Sum(s => s.Quantity),
                Revenue = rows.Sum(x => x.r.Revenue),
                NetProfit = rows.Sum(x => x.r.NetProfit),
                ExpenseByCategory = entries.Where(e => e.Kind == EntryKind.Expense)
                    .GroupBy(e => e.CategoryName)
                    .Select(g => new CategoryTotal { Name = g.Key, Amount = g.Sum(e => e.Amount) })
                    .OrderByDescending(x => x.Amount).ToList(),
                ByMarketplace = rows.GroupBy(x => x.s.MarketplaceName)
                    .Select(g => new MarketplaceTotal
                    {
                        Name = g.Key,
                        Quantity = g.Where(x => x.s.Status == SaleStatus.Completed).Sum(x => x.s.Quantity),
                        Revenue = g.Sum(x => x.r.Revenue),
                        Payout = g.Sum(x => x.r.Payout),
                        NetProfit = g.Sum(x => x.r.NetProfit)
                    })
                    .OrderByDescending(x => x.Revenue).ToList()
            };
        }
    }
}
