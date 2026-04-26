using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class JsonImportServiceTests
{
    private readonly JsonImportService _svc = new();

    [Fact]
    public void Parses_valid_intake()
    {
        var json = """
        {
          "type": "intake",
          "profile": "patrick",
          "date": "2026-04-26",
          "items": [
            {
              "name": "Chicken",
              "amount": "200g",
              "nutrients": {
                "calories": { "value": 330, "unit": "kcal" },
                "protein":  { "value": 62, "unit": "g" }
              }
            }
          ]
        }
        """;
        var result = _svc.Parse(json);
        var intake = Assert.IsType<ParsedIntake>(result);
        Assert.Equal("patrick", intake.Profile);
        Assert.Equal(new DateOnly(2026,4,26), intake.Date);
        Assert.Single(intake.Items);
        Assert.Equal("Chicken", intake.Items[0].Name);
        Assert.Equal(new NutrientValue(330, "kcal"), intake.Items[0].Nutrients["calories"]);
    }

    [Fact]
    public void Intake_without_date_yields_null_date()
    {
        var json = """{"type":"intake","items":[]}""";
        var intake = (ParsedIntake)_svc.Parse(json);
        Assert.Null(intake.Date);
    }

    [Fact]
    public void Parses_valid_targets()
    {
        var json = """
        {
          "type": "targets",
          "profile": "patrick",
          "targets": { "calories": { "value": 2200, "unit": "kcal" } }
        }
        """;
        var result = _svc.Parse(json);
        var t = Assert.IsType<ParsedTargets>(result);
        Assert.Equal("patrick", t.Profile);
        Assert.Equal(new NutrientValue(2200, "kcal"), t.Targets["calories"]);
    }

    [Fact]
    public void Missing_type_throws()
    {
        var ex = Assert.Throws<JsonImportException>(() => _svc.Parse("""{"foo":"bar"}"""));
        Assert.Contains("type", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Unknown_type_throws()
    {
        var ex = Assert.Throws<JsonImportException>(
            () => _svc.Parse("""{"type":"banana"}"""));
        Assert.Contains("banana", ex.Message);
    }

    [Fact]
    public void Invalid_json_throws_with_clear_message()
    {
        var ex = Assert.Throws<JsonImportException>(() => _svc.Parse("not json"));
        Assert.NotNull(ex.Message);
    }

    [Fact]
    public void Bad_date_throws()
    {
        var json = """{"type":"intake","date":"not-a-date","items":[]}""";
        Assert.Throws<JsonImportException>(() => _svc.Parse(json));
    }

    [Fact]
    public void Nutrient_missing_unit_throws()
    {
        var json = """
        {"type":"intake","items":[{"name":"x","amount":"1","nutrients":{"protein":{"value":1}}}]}
        """;
        Assert.Throws<JsonImportException>(() => _svc.Parse(json));
    }
}
