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
}
