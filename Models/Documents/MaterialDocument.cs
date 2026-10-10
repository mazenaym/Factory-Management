using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Documents;
/// <summary>Posted material document stored in one normalized table.
/// Purchase, sale, sorting, production and opening inventory have explicit workflows and posting services.
/// Kind is assigned by those services, never selected by a generic HTTP endpoint.
/// </summary>
public class MaterialDocument : AuditedEntity
{
    [MaxLength(50)]
    public string Number { get; set; } = "";
    public Guid RequestKey { get; set; }
    public DocumentKind Kind { get; set; }
    public DocumentStatus Status { get; set; }
    public DateOnly Date { get; set; }
    public int? PartyId { get; set; }
    public Party? Party { get; set; }
    public int? ProductionStageId { get; set; }
    public ProductionStage? ProductionStage { get; set; }
    public decimal Total { get; set; }
    public decimal InputKg { get; set; }
    public decimal OutputKg { get; set; }
    public decimal WasteKg { get; set; }
    public decimal CostPerKg { get; set; }
    public decimal DirectCost { get; set; }
    public string Notes { get; set; } = "";
    public string WasteReason { get; set; } = "";
    public string CancellationReason { get; set; } = "";
    public List<MaterialDocumentLine> Lines { get; set; } = [];
    public List<TransformationInput> Inputs { get; set; } = [];
}
