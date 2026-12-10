namespace PlasticFactoryManagement.Services;
public record PdfResult(byte[] Bytes, PrintableDocument Document, int PrintNumber);

// TASK-058: one call = build the document data, write the print log row (the "طبعة" count) and render the A4 / thermal PDF.
public class DocumentPdfService(PrintableDocumentService documents, CompanySettingsService company, DocumentPrintService prints)
{
    public async Task<PdfResult> Create(string type, int id, PrintOptions options, string user, bool download)
    {
        Rules.Require(PrintTypes.All.Contains(type), "نوع المستند غير مدعوم");
        var settings = await company.Get();
        if (options.Thermal)
        {
            Rules.Require(type is PrintTypes.Payment or PrintTypes.Cheque, "الطباعة الحرارية متاحة لسندات القبض والصرف فقط");
            Rules.Require(settings.ThermalReceiptEnabled, "الطباعة الحرارية (80مم) غير مفعلة في إعدادات الشركة");
        }
        var doc = await documents.Build(type, id, options);
        var number = await prints.Record(type, id, doc.Number, user, download);
        return new PdfResult(PdfDocumentRenderer.Render(doc, settings, number, BusinessClock.Now, user), doc, number);
    }
}
