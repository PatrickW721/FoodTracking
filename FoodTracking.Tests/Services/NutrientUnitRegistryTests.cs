using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class NutrientUnitRegistryTests
{
    [Fact]
    public void Known_macro_has_correct_metadata()
    {
        var info = NutrientUnitRegistry.Lookup("protein");
        Assert.NotNull(info);
        Assert.Equal("Protein", info!.Display);
        Assert.Equal("g", info.DefaultUnit);
        Assert.Equal(NutrientCategory.Macros, info.Category);
    }

    [Fact]
    public void Known_vitamin_has_correct_category()
    {
        var info = NutrientUnitRegistry.Lookup("vitamin_d");
        Assert.NotNull(info);
        Assert.Equal(NutrientCategory.Vitamins, info!.Category);
        Assert.Equal("mcg", info.DefaultUnit);
    }

    [Fact]
    public void Known_mineral_has_correct_category()
    {
        var info = NutrientUnitRegistry.Lookup("iron");
        Assert.NotNull(info);
        Assert.Equal(NutrientCategory.Minerals, info!.Category);
    }

    [Fact]
    public void Unknown_key_returns_null()
    {
        Assert.Null(NutrientUnitRegistry.Lookup("unobtainium"));
    }

    [Fact]
    public void DisplayFor_unknown_returns_titlecased_slug()
    {
        Assert.Equal("Vitamin K2", NutrientUnitRegistry.DisplayFor("vitamin_k2"));
    }

    [Fact]
    public void CategoryFor_unknown_returns_Other()
    {
        Assert.Equal(NutrientCategory.Other, NutrientUnitRegistry.CategoryFor("unobtainium"));
    }
}
