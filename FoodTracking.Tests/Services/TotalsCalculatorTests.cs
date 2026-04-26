using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class TotalsCalculatorTests
{
    private static FoodItem Item(params (string key, double val, string unit)[] nutrients) =>
        new("x", "1g", nutrients.ToDictionary(n => n.key, n => new NutrientValue(n.val, n.unit)));

    [Fact]
    public void Empty_items_returns_empty_totals()
    {
        var totals = TotalsCalculator.SumItems(new List<FoodItem>());
        Assert.Empty(totals);
    }

    [Fact]
    public void Single_item_totals_match_item()
    {
        var item = Item(("protein", 20, "g"), ("calories", 100, "kcal"));
        var totals = TotalsCalculator.SumItems(new[] { item });
        Assert.Equal(new NutrientValue(20, "g"), totals["protein"]);
        Assert.Equal(new NutrientValue(100, "kcal"), totals["calories"]);
    }

    [Fact]
    public void Multiple_items_sum_per_nutrient()
    {
        var a = Item(("protein", 20, "g"), ("calories", 100, "kcal"));
        var b = Item(("protein", 15, "g"), ("calories", 200, "kcal"), ("fiber", 5, "g"));
        var totals = TotalsCalculator.SumItems(new[] { a, b });
        Assert.Equal(new NutrientValue(35, "g"),   totals["protein"]);
        Assert.Equal(new NutrientValue(300, "kcal"), totals["calories"]);
        Assert.Equal(new NutrientValue(5, "g"),    totals["fiber"]);
    }

    [Fact]
    public void Mismatched_units_throw()
    {
        var a = Item(("protein", 1, "g"));
        var b = Item(("protein", 1, "mg"));
        Assert.Throws<InvalidOperationException>(() => TotalsCalculator.SumItems(new[] { a, b }));
    }

    [Fact]
    public void SumDays_aggregates_across_entries()
    {
        var d1 = new FoodEntry("p", new DateOnly(2026,4,20), new List<FoodItem>{ Item(("calories",100,"kcal")) });
        var d2 = new FoodEntry("p", new DateOnly(2026,4,21), new List<FoodItem>{ Item(("calories",250,"kcal")) });
        var totals = TotalsCalculator.SumDays(new[] { d1, d2 });
        Assert.Equal(new NutrientValue(350, "kcal"), totals["calories"]);
    }

    [Fact]
    public void Percent_returns_zero_when_no_target()
    {
        Assert.Equal(0, TotalsCalculator.Percent(new NutrientValue(50, "g"), null));
    }

    [Fact]
    public void Percent_handles_basic_ratio()
    {
        var pct = TotalsCalculator.Percent(new NutrientValue(150, "g"), new NutrientValue(200, "g"));
        Assert.Equal(75, pct);
    }

    [Fact]
    public void Percent_throws_when_units_differ()
    {
        Assert.Throws<InvalidOperationException>(() =>
            TotalsCalculator.Percent(new NutrientValue(1, "g"), new NutrientValue(1, "mg")));
    }
}
