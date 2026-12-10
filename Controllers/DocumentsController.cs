using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
// TASK-058: official A4 / thermal PDFs. GET only, Admin/Owner (same policy as the documents' own detail pages).
[Authorize(Policy = "Finance")]
public class DocumentsController(DocumentPdfService pdf) : Controller
{
    // /Documents/Pdf?type=sale-invoice&id=12            -> opens inline (طباعة PDF)
    // /Documents/Pdf?type=...&id=12&download=true       -> attachment (تحميل)
    // statement: id = party id, from / to; payroll-slip: id = payroll id, lineId; production / sorting: cost=true (internal)
    [HttpGet]
    public async Task<IActionResult> Pdf(string type, int id, bool download = false, DateOnly? from = null, DateOnly? to = null, int? lineId = null, bool cost = false, bool thermal = false)
    {
        try
        {
            var internalCost = cost && (User.IsInRole("Admin") || User.IsInRole("Owner"));
            var result = await pdf.Create(type, id, new PrintOptions(from, to, lineId, internalCost, thermal), User.Identity?.Name ?? "", download);
            Response.Headers["X-Print-Number"] = result.PrintNumber.ToString();
            var disposition = new ContentDispositionHeaderValue(download ? "attachment" : "inline");
            disposition.SetHttpFileName(result.Document.FileName);
            Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
            return File(result.Bytes, MediaTypeNames.Application.Pdf);
        }
        catch (BusinessException e)
        {
            return e.Message.Contains("غير موجود") ? NotFound(e.Message) : BadRequest(e.Message);
        }
    }
}
