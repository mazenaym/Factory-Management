namespace PlasticFactoryManagement.Models.Accounting;
// Posted journal entries are never edited or deleted; a reversal is a new entry linked by ReversalOfEntryId.
public class JournalEntry : AuditedEntity
{
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public string Description { get; set; } = "";
    public JournalSourceType SourceType { get; set; }
    // For SourceType = Reversal: the type of the reversed source (SourceId keeps its id).
    public JournalSourceType? OriginalSourceType { get; set; }
    public int? SourceId { get; set; }
    public JournalStatus Status { get; set; } = JournalStatus.Posted;
    public int? ReversalOfEntryId { get; set; }
    public JournalEntry? ReversalOf { get; set; }
    // Manual entries and the cutover entry only; automatic entries ride on their source's request key.
    public Guid? RequestKey { get; set; }
    public string ReversalReason { get; set; } = "";
    public List<JournalLine> Lines { get; set; } = [];
}
