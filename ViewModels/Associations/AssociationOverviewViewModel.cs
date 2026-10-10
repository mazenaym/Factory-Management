namespace PlasticFactoryManagement.ViewModels.Associations;

public class AssociationOverviewViewModel
{
    public DateOnly Month { get; set; }
    public DateOnly Today { get; set; }
    public List<AssociationInstallment> MonthInstallments { get; set; } = [];
    public List<SavingAssociation> Associations { get; set; } = [];
    public decimal OverdueAmount { get; set; }
    public AssociationInstallment? NextDue { get; set; }
    public int Page { get; set; }
    public int TotalAssociations { get; set; }
    public string? Query { get; set; }
    public int? FocusId { get; set; }
    public decimal MonthTotal => MonthInstallments.Sum(x => x.Amount);
    public decimal MonthPaid => MonthInstallments.Sum(x => x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount));
    public decimal MonthRemaining => MonthTotal - MonthPaid;
    public int MonthCount => MonthInstallments.Select(x => x.SavingAssociationId).Distinct().Count();
    public int UnpaidCount => MonthInstallments.Count(x => x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount) < x.Amount);
}

