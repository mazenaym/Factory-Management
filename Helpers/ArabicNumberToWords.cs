using System.Text;

namespace PlasticFactoryManagement.Helpers;
// TASK-058: amount in words for official documents, e.g. "فقط ألفان وخمسمائة جنيه مصري وخمسون قرشاً لا غير".
// The counted nouns (جنيه، قرش) are masculine, so numbers 3-10 take the "ة" form (ثلاثة جنيهات). Rules implemented:
//  - dual: 2 جنيهان / قرشان, and the annexed forms before a noun (مائتا جنيه، ألفا جنيه، مليونا جنيه)
//  - 3-10 plural (جنيهات، قروش، آلاف، ملايين), 11-99 singular accusative (جنيهاً، قرشاً، ألفاً)
//  - 100, 101, 102... singular genitive (مائة جنيه، ألف جنيه)
public static class ArabicNumberToWords
{
    private static readonly string[] OnesMasculine = ["", "واحد", "اثنان", "ثلاثة", "أربعة", "خمسة", "ستة", "سبعة", "ثمانية", "تسعة", "عشرة"];
    private static readonly string[] OnesFeminine = ["", "واحدة", "اثنتان", "ثلاث", "أربع", "خمس", "ست", "سبع", "ثمان", "تسع", "عشر"];
    private static readonly string[] TeensMasculine = ["عشرة", "أحد عشر", "اثنا عشر", "ثلاثة عشر", "أربعة عشر", "خمسة عشر", "ستة عشر", "سبعة عشر", "ثمانية عشر", "تسعة عشر"];
    private static readonly string[] TeensFeminine = ["عشر", "إحدى عشرة", "اثنتا عشرة", "ثلاث عشرة", "أربع عشرة", "خمس عشرة", "ست عشرة", "سبع عشرة", "ثماني عشرة", "تسع عشرة"];
    private static readonly string[] Tens = ["", "", "عشرون", "ثلاثون", "أربعون", "خمسون", "ستون", "سبعون", "ثمانون", "تسعون"];
    private static readonly string[] Hundreds = ["", "مائة", "مائتان", "ثلاثمائة", "أربعمائة", "خمسمائة", "ستمائة", "سبعمائة", "ثمانمائة", "تسعمائة"];
    // scale: singular, dual, plural (3-10), accusative singular (11-99)
    private static readonly (string Singular, string Dual, string Plural, string Accusative)[] Scales =
    [
        ("", "", "", ""),
        ("ألف", "ألفان", "آلاف", "ألفاً"),
        ("مليون", "مليونان", "ملايين", "مليوناً"),
        ("مليار", "ملياران", "مليارات", "ملياراً"),
        ("تريليون", "تريليونان", "تريليونات", "تريليوناً")
    ];
    public const long Max = 999_999_999_999_999;

    /// <summary>Whole number in words (no noun). Used by tests and by the amount builder.</summary>
    public static string Number(long value, bool feminine = false)
    {
        if (value < 0 || value > Max) throw new ArgumentOutOfRangeException(nameof(value));
        if (value == 0) return "صفر";
        return Compose(value, feminine, nounFollows: false);
    }

    /// <summary>"فقط ... جنيه مصري ... قرشاً لا غير" for an EGP amount rounded to piasters.</summary>
    public static string Egp(decimal amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "المبلغ بالكلمات لا يقبل قيمة سالبة.");
        var piasters = (long)Math.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);
        var pounds = piasters / 100;
        var rest = piasters % 100;
        if (pounds > Max) throw new ArgumentOutOfRangeException(nameof(amount));
        var parts = new List<string>();
        if (pounds > 0 || rest == 0) parts.Add(Counted(pounds, "جنيه", "جنيهان", "جنيهات", "جنيهاً", " مصري", " مصريان", " مصرية", " مصرياً"));
        if (rest > 0) parts.Add(Counted(rest, "قرش", "قرشان", "قروش", "قرشاً", "", "", "", ""));
        return "فقط " + string.Join(" و", parts) + " لا غير";
    }

    // Counted masculine noun with its agreeing adjective: جنيه مصري واحد / جنيهان مصريان / ثلاثة جنيهات مصرية / ... جنيهاً مصرياً.
    private static string Counted(long n, string singular, string dual, string plural, string accusative, string adjSingular, string adjDual, string adjPlural, string adjAccusative)
    {
        if (n == 0) return "صفر " + singular + adjSingular;
        if (n == 1) return singular + adjSingular + " واحد";
        if (n == 2) return dual + adjDual;
        var m = n % 100;
        if (m is >= 3 and <= 10) return Compose(n, false, true) + " " + plural + adjPlural;
        if (m >= 11) return Compose(n, false, true) + " " + accusative + adjAccusative;
        return Compose(n, false, true) + " " + singular + adjSingular;
    }

    private static string Compose(long value, bool feminine, bool nounFollows)
    {
        var groups = new List<long>();
        for (var v = value; v > 0; v /= 1000) groups.Add(v % 1000);
        var words = new List<string>();
        for (var i = groups.Count - 1; i >= 0; i--)
        {
            var g = groups[i];
            if (g == 0) continue;
            if (i == 0) { words.Add(Below1000(g, feminine, annex: nounFollows)); continue; }
            var scale = Scales[i];
            var lowerFollows = groups.Take(i).Any(x => x != 0);
            var m = g % 100;
            if (g == 1) words.Add(scale.Singular);
            else if (g == 2) words.Add(lowerFollows || !nounFollows ? scale.Dual : scale.Dual[..^1]); // ألفان وخمسمائة / ألفا جنيه
            else if (m is >= 3 and <= 10) words.Add(Below1000(g, false, false) + " " + scale.Plural);
            else if (m >= 11) words.Add(Below1000(g, false, false) + " " + (lowerFollows || !nounFollows ? scale.Accusative : scale.Singular)); // أحد عشر ألفاً وخمسمائة / أحد عشر ألف جنيه
            else words.Add(Below1000(g, false, annex: true) + " " + scale.Singular);
        }
        return string.Join(" و", words);
    }

    // annex: hundreds-only values before a singular genitive noun use the annexed dual (مائتا)
    private static string Below1000(long n, bool feminine, bool annex)
    {
        var hundreds = (int)(n / 100);
        var rest = (int)(n % 100);
        var parts = new List<string>();
        if (hundreds > 0) parts.Add(hundreds == 2 && rest == 0 && annex ? "مائتا" : Hundreds[hundreds]);
        if (rest > 0)
        {
            var ones = feminine ? OnesFeminine : OnesMasculine;
            var teens = feminine ? TeensFeminine : TeensMasculine;
            if (rest <= 10) parts.Add(ones[rest]);
            else if (rest < 20) parts.Add(teens[rest - 10]);
            else
            {
                var unit = rest % 10;
                parts.Add(unit == 0 ? Tens[rest / 10] : ones[unit] + " و" + Tens[rest / 10]);
            }
        }
        return string.Join(" و", parts);
    }
}
