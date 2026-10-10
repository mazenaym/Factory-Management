namespace PlasticFactoryManagement.ViewModels.Reports;

public class ProfitabilityFilter
{
    public string Section { get; set; } = "Material";
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? ItemId { get; set; }
    public MaterialStage? Stage { get; set; }
    public int? SupplierId { get; set; }
    public int? CustomerId { get; set; }
    public int? BatchId { get; set; }
    public int Page { get; set; } = 1;
}

public record ReportMetric(string Label, decimal? Value, string Format = "N6");
public class ProfitabilityReportViewModel
{
    public ProfitabilityFilter Filter { get; set; } = new();
    public string Title { get; set; } = "";
    public List<string> Notices { get; set; } = [];
    public string[] Columns { get; set; } = [];
    public List<string[]> Rows { get; set; } = [];
    public List<ReportMetric> Totals { get; set; } = [];
    public int RowCount { get; set; }
    public List<Item> Items { get; set; } = [];
    public List<Party> Suppliers { get; set; } = [];
    public List<Party> Customers { get; set; } = [];
    public List<InventoryBatch> SourceBatches { get; set; } = [];
}
