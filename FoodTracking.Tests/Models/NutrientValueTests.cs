using FoodTracking.Models;
using Xunit;

namespace FoodTracking.Tests.Models;

public class NutrientValueTests
{
    [Fact]
    public void Two_values_with_same_value_and_unit_are_equal()
    {
        var a = new NutrientValue(330, "kcal");
        var b = new NutrientValue(330, "kcal");
        Assert.Equal(a, b);
    }

    [Fact]
    public void Different_unit_makes_them_not_equal()
    {
        Assert.NotEqual(new NutrientValue(1, "g"), new NutrientValue(1, "mg"));
    }

    [Fact]
    public void Add_throws_when_units_differ()
    {
        var a = new NutrientValue(1, "g");
        var b = new NutrientValue(1, "mg");
        Assert.Throws<InvalidOperationException>(() => a.Add(b));
    }

    [Fact]
    public void Add_sums_value_and_keeps_unit()
    {
        var a = new NutrientValue(2.5, "g");
        var b = new NutrientValue(1.5, "g");
        Assert.Equal(new NutrientValue(4.0, "g"), a.Add(b));
    }
}
