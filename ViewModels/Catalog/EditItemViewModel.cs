using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Catalog;
public class EditItemViewModel
{
    public int Id { get; set; }
    [StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string OriginalRowVersion { get; set; } = "";

    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
    public string Code { get; set; } = "";
    public string Category { get; set; } = "";
    public MaterialStage Stage { get; set; }
    // TASK-053 reorder thresholds (KG).
    [Range(typeof(decimal), "0", "999999999")]
    public decimal? MinStockKg { get; set; }
    [Range(typeof(decimal), "0", "999999999")]
    public decimal? ReorderKg { get; set; }
}

