using System.Text.Json;
using FoodTracking.Models;

namespace FoodTracking.Services;

public class JsonImportException : Exception
{
    public JsonImportException(string message) : base(message) { }
    public JsonImportException(string message, Exception inner) : base(message, inner) { }
}

public abstract record ParsedJson;
public record ParsedIntake(string? Profile, DateOnly? Date, List<FoodItem> Items) : ParsedJson;
public record ParsedTargets(string? Profile, Dictionary<string, NutrientValue> Targets) : ParsedJson;
public record ParsedTrackedNutrients(string? Profile, List<string> Nutrients) : ParsedJson;

public class JsonImportService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ParsedJson Parse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new JsonImportException("JSON is empty.");

        JsonDocument doc;
        try { doc = JsonDocument.Parse(raw); }
        catch (JsonException ex) { throw new JsonImportException("Invalid JSON: " + ex.Message, ex); }

        if (!doc.RootElement.TryGetProperty("type", out var typeElement))
            throw new JsonImportException("Missing required field: 'type'.");

        var type = typeElement.GetString();
        return type switch
        {
            "intake"  => ParseIntake(raw),
            "targets" => ParseTargets(raw),
            "tracked-nutrients" => ParseTrackedNutrients(raw),
            _ => throw new JsonImportException(
                    $"Unknown type '{type}'. Expected 'intake', 'targets', or 'tracked-nutrients'.")
        };
    }

    private ParsedTrackedNutrients ParseTrackedNutrients(string raw)
    {
        TrackedNutrientsJson? dto;
        try { dto = JsonSerializer.Deserialize<TrackedNutrientsJson>(raw, Options); }
        catch (JsonException ex) { throw new JsonImportException("Bad tracked-nutrients shape: " + ex.Message, ex); }
        if (dto?.Nutrients is null) throw new JsonImportException("Tracked-nutrients payload missing 'nutrients' array.");
        var normalized = dto.Nutrients
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();
        return new ParsedTrackedNutrients(dto.Profile, normalized);
    }

    private ParsedIntake ParseIntake(string raw)
    {
        IntakeJson? dto;
        try { dto = JsonSerializer.Deserialize<IntakeJson>(raw, Options); }
        catch (JsonException ex) { throw new JsonImportException("Bad intake shape: " + ex.Message, ex); }
        if (dto is null) throw new JsonImportException("Could not deserialize intake.");

        DateOnly? date = null;
        if (!string.IsNullOrEmpty(dto.Date))
        {
            if (!DateOnly.TryParse(dto.Date, out var parsed))
                throw new JsonImportException($"Invalid date: '{dto.Date}'. Use YYYY-MM-DD.");
            date = parsed;
        }

        var items = (dto.Items ?? new()).Select(ConvertItem).ToList();
        return new ParsedIntake(dto.Profile, date, items);
    }

    private ParsedTargets ParseTargets(string raw)
    {
        TargetsJson? dto;
        try { dto = JsonSerializer.Deserialize<TargetsJson>(raw, Options); }
        catch (JsonException ex) { throw new JsonImportException("Bad targets shape: " + ex.Message, ex); }
        if (dto?.Targets is null) throw new JsonImportException("Targets payload missing 'targets' object.");

        var targets = dto.Targets.ToDictionary(
            kv => kv.Key,
            kv => ConvertNutrient(kv.Key, kv.Value));
        return new ParsedTargets(dto.Profile, targets);
    }

    private FoodItem ConvertItem(IntakeItemJson dto)
    {
        var nutrients = (dto.Nutrients ?? new()).ToDictionary(
            kv => kv.Key,
            kv => ConvertNutrient(kv.Key, kv.Value));
        var meal = NormalizeMeal(dto.Meal);
        return new FoodItem(dto.Name, dto.Amount ?? "", nutrients, meal);
    }

    public static readonly string[] AllowedMeals = new[] { "breakfast", "lunch", "dinner", "snack" };

    private static string? NormalizeMeal(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var slug = raw.Trim().ToLowerInvariant();
        return AllowedMeals.Contains(slug) ? slug : null;
    }

    private NutrientValue ConvertNutrient(string key, NutrientValueJson? dto)
    {
        if (dto is null || string.IsNullOrEmpty(dto.Unit))
            throw new JsonImportException($"Nutrient '{key}' must have 'value' and 'unit'.");
        return new NutrientValue(dto.Value, dto.Unit);
    }
}
