using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Commercial;

public class AgingDocumentRow
{
    public int DocumentId { get; set; }
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Total { get; set; }
    public decimal LinkedPaid { get; set; }
    public decimal SuggestedCredit { get; set; }
    public decimal Open { get; set; }
    public int DaysOverdue { get; set; }
}

public class AgingPartyRow
{
    public int PartyId { get; set; }
    public string Name { get; set; } = "";
    public decimal Balance { get; set; }
    public decimal Unlinked { get; set; }
    public decimal UnappliedCredit { get; set; }
    // 0 current, 1: 1-30, 2: 31-60, 3: 61-90, 4: 90+
    public decimal[] Buckets { get; set; } = new decimal[5];
    public decimal Overdue => Buckets[1] + Buckets[2] + Buckets[3] + Buckets[4];
    public List<AgingDocumentRow> Documents { get; set; } = [];
}

public class AgingPageViewModel
{
    public PartyKind Kind { get; set; }
    public DateOnly AsOf { get; set; }
    public int Page { get; set; } = 1;
    public int TotalParties { get; set; }
    public decimal[] Totals { get; set; } = new decimal[5];
    public decimal Unlinked { get; set; }
    public List<AgingPartyRow> Rows { get; set; } = [];
}

public class CommercialSettingsViewModel
{
    [Range(typeof(decimal), "0", "100", ErrorMessage = "النسبة بين 0 و100")]
    public decimal MaxLineDiscountPercent { get; set; }
    [Range(typeof(decimal), "0", "100", ErrorMessage = "النسبة بين 0 و100")]
    public decimal MaxDocumentDiscountPercent { get; set; }
}

public class EditPaymentTermViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "اسم الشرط مطلوب"), StringLength(80, ErrorMessage = "الحد الأقصى {1} حرفاً")]
    public string Name { get; set; } = "";
    [Range(0, 3650, ErrorMessage = "عدد الأيام بين 0 و3650")]
    public int DaysNet { get; set; }
    public bool IsActive { get; set; } = true;
}

public class EditPartyTermsViewModel
{
    public int PartyId { get; set; }
    public int? DefaultPaymentTermId { get; set; }
    public int? PriceListId { get; set; }
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "حد الائتمان بين 0 و999999999")]
    public decimal? CreditLimit { get; set; }
    [Range(0, 3650, ErrorMessage = "عدد الأيام بين 0 و3650")]
    public int? MaxOverdueDays { get; set; }
}

public class EditPriceListViewModel
{
    public int Id { get; set; }
    [StringLength(24)]
    public string OriginalRowVersion { get; set; } = "";
    [Required(ErrorMessage = "اسم القائمة مطلوب"), StringLength(120, ErrorMessage = "الحد الأقصى {1} حرفاً")]
    public string Name { get; set; } = "";
    public PriceListKind Kind { get; set; } = PriceListKind.Sales;
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public List<PriceListRowViewModel> Rows { get; set; } = [];
}

// Bulk grid row. Id 0 = new tier; Remove = deactivate (rows used by posted lines are kept, never deleted).
public class PriceListRowViewModel
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public decimal PricePerKg { get; set; }
    public decimal MinQuantityKg { get; set; }
    public bool Remove { get; set; }
}

public class PriceVarianceRow
{
    public int DocumentId { get; set; }
    public string Number { get; set; } = "";
    public DocumentKind Kind { get; set; }
    public DateOnly Date { get; set; }
    public string Party { get; set; } = "";
    public string Item { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal ListUnitPrice { get; set; }
    public PriceSource Source { get; set; }
    public decimal Variance => UnitPrice - ListUnitPrice;
    public decimal VarianceValue => Math.Round((UnitPrice - ListUnitPrice) * Quantity, 2, MidpointRounding.AwayFromZero);
}

public class DocumentCommercialViewModel
{
    public DocumentCommercialTerms? Terms { get; set; }
    public string TermName { get; set; } = "نقدي";
    public Dictionary<int, DocumentLineCommercial> Lines { get; set; } = [];
    public decimal Gross { get; set; }
    public decimal Discount { get; set; }
    public decimal Net { get; set; }
    public DateOnly DueDate { get; set; }
}
