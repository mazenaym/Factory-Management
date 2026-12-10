using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Documents;
// TASK-058: the single company profile row printed on every official document (Id is always 1).
public class CompanySettings : AuditedEntity
{
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(200)] public string Activity { get; set; } = "";
    [MaxLength(500)] public string Address { get; set; } = "";
    [MaxLength(200)] public string Phones { get; set; } = "";
    [MaxLength(60)] public string CommercialRegister { get; set; } = "";
    [MaxLength(60)] public string TaxNumber { get; set; } = "";
    // PNG / JPG stored in the database so a backup restores the logo with the data.
    public byte[]? LogoBytes { get; set; }
    [MaxLength(40)] public string LogoContentType { get; set; } = "";
    [MaxLength(500)] public string FooterText { get; set; } = "";
    [MaxLength(2000)] public string InvoiceTerms { get; set; } = "";
    // Feature flag: payment receipts may also be printed as an 80mm thermal slip.
    public bool ThermalReceiptEnabled { get; set; }
}
