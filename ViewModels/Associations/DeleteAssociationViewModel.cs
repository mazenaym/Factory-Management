namespace PlasticFactoryManagement.ViewModels.Associations;

public class DeleteAssociationViewModel
{
    public int Id { get; set; }
    public int AssociationId { get; set; }
    public bool IsInstallment { get; set; }
    public string Version { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Paid { get; set; }
    public bool Confirmed { get; set; }
}
