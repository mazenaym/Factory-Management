using System.Globalization;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace PlasticFactoryManagement.Helpers;

[HtmlTargetElement("input", Attributes = "asp-for")]
public sealed class DecimalInputTagHelper : TagHelper
{
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;
    public override int Order => 1000;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if ((Nullable.GetUnderlyingType(For.ModelExplorer.ModelType) ?? For.ModelExplorer.ModelType) != typeof(decimal)
            || output.Attributes["type"]?.Value?.ToString() != "number") return;
        // Retain MVC's attempted value (including validation failures) at full precision.
        var raw = output.Attributes["value"]?.Value?.ToString() ?? "";
        output.Attributes.SetAttribute("data-decimal-input", "");
        output.Attributes.SetAttribute("data-precise-value", raw);
        if (decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            output.Attributes.SetAttribute("data-display-value", value.ToInputNumber());
    }
}
