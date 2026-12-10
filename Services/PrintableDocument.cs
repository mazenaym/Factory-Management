namespace PlasticFactoryManagement.Services;
// TASK-058: renderer-neutral description of one official document. PrintableDocumentService fills it from the existing tables;
// PdfDocumentRenderer draws it. Nothing here ever carries internal cost / COGS / profit unless Internal is set by an Admin/Owner request.
public static class PrintTypes
{
    public const string SaleInvoice = "sale-invoice", PurchaseReceipt = "purchase-receipt", Payment = "payment", Cheque = "cheque", Expense = "expense",
        Statement = "statement", Production = "production", Sorting = "sorting", PayrollSheet = "payroll", PayrollSlip = "payroll-slip",
        SaleReturn = "sale-return", PurchaseReturn = "purchase-return", Quotation = "quotation", SalesOrder = "sales-order", PurchaseOrder = "purchase-order";
    public static readonly string[] All = [SaleInvoice, PurchaseReceipt, Payment, Cheque, Expense, Statement, Production, Sorting, PayrollSheet, PayrollSlip, SaleReturn, PurchaseReturn, Quotation, SalesOrder, PurchaseOrder];
}

public record PrintOptions(DateOnly? From = null, DateOnly? To = null, int? LineId = null, bool IncludeCost = false, bool Thermal = false);
public record PrintPair(string Label, string Value);

public class PrintTable
{
    public string Title { get; set; } = "";
    public string[] Headers { get; set; } = [];
    // Relative column widths (same length as Headers).
    public float[] Widths { get; set; } = [];
    public List<string[]> Rows { get; set; } = [];
    // Optional bold totals row under the table.
    public string[]? Footer { get; set; }
    public bool Internal { get; set; }
}

public class PrintableDocument
{
    public string Type { get; set; } = "";
    public int SourceId { get; set; }
    public string Title { get; set; } = "";
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public bool Cancelled { get; set; }
    public string CancelReason { get; set; } = "";
    public List<PrintPair> Info { get; set; } = [];
    public List<PrintTable> Tables { get; set; } = [];
    public List<PrintPair> Totals { get; set; } = [];
    public decimal? Amount { get; set; }
    public string AmountInWords { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool ShowTerms { get; set; }
    public string[] Signatures { get; set; } = ["المستلم", "المحاسب", "المدير"];
    // Set only for an Admin/Owner request of the production report with cost lines; the page is then headed "للاستخدام الداخلي".
    public bool Internal { get; set; }
    public bool Thermal { get; set; }
    public const string CancelledWatermark = "ملغي";
    public string? Watermark => Cancelled ? CancelledWatermark : null;
    public string FileName => PrintFileName.Make(Title, Number);
}

public static class PrintFileName
{
    // Letters, digits, spaces and . _ - only (path separators, quotes and control characters never reach the Content-Disposition header).
    public static string Make(string title, string number, string extension = "pdf")
    {
        static string Clean(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '.' or '_' or '-' ? c : ' ').ToArray());
        var name = string.Join(' ', Clean(title + " " + number).Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim('.', ' ');
        if (name.Length == 0) name = "document";
        return name.Replace("..", ".") + "." + extension;
    }
}
