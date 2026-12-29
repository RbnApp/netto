using System;
using System.Collections.Generic;

namespace Netto.Core
{
    /// <summary>An error whose message can be shown to the user as is.</summary>
    public class UserError : Exception
    {
        public UserError(string message, Exception inner = null) : base(message, inner) { }
    }

    public enum EntryKind { Income, Expense }

    public enum SaleStatus { Completed, Returned }

    public sealed class Category
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public EntryKind Kind { get; set; }
        public bool Active { get; set; } = true;
        /// <summary>Whether its entries count in the shop profit. Off for money already inside a sale's product cost.</summary>
        public bool InProfit { get; set; } = true;
    }

    public sealed class Marketplace
    {
        public long Id { get; set; }
        public string Name { get; set; }
        /// <summary>Commission rate in basis points (12.5 % = 1250).</summary>
        public int CommissionBp { get; set; }
        public bool Active { get; set; } = true;
    }

    /// <summary>A manually entered income or expense. Money is in kurus (1/100 lira).</summary>
    public sealed class Entry
    {
        public long Id { get; set; }
        public DateTime Date { get; set; }
        public EntryKind Kind { get; set; }
        public long CategoryId { get; set; }
        /// <summary>Filled on read only.</summary>
        public string CategoryName { get; set; }
        public long Amount { get; set; }
        public string Description { get; set; } = "";
        /// <summary>Filled on read only.</summary>
        public bool CategoryInProfit { get; set; } = true;
        /// <summary>Expenses only: first month the shop profit charges this payment to; null = the payment date.</summary>
        public DateTime? SpreadStart { get; set; }
        /// <summary>Number of months it is spread over; 0 = not spread. Cash is never affected.</summary>
        public int SpreadMonths { get; set; }
    }

    public sealed class FilamentPurchase
    {
        public long Id { get; set; }
        /// <summary>Date and amount are those of the expense entry.</summary>
        public DateTime Date { get; set; }
        public long Amount { get; set; }
        public long EntryId { get; set; }
        /// <summary>True: the purchase wrote the expense itself. False: it is linked to one the user had entered.</summary>
        public bool OwnsEntry { get; set; } = true;
        public int Spools { get; set; } = 1;
        public int SpoolGrams { get; set; } = 1000;
        public string Note { get; set; } = "";
        public long Grams => (long)Spools * SpoolGrams;
        public long KgCost => Calculator.KgCost(Amount, Grams);
    }

    /// <summary>A spool used up (-1) or a stock count correction (either sign).</summary>
    public sealed class FilamentMove
    {
        public long Id { get; set; }
        public DateTime Date { get; set; }
        public int Spools { get; set; }
        public bool IsCount { get; set; }
    }

    public sealed class Sale
    {
        public long Id { get; set; }
        public DateTime Date { get; set; }
        public long MarketplaceId { get; set; }
        /// <summary>Filled on read only.</summary>
        public string MarketplaceName { get; set; }
        public string ProductName { get; set; } = "";
        public string OrderNo { get; set; } = "";
        public int Quantity { get; set; } = 1;
        public long UnitPrice { get; set; }
        /// <summary>Copied at sale time, so later rate changes do not rewrite history.</summary>
        public int CommissionBp { get; set; }
        public long Shipping { get; set; }
        public long OtherDeduction { get; set; }
        public long UnitCost { get; set; }
        public SaleStatus Status { get; set; } = SaleStatus.Completed;

        public SaleResult Calculate() => Calculator.Sale(Quantity, UnitPrice, CommissionBp, Shipping, OtherDeduction, UnitCost, Status);
    }
}
