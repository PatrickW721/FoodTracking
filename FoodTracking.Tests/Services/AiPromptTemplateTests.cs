using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class AiPromptTemplateTests
{
    [Fact]
    public void Substitutes_profile_slug()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("\"patrick\"", prompt);
        Assert.DoesNotContain("{profile}", prompt);
    }

    [Fact]
    public void Includes_intake_shape_example()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("\"type\": \"intake\"", prompt);
        Assert.Contains("\"items\":", prompt);
    }

    [Fact]
    public void Includes_targets_shape_example()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("\"type\": \"targets\"", prompt);
    }

    [Fact]
    public void Mentions_analysis_mode()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("analysis", prompt, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Throws_when_slug_empty()
    {
        Assert.Throws<ArgumentException>(() => AiPromptTemplate.Render(""));
    }
}
