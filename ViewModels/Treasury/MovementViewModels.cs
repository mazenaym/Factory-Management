namespace PlasticFactoryManagement.ViewModels.Treasury;

// TASK-059: the central treasury movements screen ("حركة الخزينة") and its Excel export share this filter.
public class MovementFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? AccountId { get; set; }
    public CashAccountType? Type { get; set; }
    public PaymentMethod? Method { get; set; }
    // "in" = money in, "out" = money out, empty = both.
    public string? Direction { get; set; }
    public CashTransactionKind? Kind { get; set; }
    public int? PartyId { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
}

public record MovementRow(int Id, DateOnly Date, int AccountId, string Account, CashAccountType AccountType, CashTransactionKind Kind, PaymentMethod Method, string Description,
    string Party, decimal In, decimal Out, bool Reversed, string? SourceUrl, string SourceLabel);

public record MovementTypeTotal(CashAccountType Type, decimal In, decimal Out, int Count);

public class MovementsViewModel
{
    public const int PageSize = 50;
    public MovementFilter Filter { get; set; } = new();
    public List<MovementRow> Rows { get; set; } = [];
    // Totals cover ALL rows matching the filter, not only the current page.
    public int TotalRows { get; set; }
    public decimal TotalIn { get; set; }
    public decimal TotalOut { get; set; }
    public decimal Net => TotalIn - TotalOut;
    public List<MovementTypeTotal> ByType { get; set; } = [];
    public List<CashAccount> Accounts { get; set; } = [];
    public List<Party> Parties { get; set; } = [];
    public int Page => Math.Max(1, Filter.Page);
    public int Pages => Math.Max(1, (int)Math.Ceiling(TotalRows / (double)PageSize));
}

public class CoverageReport
{
    public List<string> Violations { get; set; } = [];
    public bool Ok => Violations.Count == 0;
}
