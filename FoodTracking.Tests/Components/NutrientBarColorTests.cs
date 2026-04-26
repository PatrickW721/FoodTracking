using FoodTracking.Components;
using Xunit;

namespace FoodTracking.Tests.Components;

public class NutrientBarColorTests
{
    [Theory]
    [InlineData(0,   "red")]
    [InlineData(64,  "red")]
    [InlineData(65,  "amber")]
    [InlineData(69,  "amber")]
    [InlineData(70,  "green")]
    [InlineData(100, "green")]
    [InlineData(110, "green")]
    [InlineData(111, "over")]
    [InlineData(150, "over")]
    public void Color_class_matches_threshold(int percent, string expected)
    {
        Assert.Equal(expected, NutrientBar.ColorClass(percent));
    }
}
