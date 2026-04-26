using FoodTracking.Models;

namespace FoodTracking.Services;

public class ProfileStateService(IStorageService storage)
{
    private const string ActiveProfileSetting = "activeProfileId";

    public List<Profile> Profiles { get; private set; } = new();
    public Profile?      Active   { get; private set; }
    public DateOnly      Date     { get; private set; } = DateOnly.FromDateTime(DateTime.Today);

    public event Action? Changed;

    public async Task InitializeAsync()
    {
        Profiles = await storage.GetAllProfilesAsync();
        if (Profiles.Count == 0)
        {
            var defaults = new[]
            {
                new Profile("patrick", "Patrick", "#4ade80", new(), new(), DateTime.UtcNow),
                new Profile("lisa",    "Lisa",    "#f472b6", new(), new(), DateTime.UtcNow),
                new Profile("baby",    "Baby",    "#60a5fa", new(), new(), DateTime.UtcNow),
            };
            foreach (var p in defaults) await storage.PutProfileAsync(p);
            Profiles = defaults.ToList();
        }
        var activeId = await storage.GetSettingAsync(ActiveProfileSetting);
        Active = Profiles.FirstOrDefault(p => p.Id == activeId) ?? Profiles.First();
        await storage.PutSettingAsync(ActiveProfileSetting, Active.Id);
        Changed?.Invoke();
    }

    public async Task SetActiveAsync(string profileId)
    {
        Active = Profiles.FirstOrDefault(p => p.Id == profileId);
        if (Active is not null)
            await storage.PutSettingAsync(ActiveProfileSetting, profileId);
        Changed?.Invoke();
    }

    public void SetDate(DateOnly date)
    {
        Date = date;
        Changed?.Invoke();
    }

    public async Task ReloadProfilesAsync()
    {
        Profiles = await storage.GetAllProfilesAsync();
        if (Active is not null)
            Active = Profiles.FirstOrDefault(p => p.Id == Active.Id);
        Changed?.Invoke();
    }
}
