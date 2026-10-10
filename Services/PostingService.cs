using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class PostingService(ApplicationDbContext db)
{
    public Task<int> Idempotent(Guid key, string operation, object payload, Func<Task<int>> action) => Atomic(async () =>
    {
        Rules.Require(key != Guid.Empty, "مفتاح الطلب مطلوب. افتح النموذج من جديد.");
        var hash = RequestFingerprint.Hash(payload);
        var previous = await db.Set<FinancialRequest>().AsNoTracking().SingleOrDefaultAsync(x => x.RequestKey == key);
        if (previous != null)
        {
            Rules.Require(previous.Operation == operation && previous.PayloadHash == hash,
                "تم استخدام مفتاح الطلب ببيانات مختلفة. افتح نموذجاً جديداً لتسجيل عملية جديدة.");
            return previous.Result;
        }
        // Pre-fingerprint documents and internal payments still reserve their keys.
        // Reconstructing a request from their current state could approve a different payload.
        Rules.Require(!await db.Documents.AnyAsync(x => x.RequestKey == key)
            && !await db.Set<PartyPayment>().AnyAsync(x => x.RequestKey == key),
            "مفتاح الطلب مرتبط بعملية سابقة بدون بصمة محفوظة. راجع العملية المسجلة؛ لا يمكن إعادة استخدام هذا المفتاح.");
        var result = await action();
        db.Add(new FinancialRequest { RequestKey = key, Operation = operation, PayloadHash = hash, Result = result });
        return result;
    });

    public async Task<T> Atomic<T>(Func<Task<T>> action)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource=N'FactoryPosting', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=15000; IF @r < 0 THROW 51000, N'تعذر الحفظ الآن، حاول مرة أخرى', 1;");
            var result = await action();
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return result;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<string> Number(string prefix, DateOnly date)
    {
        var n = await db.Database.SqlQueryRaw<long>("SELECT NEXT VALUE FOR dbo.DocumentNumbers AS Value").ToListAsync();
        return $"{prefix}-{date.Year}-{n[0]:D6}";
    }
}
