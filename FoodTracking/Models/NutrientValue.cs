namespace FoodTracking.Models;

public record NutrientValue(double Value, string Unit)
{
    public NutrientValue Add(NutrientValue other)
    {
        if (!string.Equals(Unit, other.Unit, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Cannot add nutrients with different units: '{Unit}' + '{other.Unit}'");
        return new NutrientValue(Value + other.Value, Unit);
    }
}
