using FoodTracking.Models;

namespace FoodTracking.Services;

public record NutrientInfo(string Display, string DefaultUnit, NutrientCategory Category);

public static class NutrientUnitRegistry
{
    private static readonly Dictionary<string, NutrientInfo> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        // Macros
        ["calories"]  = new("Calories",  "kcal", NutrientCategory.Macros),
        ["protein"]   = new("Protein",   "g",    NutrientCategory.Macros),
        ["carbs"]     = new("Carbs",     "g",    NutrientCategory.Macros),
        ["fat"]       = new("Fat",       "g",    NutrientCategory.Macros),
        ["fiber"]     = new("Fiber",     "g",    NutrientCategory.Macros),
        ["sugar"]     = new("Sugar",     "g",    NutrientCategory.Macros),
        ["saturated_fat"] = new("Saturated Fat", "g", NutrientCategory.Macros),

        // Vitamins
        ["vitamin_a"]   = new("Vitamin A",   "mcg", NutrientCategory.Vitamins),
        ["vitamin_c"]   = new("Vitamin C",   "mg",  NutrientCategory.Vitamins),
        ["vitamin_d"]   = new("Vitamin D",   "mcg", NutrientCategory.Vitamins),
        ["vitamin_e"]   = new("Vitamin E",   "mg",  NutrientCategory.Vitamins),
        ["vitamin_k"]   = new("Vitamin K",   "mcg", NutrientCategory.Vitamins),
        ["vitamin_b6"]  = new("Vitamin B6",  "mg",  NutrientCategory.Vitamins),
        ["vitamin_b12"] = new("Vitamin B12", "mcg", NutrientCategory.Vitamins),
        ["folate"]      = new("Folate",      "mcg", NutrientCategory.Vitamins),
        ["niacin"]      = new("Niacin",      "mg",  NutrientCategory.Vitamins),
        ["riboflavin"]  = new("Riboflavin",  "mg",  NutrientCategory.Vitamins),
        ["thiamin"]     = new("Thiamin",     "mg",  NutrientCategory.Vitamins),

        // Minerals
        ["iron"]       = new("Iron",       "mg",  NutrientCategory.Minerals),
        ["calcium"]    = new("Calcium",    "mg",  NutrientCategory.Minerals),
        ["magnesium"]  = new("Magnesium",  "mg",  NutrientCategory.Minerals),
        ["sodium"]     = new("Sodium",     "mg",  NutrientCategory.Minerals),
        ["potassium"]  = new("Potassium",  "mg",  NutrientCategory.Minerals),
        ["zinc"]       = new("Zinc",       "mg",  NutrientCategory.Minerals),
        ["phosphorus"] = new("Phosphorus", "mg",  NutrientCategory.Minerals),
        ["selenium"]   = new("Selenium",   "mcg", NutrientCategory.Minerals),

        // Other
        ["water"]    = new("Water",    "ml", NutrientCategory.Other),
        ["caffeine"] = new("Caffeine", "mg", NutrientCategory.Other),
    };

    public static NutrientInfo? Lookup(string key) =>
        Map.TryGetValue(key, out var info) ? info : null;

    public static string DisplayFor(string key) =>
        Lookup(key)?.Display ?? TitleCase(key);

    public static NutrientCategory CategoryFor(string key) =>
        Lookup(key)?.Category ?? NutrientCategory.Other;

    private static string TitleCase(string slug)
    {
        var parts = slug.Split('_', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts.Select(p =>
            p.Length == 0 ? p : char.ToUpperInvariant(p[0]) + p[1..]));
    }
}
