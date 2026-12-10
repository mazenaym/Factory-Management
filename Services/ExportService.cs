using System.Globalization;
using ClosedXML.Excel;

namespace PlasticFactoryManagement.Services;
// TASK-058: Excel export. ExportTable is the neutral description (title, filters, typed columns, rows); ExportService turns it into an RTL workbook.
public enum ExportKind { Text, Money, Kg, Number, Percent, Date, Integer, UnitCost }

// Finance: cost / revenue / profit / price column. Total: gets a sum in the totals row.
public record ExportColumn(string Header, ExportKind Kind = ExportKind.Text, bool Finance = false, bool Total = false);

public class ExportTable
{
    public string Sheet { get; set; } = "تقرير";
    public string Title { get; set; } = "";
    public List<(string Label, string Value)> Filters { get; set; } = [];
    public List<ExportColumn> Columns { get; set; } = [];
    // Cells: string, decimal, int, DateOnly or null (blank).
    public List<object?[]> Rows { get; set; } = [];
    public bool ShowTotals { get; set; } = true;
    public List<string> Notes { get; set; } = [];
    // More rows matched than ExportService.Cap; only the first Cap rows were exported.
    public bool Truncated { get; set; }
    public int MatchedRows { get; set; }

    // Employee-visible exports omit every Finance column (and its cells) exactly like the screens hide cost.
    public ExportTable WithoutFinance()
    {
        var keep = Columns.Select((c, i) => (c, i)).Where(x => !x.c.Finance).Select(x => x.i).ToArray();
        return new ExportTable
        {
            Sheet = Sheet, Title = Title, Filters = Filters, ShowTotals = ShowTotals, Notes = Notes, Truncated = Truncated, MatchedRows = MatchedRows,
            Columns = keep.Select(i => Columns[i]).ToList(),
            Rows = Rows.Select(r => keep.Select(i => i < r.Length ? r[i] : null).ToArray()).ToList()
        };
    }
}

public class ExportService
{
    public const int Cap = 50_000;
    public static readonly string CapMessage = $"تنبيه: عدد الصفوف المطابقة للمرشحات أكبر من الحد الأقصى للتصدير ({Cap:N0} صف). تم تصدير أول {Cap:N0} صف فقط؛ ضيّق المرشحات (الفترة أو الطرف أو المادة) وأعد التصدير للحصول على باقي البيانات.";
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string MoneyFormat = "#,##0.00", KgFormat = "#,##0.000", DateFormat = "yyyy-mm-dd", PercentFormat = "#,##0.00", IntegerFormat = "0", UnitCostFormat = "#,##0.000000";

    public static string SheetName(string name)
    {
        var clean = new string(name.Select(c => "\\/?*[]:".Contains(c) ? ' ' : c).ToArray()).Trim();
        if (clean.Length == 0) clean = "تقرير";
        return clean.Length > 31 ? clean[..31] : clean;
    }

    public byte[] Build(ExportTable table, DateTime? generatedAtLocal = null)
    {
        var at = generatedAtLocal ?? BusinessClock.Now;
        var rows = table.Rows.Count > Cap ? table.Rows.Take(Cap).ToList() : table.Rows;
        var truncated = table.Truncated || table.Rows.Count > Cap;
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(SheetName(table.Sheet));
        ws.RightToLeft = true;
        ws.Style.Font.FontName = "Cairo";
        var cols = Math.Max(1, table.Columns.Count);
        var r = 1;
        void Banner(string text, bool bold, double size, XLColor? color = null)
        {
            var range = ws.Range(r, 1, r, Math.Max(cols, 4));
            range.Merge();
            var cell = ws.Cell(r, 1);
            cell.Value = text;
            cell.Style.Font.Bold = bold;
            cell.Style.Font.FontSize = size;
            if (color != null) cell.Style.Font.FontColor = color;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            cell.Style.Alignment.WrapText = true;
            r++;
        }
        Banner(table.Title, true, 16);
        Banner("المرشحات: " + (table.Filters.Count == 0 ? "بدون مرشحات (كل البيانات)" : string.Join(" | ", table.Filters.Select(f => f.Label + ": " + f.Value))), false, 10);
        Banner("تاريخ ووقت الإنشاء (توقيت القاهرة): " + at.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), false, 10);
        if (truncated) Banner(CapMessage, true, 11, XLColor.Red);
        foreach (var note in table.Notes) Banner(note, false, 10);
        var headerRow = r;
        for (var c = 0; c < table.Columns.Count; c++)
        {
            var cell = ws.Cell(headerRow, c + 1);
            cell.Value = table.Columns[c].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EDF2");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        }
        r++;
        var first = r;
        foreach (var row in rows)
        {
            for (var c = 0; c < table.Columns.Count; c++) Write(ws.Cell(r, c + 1), c < row.Length ? row[c] : null, table.Columns[c].Kind);
            r++;
        }
        var last = r - 1;
        if (table.ShowTotals && rows.Count > 0 && table.Columns.Any(x => x.Total))
        {
            ws.Cell(r, 1).Value = "الإجمالي";
            for (var c = 0; c < table.Columns.Count; c++)
            {
                if (!table.Columns[c].Total) continue;
                var sum = rows.Sum(x => c < x.Length && x[c] is decimal d ? d : c < x.Length && x[c] is int i ? i : 0m);
                Write(ws.Cell(r, c + 1), sum, table.Columns[c].Kind);
            }
            var totalRange = ws.Range(r, 1, r, cols);
            totalRange.Style.Font.Bold = true;
            totalRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F4F6F8");
            totalRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            last = r;
        }
        // Frozen bold header: everything above and including the header row stays visible.
        ws.SheetView.FreezeRows(headerRow);
        if (table.Columns.Count > 0)
        {
            ws.Columns(1, cols).AdjustToContents(headerRow, Math.Max(headerRow, last));
            foreach (var column in ws.Columns(1, cols))
                column.Width = Math.Min(60, Math.Max(11, column.Width + 2));
            if (rows.Count > 0) ws.Range(headerRow, 1, last - (table.ShowTotals && table.Columns.Any(x => x.Total) ? 1 : 0), cols).SetAutoFilter();
        }
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void Write(IXLCell cell, object? value, ExportKind kind)
    {
        switch (value)
        {
            case null: return;
            case decimal d:
                cell.Value = d;
                cell.Style.NumberFormat.Format = kind switch { ExportKind.Kg => KgFormat, ExportKind.Percent => PercentFormat, ExportKind.Integer => IntegerFormat, ExportKind.UnitCost => UnitCostFormat, _ => MoneyFormat };
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                break;
            case int i:
                cell.Value = i;
                cell.Style.NumberFormat.Format = IntegerFormat;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                break;
            case DateOnly date:
                cell.Value = date.ToDateTime(TimeOnly.MinValue);
                cell.Style.NumberFormat.Format = DateFormat;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                break;
            case DateTime dt:
                cell.Value = dt;
                cell.Style.NumberFormat.Format = DateFormat + " hh:mm";
                break;
            default:
                // Always stored as text: a leading = + - @ never becomes a formula in Excel.
                cell.SetValue(XLCellValue.FromObject(value.ToString() ?? ""));
                cell.Style.NumberFormat.Format = "@";
                break;
        }
    }
}
