namespace FoodTracking.Services;

public class ToastService
{
    public string? Message { get; private set; }
    public event Action? Changed;

    private int _generation;

    public async Task Show(string message, int durationMs = 2400)
    {
        Message = message;
        var gen = ++_generation;
        Changed?.Invoke();
        await Task.Delay(durationMs);
        // Only clear if no newer toast has been shown
        if (gen == _generation)
        {
            Message = null;
            Changed?.Invoke();
        }
    }
}
