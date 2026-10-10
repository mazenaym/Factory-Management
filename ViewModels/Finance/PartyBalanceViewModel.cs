namespace PlasticFactoryManagement.ViewModels.Finance;

public class PartyBalanceViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public PartyKind Kind { get; set; }
    public decimal Balance { get; set; }
}
