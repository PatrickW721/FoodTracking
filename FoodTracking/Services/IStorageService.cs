using FoodTracking.Models;

namespace FoodTracking.Services;

public interface IStorageService
{
    Task<List<Profile>> GetAllProfilesAsync();
    Task<Profile?>      GetProfileAsync(string id);
    Task                PutProfileAsync(Profile profile);
    Task                DeleteProfileAsync(string id);

    Task<FoodEntry?>     GetEntryAsync(string profileId, DateOnly date);
    Task<List<FoodEntry>> GetEntriesInRangeAsync(string profileId, DateOnly from, DateOnly to);
    Task                  PutEntryAsync(FoodEntry entry);
    Task                  AppendItemsAsync(string profileId, DateOnly date, IEnumerable<FoodItem> items);

    Task<string?> GetSettingAsync(string name);
    Task          PutSettingAsync(string name, string value);
}
