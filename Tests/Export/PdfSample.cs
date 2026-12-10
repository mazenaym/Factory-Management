using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Export;
// dotnet run -- --pdf-sample <folder>: writes a sample invoice PDF and its page PNGs so the Arabic shaping / RTL layout can be checked by eye.
public static class PdfSample
{
    public static PrintableDocument Document(bool cancelled = false)
    {
        var doc = new PrintableDocument
        {
            Type = PrintTypes.SaleInvoice, Title = "فاتورة بيع", Number = "SAL-2026-000123", Date = new DateOnly(2026, 12, 9), Cancelled = cancelled, CancelReason = cancelled ? "خطأ في الكمية" : "",
            Info = [new("العميل", "شركة النور للبلاستيك"), new("الهاتف", "01001234567"), new("العنوان", "العاشر من رمضان — المنطقة الصناعية"), new("شروط السداد", "آجل 30 يوم")],
            Notes = "التسليم بمقر المصنع", ShowTerms = true, Amount = 12345.5m
        };
        var t = new PrintTable { Title = "البنود", Headers = ["م", "الصنف", "الكمية (كجم)", "السعر / كجم", "الإجمالي", "الخصم", "الصافي"], Widths = [0.6f, 3.2f, 1.5f, 1.4f, 1.5f, 1.2f, 1.6f] };
        t.Rows.Add(["1", "بلاستيك مجروش PP أبيض", "1,250.500", "9.50", "11,879.75", "0.00", "11,879.75"]);
        t.Rows.Add(["2", "هالك مفروز", "100.000", "5.00", "500.00", "34.25", "465.75"]);
        doc.Tables.Add(t);
        doc.Totals.Add(new("الإجمالي قبل الخصم", "12,379.75"));
        doc.Totals.Add(new("إجمالي الخصم", "34.25"));
        doc.Totals.Add(new("الصافي المستحق", "12,345.50"));
        doc.AmountInWords = ArabicNumberToWords.Egp(12345.5m);
        return doc;
    }

    public static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        var company = new CompanySettings { Name = "مصنع الأمل لإعادة تدوير البلاستيك", Activity = "تدوير وتصنيع المخلفات البلاستيكية", Address = "القاهرة — المنطقة الصناعية", Phones = "01001234567 - 0223456789", CommercialRegister = "123456", TaxNumber = "987-654-321", FooterText = "شكراً لتعاملكم معنا", InvoiceTerms = "البضاعة المباعة لا ترد ولا تستبدل بعد الخروج من المصنع." };
        var doc = Document(cancelled: true);
        File.WriteAllBytes(Path.Combine(folder, "sample.pdf"), PdfDocumentRenderer.Render(doc, company, 2, DateTime.Now, "admin"));
        var i = 0;
        foreach (var page in PdfDocumentRenderer.RenderImages(doc, company, 2, DateTime.Now, "admin")) File.WriteAllBytes(Path.Combine(folder, $"sample-{++i}.png"), page);
        doc.Thermal = true; doc.Cancelled = false;
        File.WriteAllBytes(Path.Combine(folder, "thermal.pdf"), PdfDocumentRenderer.Render(doc, company, 1, DateTime.Now, "admin"));
        Console.WriteLine("Written to " + folder);
    }
}
