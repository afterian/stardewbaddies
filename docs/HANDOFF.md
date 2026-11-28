# Stardew Baddies - Handoff

Date: 2026-11-28. Status: **scaffold only.** A hello-world SMAPI mod (`src/StardewBaddies/`) that loads, logs its version and adds a `baddies` console command; a game-independent `StardewBaddies.Core` library; xUnit tests and CI. Layout copied from afterian/stardewenergistics.

## Read these, in order

1. `docs/HANDOFF.md`: this file.
2. `docs/design-plan.md`: the design, once agreed.
3. `docs/decisions.md`: confirmed decisions and open questions.

## Open items

- [ ] **Concept:** what "Baddies" is about (new enemies? characters? a combat or farm-defence mechanic?). Ask the user, then write `docs/design-plan.md`.
- [ ] **Mod pack:** add `StardewBaddies` to `deploy/mods.json` in afterian/stardewmodmaster so the PC watcher builds it and the Decks install it. Needs the user's go-ahead.
- [ ] **First in-game load** on the PC: `dotnet build src/StardewBaddies/StardewBaddies.csproj`, start through SMAPI, run `baddies`.

## Next steps

1. Agree the concept with the user and write the design plan.
2. Put rules that don't need the game in `StardewBaddies.Core`, with tests.
3. Build the game side in `src/StardewBaddies/`.
