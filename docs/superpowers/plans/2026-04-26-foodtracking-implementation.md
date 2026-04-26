# FoodTracking Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Blazor WebAssembly PWA for personal nutrient tracking that imports/exports JSON to/from Claude, supports 3 local profiles, and works offline on a phone via Add-to-Home-Screen.

**Architecture:** Single-project Blazor WASM PWA on .NET 9 with no backend. State lives in IndexedDB via thin JS interop. Pure-logic services (parsing, totals, registry) are heavily unit-tested with xUnit; UI is a small set of Razor components composed into 3 pages (Today, Analytics, Profile) plus one modal (Paste JSON), all under a single bottom-tab layout.

**Tech Stack:** .NET 9, Blazor WebAssembly, PWA template, xUnit + bUnit + Moq for tests, custom IndexedDB JS interop, no NuGet UI libraries.

**Spec:** [docs/superpowers/specs/2026-04-26-foodtracking-design.md](../specs/2026-04-26-foodtracking-design.md)

---

## File Structure

```
FoodTracking/
├── .gitignore
├── README.md
├── FoodTracking.sln
├── FoodTracking/                          (the PWA project)
│   ├── FoodTracking.csproj
│   ├── Program.cs
│   ├── App.razor
│   ├── _Imports.razor
│   ├── wwwroot/
│   │   ├── index.html
│   │   ├── manifest.webmanifest
│   │   ├── service-worker.js, service-worker.published.js
│   │   ├── icons/  (icon-192.png, icon-512.png, favicon.png)
│   │   ├── css/app.css
│   │   └── js/foodDb.js, js/clipboard.js
│   ├── Layout/
│   │   ├── MainLayout.razor + .css
│   │   └── BottomNav.razor + .css
│   ├── Pages/
│   │   ├── Today.razor + .css
│   │   ├── Analytics.razor + .css
│   │   └── Profile.razor + .css
│   ├── Components/
│   │   ├── PillsCalendar.razor + .css
│   │   ├── ProfileSwitcher.razor + .css
│   │   ├── NutrientBar.razor + .css
│   │   ├── PasteJsonModal.razor + .css
│   │   ├── DayWeekToggle.razor + .css
│   │   └── EntryRow.razor + .css
│   ├── Models/
│   │   ├── Profile.cs
│   │   ├── FoodEntry.cs, FoodItem.cs
│   │   ├── NutrientValue.cs
│   │   ├── NutrientCategory.cs
│   │   └── JsonShapes.cs        (Intake/Targets/DaySummary/WeekSummary records)
│   └── Services/
│       ├── IStorageService.cs, IndexedDbStorageService.cs
│       ├── JsonImportService.cs, JsonExportService.cs
│       ├── ProfileResolver.cs
│       ├── AiPromptTemplate.cs
│       ├── NutrientUnitRegistry.cs
│       ├── ProfileStateService.cs
│       └── TotalsCalculator.cs
└── FoodTracking.Tests/
    ├── FoodTracking.Tests.csproj
    └── ...                             (mirrors Models/Services tree)
```

Each file has one clear responsibility. Pure-logic services (Calculator, Registry, Parser, Resolver, PromptTemplate) have no dependencies on Blazor or storage and are 100% unit-testable.

---

## Task 0: Project setup, solution, git init

**Files:**
- Create: `.gitignore`, `README.md`, `FoodTracking.sln`, `FoodTracking/FoodTracking.csproj`, `FoodTracking.Tests/FoodTracking.Tests.csproj`

- [ ] **Step 1: Verify .NET 9 SDK is installed**

Run: `dotnet --version`
Expected: `9.0.x` or later. If not, install from https://dotnet.microsoft.com/download.

- [ ] **Step 2: Initialize git repo**

Run from `C:\Users\Wyruc\source\repos\FoodTracking`:
```bash
git init
git config user.email "patrick.wyruch@schlattergroup.com"
git config user.name "Patrick Wyruch"
```
Expected: `Initialized empty Git repository in .git/`

- [ ] **Step 3: Create the Blazor WASM PWA project**

Run:
```bash
dotnet new blazorwasm --pwa -n FoodTracking -o FoodTracking
```
Expected: `The template "Blazor WebAssembly App" was created successfully.`

- [ ] **Step 4: Create the test project**

Run:
```bash
dotnet new xunit -n FoodTracking.Tests -o FoodTracking.Tests
dotnet add FoodTracking.Tests/FoodTracking.Tests.csproj reference FoodTracking/FoodTracking.csproj
dotnet add FoodTracking.Tests/FoodTracking.Tests.csproj package bunit --version 1.31.3
dotnet add FoodTracking.Tests/FoodTracking.Tests.csproj package Moq --version 4.20.72
```

- [ ] **Step 5: Create the solution and add both projects**

Run:
```bash
dotnet new sln -n FoodTracking
dotnet sln add FoodTracking/FoodTracking.csproj
dotnet sln add FoodTracking.Tests/FoodTracking.Tests.csproj
```

- [ ] **Step 6: Delete the demo pages and assets**

Delete these files (they're starter content that we replace):
- `FoodTracking/Pages/Counter.razor`
- `FoodTracking/Pages/FetchData.razor`
- `FoodTracking/Pages/Index.razor`
- `FoodTracking/Shared/NavMenu.razor`
- `FoodTracking/Shared/SurveyPrompt.razor`
- `FoodTracking/wwwroot/sample-data/` (entire folder)

Keep `FoodTracking/Shared/MainLayout.razor` for now (we'll rewrite it in Task 10).

- [ ] **Step 7: Create `.gitignore`**

Create `.gitignore` at repo root:
```
# .NET
bin/
obj/
*.user
*.suo

# IDE
.vs/
.vscode/
*.swp

# OS
.DS_Store
Thumbs.db

# Brainstorm artifacts (not under version control)
.superpowers/
```

- [ ] **Step 8: Create minimal README**

Create `README.md`:
```markdown
# FoodTracking

Personal nutrient-tracking PWA. Paste JSON from Claude → app stores it.
Copy JSON out → paste back to Claude / WhatsApp for analysis.

See [docs/superpowers/specs/2026-04-26-foodtracking-design.md](docs/superpowers/specs/2026-04-26-foodtracking-design.md).

## Run locally
```
dotnet run --project FoodTracking
```

## Test
```
dotnet test
```
```

- [ ] **Step 9: Build and run smoke test**

Run:
```bash
dotnet build
```
Expected: `Build succeeded.` with 0 errors.

Run:
```bash
dotnet test
```
Expected: `Passed!` (xunit's default placeholder test passes).

- [ ] **Step 10: Commit**

```bash
git add .gitignore README.md FoodTracking.sln FoodTracking/ FoodTracking.Tests/ docs/
git commit -m "chore: scaffold Blazor WASM PWA + test project + spec"
```

---

## Task 1: Domain models

**Files:**
- Create: `FoodTracking/Models/NutrientValue.cs`
- Create: `FoodTracking/Models/NutrientCategory.cs`
- Create: `FoodTracking/Models/FoodItem.cs`
- Create: `FoodTracking/Models/FoodEntry.cs`
- Create: `FoodTracking/Models/Profile.cs`
- Create: `FoodTracking.Tests/Models/NutrientValueTests.cs`

- [ ] **Step 1: Write failing test for `NutrientValue`**

Create `FoodTracking.Tests/Models/NutrientValueTests.cs`:
```csharp
using FoodTracking.Models;
using Xunit;

namespace FoodTracking.Tests.Models;

public class NutrientValueTests
{
    [Fact]
    public void Two_values_with_same_value_and_unit_are_equal()
    {
        var a = new NutrientValue(330, "kcal");
        var b = new NutrientValue(330, "kcal");
        Assert.Equal(a, b);
    }

    [Fact]
    public void Different_unit_makes_them_not_equal()
    {
        Assert.NotEqual(new NutrientValue(1, "g"), new NutrientValue(1, "mg"));
    }

    [Fact]
    public void Add_throws_when_units_differ()
    {
        var a = new NutrientValue(1, "g");
        var b = new NutrientValue(1, "mg");
        Assert.Throws<InvalidOperationException>(() => a.Add(b));
    }

    [Fact]
    public void Add_sums_value_and_keeps_unit()
    {
        var a = new NutrientValue(2.5, "g");
        var b = new NutrientValue(1.5, "g");
        Assert.Equal(new NutrientValue(4.0, "g"), a.Add(b));
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test --filter FullyQualifiedName~NutrientValueTests`
Expected: FAIL — type `NutrientValue` does not exist.

- [ ] **Step 3: Implement `NutrientValue`**

Create `FoodTracking/Models/NutrientValue.cs`:
```csharp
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
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test --filter FullyQualifiedName~NutrientValueTests`
Expected: PASS (4 passed).

- [ ] **Step 5: Implement remaining domain types (no tests needed — pure DTOs)**

Create `FoodTracking/Models/NutrientCategory.cs`:
```csharp
namespace FoodTracking.Models;

public enum NutrientCategory { Macros, Vitamins, Minerals, Other }
```

Create `FoodTracking/Models/FoodItem.cs`:
```csharp
namespace FoodTracking.Models;

public record FoodItem(
    string Name,
    string Amount,
    Dictionary<string, NutrientValue> Nutrients);
```

Create `FoodTracking/Models/FoodEntry.cs`:
```csharp
namespace FoodTracking.Models;

public record FoodEntry(
    string ProfileId,
    DateOnly Date,
    List<FoodItem> Items);
```

Create `FoodTracking/Models/Profile.cs`:
```csharp
namespace FoodTracking.Models;

public record Profile(
    string Id,
    string Name,
    string Color,
    Dictionary<string, NutrientValue> Targets,
    List<string> PinnedNutrients,
    DateTime CreatedAt);
```

- [ ] **Step 6: Build to verify no errors**

Run: `dotnet build`
Expected: `Build succeeded.`

- [ ] **Step 7: Commit**

```bash
git add FoodTracking/Models/ FoodTracking.Tests/Models/
git commit -m "feat: add core domain models (NutrientValue, FoodItem, FoodEntry, Profile)"
```

---

## Task 2: NutrientUnitRegistry

**Files:**
- Create: `FoodTracking/Services/NutrientUnitRegistry.cs`
- Create: `FoodTracking.Tests/Services/NutrientUnitRegistryTests.cs`

- [ ] **Step 1: Write failing tests**

Create `FoodTracking.Tests/Services/NutrientUnitRegistryTests.cs`:
```csharp
using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class NutrientUnitRegistryTests
{
    [Fact]
    public void Known_macro_has_correct_metadata()
    {
        var info = NutrientUnitRegistry.Lookup("protein");
        Assert.NotNull(info);
        Assert.Equal("Protein", info!.Display);
        Assert.Equal("g", info.DefaultUnit);
        Assert.Equal(NutrientCategory.Macros, info.Category);
    }

    [Fact]
    public void Known_vitamin_has_correct_category()
    {
        var info = NutrientUnitRegistry.Lookup("vitamin_d");
        Assert.NotNull(info);
        Assert.Equal(NutrientCategory.Vitamins, info!.Category);
        Assert.Equal("mcg", info.DefaultUnit);
    }

    [Fact]
    public void Known_mineral_has_correct_category()
    {
        var info = NutrientUnitRegistry.Lookup("iron");
        Assert.NotNull(info);
        Assert.Equal(NutrientCategory.Minerals, info!.Category);
    }

    [Fact]
    public void Unknown_key_returns_null()
    {
        Assert.Null(NutrientUnitRegistry.Lookup("unobtainium"));
    }

    [Fact]
    public void DisplayFor_unknown_returns_titlecased_slug()
    {
        Assert.Equal("Vitamin K2", NutrientUnitRegistry.DisplayFor("vitamin_k2"));
    }

    [Fact]
    public void CategoryFor_unknown_returns_Other()
    {
        Assert.Equal(NutrientCategory.Other, NutrientUnitRegistry.CategoryFor("unobtainium"));
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test --filter FullyQualifiedName~NutrientUnitRegistryTests`
Expected: FAIL — type does not exist.

- [ ] **Step 3: Implement registry**

Create `FoodTracking/Services/NutrientUnitRegistry.cs`:
```csharp
using FoodTracking.Models;

namespace FoodTracking.Services;

public record NutrientInfo(string Display, string DefaultUnit, NutrientCategory Category);

public static class NutrientUnitRegistry
{
    private static readonly Dictionary<string, NutrientInfo> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        // Macros
        ["calories"]  = new("Calories",  "kcal", NutrientCategory.Macros),
        ["protein"]   = new("Protein",   "g",    NutrientCategory.Macros),
        ["carbs"]     = new("Carbs",     "g",    NutrientCategory.Macros),
        ["fat"]       = new("Fat",       "g",    NutrientCategory.Macros),
        ["fiber"]     = new("Fiber",     "g",    NutrientCategory.Macros),
        ["sugar"]     = new("Sugar",     "g",    NutrientCategory.Macros),
        ["saturated_fat"] = new("Saturated Fat", "g", NutrientCategory.Macros),

        // Vitamins
        ["vitamin_a"]   = new("Vitamin A",   "mcg", NutrientCategory.Vitamins),
        ["vitamin_c"]   = new("Vitamin C",   "mg",  NutrientCategory.Vitamins),
        ["vitamin_d"]   = new("Vitamin D",   "mcg", NutrientCategory.Vitamins),
        ["vitamin_e"]   = new("Vitamin E",   "mg",  NutrientCategory.Vitamins),
        ["vitamin_k"]   = new("Vitamin K",   "mcg", NutrientCategory.Vitamins),
        ["vitamin_b6"]  = new("Vitamin B6",  "mg",  NutrientCategory.Vitamins),
        ["vitamin_b12"] = new("Vitamin B12", "mcg", NutrientCategory.Vitamins),
        ["folate"]      = new("Folate",      "mcg", NutrientCategory.Vitamins),
        ["niacin"]      = new("Niacin",      "mg",  NutrientCategory.Vitamins),
        ["riboflavin"]  = new("Riboflavin",  "mg",  NutrientCategory.Vitamins),
        ["thiamin"]     = new("Thiamin",     "mg",  NutrientCategory.Vitamins),

        // Minerals
        ["iron"]       = new("Iron",       "mg",  NutrientCategory.Minerals),
        ["calcium"]    = new("Calcium",    "mg",  NutrientCategory.Minerals),
        ["magnesium"]  = new("Magnesium",  "mg",  NutrientCategory.Minerals),
        ["sodium"]     = new("Sodium",     "mg",  NutrientCategory.Minerals),
        ["potassium"]  = new("Potassium",  "mg",  NutrientCategory.Minerals),
        ["zinc"]       = new("Zinc",       "mg",  NutrientCategory.Minerals),
        ["phosphorus"] = new("Phosphorus", "mg",  NutrientCategory.Minerals),
        ["selenium"]   = new("Selenium",   "mcg", NutrientCategory.Minerals),

        // Other
        ["water"]      = new("Water",      "ml",  NutrientCategory.Other),
        ["caffeine"]   = new("Caffeine",   "mg",  NutrientCategory.Other),
    };

    public static NutrientInfo? Lookup(string key) =>
        Map.TryGetValue(key, out var info) ? info : null;

    public static string DisplayFor(string key) =>
        Lookup(key)?.Display ?? TitleCase(key);

    public static NutrientCategory CategoryFor(string key) =>
        Lookup(key)?.Category ?? NutrientCategory.Other;

    private static string TitleCase(string slug)
    {
        var parts = slug.Split('_', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts.Select(p =>
            p.Length == 0 ? p : char.ToUpperInvariant(p[0]) + p[1..]));
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test --filter FullyQualifiedName~NutrientUnitRegistryTests`
Expected: PASS (6 passed).

- [ ] **Step 5: Commit**

```bash
git add FoodTracking/Services/NutrientUnitRegistry.cs FoodTracking.Tests/Services/NutrientUnitRegistryTests.cs
git commit -m "feat: add NutrientUnitRegistry with ~25 known nutrients"
```

---

## Task 3: TotalsCalculator

**Files:**
- Create: `FoodTracking/Services/TotalsCalculator.cs`
- Create: `FoodTracking.Tests/Services/TotalsCalculatorTests.cs`

- [ ] **Step 1: Write failing tests**

Create `FoodTracking.Tests/Services/TotalsCalculatorTests.cs`:
```csharp
using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class TotalsCalculatorTests
{
    private static FoodItem Item(params (string key, double val, string unit)[] nutrients) =>
        new("x", "1g", nutrients.ToDictionary(n => n.key, n => new NutrientValue(n.val, n.unit)));

    [Fact]
    public void Empty_items_returns_empty_totals()
    {
        var totals = TotalsCalculator.SumItems(new List<FoodItem>());
        Assert.Empty(totals);
    }

    [Fact]
    public void Single_item_totals_match_item()
    {
        var item = Item(("protein", 20, "g"), ("calories", 100, "kcal"));
        var totals = TotalsCalculator.SumItems(new[] { item });
        Assert.Equal(new NutrientValue(20, "g"), totals["protein"]);
        Assert.Equal(new NutrientValue(100, "kcal"), totals["calories"]);
    }

    [Fact]
    public void Multiple_items_sum_per_nutrient()
    {
        var a = Item(("protein", 20, "g"), ("calories", 100, "kcal"));
        var b = Item(("protein", 15, "g"), ("calories", 200, "kcal"), ("fiber", 5, "g"));
        var totals = TotalsCalculator.SumItems(new[] { a, b });
        Assert.Equal(new NutrientValue(35, "g"),   totals["protein"]);
        Assert.Equal(new NutrientValue(300, "kcal"), totals["calories"]);
        Assert.Equal(new NutrientValue(5, "g"),    totals["fiber"]);
    }

    [Fact]
    public void Mismatched_units_throw()
    {
        var a = Item(("protein", 1, "g"));
        var b = Item(("protein", 1, "mg"));
        Assert.Throws<InvalidOperationException>(() => TotalsCalculator.SumItems(new[] { a, b }));
    }

    [Fact]
    public void SumDays_aggregates_across_entries()
    {
        var d1 = new FoodEntry("p", new DateOnly(2026,4,20), new List<FoodItem>{ Item(("calories",100,"kcal")) });
        var d2 = new FoodEntry("p", new DateOnly(2026,4,21), new List<FoodItem>{ Item(("calories",250,"kcal")) });
        var totals = TotalsCalculator.SumDays(new[] { d1, d2 });
        Assert.Equal(new NutrientValue(350, "kcal"), totals["calories"]);
    }

    [Fact]
    public void Percent_returns_zero_when_no_target()
    {
        Assert.Equal(0, TotalsCalculator.Percent(new NutrientValue(50, "g"), null));
    }

    [Fact]
    public void Percent_handles_basic_ratio()
    {
        var pct = TotalsCalculator.Percent(new NutrientValue(150, "g"), new NutrientValue(200, "g"));
        Assert.Equal(75, pct);
    }

    [Fact]
    public void Percent_throws_when_units_differ()
    {
        Assert.Throws<InvalidOperationException>(() =>
            TotalsCalculator.Percent(new NutrientValue(1, "g"), new NutrientValue(1, "mg")));
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test --filter FullyQualifiedName~TotalsCalculatorTests`
Expected: FAIL — type does not exist.

- [ ] **Step 3: Implement TotalsCalculator**

Create `FoodTracking/Services/TotalsCalculator.cs`:
```csharp
using FoodTracking.Models;

namespace FoodTracking.Services;

public static class TotalsCalculator
{
    public static Dictionary<string, NutrientValue> SumItems(IEnumerable<FoodItem> items)
    {
        var totals = new Dictionary<string, NutrientValue>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            foreach (var (key, value) in item.Nutrients)
            {
                totals[key] = totals.TryGetValue(key, out var existing)
                    ? existing.Add(value)
                    : value;
            }
        }
        return totals;
    }

    public static Dictionary<string, NutrientValue> SumDays(IEnumerable<FoodEntry> entries) =>
        SumItems(entries.SelectMany(e => e.Items));

    public static int Percent(NutrientValue actual, NutrientValue? target)
    {
        if (target is null || target.Value == 0) return 0;
        if (!string.Equals(actual.Unit, target.Unit, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Cannot compute percent across different units: '{actual.Unit}' vs '{target.Unit}'");
        return (int)Math.Round(actual.Value / target.Value * 100);
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test --filter FullyQualifiedName~TotalsCalculatorTests`
Expected: PASS (8 passed).

- [ ] **Step 5: Commit**

```bash
git add FoodTracking/Services/TotalsCalculator.cs FoodTracking.Tests/Services/TotalsCalculatorTests.cs
git commit -m "feat: add TotalsCalculator (per-day, per-week, percent vs target)"
```

---

## Task 4: JSON shapes + JsonImportService

**Files:**
- Create: `FoodTracking/Models/JsonShapes.cs`
- Create: `FoodTracking/Services/JsonImportService.cs`
- Create: `FoodTracking.Tests/Services/JsonImportServiceTests.cs`

- [ ] **Step 1: Define JSON shape DTOs**

Create `FoodTracking/Models/JsonShapes.cs`:
```csharp
using System.Text.Json.Serialization;

namespace FoodTracking.Models;

// All shapes use a "type" discriminator. JsonImportService routes by it.

public record IntakeJson(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("profile")] string? Profile,
    [property: JsonPropertyName("date")] string? Date,
    [property: JsonPropertyName("items")] List<IntakeItemJson> Items);

public record IntakeItemJson(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("amount")] string? Amount,
    [property: JsonPropertyName("nutrients")] Dictionary<string, NutrientValueJson> Nutrients);

public record NutrientValueJson(
    [property: JsonPropertyName("value")] double Value,
    [property: JsonPropertyName("unit")] string Unit);

public record TargetsJson(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("profile")] string? Profile,
    [property: JsonPropertyName("targets")] Dictionary<string, NutrientValueJson> Targets);
```

- [ ] **Step 2: Write failing tests for JsonImportService**

Create `FoodTracking.Tests/Services/JsonImportServiceTests.cs`:
```csharp
using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class JsonImportServiceTests
{
    private readonly JsonImportService _svc = new();

    [Fact]
    public void Parses_valid_intake()
    {
        var json = """
        {
          "type": "intake",
          "profile": "patrick",
          "date": "2026-04-26",
          "items": [
            {
              "name": "Chicken",
              "amount": "200g",
              "nutrients": {
                "calories": { "value": 330, "unit": "kcal" },
                "protein":  { "value": 62, "unit": "g" }
              }
            }
          ]
        }
        """;
        var result = _svc.Parse(json);
        var intake = Assert.IsType<ParsedIntake>(result);
        Assert.Equal("patrick", intake.Profile);
        Assert.Equal(new DateOnly(2026,4,26), intake.Date);
        Assert.Single(intake.Items);
        Assert.Equal("Chicken", intake.Items[0].Name);
        Assert.Equal(new NutrientValue(330, "kcal"), intake.Items[0].Nutrients["calories"]);
    }

    [Fact]
    public void Intake_without_date_yields_null_date()
    {
        var json = """{"type":"intake","items":[]}""";
        var intake = (ParsedIntake)_svc.Parse(json);
        Assert.Null(intake.Date);
    }

    [Fact]
    public void Parses_valid_targets()
    {
        var json = """
        {
          "type": "targets",
          "profile": "patrick",
          "targets": { "calories": { "value": 2200, "unit": "kcal" } }
        }
        """;
        var result = _svc.Parse(json);
        var t = Assert.IsType<ParsedTargets>(result);
        Assert.Equal("patrick", t.Profile);
        Assert.Equal(new NutrientValue(2200, "kcal"), t.Targets["calories"]);
    }

    [Fact]
    public void Missing_type_throws()
    {
        var ex = Assert.Throws<JsonImportException>(() => _svc.Parse("""{"foo":"bar"}"""));
        Assert.Contains("type", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Unknown_type_throws()
    {
        var ex = Assert.Throws<JsonImportException>(
            () => _svc.Parse("""{"type":"banana"}"""));
        Assert.Contains("banana", ex.Message);
    }

    [Fact]
    public void Invalid_json_throws_with_clear_message()
    {
        var ex = Assert.Throws<JsonImportException>(() => _svc.Parse("not json"));
        Assert.NotNull(ex.Message);
    }

    [Fact]
    public void Bad_date_throws()
    {
        var json = """{"type":"intake","date":"not-a-date","items":[]}""";
        Assert.Throws<JsonImportException>(() => _svc.Parse(json));
    }

    [Fact]
    public void Nutrient_missing_unit_throws()
    {
        var json = """
        {"type":"intake","items":[{"name":"x","amount":"1","nutrients":{"protein":{"value":1}}}]}
        """;
        Assert.Throws<JsonImportException>(() => _svc.Parse(json));
    }
}
```

- [ ] **Step 3: Run tests to verify they fail**

Run: `dotnet test --filter FullyQualifiedName~JsonImportServiceTests`
Expected: FAIL — types do not exist.

- [ ] **Step 4: Implement JsonImportService**

Create `FoodTracking/Services/JsonImportService.cs`:
```csharp
using System.Text.Json;
using FoodTracking.Models;

namespace FoodTracking.Services;

public class JsonImportException : Exception
{
    public JsonImportException(string message) : base(message) { }
    public JsonImportException(string message, Exception inner) : base(message, inner) { }
}

public abstract record ParsedJson;
public record ParsedIntake(string? Profile, DateOnly? Date, List<FoodItem> Items) : ParsedJson;
public record ParsedTargets(string? Profile, Dictionary<string, NutrientValue> Targets) : ParsedJson;

public class JsonImportService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ParsedJson Parse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new JsonImportException("JSON is empty.");

        JsonDocument doc;
        try { doc = JsonDocument.Parse(raw); }
        catch (JsonException ex) { throw new JsonImportException("Invalid JSON: " + ex.Message, ex); }

        if (!doc.RootElement.TryGetProperty("type", out var typeElement))
            throw new JsonImportException("Missing required field: 'type'.");

        var type = typeElement.GetString();
        return type switch
        {
            "intake"  => ParseIntake(raw),
            "targets" => ParseTargets(raw),
            _ => throw new JsonImportException(
                    $"Unknown type '{type}'. Expected 'intake' or 'targets'.")
        };
    }

    private ParsedIntake ParseIntake(string raw)
    {
        IntakeJson? dto;
        try { dto = JsonSerializer.Deserialize<IntakeJson>(raw, Options); }
        catch (JsonException ex) { throw new JsonImportException("Bad intake shape: " + ex.Message, ex); }
        if (dto is null) throw new JsonImportException("Could not deserialize intake.");

        DateOnly? date = null;
        if (!string.IsNullOrEmpty(dto.Date))
        {
            if (!DateOnly.TryParse(dto.Date, out var parsed))
                throw new JsonImportException($"Invalid date: '{dto.Date}'. Use YYYY-MM-DD.");
            date = parsed;
        }

        var items = (dto.Items ?? new()).Select(ConvertItem).ToList();
        return new ParsedIntake(dto.Profile, date, items);
    }

    private ParsedTargets ParseTargets(string raw)
    {
        TargetsJson? dto;
        try { dto = JsonSerializer.Deserialize<TargetsJson>(raw, Options); }
        catch (JsonException ex) { throw new JsonImportException("Bad targets shape: " + ex.Message, ex); }
        if (dto?.Targets is null) throw new JsonImportException("Targets payload missing 'targets' object.");

        var targets = dto.Targets.ToDictionary(
            kv => kv.Key,
            kv => ConvertNutrient(kv.Key, kv.Value));
        return new ParsedTargets(dto.Profile, targets);
    }

    private FoodItem ConvertItem(IntakeItemJson dto)
    {
        var nutrients = (dto.Nutrients ?? new()).ToDictionary(
            kv => kv.Key,
            kv => ConvertNutrient(kv.Key, kv.Value));
        return new FoodItem(dto.Name, dto.Amount ?? "", nutrients);
    }

    private NutrientValue ConvertNutrient(string key, NutrientValueJson? dto)
    {
        if (dto is null || string.IsNullOrEmpty(dto.Unit))
            throw new JsonImportException($"Nutrient '{key}' must have 'value' and 'unit'.");
        return new NutrientValue(dto.Value, dto.Unit);
    }
}
```

- [ ] **Step 5: Run tests to verify they pass**

Run: `dotnet test --filter FullyQualifiedName~JsonImportServiceTests`
Expected: PASS (8 passed).

- [ ] **Step 6: Commit**

```bash
git add FoodTracking/Models/JsonShapes.cs FoodTracking/Services/JsonImportService.cs FoodTracking.Tests/Services/JsonImportServiceTests.cs
git commit -m "feat: add JsonImportService (parses intake/targets, validates shape)"
```

---

## Task 5: JsonExportService

**Files:**
- Create: `FoodTracking/Services/JsonExportService.cs`
- Create: `FoodTracking.Tests/Services/JsonExportServiceTests.cs`

- [ ] **Step 1: Write failing tests**

Create `FoodTracking.Tests/Services/JsonExportServiceTests.cs`:
```csharp
using System.Text.Json;
using FoodTracking.Models;
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class JsonExportServiceTests
{
    private readonly JsonExportService _svc = new();

    private static FoodItem Chicken() => new("Chicken", "200g",
        new Dictionary<string, NutrientValue>
        {
            ["calories"] = new(330, "kcal"),
            ["protein"]  = new(62, "g"),
        });

    [Fact]
    public void Day_summary_has_correct_shape()
    {
        var profile = new Profile("patrick", "Patrick", "#4ade80",
            new Dictionary<string, NutrientValue> { ["calories"] = new(2200, "kcal") },
            new(), DateTime.UtcNow);
        var entry = new FoodEntry("patrick", new DateOnly(2026,4,26), new List<FoodItem>{ Chicken() });

        var json = _svc.ExportDay(profile, new DateOnly(2026,4,26), entry);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("day-summary",  root.GetProperty("type").GetString());
        Assert.Equal("Patrick",       root.GetProperty("profile").GetString());
        Assert.Equal("2026-04-26",    root.GetProperty("date").GetString());
        Assert.Equal(2200, root.GetProperty("targets").GetProperty("calories").GetProperty("value").GetDouble());
        Assert.Equal(330,  root.GetProperty("totals").GetProperty("calories").GetProperty("value").GetDouble());
        Assert.Equal(1,    root.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public void Day_summary_with_no_entry_yields_empty_totals_and_items()
    {
        var profile = new Profile("p", "P", "#fff", new(), new(), DateTime.UtcNow);
        var json = _svc.ExportDay(profile, new DateOnly(2026,4,26), null);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(0, doc.RootElement.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public void Week_summary_has_correct_shape_and_no_items()
    {
        var profile = new Profile("p", "P", "#fff",
            new Dictionary<string, NutrientValue> { ["calories"] = new(2200, "kcal") },
            new(), DateTime.UtcNow);
        var entries = new[]
        {
            new FoodEntry("p", new DateOnly(2026,4,20), new List<FoodItem>{ Chicken() }),
            new FoodEntry("p", new DateOnly(2026,4,22), new List<FoodItem>{ Chicken() }),
        };

        var json = _svc.ExportWeek(profile, new DateOnly(2026,4,20), new DateOnly(2026,4,26), entries);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("week-summary",  root.GetProperty("type").GetString());
        Assert.Equal("2026-04-20",    root.GetProperty("from").GetString());
        Assert.Equal("2026-04-26",    root.GetProperty("to").GetString());
        Assert.Equal(2200 * 7, root.GetProperty("weekly_targets").GetProperty("calories").GetProperty("value").GetDouble());
        Assert.Equal(660, root.GetProperty("totals").GetProperty("calories").GetProperty("value").GetDouble());
        Assert.False(root.TryGetProperty("items", out _));
        Assert.Equal(2, root.GetProperty("days").GetArrayLength());
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test --filter FullyQualifiedName~JsonExportServiceTests`
Expected: FAIL — type does not exist.

- [ ] **Step 3: Implement JsonExportService**

Create `FoodTracking/Services/JsonExportService.cs`:
```csharp
using System.Text.Json;
using FoodTracking.Models;

namespace FoodTracking.Services;

public class JsonExportService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string ExportDay(Profile profile, DateOnly date, FoodEntry? entry)
    {
        var items = entry?.Items ?? new List<FoodItem>();
        var totals = TotalsCalculator.SumItems(items);

        var payload = new
        {
            type    = "day-summary",
            profile = profile.Name,
            date    = date.ToString("yyyy-MM-dd"),
            targets = ToWire(profile.Targets),
            totals  = ToWire(totals),
            items   = items.Select(i => new
            {
                name      = i.Name,
                amount    = i.Amount,
                nutrients = ToWire(i.Nutrients)
            })
        };
        return JsonSerializer.Serialize(payload, Options);
    }

    public string ExportWeek(Profile profile, DateOnly from, DateOnly to, IEnumerable<FoodEntry> entries)
    {
        var entryList = entries.ToList();
        var weeklyTargets = profile.Targets.ToDictionary(
            kv => kv.Key,
            kv => new NutrientValue(kv.Value.Value * 7, kv.Value.Unit));
        var totals = TotalsCalculator.SumDays(entryList);

        var payload = new
        {
            type            = "week-summary",
            profile         = profile.Name,
            from            = from.ToString("yyyy-MM-dd"),
            to              = to.ToString("yyyy-MM-dd"),
            weekly_targets  = ToWire(weeklyTargets),
            totals          = ToWire(totals),
            days            = entryList.Select(e => new
            {
                date   = e.Date.ToString("yyyy-MM-dd"),
                totals = ToWire(TotalsCalculator.SumItems(e.Items))
            })
        };
        return JsonSerializer.Serialize(payload, Options);
    }

    private static Dictionary<string, object> ToWire(Dictionary<string, NutrientValue> map) =>
        map.ToDictionary(
            kv => kv.Key,
            kv => (object)new { value = kv.Value.Value, unit = kv.Value.Unit });
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test --filter FullyQualifiedName~JsonExportServiceTests`
Expected: PASS (3 passed).

- [ ] **Step 5: Commit**

```bash
git add FoodTracking/Services/JsonExportService.cs FoodTracking.Tests/Services/JsonExportServiceTests.cs
git commit -m "feat: add JsonExportService (day-summary, week-summary)"
```

---

## Task 6: ProfileResolver

**Files:**
- Create: `FoodTracking/Services/ProfileResolver.cs`
- Create: `FoodTracking.Tests/Services/ProfileResolverTests.cs`

- [ ] **Step 1: Write failing tests**

Create `FoodTracking.Tests/Services/ProfileResolverTests.cs`:
```csharp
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
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test --filter FullyQualifiedName~ProfileResolverTests`
Expected: FAIL.

- [ ] **Step 3: Implement ProfileResolver**

Create `FoodTracking/Services/ProfileResolver.cs`:
```csharp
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
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test --filter FullyQualifiedName~ProfileResolverTests`
Expected: PASS (6 passed).

- [ ] **Step 5: Commit**

```bash
git add FoodTracking/Services/ProfileResolver.cs FoodTracking.Tests/Services/ProfileResolverTests.cs
git commit -m "feat: add ProfileResolver (4-rule resolution per spec §5.5)"
```

---

## Task 7: AiPromptTemplate

**Files:**
- Create: `FoodTracking/Services/AiPromptTemplate.cs`
- Create: `FoodTracking.Tests/Services/AiPromptTemplateTests.cs`

- [ ] **Step 1: Write failing tests**

Create `FoodTracking.Tests/Services/AiPromptTemplateTests.cs`:
```csharp
using FoodTracking.Services;
using Xunit;

namespace FoodTracking.Tests.Services;

public class AiPromptTemplateTests
{
    [Fact]
    public void Substitutes_profile_slug()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("\"patrick\"", prompt);
        Assert.DoesNotContain("{profile}", prompt);
    }

    [Fact]
    public void Includes_intake_shape_example()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("\"type\": \"intake\"", prompt);
        Assert.Contains("\"items\":", prompt);
    }

    [Fact]
    public void Includes_targets_shape_example()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("\"type\": \"targets\"", prompt);
    }

    [Fact]
    public void Mentions_analysis_mode()
    {
        var prompt = AiPromptTemplate.Render("patrick");
        Assert.Contains("analysis", prompt, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Throws_when_slug_empty()
    {
        Assert.Throws<ArgumentException>(() => AiPromptTemplate.Render(""));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test --filter FullyQualifiedName~AiPromptTemplateTests`
Expected: FAIL.

- [ ] **Step 3: Implement AiPromptTemplate**

Create `FoodTracking/Services/AiPromptTemplate.cs`:
```csharp
namespace FoodTracking.Services;

public static class AiPromptTemplate
{
    private const string Template = """
You help me track nutrients in a personal food-tracking app called FoodTracking.
Always respond with the requested JSON in a single ```json fenced code block, with no
prose before or after, unless I explicitly ask for analysis.

My active profile slug is: "{profile}"

WHEN I DESCRIBE WHAT I ATE, output an "intake" JSON. Estimate nutrient values per
item using standard food databases. Include calories + macros (protein, carbs,
fat, fiber) at minimum, and add vitamins/minerals when they're meaningfully
present. Use snake_case nutrient keys. Always include {value, unit} for every
nutrient. Use these conventions: calories=kcal; protein/carbs/fat/fiber/sugar=g;
vitamin_a/vitamin_d=mcg; vitamin_c=mg; iron/calcium/magnesium/sodium/potassium/zinc=mg;
vitamin_b12=mcg.

  {
    "type": "intake",
    "profile": "{profile}",
    "date": "YYYY-MM-DD",
    "items": [
      {
        "name": "Chicken breast, grilled",
        "amount": "200g",
        "nutrients": {
          "calories":  { "value": 330, "unit": "kcal" },
          "protein":   { "value": 62,  "unit": "g" },
          "fat":       { "value": 7.5, "unit": "g" },
          "carbs":     { "value": 0,   "unit": "g" },
          "iron":      { "value": 0.7, "unit": "mg" }
        }
      }
    ]
  }

WHEN I DESCRIBE MYSELF AND ASK FOR DAILY TARGETS, output a "targets" JSON with
reasonable daily values covering macros + key vitamins/minerals.

  {
    "type": "targets",
    "profile": "{profile}",
    "targets": {
      "calories": { "value": 2200, "unit": "kcal" },
      "protein":  { "value": 150,  "unit": "g" }
    }
  }

WHEN I PASTE A "day-summary" OR "week-summary" JSON AND ASK FOR ANALYSIS,
respond in plain prose - no JSON. Point out gaps vs targets, overshoots, and
suggest concrete foods to fix gaps tomorrow.

Never invent fields. Never wrap multiple JSON objects in one block. If a
request is ambiguous, ask one clarifying question instead of guessing.
""";

    public static string Render(string profileSlug)
    {
        if (string.IsNullOrWhiteSpace(profileSlug))
            throw new ArgumentException("Profile slug must not be empty.", nameof(profileSlug));
        return Template.Replace("{profile}", profileSlug);
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test --filter FullyQualifiedName~AiPromptTemplateTests`
Expected: PASS (5 passed).

- [ ] **Step 5: Commit**

```bash
git add FoodTracking/Services/AiPromptTemplate.cs FoodTracking.Tests/Services/AiPromptTemplateTests.cs
git commit -m "feat: add AiPromptTemplate (Claude-ready instruction set)"
```

---

## Task 8: IndexedDB JS interop + IStorageService

**Files:**
- Create: `FoodTracking/wwwroot/js/foodDb.js`
- Create: `FoodTracking/wwwroot/js/clipboard.js`
- Modify: `FoodTracking/wwwroot/index.html` (add script tags)
- Create: `FoodTracking/Services/IStorageService.cs`
- Create: `FoodTracking/Services/IndexedDbStorageService.cs`

> No unit tests — this is JS interop, tested manually + indirectly through later tasks. Pure-logic services already cover ~80% of code.

- [ ] **Step 1: Create JS interop for IndexedDB**

Create `FoodTracking/wwwroot/js/foodDb.js`:
```javascript
window.foodDb = (() => {
  const DB_NAME = 'foodTracking';
  const DB_VERSION = 1;
  let dbPromise = null;

  function open() {
    if (dbPromise) return dbPromise;
    dbPromise = new Promise((resolve, reject) => {
      const req = indexedDB.open(DB_NAME, DB_VERSION);
      req.onupgradeneeded = e => {
        const db = e.target.result;
        if (!db.objectStoreNames.contains('profiles')) db.createObjectStore('profiles', { keyPath: 'id' });
        if (!db.objectStoreNames.contains('entries'))  db.createObjectStore('entries',  { keyPath: ['profileId', 'date'] });
        if (!db.objectStoreNames.contains('settings')) db.createObjectStore('settings', { keyPath: 'name' });
      };
      req.onsuccess = e => resolve(e.target.result);
      req.onerror   = e => reject(e.target.error);
    });
    return dbPromise;
  }

  async function tx(store, mode) {
    const db = await open();
    return db.transaction(store, mode).objectStore(store);
  }

  async function getJson(store, key) {
    const s = await tx(store, 'readonly');
    return new Promise((res, rej) => {
      const r = s.get(key);
      r.onsuccess = () => res(r.result ? JSON.stringify(r.result) : null);
      r.onerror = () => rej(r.error);
    });
  }

  async function getAllJson(store) {
    const s = await tx(store, 'readonly');
    return new Promise((res, rej) => {
      const r = s.getAll();
      r.onsuccess = () => res(JSON.stringify(r.result));
      r.onerror = () => rej(r.error);
    });
  }

  async function putJson(store, json) {
    const obj = JSON.parse(json);
    const s = await tx(store, 'readwrite');
    return new Promise((res, rej) => {
      const r = s.put(obj);
      r.onsuccess = () => res();
      r.onerror = () => rej(r.error);
    });
  }

  async function del(store, key) {
    const s = await tx(store, 'readwrite');
    return new Promise((res, rej) => {
      const r = s.delete(key);
      r.onsuccess = () => res();
      r.onerror = () => rej(r.error);
    });
  }

  return { getJson, getAllJson, putJson, del };
})();
```

- [ ] **Step 2: Create clipboard interop**

Create `FoodTracking/wwwroot/js/clipboard.js`:
```javascript
window.clipboardInterop = {
  copy: async (text) => {
    try { await navigator.clipboard.writeText(text); return true; }
    catch { return false; }
  }
};
```

- [ ] **Step 3: Reference scripts in index.html**

Modify `FoodTracking/wwwroot/index.html` — find the line that loads `_framework/blazor.webassembly.js` and **add immediately above it**:
```html
    <script src="js/foodDb.js"></script>
    <script src="js/clipboard.js"></script>
```

- [ ] **Step 4: Define `IStorageService`**

Create `FoodTracking/Services/IStorageService.cs`:
```csharp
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
```

- [ ] **Step 5: Implement `IndexedDbStorageService`**

Create `FoodTracking/Services/IndexedDbStorageService.cs`:
```csharp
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
        var json = await js.InvokeAsync<string>("foodDb.getAllJson", "profiles");
        return JsonSerializer.Deserialize<List<Profile>>(json, Json) ?? new();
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
        var json = await js.InvokeAsync<string>("foodDb.getAllJson", "entries");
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
            DateOnly.Parse(r.GetString()!);
        public override void Write(Utf8JsonWriter w, DateOnly v, JsonSerializerOptions _) =>
            w.WriteStringValue(v.ToString("yyyy-MM-dd"));
    }
}
```

- [ ] **Step 6: Register service in `Program.cs`**

Modify `FoodTracking/Program.cs` — add inside `Main` before `await builder.Build().RunAsync();`:
```csharp
builder.Services.AddScoped<IStorageService, IndexedDbStorageService>();
```

- [ ] **Step 7: Build to verify**

Run: `dotnet build`
Expected: `Build succeeded.`

- [ ] **Step 8: Commit**

```bash
git add FoodTracking/wwwroot/js/ FoodTracking/wwwroot/index.html FoodTracking/Services/IStorageService.cs FoodTracking/Services/IndexedDbStorageService.cs FoodTracking/Program.cs
git commit -m "feat: add IndexedDB storage service via JS interop"
```

---

## Task 9: ProfileStateService

**Files:**
- Create: `FoodTracking/Services/ProfileStateService.cs`
- Modify: `FoodTracking/Program.cs` (register)

> No unit test — this is a thin observable wrapper over `IStorageService`. Behavior is exercised by Today/Analytics manual smoke tests.

- [ ] **Step 1: Implement `ProfileStateService`**

Create `FoodTracking/Services/ProfileStateService.cs`:
```csharp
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
        var activeId = await storage.GetSettingAsync(ActiveProfileSetting);
        Active = Profiles.FirstOrDefault(p => p.Id == activeId) ?? Profiles.FirstOrDefault();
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
```

- [ ] **Step 2: Register in `Program.cs`**

Add to `FoodTracking/Program.cs`:
```csharp
builder.Services.AddScoped<ProfileStateService>();
builder.Services.AddScoped<JsonImportService>();
builder.Services.AddScoped<JsonExportService>();
builder.Services.AddScoped<ProfileResolver>();
```

- [ ] **Step 3: Build**

Run: `dotnet build`
Expected: `Build succeeded.`

- [ ] **Step 4: Commit**

```bash
git add FoodTracking/Services/ProfileStateService.cs FoodTracking/Program.cs
git commit -m "feat: add ProfileStateService + register DI"
```

---

## Task 10: App shell — MainLayout, BottomNav, ProfileSwitcher, routing

**Files:**
- Replace: `FoodTracking/Layout/MainLayout.razor` (already exists from .NET template)
- Create: `FoodTracking/Layout/BottomNav.razor` + `.css`
- Create: `FoodTracking/Components/ProfileSwitcher.razor` + `.css`
- Modify: `FoodTracking/_Imports.razor`
- Modify: `FoodTracking/wwwroot/css/app.css`
- Delete: `FoodTracking/Pages/NotFound.razor` (template artifact; the new App.razor inlines the not-found view)

- [ ] **Step 1: Rewrite MainLayout (already in `Layout/` folder)**

Replace `FoodTracking/Layout/MainLayout.razor` contents:
```razor
@inherits LayoutComponentBase
@inject ProfileStateService State
@implements IDisposable

<div class="app-shell">
    <header class="app-header">
        <h1 class="app-title">@Title</h1>
        <ProfileSwitcher />
    </header>
    <main class="app-content">
        @Body
    </main>
    <BottomNav />
</div>

@code {
    [CascadingParameter] private string? Title { get; set; }

    protected override async Task OnInitializedAsync()
    {
        State.Changed += OnChanged;
        await State.InitializeAsync();
    }

    private void OnChanged() => InvokeAsync(StateHasChanged);
    public void Dispose() => State.Changed -= OnChanged;
}
```

Create `FoodTracking/Layout/MainLayout.razor.css`:
```css
.app-shell { display: flex; flex-direction: column; min-height: 100vh; background: #111; color: #eee; }
.app-header { display: flex; justify-content: space-between; align-items: center; padding: 14px 16px 4px; }
.app-title { font-size: 18px; font-weight: 700; margin: 0; }
.app-content { flex: 1; padding: 8px 14px 76px; overflow-y: auto; }
```

- [ ] **Step 2: Create `BottomNav`**

Create `FoodTracking/Layout/BottomNav.razor`:
```razor
<nav class="bottom-nav">
    <NavLink class="tab" href="" Match="NavLinkMatch.All">
        <span class="ico">📅</span><span class="label">Today</span>
    </NavLink>
    <NavLink class="tab" href="analytics">
        <span class="ico">📊</span><span class="label">Analytics</span>
    </NavLink>
    <NavLink class="tab" href="profile">
        <span class="ico">⚙</span><span class="label">Profile</span>
    </NavLink>
</nav>
```

Create `FoodTracking/Layout/BottomNav.razor.css`:
```css
.bottom-nav { position: fixed; bottom: 0; left: 0; right: 0; background: #1a1a1a; display: flex; padding: 8px 0; border-top: 1px solid #222; z-index: 50; }
.tab { flex: 1; text-align: center; font-size: 10px; color: #777; padding: 4px; text-decoration: none; }
.tab .ico { font-size: 18px; display: block; margin-bottom: 2px; }
.tab.active { color: #4ade80; }
```

- [ ] **Step 3: Create `ProfileSwitcher`**

Create `FoodTracking/Components/ProfileSwitcher.razor`:
```razor
@inject ProfileStateService State
@implements IDisposable

@if (State.Active is not null)
{
    <div class="switcher" @onclick="Toggle">
        <div class="dot" style="background:@State.Active.Color">@Initial(State.Active.Name)</div>
        <span class="name">@State.Active.Name</span>
        <span class="chev">▾</span>
    </div>
    @if (_open)
    {
        <div class="dropdown">
            @foreach (var p in State.Profiles)
            {
                <div class="row @(p.Id == State.Active.Id ? "active" : "")" @onclick="() => Pick(p.Id)">
                    <div class="dot" style="background:@p.Color">@Initial(p.Name)</div>
                    <span>@p.Name</span>
                </div>
            }
        </div>
    }
}

@code {
    private bool _open;

    protected override void OnInitialized() => State.Changed += Refresh;
    public void Dispose() => State.Changed -= Refresh;
    private void Refresh() => InvokeAsync(StateHasChanged);

    private void Toggle() => _open = !_open;
    private async Task Pick(string id)
    {
        _open = false;
        await State.SetActiveAsync(id);
    }
    private static string Initial(string name) => string.IsNullOrEmpty(name) ? "?" : name[..1].ToUpperInvariant();
}
```

Create `FoodTracking/Components/ProfileSwitcher.razor.css`:
```css
.switcher { display: flex; align-items: center; gap: 6px; background: #2a2a2a; padding: 6px 12px; border-radius: 20px; cursor: pointer; }
.dot { width: 18px; height: 18px; border-radius: 50%; color: #0a0a0a; font-size: 10px; font-weight: 700; display: flex; align-items: center; justify-content: center; }
.name { font-size: 12px; color: #ddd; }
.chev { color: #888; font-size: 10px; }
.dropdown { position: absolute; top: 50px; right: 14px; background: #1f1f1f; border: 1px solid #2a2a2a; border-radius: 12px; padding: 4px; z-index: 100; min-width: 160px; box-shadow: 0 6px 20px rgba(0,0,0,0.5); }
.row { display: flex; align-items: center; gap: 8px; padding: 8px 10px; border-radius: 8px; cursor: pointer; color: #ddd; font-size: 13px; }
.row:hover { background: #2a2a2a; }
.row.active { background: #2a2a2a; color: #4ade80; }
```

- [ ] **Step 4: Update `_Imports.razor`**

Replace `FoodTracking/_Imports.razor` contents:
```razor
@using System.Net.Http
@using System.Net.Http.Json
@using Microsoft.AspNetCore.Components.Forms
@using Microsoft.AspNetCore.Components.Routing
@using Microsoft.AspNetCore.Components.Web
@using Microsoft.AspNetCore.Components.Web.Virtualization
@using Microsoft.JSInterop
@using FoodTracking
@using FoodTracking.Components
@using FoodTracking.Layout
@using FoodTracking.Models
@using FoodTracking.Services
```

- [ ] **Step 5: Update `App.razor` to point at the new layout**

Replace `FoodTracking/App.razor`:
```razor
<Router AppAssembly="@typeof(App).Assembly">
    <Found Context="routeData">
        <RouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)" />
        <FocusOnNavigate RouteData="@routeData" Selector="h1" />
    </Found>
    <NotFound>
        <LayoutView Layout="@typeof(MainLayout)">
            <p>Page not found.</p>
        </LayoutView>
    </NotFound>
</Router>
```

- [ ] **Step 6: Add base CSS theme**

Replace `FoodTracking/wwwroot/css/app.css`:
```css
html, body { margin: 0; padding: 0; background: #0a0a0a; color: #eee; font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif; }
* { box-sizing: border-box; }
button { font-family: inherit; }
a { color: inherit; }

#blazor-error-ui {
    background: #f87171; color: #0a0a0a; bottom: 0; box-shadow: 0 -1px 2px rgba(0,0,0,.2);
    display: none; left: 0; padding: 0.6rem 1.25rem 0.7rem 1.25rem; position: fixed; width: 100%; z-index: 1000;
}
#blazor-error-ui .dismiss { cursor: pointer; position: absolute; right: 0.75rem; top: 0.5rem; }
```

- [ ] **Step 7: Create empty placeholder pages so the app builds**

Create `FoodTracking/Pages/Today.razor`:
```razor
@page "/"
<CascadingValue Value="@("Today")" Name="Title">
    <p>Today (placeholder)</p>
</CascadingValue>
```

Create `FoodTracking/Pages/Analytics.razor`:
```razor
@page "/analytics"
<CascadingValue Value="@("Analytics")" Name="Title">
    <p>Analytics (placeholder)</p>
</CascadingValue>
```

Create `FoodTracking/Pages/Profile.razor`:
```razor
@page "/profile"
<CascadingValue Value="@("Profile")" Name="Title">
    <p>Profile (placeholder)</p>
</CascadingValue>
```

- [ ] **Step 8: Run the app and verify shell works**

Run: `dotnet run --project FoodTracking`
Open the URL it prints (e.g. `http://localhost:5xxx`). Expected: empty page shell with bottom nav (Today highlighted), title "Today" in header, no profile switcher visible (no profiles exist yet — that's fine; we'll add seeding in Task 18).

Press Ctrl+C to stop.

- [ ] **Step 9: Commit**

```bash
git add FoodTracking/Layout/ FoodTracking/Components/ProfileSwitcher.razor* FoodTracking/_Imports.razor FoodTracking/App.razor FoodTracking/wwwroot/css/app.css FoodTracking/Pages/
# also remove the old Shared folder if it still exists
git add -A
git commit -m "feat: app shell with bottom nav + profile switcher + routing"
```

---

## Task 11: PillsCalendar component

**Files:**
- Create: `FoodTracking/Components/PillsCalendar.razor` + `.css`

> No formal unit test (it's mostly view code with one click event). Manual smoke check in Task 13.

- [ ] **Step 1: Implement component**

Create `FoodTracking/Components/PillsCalendar.razor`:
```razor
<div class="pills-cal">
    <div class="month-label">@CurrentMonthLabel</div>
    <div class="pills-strip">
        @foreach (var d in Days)
        {
            <div class="pill @(d == Selected ? "active" : "")"
                 @onclick="() => OnPick(d)">
                <span class="dow">@DowLabel(d)</span>
                <span class="num">@d.Day</span>
                @if (d != Selected && IsTargetMet?.Invoke(d) == true)
                {
                    <span class="dot met"></span>
                }
            </div>
        }
    </div>
</div>

@code {
    [Parameter] public DateOnly Selected { get; set; }
    [Parameter] public EventCallback<DateOnly> SelectedChanged { get; set; }
    [Parameter] public Func<DateOnly, bool>? IsTargetMet { get; set; }

    // Render 14 days centered on Selected (7 before, 6 after).
    private IEnumerable<DateOnly> Days =>
        Enumerable.Range(-7, 14).Select(i => Selected.AddDays(i));

    private string CurrentMonthLabel => Selected.ToString("MMM yyyy");

    private static string DowLabel(DateOnly d) => d.DayOfWeek switch
    {
        DayOfWeek.Monday    => "M",
        DayOfWeek.Tuesday   => "T",
        DayOfWeek.Wednesday => "W",
        DayOfWeek.Thursday  => "T",
        DayOfWeek.Friday    => "F",
        DayOfWeek.Saturday  => "S",
        DayOfWeek.Sunday    => "S",
        _ => "?"
    };

    private Task OnPick(DateOnly d) => SelectedChanged.InvokeAsync(d);
}
```

Create `FoodTracking/Components/PillsCalendar.razor.css`:
```css
.pills-cal { margin-bottom: 14px; }
.month-label { font-size: 10px; color: #888; text-transform: uppercase; letter-spacing: 1px; margin-bottom: 6px; }
.pills-strip { display: flex; gap: 6px; overflow-x: auto; padding-bottom: 4px; scrollbar-width: none; }
.pills-strip::-webkit-scrollbar { display: none; }
.pill { flex: 0 0 auto; width: 42px; height: 56px; border-radius: 22px; background: #222; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 1px; cursor: pointer; }
.pill .dow { font-size: 9px; color: #888; text-transform: uppercase; }
.pill .num { font-size: 15px; font-weight: 600; color: #eee; }
.pill.active { background: #4ade80; }
.pill.active .dow, .pill.active .num { color: #0a0a0a; }
.pill .dot { width: 4px; height: 4px; border-radius: 2px; background: #555; margin-top: 1px; }
.pill .dot.met { background: #4ade80; }
```

- [ ] **Step 2: Build to verify**

Run: `dotnet build`
Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add FoodTracking/Components/PillsCalendar.razor*
git commit -m "feat: add PillsCalendar component"
```

---

## Task 12: NutrientBar component

**Files:**
- Create: `FoodTracking/Components/NutrientBar.razor` + `.css`
- Create: `FoodTracking.Tests/Components/NutrientBarColorTests.cs`

- [ ] **Step 1: Write failing tests for color logic**

Create `FoodTracking.Tests/Components/NutrientBarColorTests.cs`:
```csharp
using FoodTracking.Components;
using Xunit;

namespace FoodTracking.Tests.Components;

public class NutrientBarColorTests
{
    [Theory]
    [InlineData(0,   "red")]
    [InlineData(64,  "red")]
    [InlineData(65,  "amber")]
    [InlineData(69,  "amber")]
    [InlineData(70,  "green")]
    [InlineData(100, "green")]
    [InlineData(110, "green")]
    [InlineData(111, "over")]
    [InlineData(150, "over")]
    public void Color_class_matches_threshold(int percent, string expected)
    {
        Assert.Equal(expected, NutrientBar.ColorClass(percent));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test --filter FullyQualifiedName~NutrientBarColorTests`
Expected: FAIL — class/method does not exist.

- [ ] **Step 3: Implement component**

Create `FoodTracking/Components/NutrientBar.razor`:
```razor
<div class="nut">
    <div class="nut-row">
        <span class="nut-name">@Name</span>
        <span class="nut-meta">
            <span class="nut-val">@Value</span>
            @if (Percent.HasValue)
            {
                <span class="nut-pct @ColorClass(Percent.Value)">@Percent.Value%</span>
            }
            else
            {
                <span class="nut-no-target">no target</span>
            }
        </span>
    </div>
    @if (Percent.HasValue)
    {
        <div class="bar"><div class="bar-fill @ColorClass(Percent.Value)" style="width:@(Math.Min(100, Percent.Value))%"></div></div>
    }
</div>

@code {
    [Parameter, EditorRequired] public string Name { get; set; } = "";
    [Parameter, EditorRequired] public string Value { get; set; } = "";
    [Parameter] public int? Percent { get; set; }

    public static string ColorClass(int pct) => pct switch
    {
        < 65  => "red",
        < 70  => "amber",
        <= 110 => "green",
        _ => "over"
    };
}
```

Create `FoodTracking/Components/NutrientBar.razor.css`:
```css
.nut { margin-bottom: 8px; }
.nut-row { display: flex; justify-content: space-between; align-items: baseline; margin-bottom: 3px; }
.nut-name { font-size: 12px; color: #eee; font-weight: 500; }
.nut-meta { display: inline-flex; gap: 6px; align-items: baseline; }
.nut-val { font-size: 11px; color: #aaa; }
.nut-pct { font-size: 11px; font-weight: 700; }
.nut-pct.green { color: #4ade80; }
.nut-pct.amber { color: #fbbf24; }
.nut-pct.red   { color: #f87171; }
.nut-pct.over  { color: #4ade80; }
.nut-no-target { color: #888; font-style: italic; font-size: 11px; }
.bar { width: 100%; height: 5px; background: #1f1f1f; border-radius: 3px; overflow: hidden; }
.bar-fill { height: 100%; border-radius: 3px; }
.bar-fill.green { background: #4ade80; }
.bar-fill.amber { background: #fbbf24; }
.bar-fill.red   { background: #f87171; }
.bar-fill.over  { background: linear-gradient(to right, #4ade80 0%, #4ade80 70%, #f87171 100%); }
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test --filter FullyQualifiedName~NutrientBarColorTests`
Expected: PASS (9 passed).

- [ ] **Step 5: Commit**

```bash
git add FoodTracking/Components/NutrientBar.razor* FoodTracking.Tests/Components/NutrientBarColorTests.cs
git commit -m "feat: add NutrientBar component + color threshold tests"
```

---

## Task 13: Today page (full)

**Files:**
- Create: `FoodTracking/Components/DayWeekToggle.razor` + `.css`
- Create: `FoodTracking/Components/EntryRow.razor` + `.css`
- Replace: `FoodTracking/Pages/Today.razor` + `.css`

- [ ] **Step 1: Create `DayWeekToggle`**

Create `FoodTracking/Components/DayWeekToggle.razor`:
```razor
<div class="seg">
    <div class="seg-opt @(Mode == "day" ? "active" : "")" @onclick="@(() => Pick("day"))">Today</div>
    <div class="seg-opt @(Mode == "week" ? "active" : "")" @onclick="@(() => Pick("week"))">Week</div>
</div>

@code {
    [Parameter] public string Mode { get; set; } = "day";
    [Parameter] public EventCallback<string> ModeChanged { get; set; }
    private Task Pick(string m) => ModeChanged.InvokeAsync(m);
}
```

Create `FoodTracking/Components/DayWeekToggle.razor.css`:
```css
.seg { display: flex; background: #1a1a1a; border-radius: 10px; padding: 3px; margin-bottom: 12px; }
.seg-opt { flex: 1; text-align: center; padding: 6px; font-size: 12px; color: #aaa; border-radius: 8px; font-weight: 600; cursor: pointer; }
.seg-opt.active { background: #2a2a2a; color: #4ade80; }
```

- [ ] **Step 2: Create `EntryRow`**

Create `FoodTracking/Components/EntryRow.razor`:
```razor
<div class="entry">
    <div class="entry-head">
        <span class="entry-name">@Item.Name</span>
        @if (Item.Nutrients.TryGetValue("calories", out var kcal))
        {
            <span class="entry-kcal">@kcal.Value.ToString("0") kcal</span>
        }
    </div>
    <div class="entry-meta">@Item.Amount@Macros</div>
</div>

@code {
    [Parameter, EditorRequired] public FoodItem Item { get; set; } = default!;

    private string Macros
    {
        get
        {
            var parts = new List<string>();
            foreach (var key in new[] { "protein", "fat", "carbs" })
                if (Item.Nutrients.TryGetValue(key, out var v))
                    parts.Add($"{v.Value:0.#}{v.Unit} {key}");
            return parts.Count == 0 ? "" : " · " + string.Join(" · ", parts);
        }
    }
}
```

Create `FoodTracking/Components/EntryRow.razor.css`:
```css
.entry { background: #1a1a1a; border-radius: 10px; padding: 10px; margin-bottom: 6px; }
.entry-head { display: flex; justify-content: space-between; align-items: baseline; }
.entry-name { font-size: 13px; color: #eee; font-weight: 600; }
.entry-kcal { font-size: 12px; color: #4ade80; font-weight: 600; }
.entry-meta { font-size: 11px; color: #777; margin-top: 2px; }
```

- [ ] **Step 3: Implement Today page**

Replace `FoodTracking/Pages/Today.razor`:
```razor
@page "/"
@inject ProfileStateService State
@inject IStorageService Storage
@inject JsonExportService Export
@inject IJSRuntime JS
@implements IDisposable

<CascadingValue Value="@("Today")" Name="Title">
    @if (State.Active is null)
    {
        <p class="empty">No profiles yet. Go to <a href="profile">Profile</a> to create one.</p>
    }
    else
    {
        <DayWeekToggle Mode="@_mode" ModeChanged="OnModeChanged" />
        <PillsCalendar Selected="@State.Date" SelectedChanged="OnDatePicked" IsTargetMet="@IsDayMet" />

        <div class="summary">
            @foreach (var key in PinnedKeys())
            {
                var actual = _totals.GetValueOrDefault(key);
                var target = State.Active.Targets.GetValueOrDefault(key);
                <div class="sum-row">
                    <span class="sum-name">@NutrientUnitRegistry.DisplayFor(key)</span>
                    <span class="sum-val">
                        @(actual is null ? "0" : actual.Value.ToString("0.#"))@(target is null ? "" : $" / {target.Value:0.#}")
                        @(target?.Unit ?? actual?.Unit ?? "")
                    </span>
                </div>
                <div class="sum-bar">
                    <div class="sum-bar-fill" style="width:@(PercentFor(actual, target))%"></div>
                </div>
            }
        </div>

        <div class="actions">
            <button class="action paste" @onclick="OpenPaste">＋ Paste JSON</button>
            <button class="action copy" @onclick="CopyJson">↗ Copy JSON</button>
        </div>

        @if (_mode == "day")
        {
            @foreach (var item in _entry?.Items ?? new())
            {
                <EntryRow Item="item" />
            }
            @if ((_entry?.Items?.Count ?? 0) == 0)
            {
                <p class="empty">No entries yet for this day.</p>
            }
        }
        else
        {
            @foreach (var e in _weekEntries.OrderBy(e => e.Date))
            {
                <h3 class="day-header">@e.Date.ToString("ddd MMM d")</h3>
                @foreach (var item in e.Items)
                {
                    <EntryRow Item="item" />
                }
            }
            @if (_weekEntries.Count == 0)
            {
                <p class="empty">No entries this week.</p>
            }
        }

        <PasteJsonModal @ref="_modal" OnSaved="OnPasted" />
    }
</CascadingValue>

@code {
    private string _mode = "day";
    private FoodEntry? _entry;
    private List<FoodEntry> _weekEntries = new();
    private Dictionary<string, NutrientValue> _totals = new();
    private PasteJsonModal? _modal;

    protected override async Task OnInitializedAsync()
    {
        State.Changed += OnStateChanged;
        await Reload();
    }
    public void Dispose() => State.Changed -= OnStateChanged;
    private void OnStateChanged() => InvokeAsync(async () => { await Reload(); StateHasChanged(); });

    private async Task Reload()
    {
        if (State.Active is null) return;
        if (_mode == "day")
        {
            _entry = await Storage.GetEntryAsync(State.Active.Id, State.Date);
            _totals = TotalsCalculator.SumItems(_entry?.Items ?? new());
        }
        else
        {
            var (from, to) = WeekRange(State.Date);
            _weekEntries = await Storage.GetEntriesInRangeAsync(State.Active.Id, from, to);
            _totals = TotalsCalculator.SumDays(_weekEntries);
        }
    }

    private async Task OnModeChanged(string mode) { _mode = mode; await Reload(); }
    private async Task OnDatePicked(DateOnly d) { State.SetDate(d); await Reload(); }
    private async Task OnPasted() { await Reload(); StateHasChanged(); }

    private void OpenPaste() => _modal?.Open();

    private async Task CopyJson()
    {
        if (State.Active is null) return;
        string json;
        if (_mode == "day")
            json = Export.ExportDay(State.Active, State.Date, _entry);
        else
        {
            var (from, to) = WeekRange(State.Date);
            json = Export.ExportWeek(State.Active, from, to, _weekEntries);
        }
        await JS.InvokeVoidAsync("clipboardInterop.copy", json);
    }

    private IEnumerable<string> PinnedKeys() =>
        State.Active!.PinnedNutrients.Count == 0
            ? new[] { "calories", "protein", "carbs", "fat" }
            : State.Active.PinnedNutrients;

    private static int PercentFor(NutrientValue? a, NutrientValue? t)
    {
        if (a is null || t is null) return 0;
        try { return Math.Min(100, TotalsCalculator.Percent(a, t)); } catch { return 0; }
    }

    private bool IsDayMet(DateOnly _) => false; // Phase-2 enrichment; simple "all green" check could go here

    public static (DateOnly from, DateOnly to) WeekRange(DateOnly d)
    {
        var diff = ((int)d.DayOfWeek + 6) % 7; // Monday = 0
        var from = d.AddDays(-diff);
        return (from, from.AddDays(6));
    }
}
```

Create `FoodTracking/Pages/Today.razor.css`:
```css
.summary { background: #1a1a1a; border-radius: 12px; padding: 12px; margin-bottom: 12px; }
.sum-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px; }
.sum-name { font-size: 11px; color: #aaa; text-transform: uppercase; letter-spacing: 0.5px; }
.sum-val { font-size: 11px; color: #ddd; }
.sum-bar { width: 100%; height: 5px; background: #2a2a2a; border-radius: 3px; overflow: hidden; margin-bottom: 8px; }
.sum-bar-fill { height: 100%; background: #4ade80; border-radius: 3px; }
.actions { display: flex; gap: 8px; margin-bottom: 12px; }
.action { flex: 1; padding: 11px; border-radius: 11px; font-size: 13px; font-weight: 700; text-align: center; border: 0; cursor: pointer; }
.action.paste { background: linear-gradient(135deg, #4ade80, #22c55e); color: #0a0a0a; }
.action.copy { background: #2a2a2a; color: #4ade80; border: 1px solid #333; }
.empty { color: #777; text-align: center; padding: 24px 12px; font-size: 13px; }
.day-header { font-size: 12px; color: #888; margin: 14px 0 6px; text-transform: uppercase; letter-spacing: 1px; font-weight: 600; }
```

- [ ] **Step 4: Build (will fail because PasteJsonModal doesn't exist yet — that's OK, we add it next)**

Run: `dotnet build`
Expected: FAIL — `PasteJsonModal` not found. Continue to Task 14 to add it; Today page completion verified at end of Task 14.

- [ ] **Step 5: Commit (work-in-progress for Today)**

```bash
git add FoodTracking/Components/DayWeekToggle.razor* FoodTracking/Components/EntryRow.razor* FoodTracking/Pages/Today.razor*
git commit -m "feat: Today page (depends on PasteJsonModal — added next)"
```

---

## Task 14: PasteJsonModal

**Files:**
- Create: `FoodTracking/Components/PasteJsonModal.razor` + `.css`

- [ ] **Step 1: Implement modal**

Create `FoodTracking/Components/PasteJsonModal.razor`:
```razor
@inject JsonImportService Import
@inject ProfileResolver Resolver
@inject ProfileStateService State
@inject IStorageService Storage

@if (_open)
{
    <div class="backdrop" @onclick="Close">
        <div class="modal" @onclick:stopPropagation="true">
            <div class="head">
                <h3>Paste JSON</h3>
                <button class="close" @onclick="Close">✕</button>
            </div>

            @if (_stage == Stage.Edit)
            {
                <textarea @bind="_text" @bind:event="oninput" placeholder="Paste JSON from Claude here…"></textarea>
                @if (!string.IsNullOrEmpty(_error))
                {
                    <p class="error">@_error</p>
                }
                <div class="actions">
                    <button class="ghost" @onclick="() => _text = string.Empty">Clear</button>
                    <button class="primary" @onclick="OnSaveClicked" disabled="@string.IsNullOrWhiteSpace(_text)">Save</button>
                </div>
            }
            else if (_stage == Stage.ConfirmOther && _confirmProfile is not null)
            {
                <p>This JSON is for <strong>@_confirmProfile.Name</strong>, but you're viewing <strong>@(State.Active?.Name)</strong>.</p>
                <div class="actions">
                    <button class="ghost" @onclick="BackToEdit">Cancel</button>
                    <button class="primary" @onclick="ConfirmOther">Save to @_confirmProfile.Name</button>
                </div>
            }
            else if (_stage == Stage.UnknownProfile && _unknownSlug is not null)
            {
                <p>Profile <strong>"@_unknownSlug"</strong> doesn't exist. What would you like to do?</p>
                <div class="actions stack">
                    <button class="primary" @onclick="CreateNewProfile">Create new profile "@_unknownSlug"</button>
                    <select @bind="_assignTo">
                        <option value="">Assign to existing…</option>
                        @foreach (var p in State.Profiles)
                        {
                            <option value="@p.Id">@p.Name</option>
                        }
                    </select>
                    <button class="primary" @onclick="AssignToExisting" disabled="@string.IsNullOrEmpty(_assignTo)">Assign</button>
                    <button class="ghost" @onclick="BackToEdit">Cancel</button>
                </div>
            }
        </div>
    </div>
}

@code {
    [Parameter] public EventCallback OnSaved { get; set; }

    private enum Stage { Edit, ConfirmOther, UnknownProfile }

    private bool   _open;
    private string _text = "";
    private string? _error;
    private Stage  _stage = Stage.Edit;
    private ParsedJson? _parsed;
    private Profile? _confirmProfile;
    private string?  _unknownSlug;
    private string   _assignTo = "";

    public void Open()
    {
        _open = true; _text = ""; _error = null; _stage = Stage.Edit;
        _parsed = null; _confirmProfile = null; _unknownSlug = null; _assignTo = "";
        StateHasChanged();
    }

    public void Close() { _open = false; StateHasChanged(); }

    private async Task OnSaveClicked()
    {
        _error = null;
        try { _parsed = Import.Parse(_text); }
        catch (JsonImportException ex) { _error = ex.Message; return; }

        if (State.Active is null) { _error = "No active profile."; return; }
        var jsonProfile = _parsed switch
        {
            ParsedIntake i  => i.Profile,
            ParsedTargets t => t.Profile,
            _ => null
        };

        var resolution = Resolver.Resolve(jsonProfile, State.Active.Id, State.Profiles);
        switch (resolution)
        {
            case ResolveSaveTo s:
                await SaveTo(s.ProfileId);
                break;
            case ResolveNeedsConfirm c:
                _confirmProfile = c.OtherProfile;
                _stage = Stage.ConfirmOther;
                break;
            case ResolveNeedsCreateOrAssign u:
                _unknownSlug = u.Slug;
                _stage = Stage.UnknownProfile;
                break;
        }
    }

    private async Task ConfirmOther()
    {
        if (_confirmProfile is null) return;
        await State.SetActiveAsync(_confirmProfile.Id);
        await SaveTo(_confirmProfile.Id);
    }

    private void BackToEdit() => _stage = Stage.Edit;

    private async Task CreateNewProfile()
    {
        if (_unknownSlug is null) return;
        var newProfile = new Profile(
            Id: _unknownSlug,
            Name: char.ToUpperInvariant(_unknownSlug[0]) + _unknownSlug[1..],
            Color: "#4ade80",
            Targets: new(),
            PinnedNutrients: new(),
            CreatedAt: DateTime.UtcNow);
        await Storage.PutProfileAsync(newProfile);
        await State.ReloadProfilesAsync();
        await State.SetActiveAsync(newProfile.Id);
        await SaveTo(newProfile.Id);
    }

    private async Task AssignToExisting()
    {
        if (string.IsNullOrEmpty(_assignTo)) return;
        await SaveTo(_assignTo);
    }

    private async Task SaveTo(string profileId)
    {
        if (_parsed is ParsedIntake intake)
        {
            var date = intake.Date ?? State.Date;
            await Storage.AppendItemsAsync(profileId, date, intake.Items);
        }
        else if (_parsed is ParsedTargets targets)
        {
            var profile = State.Profiles.First(p => p.Id == profileId);
            var updated = profile with { Targets = targets.Targets };
            await Storage.PutProfileAsync(updated);
            await State.ReloadProfilesAsync();
        }
        Close();
        await OnSaved.InvokeAsync();
    }
}
```

Create `FoodTracking/Components/PasteJsonModal.razor.css`:
```css
.backdrop { position: fixed; inset: 0; background: rgba(0,0,0,0.7); z-index: 100; display: flex; align-items: flex-end; justify-content: center; }
.modal { background: #1a1a1a; border-radius: 16px 16px 0 0; padding: 16px; width: 100%; max-width: 480px; max-height: 80vh; overflow-y: auto; }
.head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px; }
.head h3 { margin: 0; font-size: 16px; color: #eee; }
.close { background: transparent; border: 0; color: #888; font-size: 18px; cursor: pointer; }
textarea { width: 100%; min-height: 220px; background: #111; border: 1px solid #333; border-radius: 10px; color: #eee; padding: 10px; font-family: ui-monospace, Menlo, monospace; font-size: 12px; box-sizing: border-box; }
.error { color: #f87171; font-size: 12px; margin: 8px 0 0; }
.actions { display: flex; gap: 8px; margin-top: 12px; }
.actions.stack { flex-direction: column; }
.actions button { padding: 11px 14px; border-radius: 10px; font-size: 13px; font-weight: 600; cursor: pointer; border: 0; }
.primary { background: #4ade80; color: #0a0a0a; }
.primary:disabled { opacity: 0.4; }
.ghost { background: #2a2a2a; color: #ccc; }
select { padding: 11px 14px; border-radius: 10px; background: #2a2a2a; color: #eee; border: 1px solid #333; font-size: 13px; }
```

- [ ] **Step 2: Build to verify (Today now compiles)**

Run: `dotnet build`
Expected: `Build succeeded.`

- [ ] **Step 3: Run all tests to verify nothing regressed**

Run: `dotnet test`
Expected: PASS (all tests from Tasks 1–7 + 12 still pass).

- [ ] **Step 4: Commit**

```bash
git add FoodTracking/Components/PasteJsonModal.razor*
git commit -m "feat: PasteJsonModal with profile-resolution flows"
```

---

## Task 15: Analytics page

**Files:**
- Replace: `FoodTracking/Pages/Analytics.razor` + `.css`

- [ ] **Step 1: Implement Analytics page**

Replace `FoodTracking/Pages/Analytics.razor`:
```razor
@page "/analytics"
@inject ProfileStateService State
@inject IStorageService Storage
@implements IDisposable

<CascadingValue Value="@("Analytics")" Name="Title">
    @if (State.Active is null)
    {
        <p class="empty">No profile selected.</p>
    }
    else
    {
        <DayWeekToggle Mode="@_mode" ModeChanged="OnModeChanged" />
        <PillsCalendar Selected="@State.Date" SelectedChanged="OnDatePicked" />

        @foreach (var category in new[] { NutrientCategory.Macros, NutrientCategory.Vitamins, NutrientCategory.Minerals, NutrientCategory.Other })
        {
            var keys = AllKeys().Where(k => NutrientUnitRegistry.CategoryFor(k) == category).ToList();
            if (keys.Count == 0) continue;
            <div class="cat">
                <div class="cat-head">@category.ToString()</div>
                @foreach (var key in keys)
                {
                    var actual = _totals.GetValueOrDefault(key);
                    var target = TargetFor(key);
                    var pct = (actual is not null && target is not null && target.Value > 0)
                        ? (int?)TotalsCalculator.Percent(actual, target)
                        : null;
                    var unit = target?.Unit ?? actual?.Unit ?? "";
                    var valueText = target is null
                        ? $"{actual?.Value:0.#} {unit}"
                        : $"{actual?.Value ?? 0:0.#} / {target.Value:0.#} {unit}";
                    <NutrientBar Name="@NutrientUnitRegistry.DisplayFor(key)"
                                 Value="@valueText"
                                 Percent="@pct" />
                }
            </div>
        }
    }
</CascadingValue>

@code {
    private string _mode = "day";
    private Dictionary<string, NutrientValue> _totals = new();

    protected override async Task OnInitializedAsync()
    {
        State.Changed += OnStateChanged;
        await Reload();
    }
    public void Dispose() => State.Changed -= OnStateChanged;
    private void OnStateChanged() => InvokeAsync(async () => { await Reload(); StateHasChanged(); });

    private async Task Reload()
    {
        if (State.Active is null) return;
        if (_mode == "day")
        {
            var entry = await Storage.GetEntryAsync(State.Active.Id, State.Date);
            _totals = TotalsCalculator.SumItems(entry?.Items ?? new());
        }
        else
        {
            var (from, to) = Pages.Today.WeekRange(State.Date);
            var entries = await Storage.GetEntriesInRangeAsync(State.Active.Id, from, to);
            _totals = TotalsCalculator.SumDays(entries);
        }
    }

    private async Task OnModeChanged(string m) { _mode = m; await Reload(); }
    private async Task OnDatePicked(DateOnly d) { State.SetDate(d); await Reload(); }

    private NutrientValue? TargetFor(string key)
    {
        var t = State.Active!.Targets.GetValueOrDefault(key);
        if (t is null) return null;
        return _mode == "week" ? new NutrientValue(t.Value * 7, t.Unit) : t;
    }

    private IEnumerable<string> AllKeys()
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in State.Active!.Targets.Keys) keys.Add(k);
        foreach (var k in _totals.Keys) keys.Add(k);
        return keys.OrderBy(k => k);
    }
}
```

Create `FoodTracking/Pages/Analytics.razor.css`:
```css
.cat { margin-bottom: 16px; }
.cat-head { font-size: 10px; color: #888; text-transform: uppercase; letter-spacing: 1px; margin-bottom: 8px; padding-bottom: 4px; border-bottom: 1px solid #222; }
.empty { color: #777; text-align: center; padding: 24px 12px; font-size: 13px; }
```

- [ ] **Step 2: Build**

Run: `dotnet build`
Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add FoodTracking/Pages/Analytics.razor*
git commit -m "feat: Analytics page with categorized nutrient bars"
```

---

## Task 16: Profile page (full)

**Files:**
- Replace: `FoodTracking/Pages/Profile.razor` + `.css`

- [ ] **Step 1: Implement Profile page**

Replace `FoodTracking/Pages/Profile.razor`:
```razor
@page "/profile"
@inject ProfileStateService State
@inject IStorageService Storage
@inject IJSRuntime JS
@implements IDisposable

<CascadingValue Value="@("Profile")" Name="Title">
    @if (State.Active is null)
    {
        <p class="empty">No profile yet.</p>
        <button class="primary" @onclick="CreateFirstProfile">Create "Patrick"</button>
    }
    else
    {
        <h2>@State.Active.Name</h2>

        <section>
            <h3>Targets</h3>
            @if (State.Active.Targets.Count == 0)
            {
                <p class="hint">No targets set. Paste a "targets" JSON from Claude or use the AI prompt below.</p>
            }
            else
            {
                <ul class="targets">
                    @foreach (var (key, val) in State.Active.Targets.OrderBy(kv => kv.Key))
                    {
                        <li>
                            <span>@NutrientUnitRegistry.DisplayFor(key)</span>
                            <span>@val.Value @val.Unit</span>
                        </li>
                    }
                </ul>
            }
            <button class="primary" @onclick="OpenPaste">＋ Paste targets JSON</button>
            <PasteJsonModal @ref="_modal" OnSaved="OnSaved" />
        </section>

        <section>
            <h3>Pinned nutrients</h3>
            <p class="hint">Up to 5 nutrients shown on the Today screen.</p>
            <div class="pin-grid">
                @foreach (var key in CandidateKeys())
                {
                    var pinned = State.Active.PinnedNutrients.Contains(key);
                    <button class="pin @(pinned ? "on" : "")" @onclick="() => TogglePin(key)" disabled="@(!pinned && State.Active.PinnedNutrients.Count >= 5)">
                        @NutrientUnitRegistry.DisplayFor(key)
                    </button>
                }
            </div>
        </section>

        <section>
            <h3>AI prompt for Claude</h3>
            <p class="hint">Paste this as the first message in a Claude conversation. Claude will then know exactly what JSON to emit.</p>
            <button class="primary" @onclick="CopyAiPrompt">📋 Copy AI prompt</button>
            @if (_promptCopied)
            {
                <p class="ok">Copied — paste into Claude.</p>
            }
        </section>

        <section>
            <h3>Profiles</h3>
            <ul class="profiles">
                @foreach (var p in State.Profiles)
                {
                    <li class="@(p.Id == State.Active.Id ? "active" : "")">
                        <span class="dot" style="background:@p.Color"></span>
                        <span class="name">@p.Name</span>
                        @if (p.Id != State.Active.Id)
                        {
                            <button class="ghost" @onclick="() => Switch(p.Id)">Switch</button>
                        }
                    </li>
                }
            </ul>
            <input @bind="_newProfileName" placeholder="New profile name…" />
            <button class="primary" @onclick="AddProfile" disabled="@string.IsNullOrWhiteSpace(_newProfileName)">＋ Add profile</button>
        </section>
    }
</CascadingValue>

@code {
    private PasteJsonModal? _modal;
    private string _newProfileName = "";
    private bool _promptCopied;

    protected override void OnInitialized() => State.Changed += Refresh;
    public void Dispose() => State.Changed -= Refresh;
    private void Refresh() => InvokeAsync(StateHasChanged);

    private async Task CreateFirstProfile()
    {
        var p = new Profile("patrick", "Patrick", "#4ade80", new(), new(), DateTime.UtcNow);
        await Storage.PutProfileAsync(p);
        await State.ReloadProfilesAsync();
        await State.SetActiveAsync(p.Id);
    }

    private void OpenPaste() => _modal?.Open();
    private async Task OnSaved() => await State.ReloadProfilesAsync();

    private IEnumerable<string> CandidateKeys()
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in State.Active!.Targets.Keys) keys.Add(k);
        // also surface common defaults so user can pin them even before targets exist
        foreach (var k in new[] { "calories", "protein", "carbs", "fat", "fiber" }) keys.Add(k);
        return keys.OrderBy(k => k);
    }

    private async Task TogglePin(string key)
    {
        var pinned = State.Active!.PinnedNutrients.ToList();
        if (pinned.Contains(key)) pinned.Remove(key);
        else if (pinned.Count < 5) pinned.Add(key);
        else return;
        var updated = State.Active with { PinnedNutrients = pinned };
        await Storage.PutProfileAsync(updated);
        await State.ReloadProfilesAsync();
    }

    private async Task CopyAiPrompt()
    {
        var prompt = AiPromptTemplate.Render(State.Active!.Id);
        await JS.InvokeVoidAsync("clipboardInterop.copy", prompt);
        _promptCopied = true;
        StateHasChanged();
        _ = Task.Delay(2000).ContinueWith(_ => InvokeAsync(() => { _promptCopied = false; StateHasChanged(); }));
    }

    private async Task Switch(string id) => await State.SetActiveAsync(id);

    private async Task AddProfile()
    {
        var slug = _newProfileName.Trim().ToLowerInvariant().Replace(' ', '_');
        if (string.IsNullOrEmpty(slug)) return;
        if (State.Profiles.Any(p => p.Id == slug)) { _newProfileName = ""; return; }
        var palette = new[] { "#4ade80", "#fbbf24", "#60a5fa", "#f472b6", "#a78bfa" };
        var color = palette[State.Profiles.Count % palette.Length];
        var p = new Profile(slug, _newProfileName.Trim(), color, new(), new(), DateTime.UtcNow);
        await Storage.PutProfileAsync(p);
        await State.ReloadProfilesAsync();
        _newProfileName = "";
    }
}
```

Create `FoodTracking/Pages/Profile.razor.css`:
```css
section { margin-bottom: 22px; }
h3 { font-size: 12px; color: #888; text-transform: uppercase; letter-spacing: 1px; margin: 12px 0 8px; }
.hint { color: #888; font-size: 12px; margin: 0 0 8px; }
.targets { list-style: none; padding: 0; margin: 0 0 8px; }
.targets li { display: flex; justify-content: space-between; padding: 7px 0; border-bottom: 1px solid #1f1f1f; font-size: 13px; }
.pin-grid { display: flex; flex-wrap: wrap; gap: 6px; }
.pin { background: #1a1a1a; color: #888; padding: 6px 12px; border-radius: 16px; border: 1px solid #2a2a2a; font-size: 12px; cursor: pointer; }
.pin.on { background: #4ade80; color: #0a0a0a; border-color: #4ade80; }
.profiles { list-style: none; padding: 0; margin: 0 0 8px; }
.profiles li { display: flex; align-items: center; gap: 10px; padding: 8px 0; }
.profiles .dot { width: 14px; height: 14px; border-radius: 50%; }
.profiles .name { flex: 1; }
.profiles .active .name { color: #4ade80; font-weight: 600; }
input[type=text], input { width: 100%; padding: 11px; background: #1a1a1a; border: 1px solid #2a2a2a; border-radius: 10px; color: #eee; font-size: 13px; box-sizing: border-box; margin-bottom: 6px; }
.primary { background: #4ade80; color: #0a0a0a; padding: 10px 14px; border-radius: 10px; font-weight: 700; border: 0; cursor: pointer; font-size: 13px; }
.primary:disabled { opacity: 0.4; }
.ghost { background: #2a2a2a; color: #ccc; padding: 6px 10px; border-radius: 8px; border: 0; cursor: pointer; font-size: 12px; }
.empty { color: #777; text-align: center; padding: 24px 12px; font-size: 13px; }
.ok { color: #4ade80; font-size: 12px; margin: 6px 0 0; }
```

- [ ] **Step 2: Build**

Run: `dotnet build`
Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add FoodTracking/Pages/Profile.razor*
git commit -m "feat: Profile page (targets, pins, AI prompt copy, profile management)"
```

---

## Task 17: First-run seeding

**Files:**
- Modify: `FoodTracking/Services/ProfileStateService.cs`

- [ ] **Step 1: Add seeding to `InitializeAsync`**

Modify `FoodTracking/Services/ProfileStateService.cs` — replace the `InitializeAsync` method body:
```csharp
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
```

- [ ] **Step 2: Build & run; manual smoke test**

Run: `dotnet run --project FoodTracking`

Open the URL. Verify:
1. Header shows "Today" + a profile switcher (now visible because seeded)
2. Tap the switcher → see Patrick / Lisa / Baby. Switching works.
3. Pills calendar shows ~14 days centered on today.
4. Bottom nav switches between Today / Analytics / Profile.
5. Profile screen shows the active profile, "No targets set" hint, and a Copy AI prompt button.

Press Ctrl+C to stop.

- [ ] **Step 3: Commit**

```bash
git add FoodTracking/Services/ProfileStateService.cs
git commit -m "feat: seed default Patrick/Lisa/Baby profiles on first run"
```

---

## Task 18: End-to-end smoke test (paste flows)

> No code changes. Manual verification of the full user journey.

- [ ] **Step 1: Run the app**

Run: `dotnet run --project FoodTracking`

- [ ] **Step 2: Set targets via paste**

Switch to "Patrick", go to Profile, tap **+ Paste targets JSON**, paste:
```json
{
  "type": "targets",
  "profile": "patrick",
  "targets": {
    "calories": { "value": 2200, "unit": "kcal" },
    "protein":  { "value": 150,  "unit": "g" },
    "carbs":    { "value": 220,  "unit": "g" },
    "fat":      { "value": 75,   "unit": "g" },
    "vitamin_d":{ "value": 20,   "unit": "mcg" },
    "iron":     { "value": 8,    "unit": "mg" }
  }
}
```

Click **Save**. Verify the targets list updates.

- [ ] **Step 3: Log food via paste**

Go to Today, tap **+ Paste JSON**, paste:
```json
{
  "type": "intake",
  "profile": "patrick",
  "items": [
    {
      "name": "Chicken breast, grilled",
      "amount": "200g",
      "nutrients": {
        "calories": { "value": 330, "unit": "kcal" },
        "protein":  { "value": 62,  "unit": "g" },
        "fat":      { "value": 7.5, "unit": "g" },
        "iron":     { "value": 0.7, "unit": "mg" }
      }
    }
  ]
}
```

Click **Save**. Verify:
- Summary bars update (Calories ~15%, Protein ~41%)
- Entry "Chicken breast, grilled" appears in the list
- Going to Analytics shows iron in Minerals section

- [ ] **Step 4: Test profile-mismatch flow**

While viewing Patrick, paste an intake with `"profile": "lisa"`. Verify the **"Save to Lisa?"** confirmation appears. Click Save → verify the active profile switches to Lisa and the data is saved there.

- [ ] **Step 5: Test unknown-profile flow**

Paste an intake with `"profile": "grandma"`. Verify the **"Profile 'grandma' doesn't exist"** dialog appears with **Create new profile** and **Assign to existing** options. Click "Create new profile 'grandma'" → verify a new profile is created and active.

- [ ] **Step 6: Test Copy JSON**

Back on Patrick, on Today screen, click **↗ Copy JSON**. Paste the clipboard somewhere (a notepad). Verify it's a `"day-summary"` JSON with profile/date/targets/totals/items.

- [ ] **Step 7: Test Copy AI prompt**

On Profile, click **📋 Copy AI prompt**. Paste somewhere. Verify it's the AI prompt template with `"patrick"` (or current profile) substituted in.

- [ ] **Step 8: Test Week mode**

Today screen → toggle **Week**. Verify entries from the current week are shown grouped by day. Click **↗ Copy JSON** → verify it's a `"week-summary"` shape with `from`/`to`/`days`.

- [ ] **Step 9: Run all unit tests one more time**

Run: `dotnet test`
Expected: PASS (all green).

- [ ] **Step 10: Commit (only if any fixes were needed during smoke test)**

If any bug was found and fixed during the smoke test:
```bash
git add -A
git commit -m "fix: <describe the issue found during smoke test>"
```

Otherwise no commit needed.

---

## Task 19: PWA polish — icons, manifest, mobile viewport

**Files:**
- Replace: `FoodTracking/wwwroot/manifest.webmanifest`
- Modify: `FoodTracking/wwwroot/index.html`
- Generate: `FoodTracking/wwwroot/icons/icon-192.png`, `icon-512.png`

- [ ] **Step 1: Update manifest**

Replace `FoodTracking/wwwroot/manifest.webmanifest`:
```json
{
  "name": "FoodTracking",
  "short_name": "FoodTracking",
  "id": "/",
  "start_url": "./",
  "display": "standalone",
  "background_color": "#0a0a0a",
  "theme_color": "#4ade80",
  "prefer_related_applications": false,
  "orientation": "portrait",
  "icons": [
    { "src": "icons/icon-192.png", "type": "image/png", "sizes": "192x192", "purpose": "any maskable" },
    { "src": "icons/icon-512.png", "type": "image/png", "sizes": "512x512", "purpose": "any maskable" }
  ]
}
```

- [ ] **Step 2: Generate icons**

Use any tool (online "favicon generator", or your design tool of choice) to create two solid-color PNGs with a stylized fork-and-leaf or "FT" mark:
- `FoodTracking/wwwroot/icons/icon-192.png` (192×192)
- `FoodTracking/wwwroot/icons/icon-512.png` (512×512)

A solid green (`#4ade80`) square with white "FT" text is a perfectly fine v1.

- [ ] **Step 3: Update index.html for mobile**

Modify `FoodTracking/wwwroot/index.html`:
- Ensure the `<meta name="viewport">` tag is `<meta name="viewport" content="width=device-width, initial-scale=1.0, viewport-fit=cover" />`
- Add inside `<head>`: `<meta name="theme-color" content="#4ade80" />`
- Add inside `<head>`: `<meta name="apple-mobile-web-app-capable" content="yes" />`
- Add inside `<head>`: `<meta name="apple-mobile-web-app-status-bar-style" content="black-translucent" />`
- Update `<title>` to `FoodTracking`

- [ ] **Step 4: Build & publish smoke test**

Run:
```bash
dotnet publish FoodTracking -c Release -o publish
```
Expected: `publish/wwwroot/` contains the static site.

Quick local serve test:
```bash
dotnet run --project FoodTracking -c Release
```
Open in mobile-emulator browser (Chrome DevTools → toggle device toolbar). Verify:
- Layout looks right at 375×667 (iPhone SE) and 390×844 (iPhone 14)
- Bottom nav doesn't overlap content
- Pills calendar scrolls horizontally without page scroll
- "Add to Home Screen" prompt appears or works manually (Chrome menu → Install)

- [ ] **Step 5: Commit**

```bash
git add FoodTracking/wwwroot/manifest.webmanifest FoodTracking/wwwroot/index.html FoodTracking/wwwroot/icons/
git commit -m "feat: PWA polish (manifest, icons, mobile viewport, theme color)"
```

---

## Task 20: Deploy to GitHub Pages + README

**Files:**
- Create: `.github/workflows/deploy.yml`
- Modify: `README.md`

- [ ] **Step 1: Create GitHub Actions workflow**

Create `.github/workflows/deploy.yml`:
```yaml
name: Deploy to GitHub Pages

on:
  push:
    branches: [main]
  workflow_dispatch:

permissions:
  contents: read
  pages: write
  id-token: write

jobs:
  build-deploy:
    runs-on: ubuntu-latest
    environment:
      name: github-pages
      url: ${{ steps.deployment.outputs.page_url }}
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: '9.0.x' }

      - name: Publish
        run: dotnet publish FoodTracking -c Release -o publish

      - name: Fix base href for GitHub Pages
        run: |
          REPO=$(echo "${{ github.repository }}" | cut -d'/' -f2)
          sed -i "s|<base href=\"/\" />|<base href=\"/$REPO/\" />|g" publish/wwwroot/index.html

      - name: Add 404.html (GitHub Pages SPA fallback)
        run: cp publish/wwwroot/index.html publish/wwwroot/404.html

      - uses: actions/upload-pages-artifact@v3
        with: { path: publish/wwwroot }

      - id: deployment
        uses: actions/deploy-pages@v4
```

- [ ] **Step 2: Update README with deploy + use instructions**

Replace `README.md`:
```markdown
# FoodTracking

Personal nutrient-tracking PWA. Three local profiles (Patrick, Lisa, Baby).
Paste JSON from Claude → app stores it. Copy JSON out → paste back to Claude
or send via WhatsApp for analysis.

See spec: [docs/superpowers/specs/2026-04-26-foodtracking-design.md](docs/superpowers/specs/2026-04-26-foodtracking-design.md)

## Run locally

```bash
dotnet run --project FoodTracking
```

Open the printed URL in your browser.

## Test

```bash
dotnet test
```

## Deploy to GitHub Pages

1. Create a public GitHub repo and push this code.
2. In repo Settings → Pages → set Source to **GitHub Actions**.
3. Push to `main`. The workflow at `.github/workflows/deploy.yml` builds and deploys.
4. Open the published URL on your phone (Chrome on Android, Safari on iOS).
5. Tap browser menu → **Add to Home Screen**. The app appears as a native-looking icon.

## Using it with Claude

1. Open the app → **Profile** → **📋 Copy AI prompt**.
2. Start a new Claude conversation, paste the prompt as the first message.
3. From then on, tell Claude what you ate. Claude returns JSON.
4. Copy the JSON, open the app, **+ Paste JSON** → Save.

To set targets: tell Claude your stats ("30yo male, 80kg, building muscle"), Claude returns a `"targets"` JSON, paste into Profile → **+ Paste targets JSON**.

To analyse: in the app, tap **↗ Copy JSON** to copy a day or week summary, paste back to Claude with "analyse this".

## Multi-person

Switch profiles via the top-right dropdown. Pasting a JSON with `"profile": "name"` will:
- Save normally if it matches the current profile
- Confirm "Save to <name>?" if it matches another existing profile
- Offer "Create new profile" or "Assign to existing" if the name is unknown
```

- [ ] **Step 3: Commit**

```bash
git add .github/workflows/deploy.yml README.md
git commit -m "chore: GitHub Pages deploy workflow + README usage docs"
```

- [ ] **Step 4: Final test run**

Run:
```bash
dotnet build
dotnet test
```
Expected: Build OK, all tests PASS.

---

## Self-Review

After all tasks complete, the implementer should verify:

**Spec coverage** (each spec section maps to at least one task):
- §1 Goal → entire plan
- §2 Non-goals → respected (no auth, no backend, no recipes, no trends)
- §3 Platform & Tech → Task 0 (project), Task 19 (PWA polish), Task 20 (deploy)
- §4 Profiles → Task 1 (model), Task 17 (seeding), Task 16 (management), Task 14 (auto-create)
- §5.1 Global header → Task 10 (MainLayout, ProfileSwitcher), Task 11 (PillsCalendar)
- §5.2 Today → Task 13
- §5.3 Analytics → Task 15
- §5.4 Profile → Task 16 (incl. Copy AI prompt)
- §5.5 Paste modal + profile-resolution → Task 14
- §6.1–6.4 JSON schemas → Task 4 (import), Task 5 (export)
- §6.5 AI prompt → Task 7 (template), Task 16 (Copy button)
- §7 Data model → Task 8 (IndexedDB stores)
- §8 Nutrient unit handling → Task 2 (registry)
- §9 Color rules → Task 12 (NutrientBar)
- §10 Project layout → matches as built across all tasks
- §11 Open questions → all flagged as deferred (no tasks needed)

**No placeholders:** Every step contains actual code or exact commands. No "TODO", "TBD", "implement later".

**Type consistency:** `Profile`, `FoodEntry`, `FoodItem`, `NutrientValue`, and `ParsedJson` shapes are defined once and used consistently. `ProfileStateService.SetActiveAsync`, `ReloadProfilesAsync`, and `SetDate` are referenced by their declared signatures throughout.

**Frequent commits:** Every task ends in a commit. ~20 commits total.

**TDD applied where it pays off:** Pure logic services (NutrientUnitRegistry, TotalsCalculator, JsonImportService, JsonExportService, ProfileResolver, AiPromptTemplate, NutrientBar.ColorClass) all test-first. UI shell, JS interop, and pages are manually smoke-tested at the end of their tasks.
