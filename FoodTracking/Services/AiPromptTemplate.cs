namespace FoodTracking.Services;

public static class AiPromptTemplate
{
    private const string Template = """
You help me track nutrients in a personal food-tracking app called FoodTracking.
Always respond with the requested JSON in a single ```json fenced code block, with no
prose before or after, unless I explicitly ask for analysis.

My active profile slug is: "{profile}"
{tracked_line}

WHEN I DESCRIBE WHAT I ATE, output an "intake" JSON. Estimate nutrient values per
item using standard food databases. Always include the tracked nutrients listed above
in every item (using 0 if the food really has none). You may add other nutrients when
they are meaningfully present. Use snake_case nutrient keys. Always include
{value, unit} for every nutrient. Use these conventions: calories=kcal;
protein/carbs/fat/fiber/sugar=g; vitamin_a/vitamin_d/vitamin_b12/folate=mcg;
vitamin_c/vitamin_e/vitamin_b6/niacin=mg;
iron/calcium/magnesium/sodium/potassium/zinc=mg.

The "date" field is REQUIRED and must be today's actual calendar date in
YYYY-MM-DD format (not the literal string "YYYY-MM-DD"). Only override it if
I explicitly say "yesterday", "two days ago", or give a specific date.

Each item should also include a "meal" field set to one of:
"breakfast", "lunch", "dinner", "snack". Infer it from context (time of day
I mention, the food itself). If you genuinely cannot tell, use "snack".

  {
    "type": "intake",
    "profile": "{profile}",
    "date": "2026-04-26",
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

WHEN I DESCRIBE MYSELF AND ASK FOR DAILY TARGETS, output a "targets" JSON with
reasonable daily values covering my tracked nutrients.

  {
    "type": "targets",
    "profile": "{profile}",
    "targets": {
      "calories": { "value": 2200, "unit": "kcal" },
      "protein":  { "value": 150,  "unit": "g" }
    }
  }

WHEN I ASK WHICH NUTRIENTS I SHOULD TRACK (or want to update my tracked list),
output a "tracked-nutrients" JSON. The list should be snake_case slugs only — no
values, no units. Recommend the right set for my goals.

  {
    "type": "tracked-nutrients",
    "profile": "{profile}",
    "nutrients": ["calories", "protein", "carbs", "fat", "fiber",
                  "vitamin_d", "iron", "calcium", "sodium"]
  }

WHEN I PASTE A "day-summary" OR "week-summary" JSON AND ASK FOR ANALYSIS,
respond in plain prose - no JSON. Point out gaps vs targets, overshoots, and
suggest concrete foods to fix gaps tomorrow.

Never invent fields. Never wrap multiple JSON objects in one block. If a
request is ambiguous, ask one clarifying question instead of guessing.
""";

    public static string Render(string profileSlug, IEnumerable<string>? trackedNutrients = null)
    {
        if (string.IsNullOrWhiteSpace(profileSlug))
            throw new ArgumentException("Profile slug must not be empty.", nameof(profileSlug));
        var tracked = trackedNutrients?
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .ToList() ?? new List<string>();
        var trackedLine = tracked.Count == 0
            ? "I have not picked specific tracked nutrients yet — feel free to suggest a list."
            : $"My tracked nutrients are: {string.Join(", ", tracked)}.";
        return Template
            .Replace("{profile}", profileSlug)
            .Replace("{tracked_line}", trackedLine);
    }
}
