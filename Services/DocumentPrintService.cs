using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-058: every printed or downloaded PDF writes one DocumentPrintLog row; the count of rows is the "طبعة" stamped on the copy.
public class DocumentPrintService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Record(string type, int id, string number, string user, bool download) => posting.Atomic(async () =>
    {
        var count = await db.Set<DocumentPrintLog>().CountAsync(x => x.DocumentType == type && x.DocumentId == id);
        db.Add(new DocumentPrintLog { DocumentType = type, DocumentId = id, DocumentNumber = number, UserName = user, PrintedAtUtc = DateTime.UtcNow, PrintNumber = count + 1, IsDownload = download });
        return count + 1;
    });

    public Task<int> Count(string type, int id) => db.Set<DocumentPrintLog>().CountAsync(x => x.DocumentType == type && x.DocumentId == id);
}
