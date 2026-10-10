namespace PlasticFactoryManagement.ViewModels.Associations;

public class AssociationTrashViewModel
{
    public List<SavingAssociation> Associations { get; set; } = [];
    public List<AssociationInstallment> Installments { get; set; } = [];
}
