using System.Reflection;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PlasticFactoryManagement.Services;
// TASK-058: A4 RTL official documents drawn with QuestPDF (Community license, see docs/TASK-058.md). Arabic shaping comes from
// QuestPDF's HarfBuzz text engine with the embedded Cairo font; Render(...) is a pure function of its arguments.
public static class PdfDocumentRenderer
{
    private const string Font = "Cairo";
    private static readonly string Ink = "#1F2933", Muted = "#5F6B76", Line = "#B8C0C8", Head = "#E8EDF2", Danger = "#B42318";
    private static readonly object Gate = new();
    private static bool _ready;

    public static void Prepare()
    {
        lock (Gate)
        {
            if (_ready) return;
            QuestPDF.Settings.License = LicenseType.Community;
            var assembly = typeof(PdfDocumentRenderer).Assembly;
            foreach (var name in new[] { "Fonts.cairo-400.ttf", "Fonts.cairo-700.ttf" })
            {
                using var stream = assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException("الخط المضمّن غير موجود: " + name);
                FontManager.RegisterFont(stream);
            }
            _ready = true;
        }
    }

    public static byte[] Render(PrintableDocument doc, CompanySettings company, int printNumber, DateTime printedAtLocal, string user)
    {
        Prepare();
        return Build(doc, company, printNumber, printedAtLocal, user).GeneratePdf();
    }

    // Page images (PNG) are used by tests / manual verification of the Arabic shaping.
    public static IEnumerable<byte[]> RenderImages(PrintableDocument doc, CompanySettings company, int printNumber, DateTime printedAtLocal, string user)
    {
        Prepare();
        return Build(doc, company, printNumber, printedAtLocal, user).GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 110 });
    }

    private static Document Build(PrintableDocument doc, CompanySettings company, int printNumber, DateTime printedAt, string user) => Document.Create(container =>
    {
        container.Page(page =>
        {
            if (doc.Thermal) { page.ContinuousSize(80, Unit.Millimetre); page.Margin(4, Unit.Millimetre); }
            else { page.Size(PageSizes.A4); page.Margin(14, Unit.Millimetre); }
            page.ContentFromRightToLeft();
            page.DefaultTextStyle(x => x.FontFamily(Font).FontSize(doc.Thermal ? 8 : 10).FontColor(Ink));
            if (doc.Watermark != null && !doc.Thermal)
                page.Foreground().AlignCenter().AlignMiddle().Rotate(-38).Text(doc.Watermark).FontSize(130).Bold().FontColor(Color.FromRGB(180, 35, 24).WithAlpha(70));
            page.Header().Element(c => Header(c, doc, company, printNumber, printedAt));
            page.Content().PaddingVertical(6).Element(c => { if (doc.Thermal) ThermalBody(c, doc); else Body(c, doc, company); });
            page.Footer().Element(c => Footer(c, doc, company, printNumber, printedAt, user));
        });
    });

    private static void Header(IContainer c, PrintableDocument doc, CompanySettings company, int printNumber, DateTime printedAt) => c.Column(col =>
    {
        if (doc.Internal) col.Item().Background(Danger).AlignCenter().PaddingVertical(2).Text("للاستخدام الداخلي فقط — يحتوي على بيانات تكلفة ولا يُسلَّم للعميل أو المورد").FontColor(Colors.White).Bold().FontSize(9);
        col.Item().PaddingBottom(4).Row(row =>
        {
            if (company.LogoBytes is { Length: > 0 } && !doc.Thermal)
                row.ConstantItem(70).Height(52).AlignMiddle().Image(company.LogoBytes).FitArea();
            row.RelativeItem().PaddingHorizontal(8).Column(info =>
            {
                info.Item().Text(company.Name).FontSize(doc.Thermal ? 11 : 16).Bold();
                if (!string.IsNullOrWhiteSpace(company.Activity)) info.Item().Text(company.Activity).FontColor(Muted);
                if (!doc.Thermal)
                {
                    if (!string.IsNullOrWhiteSpace(company.Address)) info.Item().Text(company.Address).FontSize(9);
                    var ids = new List<string>();
                    if (!string.IsNullOrWhiteSpace(company.Phones)) ids.Add("هاتف: " + company.Phones);
                    if (!string.IsNullOrWhiteSpace(company.CommercialRegister)) ids.Add("سجل تجاري: " + company.CommercialRegister);
                    if (!string.IsNullOrWhiteSpace(company.TaxNumber)) ids.Add("رقم ضريبي: " + company.TaxNumber);
                    if (ids.Count > 0) info.Item().Text(string.Join("   |   ", ids)).FontSize(9).FontColor(Muted);
                }
            });
            if (!doc.Thermal)
                row.ConstantItem(150).Column(meta =>
                {
                    meta.Item().Border(0.6f).BorderColor(Line).Padding(4).Column(m =>
                    {
                        m.Item().Text("رقم المستند: " + doc.Number).Bold();
                        m.Item().Text("التاريخ: " + PrintableDocumentService.Day(doc.Date));
                        m.Item().Text("طبعة رقم " + printNumber).FontColor(Muted);
                    });
                });
        });
        col.Item().LineHorizontal(1.2f).LineColor(Ink);
        col.Item().PaddingTop(4).AlignCenter().Text(doc.Title).FontSize(doc.Thermal ? 11 : 15).Bold();
        if (doc.Thermal) col.Item().AlignCenter().Text(doc.Number + "   " + PrintableDocumentService.Day(doc.Date)).FontSize(8);
        if (doc.Cancelled)
            col.Item().PaddingTop(2).Border(0.8f).BorderColor(Danger).Padding(3).Text(t =>
            {
                t.Span("ملغي").Bold().FontColor(Danger);
                if (!string.IsNullOrWhiteSpace(doc.CancelReason)) t.Span(" — سبب الإلغاء: " + doc.CancelReason).FontColor(Danger);
            });
    });

    private static void Body(IContainer c, PrintableDocument doc, CompanySettings company) => c.Column(col =>
    {
        col.Spacing(8);
        if (doc.Info.Count > 0)
            col.Item().Table(t =>
            {
                t.ColumnsDefinition(d => { d.RelativeColumn(); d.RelativeColumn(); });
                foreach (var pair in doc.Info)
                    t.Cell().Border(0.4f).BorderColor(Line).Padding(3).Text(x => { x.Span(pair.Label + ": ").Bold(); x.Span(pair.Value); });
            });
        foreach (var table in doc.Tables) col.Item().Element(x => DataTable(x, table));
        if (doc.Totals.Count > 0)
            col.Item().AlignLeft().Width(250).Table(t =>
            {
                t.ColumnsDefinition(d => { d.RelativeColumn(2); d.RelativeColumn(1.4f); });
                for (var i = 0; i < doc.Totals.Count; i++)
                {
                    var last = i == doc.Totals.Count - 1;
                    var pair = doc.Totals[i];
                    t.Cell().Background(last ? Head : Colors.White).Border(0.4f).BorderColor(Line).Padding(3).Text(pair.Label).Bold();
                    t.Cell().Background(last ? Head : Colors.White).Border(0.4f).BorderColor(Line).Padding(3).AlignLeft().Text(pair.Value).Bold();
                }
            });
        if (!string.IsNullOrWhiteSpace(doc.AmountInWords))
            col.Item().Border(0.6f).BorderColor(Ink).Padding(5).Text(x => { x.Span("المبلغ بالحروف: ").Bold(); x.Span(doc.AmountInWords); });
        if (!string.IsNullOrWhiteSpace(doc.Notes)) col.Item().Text(x => { x.Span("ملاحظات: ").Bold(); x.Span(doc.Notes); });
        if (doc.ShowTerms && !string.IsNullOrWhiteSpace(company.InvoiceTerms))
            col.Item().Column(k => { k.Item().Text("الشروط والأحكام").Bold(); k.Item().Text(company.InvoiceTerms).FontSize(9).FontColor(Muted); });
        col.Item().PaddingTop(18).Row(row =>
        {
            foreach (var s in doc.Signatures)
                row.RelativeItem().PaddingHorizontal(10).Column(k =>
                {
                    k.Item().AlignCenter().Text(s).Bold();
                    k.Item().PaddingTop(26).LineHorizontal(0.6f).LineColor(Ink);
                    k.Item().AlignCenter().Text("الاسم والتوقيع").FontSize(8).FontColor(Muted);
                });
        });
    });

    private static void ThermalBody(IContainer c, PrintableDocument doc) => c.Column(col =>
    {
        col.Spacing(3);
        foreach (var pair in doc.Info) col.Item().Text(x => { x.Span(pair.Label + ": ").Bold(); x.Span(pair.Value); });
        foreach (var pair in doc.Totals) col.Item().BorderTop(0.5f).PaddingTop(2).Text(x => { x.Span(pair.Label + ": ").Bold().FontSize(10); x.Span(pair.Value + " ج.م").Bold().FontSize(10); });
        if (!string.IsNullOrWhiteSpace(doc.AmountInWords)) col.Item().Text(doc.AmountInWords).FontSize(8);
        if (!string.IsNullOrWhiteSpace(doc.Notes)) col.Item().Text(doc.Notes).FontSize(8);
        col.Item().PaddingTop(14).LineHorizontal(0.5f);
        col.Item().AlignCenter().Text(doc.Signatures.FirstOrDefault() ?? "").FontSize(8);
    });

    private static void DataTable(IContainer c, PrintTable table) => c.Column(col =>
    {
        if (!string.IsNullOrWhiteSpace(table.Title)) col.Item().PaddingBottom(2).Text(table.Title).Bold().FontColor(table.Internal ? Danger : Ink);
        col.Item().Table(t =>
        {
            t.ColumnsDefinition(d => { foreach (var w in table.Widths.Length == table.Headers.Length ? table.Widths : table.Headers.Select(_ => 1f)) d.RelativeColumn(w); });
            t.Header(h => { foreach (var head in table.Headers) h.Cell().Background(Head).Border(0.4f).BorderColor(Line).Padding(3).AlignCenter().Text(head).Bold().FontSize(9); });
            foreach (var row in table.Rows)
                for (var i = 0; i < table.Headers.Length; i++)
                    t.Cell().Border(0.4f).BorderColor(Line).Padding(3).AlignCenter().Text(i < row.Length ? row[i] : "").FontSize(9);
            if (table.Footer != null)
                for (var i = 0; i < table.Headers.Length; i++)
                    t.Cell().Background(Head).Border(0.4f).BorderColor(Line).Padding(3).AlignCenter().Text(i < table.Footer.Length ? table.Footer[i] : "").Bold().FontSize(9);
        });
    });

    private static void Footer(IContainer c, PrintableDocument doc, CompanySettings company, int printNumber, DateTime printedAt, string user) => c.Column(col =>
    {
        if (!doc.Thermal && !string.IsNullOrWhiteSpace(company.FooterText)) col.Item().AlignCenter().Text(company.FooterText).FontSize(8).FontColor(Muted);
        col.Item().BorderTop(0.5f).BorderColor(Line).PaddingTop(2).Row(row =>
        {
            row.RelativeItem().Text("طبعة رقم " + printNumber + " — " + printedAt.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) + (string.IsNullOrWhiteSpace(user) ? "" : " — " + user)).FontSize(8).FontColor(Muted);
            if (!doc.Thermal)
                row.ConstantItem(90).AlignLeft().Text(t => { t.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted)); t.Span("صفحة "); t.CurrentPageNumber(); t.Span(" من "); t.TotalPages(); });
        });
    });
}
