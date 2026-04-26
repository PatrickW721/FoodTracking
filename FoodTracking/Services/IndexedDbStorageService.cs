using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using FoodTracking.Models;
using Microsoft.JSInterop;

namespace FoodTracking.Services;

public class IndexedDbStorageService(IJSRuntime js) : IStorageService
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new DateOnlyJsonConverter() }
    };

    // -- profiles --
    public async Task<List<Profile>> GetAllProfilesAsync()
    {
        var json = await js.InvokeAsync<string?>("foodDb.getAllJson", "profiles");
        return json is null ? new() : JsonSerializer.Deserialize<List<Profile>>(json, Json) ?? new();
    }

    public async Task<Profile?> GetProfileAsync(string id)
    {
        var json = await js.InvokeAsync<string?>("foodDb.getJson", "profiles", id);
        return json is null ? null : JsonSerializer.Deserialize<Profile>(json, Json);
    }

    public Task PutProfileAsync(Profile profile) =>
        js.InvokeVoidAsync("foodDb.putJson", "profiles", JsonSerializer.Serialize(profile, Json)).AsTask();

    public Task DeleteProfileAsync(string id) =>
        js.InvokeVoidAsync("foodDb.del", "profiles", id).AsTask();

    // -- entries --
    public async Task<FoodEntry?> GetEntryAsync(string profileId, DateOnly date)
    {
        var key = new object[] { profileId, date.ToString("yyyy-MM-dd") };
        var json = await js.InvokeAsync<string?>("foodDb.getJson", "entries", key);
        return json is null ? null : JsonSerializer.Deserialize<FoodEntry>(json, Json);
    }

    public async Task<List<FoodEntry>> GetEntriesInRangeAsync(string profileId, DateOnly from, DateOnly to)
    {
        var json = await js.InvokeAsync<string?>("foodDb.getAllJson", "entries");
        if (json is null) return new();
        var all = JsonSerializer.Deserialize<List<FoodEntry>>(json, Json) ?? new();
        return all.Where(e => e.ProfileId == profileId && e.Date >= from && e.Date <= to)
                  .OrderBy(e => e.Date)
                  .ToList();
    }

    public Task PutEntryAsync(FoodEntry entry) =>
        js.InvokeVoidAsync("foodDb.putJson", "entries", JsonSerializer.Serialize(entry, Json)).AsTask();

    public async Task AppendItemsAsync(string profileId, DateOnly date, IEnumerable<FoodItem> items)
    {
        var existing = await GetEntryAsync(profileId, date);
        var merged = existing is null
            ? new FoodEntry(profileId, date, items.ToList())
            : new FoodEntry(profileId, date, existing.Items.Concat(items).ToList());
        await PutEntryAsync(merged);
    }

    // -- settings --
    public async Task<string?> GetSettingAsync(string name)
    {
        var json = await js.InvokeAsync<string?>("foodDb.getJson", "settings", name);
        if (json is null) return null;
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("value").GetString();
    }

    public Task PutSettingAsync(string name, string value)
    {
        var payload = JsonSerializer.Serialize(new { name, value });
        return js.InvokeVoidAsync("foodDb.putJson", "settings", payload).AsTask();
    }

    // DateOnly support on the wire
    private class DateOnlyJsonConverter : JsonConverter<DateOnly>
    {
        public override DateOnly Read(ref Utf8JsonReader r, Type _, JsonSerializerOptions __) =>
            DateOnly.ParseExact(r.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        public override void Write(Utf8JsonWriter w, DateOnly v, JsonSerializerOptions _) =>
            w.WriteStringValue(v.ToString("yyyy-MM-dd"));
    }
}
