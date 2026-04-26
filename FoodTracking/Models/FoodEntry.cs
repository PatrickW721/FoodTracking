namespace FoodTracking.Models;

public record FoodEntry(
    string ProfileId,
    DateOnly Date,
    List<FoodItem> Items);
