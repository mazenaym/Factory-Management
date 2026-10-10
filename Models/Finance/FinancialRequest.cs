namespace PlasticFactoryManagement.Models.Finance;

public class FinancialRequest
{
    public Guid RequestKey { get; set; }
    public string Operation { get; set; } = "";
    public string PayloadHash { get; set; } = "";
    public int Result { get; set; }
}
