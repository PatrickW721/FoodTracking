using System.Text.Json;
using FoodTracking.Models;

namespace FoodTracking.Services;

public class JsonExportService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string ExportDay(Profile profile, DateOnly date, FoodEntry? entry)
    {
        var items = entry?.Items ?? new List<FoodItem>();
        var totals = TotalsCalculator.SumItems(items);

        var payload = new
        {
            type    = "day-summary",
            profile = profile.Name,
            date    = date.ToString("yyyy-MM-dd"),
            targets = ToWire(profile.Targets),
            totals  = ToWire(totals),
            items   = items.Select(i => new
            {
                name      = i.Name,
                amount    = i.Amount,
                meal      = i.Meal,
                nutrients = ToWire(i.Nutrients)
            })
        };
        return JsonSerializer.Serialize(payload, Options);
    }

    public string ExportWeek(Profile profile, DateOnly from, DateOnly to, IEnumerable<FoodEntry> entries)
    {
        var entryList = entries.ToList();
        var weeklyTargets = profile.Targets.ToDictionary(
            kv => kv.Key,
            kv => new NutrientValue(kv.Value.Value * 7, kv.Value.Unit));
        var totals = TotalsCalculator.SumDays(entryList);

        var payload = new
        {
            type            = "week-summary",
            profile         = profile.Name,
            from            = from.ToString("yyyy-MM-dd"),
            to              = to.ToString("yyyy-MM-dd"),
            weekly_targets  = ToWire(weeklyTargets),
            totals          = ToWire(totals),
            days            = entryList.Select(e => new
            {
                date   = e.Date.ToString("yyyy-MM-dd"),
                totals = ToWire(TotalsCalculator.SumItems(e.Items))
            })
        };
        return JsonSerializer.Serialize(payload, Options);
    }

    private static Dictionary<string, object> ToWire(Dictionary<string, NutrientValue> map) =>
        map.ToDictionary(
            kv => kv.Key,
            kv => (object)new { value = kv.Value.Value, unit = kv.Value.Unit });
}
