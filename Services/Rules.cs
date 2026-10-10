using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public static class Rules
{
    public static void Require(bool condition, string message)
    {
        if (!condition)
            throw new BusinessException(message);
    }

    public static decimal Money(decimal n) => decimal.Round(n, 2, MidpointRounding.AwayFromZero);
    public static void Weight(decimal n) => Require(n > 0 && n <= 999999999 && decimal.Round(n, 3) == n, "الوزن يجب أن يكون موجباً وبحد أقصى ثلاث منازل عشرية");
    public static void Amount(decimal n) => Require(n >= 0 && n <= 999999999 && Money(n) == n, "المبلغ غير صحيح (منزلتان عشريتان)");
    public static decimal[] Allocate(decimal total, IReadOnlyList<decimal> weights, int digits = 6)
    {
        Require(weights.Count > 0 && weights.Sum() > 0, "لا توجد كمية للتوزيع");
        var result = new decimal[weights.Count];
        var left = total;
        for (var i = 0; i < weights.Count; i++)
        {
            result[i] = i == weights.Count - 1 ? left : decimal.Round(total * weights[i] / weights.Sum(), digits, MidpointRounding.ToZero);
            left -= result[i];
        }

        return result;
    }
}
