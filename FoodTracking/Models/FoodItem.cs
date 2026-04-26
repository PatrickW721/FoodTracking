namespace FoodTracking.Models;

public record FoodItem(
    string Name,
    string Amount,
    Dictionary<string, NutrientValue> Nutrients,
    string? Meal = null);
