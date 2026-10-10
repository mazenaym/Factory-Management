namespace PlasticFactoryManagement.ViewModels.Associations;

public class EditAssociationInstallmentViewModel
{
    public int Id { get; set; }
    public string Version { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
    public string AssociationName { get; set; } = "";
    public int AssociationId { get; set; }
    public int Period { get; set; }
    public decimal Paid { get; set; }
}
