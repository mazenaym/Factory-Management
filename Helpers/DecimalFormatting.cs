using System.Globalization;

namespace PlasticFactoryManagement.Helpers;

/// <summary>Presentation only. Never use formatted strings as calculation inputs.</summary>
public static class DecimalFormatting
{
    public static string ToDisplayNumber(this decimal value) => value.ToString("#,0.##", CultureInfo.CurrentCulture);
    public static string ToInputNumber(this decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
