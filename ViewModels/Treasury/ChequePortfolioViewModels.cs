namespace PlasticFactoryManagement.ViewModels.Treasury;

// TASK-059: cheque portfolio ("محفظة الشيكات") inside the treasury area. Informational: nothing here changes an account balance
// until a cheque is cashed.
public class ChequeFilter
{
    // "in" = received (customer) cheques, "out" = issued (supplier) cheques, empty = both.
    public string? Direction { get; set; }
    public ChequeStatus? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? PartyId { get; set; }
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
}

public record ChequeRow(int Id, string Number, string Bank, int PartyId, string PartyName, bool Incoming, decimal Amount, DateOnly IssueDate, DateOnly DueDate,
    ChequeStatus Status, int DaysToDue, bool Overdue, int? PaymentId, string Notes);

public record ChequeStatusTotal(ChequeStatus Status, int Count, decimal Incoming, decimal Outgoing);
public record ChequeBucket(string Label, int Count, decimal Incoming, decimal Outgoing);

public class ChequePortfolioViewModel
{
    public const int PageSize = 50;
    public ChequeFilter Filter { get; set; } = new();
    public List<ChequeRow> Rows { get; set; } = [];
    public int TotalRows { get; set; }
    public List<ChequeStatusTotal> ByStatus { get; set; } = [];
    // Pending cheques only: an overdue bucket, then weeks (Saturday start) and months of the due date.
    public List<ChequeBucket> ByWeek { get; set; } = [];
    public List<ChequeBucket> ByMonth { get; set; } = [];
    public List<CashAccount> Accounts { get; set; } = [];
    public List<Party> Parties { get; set; } = [];
    public ChequeExposure Exposure { get; set; } = new(0, 0, 0, 0, 0, 0);
    public int Page => Math.Max(1, Filter.Page);
    public int Pages => Math.Max(1, (int)Math.Ceiling(TotalRows / (double)PageSize));
}
