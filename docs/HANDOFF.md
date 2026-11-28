# Stardew Baddies - Handoff

Date: 2026-11-28. Status: **M0 done, M1 code done, waiting for the first in-game test on the PC.**

Living docs (source of truth, take precedence over the summaries in this folder):
- Design plan: https://claude.ai/artifact/Js9jk6szMgmk6fLYu1H4aP
- Art list: https://claude.ai/artifact/1fmPfn9h9FJnYQd8jFkGVB
- Implementation plan: https://claude.ai/artifact/EueB8rz4W2nauukWnjAbip

## What exists

- `StardewBaddies.Core`: attack timeline, fairness rule (measured player speeds), stagger meter, phases, zone shapes and edge masks, the boss brain state machine, difficulty scaling, loot rolls, boss JSON loading and validation. 37 tests.
- `StardewBaddies` (SMAPI): Mudmaw on mine floor 10 (`assets/bosses/mudmaw.json`). Seals the floor chest, wakes when you get close, belly-flop (tracking 3x3 circle), mud spit (three marked tiles), phase roar at 50% with three slimelets, stagger, recovery bonus damage, boss bar, drops (Mudmaw's Core, Elite Essence, slime), chest restored on kill, kill record with weekly respawn. Placeholder visuals only.
- Debug commands: `baddies`, `baddies_floor10`, `baddies_spawn mudmaw`, `baddies_boss hp <n>`, `baddies_boss reset`, `baddies_zones`.

## Building

- Tests: `dotnet test tests/StardewBaddies.Tests`.
- Mod on the PC: `dotnet build src/StardewBaddies/StardewBaddies.csproj` (ModBuildConfig finds the game and copies the mod to `Mods`).
- Cloud sessions compile the mod against the game DLLs in `E:\Projects\stardewenergistics\.refs\game` with `-p:GamePath=<folder> -p:EnableModDeploy=false`.

## Decisions

See `docs/decisions.md`.

## Next steps

1. User plays the M1 checklist (implementation plan, Testing section) and reports what feels off.
2. M2: hook up batch 1 art, Bogslosh Mace and the recipe letter, settings menu (GMCM).
3. Add the mod to the Steam Deck pack (`deploy/mods.json` in afterian/stardewmodmaster) once the user says so.
