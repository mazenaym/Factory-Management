namespace PlasticFactoryManagement.Models.Accounting;
// Exactly one of Debit / Credit is positive. Six decimals so inventory and COGS match batch costs exactly.
public class JournalLine : AuditedEntity
{
    public int JournalEntryId { get; set; }
    public JournalEntry JournalEntry { get; set; } = null!;
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public int? PartyId { get; set; }
    public Party? Party { get; set; }
    public string Description { get; set; } = "";
}
