using FoodTracking.Models;

namespace FoodTracking.Services;

public static class TotalsCalculator
{
    public static Dictionary<string, NutrientValue> SumItems(IEnumerable<FoodItem> items)
    {
        var totals = new Dictionary<string, NutrientValue>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            foreach (var (key, value) in item.Nutrients)
            {
                totals[key] = totals.TryGetValue(key, out var existing)
                    ? existing.Add(value)
                    : value;
            }
        }
        return totals;
    }

    public static Dictionary<string, NutrientValue> SumDays(IEnumerable<FoodEntry> entries) =>
        SumItems(entries.SelectMany(e => e.Items));

    public static int Percent(NutrientValue actual, NutrientValue? target)
    {
        if (target is null || target.Value == 0) return 0;
        if (!string.Equals(actual.Unit, target.Unit, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Cannot compute percent across different units: '{actual.Unit}' vs '{target.Unit}'");
        return (int)Math.Round(actual.Value / target.Value * 100);
    }
}
