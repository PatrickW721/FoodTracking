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

        var match = allProfiles.FirstOrDefault(p =>
            string.Equals(p.Id, jsonProfile, StringComparison.OrdinalIgnoreCase));

        if (match is null)
            return new ResolveNeedsCreateOrAssign(jsonProfile.ToLowerInvariant());

        if (string.Equals(match.Id, activeProfileId, StringComparison.OrdinalIgnoreCase))
            return new ResolveSaveTo(match.Id, SwitchActive: false);

        return new ResolveNeedsConfirm(match);
    }
}
