using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
// TASK-058: company profile printed on every official document (Admin / Owner).
[Authorize(Policy = "Finance")]
public class CompanySettingsController(CompanySettingsService service) : FactoryController
{
    public async Task<IActionResult> Index() => View(await service.Form());

    [HttpPost]
    public async Task<IActionResult> Index(CompanySettingsViewModel input, IFormFile? logo)
    {
        byte[]? bytes = null;
        if (logo is { Length: > 0 })
        {
            if (logo.Length > CompanySettingsService.MaxLogoBytes) ModelState.AddModelError("", "حجم الشعار أكبر من 512 كيلوبايت. صغّر الصورة ثم أعد الرفع.");
            else { using var ms = new MemoryStream(); await logo.CopyToAsync(ms); bytes = ms.ToArray(); }
        }
        if (ModelState.IsValid && await Attempt(() => service.Save(input, bytes))) return RedirectToAction(nameof(Index));
        input.HasLogo = (await service.Get()).LogoBytes is { Length: > 0 };
        return View(input);
    }

    // The stored logo (type validated at upload); nosniff keeps browsers from treating it as anything but an image.
    public async Task<IActionResult> Logo()
    {
        var s = await service.Get();
        if (s.LogoBytes is not { Length: > 0 }) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(s.LogoBytes, s.LogoContentType);
    }
}
