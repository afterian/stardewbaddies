# Stardew Baddies - instructions for Claude

Start every session by reading `docs/HANDOFF.md`. It holds the status, decisions, open items and next steps.

- **What:** a Stardew Valley SMAPI mod (C#, .NET 6, Stardew 1.6+). The concept is not written down yet: see the open items in `docs/HANDOFF.md` and ask the user before building features.
- **Source of truth:** `docs/design-plan.md` (design, once agreed) and `docs/decisions.md` (confirmed decisions log). Update `docs/decisions.md` and `docs/HANDOFF.md` status as work lands.
- **User:** first-time modder. Claude writes and tests the code; give the user short, exact steps for anything they must do on the PC or Steam Decks.
- **Testing:** game-independent logic lives in `src/StardewBaddies.Core` (no game references; a test enforces it) with xUnit tests in `tests/`: `dotnet test tests/StardewBaddies.Tests`. The SMAPI mod itself can only be built on the PC, where ModBuildConfig finds the game.
- **Deploy:** the mod pack loader lives in afterian/stardewmodmaster (`deploy/mods.json`). This mod reaches the Steam Decks once it has an entry there; don't add one without the user's go-ahead.
- **Art:** placeholders until PNGs appear in `artwork/exports/`; the build copies them to `assets/sprites/`.
