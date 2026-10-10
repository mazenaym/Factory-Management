using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

internal static class RowVersionGuard
{
    public const string ConflictMessage = "تم تعديل هذه البيانات بعد فتح الصفحة. لم يُحفظ تعديلك؛ افتح أحدث نسخة وراجع التغييرات ثم أعد المحاولة.";

    public static void Apply(ApplicationDbContext db, AuditedEntity entity, string? version)
    {
        var original = new byte[8];
        Rules.Require(version != null && Convert.TryFromBase64String(version, original, out var written) && written == original.Length,
            "نسخة البيانات الأصلية مفقودة أو غير صحيحة. افتح أحدث نسخة ثم أعد المحاولة.");
        // SQL must compare against the token from the edit page, not the later SELECT.
        db.Entry(entity).Property(x => x.Version).OriginalValue = original;
        // An unchanged form must still execute the version check and advance the token.
        db.Entry(entity).Property(x => x.UpdatedAt).IsModified = true;
    }
}
