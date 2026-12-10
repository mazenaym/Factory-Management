using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-058: the single company profile row (Id 1) printed on official documents. A missing row reads as placeholders.
public class CompanySettingsService(ApplicationDbContext db, PostingService posting)
{
    public const int MaxLogoBytes = 512 * 1024;

    public async Task<CompanySettings> Get() =>
        await db.Set<CompanySettings>().AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync()
        ?? new CompanySettings { Name = "اسم الشركة (حدّده من الإعدادات)" };

    public async Task<CompanySettingsViewModel> Form()
    {
        var s = await Get();
        return new CompanySettingsViewModel
        {
            Name = s.Name, Activity = s.Activity, Address = s.Address, Phones = s.Phones, CommercialRegister = s.CommercialRegister,
            TaxNumber = s.TaxNumber, FooterText = s.FooterText, InvoiceTerms = s.InvoiceTerms, ThermalReceiptEnabled = s.ThermalReceiptEnabled,
            HasLogo = s.LogoBytes is { Length: > 0 }
        };
    }

    // PNG or JPG only, signature checked (the browser-reported content type is never trusted), at most 512 KB.
    public static string ValidateLogo(byte[] bytes)
    {
        Rules.Require(bytes.Length > 0, "ملف الشعار فارغ");
        Rules.Require(bytes.Length <= MaxLogoBytes, "حجم الشعار أكبر من 512 كيلوبايت. صغّر الصورة ثم أعد الرفع.");
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
            return "image/png";
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";
        throw new BusinessException("الشعار يجب أن يكون صورة PNG أو JPG صحيحة.");
    }

    public Task<int> Save(CompanySettingsViewModel f, byte[]? logo) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(f.Name), "اسم الشركة مطلوب");
        var type = logo is { Length: > 0 } ? ValidateLogo(logo) : null;
        var row = await db.Set<CompanySettings>().OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (row == null) db.Add(row = new CompanySettings());
        row.Name = f.Name.Trim(); row.Activity = f.Activity?.Trim() ?? ""; row.Address = f.Address?.Trim() ?? ""; row.Phones = f.Phones?.Trim() ?? "";
        row.CommercialRegister = f.CommercialRegister?.Trim() ?? ""; row.TaxNumber = f.TaxNumber?.Trim() ?? "";
        row.FooterText = f.FooterText?.Trim() ?? ""; row.InvoiceTerms = f.InvoiceTerms?.Trim() ?? ""; row.ThermalReceiptEnabled = f.ThermalReceiptEnabled;
        if (type != null) { row.LogoBytes = logo; row.LogoContentType = type; }
        else if (f.RemoveLogo) { row.LogoBytes = null; row.LogoContentType = ""; }
        return row.Id;
    });
}
