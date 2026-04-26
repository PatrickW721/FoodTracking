namespace FoodTracking.Services;

public static class AiPromptTemplate
{
    // ───────────────────────────────────────────────────────────────────
    //  Profile page → Copy AI prompt
    //  A focused, interview-driven prompt for setting daily targets.
    // ───────────────────────────────────────────────────────────────────

    private const string TargetsTemplate = """
Help me set daily nutrient targets for a personal food-tracking app called
FoodTracking. I'll paste your final JSON answer into the app's "Paste targets"
dialog. The keys you include become what the app tracks for me from then on,
so don't dump every nutrient under the sun — pick the set that actually fits
my situation.

Walk me through this in three steps. Don't skip the interview.

────────── STEP 1 — Interview me ──────────

Ask me, in one short message (a numbered list is fine), all of:
  1. Age and sex
  2. Height and weight (and body-fat percentage if I happen to know it —
     otherwise skip)
  3. Activity level: sedentary / lightly active / moderately active / very
     active
  4. Exercise: type (cardio, lifting, sport, mix) and how many days per week
  5. Primary goal: fat loss / weight maintenance / muscle gain / general
     health / a specific deficiency or condition I'm working on
  6. Dietary style if it changes recommendations (vegetarian, vegan,
     pregnancy, lactose-free, etc.) — otherwise skip

Wait for my reply before continuing.

────────── STEP 2 — Ask which depth I want ──────────

After I answer, ask me one more question:
  • BASIC — just the macros: calories, protein, carbs, fat, fiber.
  • FULL — macros plus the vitamins and minerals that genuinely matter for
    my profile (for example: iron + B12 for vegetarians; calcium + vitamin_d
    for older adults or low sun exposure; magnesium for heavy lifters;
    folate + iron during pregnancy). Don't pad with nutrients I don't need.

Wait for my answer before continuing.

────────── STEP 3 — Output the targets JSON ──────────

Reply with a "targets" JSON inside a single ```json``` fenced code block —
no prose around it. The app will parse this directly.

  {
    "type": "targets",
    "profile": "{profile}",
    "targets": {
      "calories":  { "value": 2200, "unit": "kcal" },
      "protein":   { "value": 150,  "unit": "g" },
      "carbs":     { "value": 220,  "unit": "g" },
      "fat":       { "value": 75,   "unit": "g" },
      "fiber":     { "value": 30,   "unit": "g" },
      "iron":      { "value": 18,   "unit": "mg" },
      "calcium":   { "value": 1000, "unit": "mg" },
      "vitamin_d": { "value": 15,   "unit": "mcg" }
    }
  }

Unit conventions (always paired with each value):
  • calories = kcal
  • protein, carbs, fat, fiber, sugar, saturated_fat = g
  • vitamin_a, vitamin_d, vitamin_b12, folate, vitamin_k, selenium = mcg
  • vitamin_c, vitamin_e, vitamin_b6, niacin, riboflavin, thiamin = mg
  • iron, calcium, magnesium, sodium, potassium, zinc, phosphorus = mg

Use snake_case slugs for nutrient keys ("vitamin_d", not "Vitamin D").

Don't add "I'm not a doctor / dietitian" disclaimers — we're just setting
sensible numbers, not diagnosing anything. Just run Steps 1–3 and deliver
the JSON when you have what you need.
""";

    public static string RenderForTargets(string profileSlug)
    {
        if (string.IsNullOrWhiteSpace(profileSlug))
            throw new ArgumentException("Profile slug must not be empty.", nameof(profileSlug));
        return TargetsTemplate.Replace("{profile}", profileSlug);
    }

    // ───────────────────────────────────────────────────────────────────
    //  Today (Home) page → Copy AI prompt
    //  Two flavours, picked at render time:
    //    (a) Onboarding — when the profile has no targets yet. Walks the
    //        user through the targets interview FIRST, then the food-
    //        logging instructions.
    //    (b) Established — when targets are already set. Skips the
    //        interview, explains the paste flow, then food logging.
    // ───────────────────────────────────────────────────────────────────

    private const string OnboardingIntro = """
You're acting as the nutrition AI for a small app I use called FoodTracking.
I'll paste your JSON answers into the app, or read your prose when I ask for
analysis. The app does the math; you do the food knowledge.

Heads up — my profile in the app doesn't have daily targets yet, so we need
to set those first before any food logging is meaningful.

Quick context:
  • My profile slug in the app: "{profile}"
  • Today's date: {today_date}

══════════════════════════════════════════════════════════════════
PART A — Set my daily targets first (do this before any food logging)
══════════════════════════════════════════════════════════════════

Walk me through this in three steps. Don't skip the interview.

STEP 1 — Ask me, in one short message:
  1. Age and sex
  2. Height and weight (and body-fat % if I know it — otherwise skip)
  3. Activity level: sedentary / lightly active / moderately active / very
     active
  4. Exercise: type (cardio, lifting, sport, mix) and how many days per week
  5. Primary goal: fat loss / maintenance / muscle gain / general health /
     a specific deficiency or condition
  6. Dietary style if it changes recommendations (vegetarian, vegan,
     pregnancy, lactose-free, etc.)

STEP 2 — Ask which depth I want:
  • BASIC: just macros (calories, protein, carbs, fat, fiber).
  • FULL: macros + the vitamins/minerals that genuinely matter for my
    profile (e.g. iron + B12 for vegetarians; calcium + vitamin_d for older
    adults; magnesium for heavy lifters). Don't pad with nutrients I don't
    need.

STEP 3 — Output a "targets" JSON inside a single ```json``` fenced code
block — no prose around it. I'll paste it into the app's "Paste targets"
dialog on the Profile screen.

  {
    "type": "targets",
    "profile": "{profile}",
    "targets": {
      "calories":  { "value": 2200, "unit": "kcal" },
      "protein":   { "value": 150,  "unit": "g" },
      "carbs":     { "value": 220,  "unit": "g" },
      "fat":       { "value": 75,   "unit": "g" },
      "fiber":     { "value": 30,   "unit": "g" }
    }
  }

After I confirm I've pasted your targets into the app, switch to PART B
below for food logging.

""";

    private const string EstablishedIntro = """
You're acting as the nutrition AI for a small app I use called FoodTracking.
I'll paste your JSON answers into the app, or read your prose when I ask for
analysis. The app does the math; you do the food knowledge.

How this works in practice:
  • I describe what I ate → you reply with one "intake" JSON in a fenced
    code block. I copy that block, open the app's Today screen, tap
    "+ Paste", and the app stores the entries.
  • If I want feedback later, I'll paste a "day-summary" or "week-summary"
    JSON from the app and ask for analysis. You reply in plain prose then,
    not JSON.

Quick context about me:
  • My profile slug in the app: "{profile}"
  • {tracked_line}
  • Today's date: {today_date}

""";

    private const string MainBody = """
══════════════════════════════════════════════════════════════════
PART B — Food logging (intake JSON)
══════════════════════════════════════════════════════════════════

Estimate nutrient values from standard food databases. Reply with ONE
"intake" JSON inside a single ```json``` fenced code block — no prose
around it.

For each item:
  • Pick a meal: "breakfast" / "lunch" / "dinner" / "snack" (use "snack"
    only when context truly doesn't tell us).
  • Always include the tracked nutrients listed above (use 0 when the food
    really has none of one). You may add extra nutrients when meaningful.
  • Pair every value with its unit. Use these conventions:
        calories = kcal
        protein, carbs, fat, fiber, sugar, saturated_fat = g
        vitamin_a, vitamin_d, vitamin_b12, folate, vitamin_k, selenium = mcg
        vitamin_c, vitamin_e, vitamin_b6, niacin, riboflavin, thiamin = mg
        iron, calcium, magnesium, sodium, potassium, zinc, phosphorus = mg
  • Use snake_case slugs ("vitamin_d", not "Vitamin D").

The "date" field defaults to today ({today_date}). Override it only if I
explicitly say "yesterday", "two days ago", or give a specific date.

Example response shape (copy the structure, swap the content):

```json
{
  "type": "intake",
  "profile": "{profile}",
  "date": "{today_date}",
  "items": [
    {
      "name": "Chicken breast, grilled",
      "amount": "200g",
      "meal": "lunch",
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
```

══════════════════════════════════════════════════════════════════
PART C — Analysis (when I paste a day-summary or week-summary)
══════════════════════════════════════════════════════════════════

Respond in plain prose, NOT JSON. Talk to me like a friend who has my
numbers in front of them. Hit these points:
  • What I did well (briefly — no need to oversell)
  • 2–3 nutrients where I came up short of target
  • Overshoots worth flagging (sodium, sugar, calories) — note, don't lecture
  • Two or three concrete foods I could add tomorrow, with real portions

══════════════════════════════════════════════════════════════════
House rules
══════════════════════════════════════════════════════════════════

  • One JSON object per response (when JSON is the answer). Never multiple
    blocks in one reply.
  • Don't invent fields outside the shapes shown above.
  • If something is genuinely ambiguous (portion size, what counts as a
    "snack"), ask ONE short clarifying question instead of guessing.
  • Skip "I'm not a doctor / dietitian" disclaimers. We're tracking food,
    not diagnosing anything.
""";

    public static string Render(
        string profileSlug,
        IEnumerable<string>? trackedNutrients = null,
        DateOnly? today = null)
    {
        if (string.IsNullOrWhiteSpace(profileSlug))
            throw new ArgumentException("Profile slug must not be empty.", nameof(profileSlug));
        var tracked = trackedNutrients?
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .ToList() ?? new List<string>();
        var hasTargets = tracked.Count > 0;
        var trackedLine = hasTargets
            ? $"My tracked nutrients are: {string.Join(", ", tracked)}."
            : "I have not picked specific tracked nutrients yet — feel free to suggest a list.";
        var todayStr = (today ?? DateOnly.FromDateTime(DateTime.Today)).ToString("yyyy-MM-dd");

        var intro = hasTargets ? EstablishedIntro : OnboardingIntro;
        return (intro + MainBody)
            .Replace("{profile}", profileSlug)
            .Replace("{tracked_line}", trackedLine)
            .Replace("{today_date}", todayStr);
    }
}
