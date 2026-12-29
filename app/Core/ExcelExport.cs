using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Netto.Core
{
    /// <summary>
    /// Small dependency-free .xlsx (OpenXML) writer. Text is written as inline strings; the file contains no
    /// formulas at all, so a description starting with "=" stays plain text.
    /// </summary>
    public static class ExcelExport
    {
        // Order of cellXfs in styles.xml
        private const int TextStyle = 0, HeaderStyle = 1, MoneyStyle = 2, DateStyle = 3, IntegerStyle = 4, PercentStyle = 5, QuotedStyle = 6;

        private struct Cell
        {
            public string Text;
            public string Number;
            public int Style;
        }

        private static Cell T(string s) => new Cell
        {
            Text = s ?? "",
            Style = !string.IsNullOrEmpty(s) && "=+-@".IndexOf(s[0]) >= 0 ? QuotedStyle : TextStyle
        };
        private static Cell H(string s) => new Cell { Text = s, Style = HeaderStyle };
        private static Cell M(long kurus) => new Cell { Number = (kurus / 100m).ToString(CultureInfo.InvariantCulture), Style = MoneyStyle };
        private static Cell N(long n) => new Cell { Number = n.ToString(CultureInfo.InvariantCulture), Style = IntegerStyle };
        private static Cell Kg(long grams) => new Cell { Number = (grams / 1000m).ToString(CultureInfo.InvariantCulture), Style = TextStyle };
        private static Cell P(int bp) => new Cell { Number = (bp / 10000m).ToString(CultureInfo.InvariantCulture), Style = PercentStyle };
        private static Cell D(DateTime d) => new Cell { Number = ((int)d.ToOADate()).ToString(CultureInfo.InvariantCulture), Style = DateStyle };

        private sealed class Sheet
        {
            public string Name;
            public bool FrozenHeader = true;
            public double[] Widths;
            public readonly List<Cell[]> Rows = new List<Cell[]>();
            public void Row(params Cell[] cells) => Rows.Add(cells);
        }

        public static void Export(Database db, Period period, string periodName, string target)
        {
            var entries = db.Entries(period).OrderBy(e => e.Date).ThenBy(e => e.Id).ToList();
            var sales = db.Sales(period).OrderBy(s => s.Date).ThenBy(s => s.Id).ToList();
            var sum = db.Summarize(period);

            var first = new Sheet { Name = Strings.Entries, Widths = new double[] { 12, 8, 32, 16, 50, 18, 12 } };
            first.Row(H(Strings.Date), H(Strings.Kind), H(Strings.Category), H(Strings.Amount), H(Strings.Description),
                H(Strings.SpreadStartColumn), H(Strings.SpreadMonthsColumn));
            foreach (var e in entries)
                first.Row(D(e.Date), T(e.Kind == EntryKind.Income ? Strings.Income : Strings.Expense), T(e.CategoryName), M(e.Amount), T(e.Description),
                    e.SpreadStart == null ? T("") : D(e.SpreadStart.Value), e.SpreadMonths == 0 ? T("") : N(e.SpreadMonths));

            var second = new Sheet { Name = Strings.Sales, Widths = new double[] { 12, 14, 30, 16, 7, 13, 13, 11, 13, 11, 13, 15, 13, 14, 13 } };
            second.Row(H(Strings.Date), H(Strings.Marketplace), H(Strings.ProductColumn), H(Strings.OrderNo), H(Strings.Quantity),
                H(Strings.UnitPrice), H(Strings.Revenue), H(Strings.CommissionPercent), H(Strings.Commission), H(Strings.Shipping),
                H(Strings.OtherDeduction), H(Strings.Payout), H(Strings.UnitCost), H(Strings.NetProfit), H(Strings.Status));
            foreach (var s in sales)
            {
                var r = s.Calculate();
                second.Row(D(s.Date), T(s.MarketplaceName), T(s.ProductName), T(s.OrderNo), N(s.Quantity), M(s.UnitPrice), M(r.Revenue),
                    P(s.CommissionBp), M(r.Commission), M(s.Shipping), M(s.OtherDeduction), M(r.Payout), M(s.UnitCost), M(r.NetProfit),
                    T(s.Status == SaleStatus.Returned ? Strings.Returned : Strings.Completed));
            }

            var third = new Sheet { Name = Strings.Overview, FrozenHeader = false, Widths = new double[] { 36, 16, 16, 18, 16 } };
            third.Row(H(Strings.Period), T(periodName));
            third.Row();
            third.Row(T(Strings.SalesPayout), M(sum.SalesPayout));
            third.Row(T(Strings.OtherIncome), M(sum.OtherIncome));
            third.Row(T(Strings.CashIncome), M(sum.CashIncome));
            third.Row(T(Strings.Expense), M(sum.Expense));
            third.Row(T(Strings.CashBalance), M(sum.CashBalance));
            third.Row();
            third.Row(T(Strings.SalesCount), N(sum.SoldQuantity));
            third.Row(T(Strings.ReturnCount), N(sum.ReturnedQuantity));
            third.Row(T(Strings.Revenue), M(sum.Revenue));
            third.Row(T(Strings.NetProfit), M(sum.NetProfit));
            third.Row();
            third.Row(H(Strings.ShopProfit), M(sum.Shop.Total));
            third.Row(T(Strings.ShopSalesProfit), M(sum.Shop.SalesProfit));
            third.Row(T(Strings.ShopOtherIncome), M(sum.Shop.OtherIncome));
            third.Row(T(Strings.ShopExpense), M(sum.Shop.Expense));
            third.Row(T(Strings.ShopSpreadPart), M(sum.Shop.SpreadExpense));
            third.Row();
            third.Row(H(Strings.ExpenseCategory), H(Strings.Amount));
            foreach (var c in sum.ExpenseByCategory) third.Row(T(c.Name), M(c.Amount));
            third.Row();
            third.Row(H(Strings.Marketplace), H(Strings.Quantity), H(Strings.Revenue), H(Strings.Payout), H(Strings.NetProfit));
            foreach (var m in sum.ByMarketplace) third.Row(T(m.Name), N(m.Quantity), M(m.Revenue), M(m.Payout), M(m.NetProfit));
            third.Row();
            third.Row(T(Strings.NoTaxes));

            var bought = new Sheet { Name = Strings.PurchaseSheet, Widths = new double[] { 24, 9, 14, 9, 14, 14, 30 } };
            bought.Row(H(Strings.Date), H(Strings.Spools), H(Strings.SpoolKgColumn), H(Strings.Kg), H(Strings.Amount),
                H(Strings.KgCostColumn), H(Strings.Note));
            foreach (var p in db.FilamentPurchases().Where(p => p.Date >= period.From && p.Date <= period.To).Reverse())
                bought.Row(D(p.Date), N(p.Spools), Kg(p.SpoolGrams), Kg(p.Grams), M(p.Amount), M(p.KgCost), T(p.Note));
            var filament = db.Filament();
            bought.Row();
            bought.Row(T(Strings.AverageKgCost), T(""), T(""), T(""), T(""), M(filament.AverageKgCost));
            bought.Row(T(Strings.StockSpools), N(filament.Spools));
            bought.Row(T(Strings.StockTodayNote));

            Write(target, new[] { first, second, third, bought });
        }

        private static void Write(string target, Sheet[] sheets)
        {
            var temp = target + ".writing";
            try
            {
                using (var fs = new FileStream(temp, FileMode.Create))
                using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    const string main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                    const string rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
                    const string pkg = "http://schemas.openxmlformats.org/package/2006/";
                    const string type = "application/vnd.openxmlformats-officedocument.spreadsheetml.";

                    Part(zip, "[Content_Types].xml",
                        "<Types xmlns=\"" + pkg + "content-types\">" +
                        "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                        "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                        "<Override PartName=\"/xl/workbook.xml\" ContentType=\"" + type + "sheet.main+xml\"/>" +
                        "<Override PartName=\"/xl/styles.xml\" ContentType=\"" + type + "styles+xml\"/>" +
                        string.Concat(sheets.Select((s, i) =>
                            "<Override PartName=\"/xl/worksheets/sheet" + (i + 1) + ".xml\" ContentType=\"" + type + "worksheet+xml\"/>")) +
                        "</Types>");
                    Part(zip, "_rels/.rels",
                        "<Relationships xmlns=\"" + pkg + "relationships\">" +
                        "<Relationship Id=\"rId1\" Type=\"" + rel + "/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
                    Part(zip, "xl/workbook.xml",
                        "<workbook xmlns=\"" + main + "\" xmlns:r=\"" + rel + "\"><sheets>" +
                        string.Concat(sheets.Select((s, i) =>
                            "<sheet name=\"" + Escape(s.Name) + "\" sheetId=\"" + (i + 1) + "\" r:id=\"rId" + (i + 1) + "\"/>")) +
                        "</sheets></workbook>");
                    Part(zip, "xl/_rels/workbook.xml.rels",
                        "<Relationships xmlns=\"" + pkg + "relationships\">" +
                        string.Concat(sheets.Select((s, i) =>
                            "<Relationship Id=\"rId" + (i + 1) + "\" Type=\"" + rel + "/worksheet\" Target=\"worksheets/sheet" + (i + 1) + ".xml\"/>")) +
                        "<Relationship Id=\"rId" + (sheets.Length + 1) + "\" Type=\"" + rel + "/styles\" Target=\"styles.xml\"/></Relationships>");
                    Part(zip, "xl/styles.xml",
                        "<styleSheet xmlns=\"" + main + "\">" +
                        "<numFmts count=\"2\"><numFmt numFmtId=\"164\" formatCode=\"#,##0.00\"/><numFmt numFmtId=\"165\" formatCode=\"dd\\.mm\\.yyyy\"/></numFmts>" +
                        "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
                        "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>" +
                        "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                        "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                        "<cellXfs count=\"7\">" +
                        Xf(0, 0, "") + Xf(0, 1, "") + Xf(164, 0, "") + Xf(165, 0, "") + Xf(1, 0, "") + Xf(10, 0, "") + Xf(49, 0, " quotePrefix=\"1\"") +
                        "</cellXfs><cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>");

                    for (var i = 0; i < sheets.Length; i++)
                        Part(zip, "xl/worksheets/sheet" + (i + 1) + ".xml", SheetXml(sheets[i], main));
                }
                if (File.Exists(target)) File.Delete(target);
                File.Move(temp, target);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private static string Xf(int numFmt, int font, string extra) =>
            "<xf numFmtId=\"" + numFmt + "\" fontId=\"" + font + "\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"" + extra + "/>";

        private static string SheetXml(Sheet s, string main)
        {
            var x = new StringBuilder("<worksheet xmlns=\"" + main + "\">");
            x.Append("<sheetViews><sheetView workbookViewId=\"0\">");
            if (s.FrozenHeader) x.Append("<pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/>");
            x.Append("</sheetView></sheetViews><cols>");
            for (var i = 0; i < s.Widths.Length; i++)
                x.Append("<col min=\"").Append(i + 1).Append("\" max=\"").Append(i + 1).Append("\" width=\"")
                 .Append(s.Widths[i].ToString(CultureInfo.InvariantCulture)).Append("\" customWidth=\"1\"/>");
            x.Append("</cols><sheetData>");
            for (var r = 0; r < s.Rows.Count; r++)
            {
                x.Append("<row r=\"").Append(r + 1).Append("\">");
                var row = s.Rows[r];
                for (var c = 0; c < row.Length; c++)
                {
                    var cell = row[c];
                    x.Append("<c r=\"").Append((char)('A' + c)).Append(r + 1).Append("\" s=\"").Append(cell.Style).Append('"');
                    if (cell.Number != null) x.Append("><v>").Append(cell.Number).Append("</v></c>");
                    else x.Append(" t=\"inlineStr\"><is><t xml:space=\"preserve\">").Append(Escape(cell.Text)).Append("</t></is></c>");
                }
                x.Append("</row>");
            }
            x.Append("</sheetData></worksheet>");
            return x.ToString();
        }

        /// <summary>XML escaping; drops characters XML cannot carry.</summary>
        private static string Escape(string s)
        {
            var b = new StringBuilder(s.Length);
            for (var i = 0; i < s.Length; i++)
            {
                var c = s[i];
                if (c == '&') b.Append("&amp;");
                else if (c == '<') b.Append("&lt;");
                else if (c == '>') b.Append("&gt;");
                else if (c == '"') b.Append("&quot;");
                else if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) b.Append(c).Append(s[++i]);
                else if (c == '\t' || c == '\n' || c == '\r' || (c >= ' ' && c <= '\uFFFD' && !char.IsSurrogate(c))) b.Append(c);
            }
            return b.ToString();
        }

        private static void Part(ZipArchive zip, string name, string xml)
        {
            using (var w = new StreamWriter(zip.CreateEntry(name, CompressionLevel.Optimal).Open(), new UTF8Encoding(false)))
                w.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + xml);
        }
    }
}
