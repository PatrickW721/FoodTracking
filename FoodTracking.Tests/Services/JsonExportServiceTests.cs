using System.Text.Json;
using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class JsonExportServiceTests
{
    private readonly JsonExportService _svc = new();

    private static FoodItem Chicken() => new("Chicken", "200g",
        new Dictionary<string, NutrientValue>
        {
            ["calories"] = new(330, "kcal"),
            ["protein"]  = new(62, "g"),
        });

    [Fact]
    public void Day_summary_has_correct_shape()
    {
        var profile = new Profile("patrick", "Patrick", "#4ade80",
            new Dictionary<string, NutrientValue> { ["calories"] = new(2200, "kcal") },
            new(), DateTime.UtcNow);
        var entry = new FoodEntry("patrick", new DateOnly(2026,4,26), new List<FoodItem>{ Chicken() });

        var json = _svc.ExportDay(profile, new DateOnly(2026,4,26), entry);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("day-summary",  root.GetProperty("type").GetString());
        Assert.Equal("Patrick",       root.GetProperty("profile").GetString());
        Assert.Equal("2026-04-26",    root.GetProperty("date").GetString());
        Assert.Equal(2200, root.GetProperty("targets").GetProperty("calories").GetProperty("value").GetDouble());
        Assert.Equal(330,  root.GetProperty("totals").GetProperty("calories").GetProperty("value").GetDouble());
        Assert.Equal(1,    root.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public void Day_summary_with_no_entry_yields_empty_totals_and_items()
    {
        var profile = new Profile("p", "P", "#fff", new(), new(), DateTime.UtcNow);
        var json = _svc.ExportDay(profile, new DateOnly(2026,4,26), null);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(0, doc.RootElement.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public void Week_summary_has_correct_shape_and_no_items()
    {
        var profile = new Profile("p", "P", "#fff",
            new Dictionary<string, NutrientValue> { ["calories"] = new(2200, "kcal") },
            new(), DateTime.UtcNow);
        var entries = new[]
        {
            new FoodEntry("p", new DateOnly(2026,4,20), new List<FoodItem>{ Chicken() }),
            new FoodEntry("p", new DateOnly(2026,4,22), new List<FoodItem>{ Chicken() }),
        };

        var json = _svc.ExportWeek(profile, new DateOnly(2026,4,20), new DateOnly(2026,4,26), entries);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("week-summary",  root.GetProperty("type").GetString());
        Assert.Equal("2026-04-20",    root.GetProperty("from").GetString());
        Assert.Equal("2026-04-26",    root.GetProperty("to").GetString());
        Assert.Equal(2200 * 7, root.GetProperty("weekly_targets").GetProperty("calories").GetProperty("value").GetDouble());
        Assert.Equal(660, root.GetProperty("totals").GetProperty("calories").GetProperty("value").GetDouble());
        Assert.False(root.TryGetProperty("items", out _));
        Assert.Equal(2, root.GetProperty("days").GetArrayLength());
    }
}
