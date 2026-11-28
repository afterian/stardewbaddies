# Stardew Baddies - Handoff

Date: 2026-11-28. Status: **M0 done, M1 done with Mudmaw's production art (batch 01) wired in; waiting for the first in-game test on the PC.**

Living docs (source of truth, take precedence over the summaries in this folder):
- Design plan: [docs/design-plan.md](design-plan.md)
- Art list: [docs/art-asset-list.md](art-asset-list.md) (share this with the artist)
- Implementation plan: [docs/implementation-plan.md](implementation-plan.md)

## What exists

- `StardewBaddies.Core`: attack timeline, fairness rule (measured player speeds), stagger meter, phases, zone shapes and edge masks, the boss brain state machine, difficulty scaling, loot rolls, boss JSON loading and validation. Art timing (`Core/Art`: strip frame timing, beat-to-strip runs, art file validation). 43 tests.
- `StardewBaddies` (SMAPI): Mudmaw on mine floor 10 (`assets/bosses/mudmaw.json`). Seals the floor chest, wakes when you get close, belly-flop (tracking 3x3 circle), mud spit (three marked tiles), phase roar at 50% with three slimelets, stagger, recovery bonus damage, boss bar, drops (Mudmaw's Core, Elite Essence, slime), chest restored on kill, kill record with a respawn setting (`BossRespawn`: Daily, the play-test default, Weekly or Never). Mudmaw's body, slimelets and effects use the art in `artwork/exports` through `assets/art/mudmaw.json` (one-shot strips stretch over their beats so they stay in step at every difficulty; bosses without an art file keep the placeholder slime). Danger zones use the zone atlases (tracking, locked, strike, knockback, colour-blind hatching) over a fill that shows hold progress. The boss HUD (encounter banner, health and stagger bars) and the shared effects (hit spark, poise break, recovery glint, reward glint) use the shared-combat-01 art. Items are still placeholders; elite icons and elite-wake wait for elites (M3).
- Rewards (`assets/rewards/<boss>.json`): every boss has a wall trophy (painting furniture), a weapon, boots and a hat, crafted from its trophy. The first kill teaches the recipes (synced to farmhands with a mod message) and Marlon's letter lists them next morning; saves that beat Mudmaw before rewards existed get them on the next day start. Bogslosh Mace hits splat mud and halve a monster's speed for 2.5 s (`Patches/WeaponPatches.cs`). Missing item art uses code-drawn stand-ins in `assets/placeholders` (`tools/make_placeholders.py`); a PNG with the same name in `artwork/exports` replaces it at the next build.
- Bartholomew, the first world boss (`assets/bosses/bartholomew.json`, art from `tools/build_bartholomew_art.py`, which reads the production-02 and deeper-02b manifests): front and side strips (mirrored left), antlers and nest drawn as part layers at each frame's head point. Three acts: Act 1 (100-60%) antler charge, belly flop, bellow; Act 2 (60-25%, enraged) double charge (`FollowUp` into `charge-back`), antler sweep (`Arc` zone, needs an antler), mud wallow (open while rolling, mud patches that slow), belly-flop splashes slow; Act 3 (25-0%, exhausted) sits for 3 s after every second attack (`PhaseDef.RestEvery`) and does the Big Flop once at 10% (`ForceAtHealth`), then lies on his back for 5 s. Tricks: a charge that meets a tree, stump or boulder stops there and he's stuck for 4 s (a `Holds.StuckTree` hold; antlers exposed); fruit on the ground or a Smelly Lure distracts him once per act (sniff, walk, eat: `LureDef`); a Snare holds any world boss 3 s once per act. Gerald's "!" pops over the nest at each attack start while the nest is intact (`ArtDef.Alert`), and he flies off when it breaks. Holds are `BossState.Held` with a kind synced in modData; ground marks (mud, snare, lure) sync as `KeyMarks`. The kit items live in `assets/rewards/bartholomew.json` and are used through `Bosses/HuntersKit.cs`; slows go through `Bosses/PlayerEffects.cs` (a buff, sent to farmhands by message). Not built yet: moving to a second spot (the river bank) at Act 2.
- World boss days (`Bosses/WorldBossManager.cs`): after mine floor 40, each evening may roll one for tomorrow (`WorldBossFrequency`, about twice a season on Normal; not on festival days). Everyone gets Lewis's sighting letter, the boss grazes in Cindersap with a trail of hoofprints, twigs and a nibbled bush to the north of it, and it's removed before saving.
- Not done yet for world bosses: relocation when hurt, the TV mention, villagers staying in, the wanted doodle on the letter, the enraged steam and exhausted drool effects, the Moosebreaker's antler-charge special attack.
- Debug commands: `baddies`, `baddies_floor10`, `baddies_spawn <boss>`, `baddies_boss hp <n>`, `baddies_boss reset`, `baddies_zones`, `baddies_world [boss] [tomorrow]` (brings a world boss out today and warps you to it, or schedules it with the letter), `baddies_rewards [boss]` (learn its recipes and get every reward item).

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
