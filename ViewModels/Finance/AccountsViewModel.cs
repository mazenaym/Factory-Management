namespace PlasticFactoryManagement.ViewModels.Finance;

public class AccountsViewModel
{
    public decimal Receivables { get; set; }
    public decimal Payables { get; set; }
    public decimal MonthExpenses { get; set; }
    public List<ExpenseCategoryTotalViewModel> ExpenseCategories { get; set; } = [];
    public List<PartyBalanceViewModel> Parties { get; set; } = [];
    public List<Cheque> Cheques { get; set; } = [];
    public string Tab { get; set; } = "customers";
    public string? Query { get; set; }
    public int Page { get; set; } = 1;
}
