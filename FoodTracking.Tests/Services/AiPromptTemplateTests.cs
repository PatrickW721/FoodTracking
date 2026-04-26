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

    [Fact]
    public void With_no_tracked_list_says_user_has_not_picked()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("not picked specific tracked nutrients", prompt);
    }

    [Fact]
    public void With_tracked_list_includes_nutrient_names_inline()
    {
        var prompt = AiPromptTemplate.Render("patrick", new[] { "calories", "protein", "iron" });
        Assert.Contains("My tracked nutrients are: calories, protein, iron.", prompt);
        Assert.DoesNotContain("not picked specific tracked nutrients", prompt);
    }

    [Fact]
    public void Substitutes_today_date_when_provided()
    {
        var prompt = AiPromptTemplate.Render("patrick", null, new DateOnly(2026, 4, 26));
        Assert.Contains("Today's date: 2026-04-26", prompt);
        Assert.Contains("\"date\": \"2026-04-26\"", prompt);
        Assert.DoesNotContain("{today_date}", prompt);
    }
}
