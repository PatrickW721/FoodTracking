using FoodTracking.Models;

namespace FoodTracking.Services;

public abstract record ResolveResult;
public record ResolveSaveTo(string ProfileId, bool SwitchActive) : ResolveResult;
public record ResolveNeedsConfirm(Profile OtherProfile) : ResolveResult;
public record ResolveNeedsCreateOrAssign(string Slug) : ResolveResult;

public class ProfileResolver
{
    public ResolveResult Resolve(
        string? jsonProfile,
        string activeProfileId,
        IEnumerable<Profile> allProfiles)
    {
        if (string.IsNullOrWhiteSpace(jsonProfile))
            return new ResolveSaveTo(activeProfileId, SwitchActive: false);

        var profiles = allProfiles.ToList();
        var jsonSlug = Slug.From(jsonProfile);

        // Match by stable Id (case-insensitive) OR by current Name slugified.
        // The Name match handles renamed profiles: a profile created as "lisa"
        // and renamed to "Panisara" should still match jsonProfile = "panisara".
        var match = profiles.FirstOrDefault(p =>
            string.Equals(p.Id, jsonProfile, StringComparison.OrdinalIgnoreCase)
            || string.Equals(p.Id, jsonSlug, StringComparison.OrdinalIgnoreCase)
            || string.Equals(Slug.From(p.Name), jsonSlug, StringComparison.OrdinalIgnoreCase));

        if (match is null)
            return new ResolveNeedsCreateOrAssign(jsonSlug);

        if (string.Equals(match.Id, activeProfileId, StringComparison.OrdinalIgnoreCase))
            return new ResolveSaveTo(match.Id, SwitchActive: false);

        return new ResolveNeedsConfirm(match);
    }
}
