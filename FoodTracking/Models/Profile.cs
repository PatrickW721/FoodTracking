namespace FoodTracking.Models;

public record Profile(
    string Id,
    string Name,
    string Color,
    Dictionary<string, NutrientValue> Targets,
    List<string> PinnedNutrients,
    DateTime CreatedAt,
    List<string>? TrackedNutrients = null);
