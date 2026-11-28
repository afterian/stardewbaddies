# Stardew Baddies - Handoff

Date: 2026-11-28. Status: **M0 done, M1 done with Mudmaw's production art (batch 01) wired in; waiting for the first in-game test on the PC.**

Living docs (source of truth, take precedence over the summaries in this folder):
- Design plan: [docs/design-plan.md](design-plan.md)
- Art list: [docs/art-asset-list.md](art-asset-list.md) (share this with the artist)
- Implementation plan: [docs/implementation-plan.md](implementation-plan.md)

## What exists

- `StardewBaddies.Core`: attack timeline, fairness rule (measured player speeds), stagger meter, phases, zone shapes and edge masks, the boss brain state machine, difficulty scaling, loot rolls, boss JSON loading and validation. Art timing (`Core/Art`: strip frame timing, beat-to-strip runs, art file validation). 43 tests.
- `StardewBaddies` (SMAPI): Mudmaw on mine floor 10 (`assets/bosses/mudmaw.json`). Seals the floor chest, wakes when you get close, belly-flop (tracking 3x3 circle), mud spit (three marked tiles), phase roar at 50% with three slimelets, stagger, recovery bonus damage, boss bar, drops (Mudmaw's Core, Elite Essence, slime), chest restored on kill, kill record with a respawn setting (`BossRespawn`: Daily, the play-test default, Weekly or Never). Mudmaw's body, slimelets and effects use the art in `artwork/exports` through `assets/art/mudmaw.json` (one-shot strips stretch over their beats so they stay in step at every difficulty; bosses without an art file keep the placeholder slime). Danger zones use the zone atlases (tracking, locked, strike, knockback, colour-blind hatching) over a fill that shows hold progress. The boss HUD (encounter banner, health and stagger bars) and the shared effects (hit spark, poise break, recovery glint, reward glint) use the shared-combat-01 art. Items are still placeholders; elite icons and elite-wake wait for elites (M3).
- Debug commands: `baddies`, `baddies_floor10`, `baddies_spawn mudmaw`, `baddies_boss hp <n>`, `baddies_boss reset`, `baddies_zones`.

## Building

- Tests: `dotnet test tests/StardewBaddies.Tests`.
- Mod on the PC: `dotnet build src/StardewBaddies/StardewBaddies.csproj` (ModBuildConfig finds the game and copies the mod to `Mods`).
- `artwork/exports/*.png` is copied into `src/StardewBaddies/assets/sprites/` (git-ignored) before each build; ModBuildConfig only packages the project's own `assets/` folder.
- The PC has no .NET SDK yet, so cloud sessions build play-test zips and copy them to `E:\Projects\stardewbaddies\release\`.
- Cloud sessions compile the mod against the game DLLs in `E:\Projects\stardewenergistics\.refs\game` with `-p:GamePath=<folder> -p:EnableModDeploy=false`.

## Decisions

See `docs/decisions.md`.

## Next steps

1. User plays the M1 checklist (implementation plan, Testing section) and reports what feels off.
2. M2: the rest of batch 1 (danger zone tiles, boss bar, items, trophy, Bogslosh Mace), the Bogslosh Mace and the recipe letter, settings menu (GMCM).
3. Add the mod to the Steam Deck pack (`deploy/mods.json` in afterian/stardewmodmaster) once the user says so.
