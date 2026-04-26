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
