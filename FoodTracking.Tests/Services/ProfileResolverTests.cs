using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class ProfileResolverTests
{
    private static Profile P(string id, string name) =>
        new(id, name, "#fff", new(), new(), DateTime.UtcNow);

    private readonly Profile _patrick = P("patrick", "Patrick");
    private readonly Profile _lisa    = P("lisa",    "Lisa");
    private readonly ProfileResolver _r = new();

    [Fact]
    public void No_profile_in_json_saves_to_active()
    {
        var result = _r.Resolve(jsonProfile: null, _patrick.Id, new[]{_patrick, _lisa});
        var save = Assert.IsType<ResolveSaveTo>(result);
        Assert.Equal("patrick", save.ProfileId);
        Assert.False(save.SwitchActive);
    }

    [Fact]
    public void Matching_active_saves_to_active()
    {
        var result = _r.Resolve("patrick", _patrick.Id, new[]{_patrick, _lisa});
        var save = Assert.IsType<ResolveSaveTo>(result);
        Assert.Equal("patrick", save.ProfileId);
        Assert.False(save.SwitchActive);
    }

    [Fact]
    public void Matching_other_existing_needs_confirm()
    {
        var result = _r.Resolve("lisa", _patrick.Id, new[]{_patrick, _lisa});
        var confirm = Assert.IsType<ResolveNeedsConfirm>(result);
        Assert.Equal("lisa", confirm.OtherProfile.Id);
        Assert.Equal("Lisa", confirm.OtherProfile.Name);
    }

    [Fact]
    public void Unknown_profile_needs_create_or_assign()
    {
        var result = _r.Resolve("grandma", _patrick.Id, new[]{_patrick, _lisa});
        var unknown = Assert.IsType<ResolveNeedsCreateOrAssign>(result);
        Assert.Equal("grandma", unknown.Slug);
    }

    [Fact]
    public void Empty_profile_string_treated_as_missing()
    {
        var result = _r.Resolve("", _patrick.Id, new[]{_patrick, _lisa});
        Assert.IsType<ResolveSaveTo>(result);
    }

    [Fact]
    public void Slug_lookup_is_case_insensitive()
    {
        var result = _r.Resolve("PATRICK", _patrick.Id, new[]{_patrick});
        var save = Assert.IsType<ResolveSaveTo>(result);
        Assert.Equal("patrick", save.ProfileId);
    }

    [Fact]
    public void Renamed_profile_matches_by_slug_of_name()
    {
        // Original Lisa profile renamed to "Panisara" — Id stays "lisa", Name is now "Panisara".
        var renamed = new Profile("lisa", "Panisara", "#fff", new(), new(), DateTime.UtcNow);
        var result = _r.Resolve("panisara", _patrick.Id, new[]{ _patrick, renamed });
        var confirm = Assert.IsType<ResolveNeedsConfirm>(result);
        Assert.Equal("lisa", confirm.OtherProfile.Id);
        Assert.Equal("Panisara", confirm.OtherProfile.Name);
    }

    [Fact]
    public void Renamed_profile_with_active_id_saves_directly()
    {
        var renamed = new Profile("lisa", "Panisara", "#fff", new(), new(), DateTime.UtcNow);
        var result = _r.Resolve("panisara", "lisa", new[]{ renamed });
        var save = Assert.IsType<ResolveSaveTo>(result);
        Assert.Equal("lisa", save.ProfileId);
    }

    [Fact]
    public void Multi_word_name_matches_underscored_slug()
    {
        var renamed = new Profile("lisa", "Mother In Law", "#fff", new(), new(), DateTime.UtcNow);
        var result = _r.Resolve("mother_in_law", _patrick.Id, new[]{ _patrick, renamed });
        Assert.IsType<ResolveNeedsConfirm>(result);
    }
}
