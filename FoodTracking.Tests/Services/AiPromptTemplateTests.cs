using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class AiPromptTemplateTests
{
    private static readonly DateOnly Today = new(2026, 4, 26);

    [Fact]
    public void Substitutes_profile_slug()
    {
        var prompt = AiPromptTemplate.Render("patrick", null, Today);
        Assert.Contains("\"patrick\"", prompt);
        Assert.DoesNotContain("{profile}", prompt);
    }

    [Fact]
    public void Includes_intake_shape_example()
    {
        var prompt = AiPromptTemplate.Render("patrick", null, Today);
        Assert.Contains("\"type\": \"intake\"", prompt);
        Assert.Contains("\"items\":", prompt);
    }

    [Fact]
    public void Mentions_analysis_mode()
    {
        var prompt = AiPromptTemplate.Render("patrick", null, Today);
        Assert.Contains("analysis", prompt, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Throws_when_slug_empty()
    {
        Assert.Throws<ArgumentException>(() => AiPromptTemplate.Render(""));
    }

    [Fact]
    public void Substitutes_today_date_when_provided()
    {
        var prompt = AiPromptTemplate.Render("patrick", null, Today);
        Assert.Contains("Today's date: 2026-04-26", prompt);
        Assert.Contains("\"date\": \"2026-04-26\"", prompt);
        Assert.DoesNotContain("{today_date}", prompt);
    }

    // ── Onboarding (no targets yet) ──

    [Fact]
    public void Onboarding_intro_includes_targets_interview_and_intake_body()
    {
        var prompt = AiPromptTemplate.Render("patrick", null, Today);
        Assert.Contains("doesn't have daily targets yet", prompt);
        Assert.Contains("STEP 1 — Ask me", prompt);
        Assert.Contains("STEP 3 — Output a \"targets\" JSON", prompt);
        Assert.Contains("\"type\": \"targets\"", prompt);
        // …and still flows into food logging instructions
        Assert.Contains("PART B — Food logging", prompt);
        Assert.Contains("\"type\": \"intake\"", prompt);
    }

    // ── Established (has targets) ──

    [Fact]
    public void Established_intro_explains_paste_flow_not_interview()
    {
        var prompt = AiPromptTemplate.Render(
            "patrick",
            new[] { "calories", "protein", "iron" },
            Today);
        Assert.Contains("How this works in practice", prompt);
        Assert.Contains("+ Paste", prompt);
        // No interview ceremony when targets are already set
        Assert.DoesNotContain("STEP 1 — Ask me", prompt);
        Assert.DoesNotContain("PART A —", prompt);
    }

    [Fact]
    public void Established_includes_tracked_list_inline()
    {
        var prompt = AiPromptTemplate.Render(
            "patrick",
            new[] { "calories", "protein", "iron" },
            Today);
        Assert.Contains("My tracked nutrients are: calories, protein, iron.", prompt);
        Assert.DoesNotContain("not picked specific tracked nutrients", prompt);
    }

    // ── Profile-specific targets prompt ──

    [Fact]
    public void RenderForTargets_substitutes_slug_and_walks_three_steps()
    {
        var prompt = AiPromptTemplate.RenderForTargets("patrick");
        Assert.Contains("\"patrick\"", prompt);
        Assert.DoesNotContain("{profile}", prompt);
        Assert.Contains("STEP 1 — Interview me", prompt);
        Assert.Contains("STEP 2 — Ask which depth", prompt);
        Assert.Contains("STEP 3 — Output the targets JSON", prompt);
        Assert.Contains("\"type\": \"targets\"", prompt);
    }

    [Fact]
    public void RenderForTargets_throws_when_slug_empty()
    {
        Assert.Throws<ArgumentException>(() => AiPromptTemplate.RenderForTargets(""));
    }

    [Fact]
    public void RenderForTargets_does_not_include_intake_or_analysis_sections()
    {
        var prompt = AiPromptTemplate.RenderForTargets("patrick");
        Assert.DoesNotContain("\"type\": \"intake\"", prompt);
        Assert.DoesNotContain("PART B — Food logging", prompt);
    }
}
