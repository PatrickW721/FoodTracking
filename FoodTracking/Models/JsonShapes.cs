using System.Text.Json.Serialization;

namespace FoodTracking.Models;

// All shapes use a "type" discriminator. JsonImportService routes by it.

public record IntakeJson(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("profile")] string? Profile,
    [property: JsonPropertyName("date")] string? Date,
    [property: JsonPropertyName("items")] List<IntakeItemJson> Items);

public record IntakeItemJson(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("amount")] string? Amount,
    [property: JsonPropertyName("nutrients")] Dictionary<string, NutrientValueJson> Nutrients,
    [property: JsonPropertyName("meal")] string? Meal = null);

public record NutrientValueJson(
    [property: JsonPropertyName("value")] double Value,
    [property: JsonPropertyName("unit")] string Unit);

public record TargetsJson(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("profile")] string? Profile,
    [property: JsonPropertyName("targets")] Dictionary<string, NutrientValueJson> Targets);

public record TrackedNutrientsJson(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("profile")] string? Profile,
    [property: JsonPropertyName("nutrients")] List<string> Nutrients);
