# Stardew Baddies - Implementation plan

This file is the full, shareable copy. Open it on GitHub or in `E:\Projects\stardewbaddies\docs\`. The Claude Docs version is a private working copy, so share this file instead.

Last updated 2026-11-28 by afterian.

## Approach

We build the shared combat framework and one complete boss, Mudmaw on mine floor 10, before anything else. Every later boss, elite and world boss reuses the same parts. Design: [design plan](design-plan.md). Art: [art list](art-asset-list.md).

**Key technical choices**

1. **Bosses are vanilla monsters underneath.** Mudmaw is a vanilla `GreenSlime` tagged in its `modData`. Our code takes over its movement, attacks and drawing through Harmony patches. A custom monster class would break multiplayer for farmhands and could break saves, so we avoid it.
2. **The host runs the fight.** All AI, attack timing and damage run on the host only. The boss's state (which attack, which beat, when it started) goes into `modData`, which the game syncs, so farmhands draw the same poses and danger zones.
3. **Attacks are data.** Each attack is a JSON entry: beats (wind-up, hold, strike, recovery) in milliseconds, a zone shape, damage, and what the zone does (track then lock, fixed). A unit test checks every attack against the fairness rule.
4. **Timing and rules live in Core.** The beat timeline, the fairness check, the stagger meter, phase thresholds, difficulty scaling and drop rolls are plain C# in `StardewBaddies.Core`, tested without the game.
5. **Art never blocks code.** Missing sprites fall back to a tinted, scaled vanilla slime, and zones are drawn as plain coloured tiles until `zone-danger.png` exists.
6. **Measured numbers.** From the game code: walk speed 5 px a frame (about 5 tiles a second), 2 px a frame while swinging, and 1.2 s of invincibility after a hit. These go into Core as constants used by the fairness test.

## Code layout

**`src/StardewBaddies.Core/` (no game references, fully tested)**

| Folder | Contents |
| --- | --- |
| `Combat/` | `AttackDef` (beats, zone, damage), `AttackTimeline` (which beat at time t), `FairnessRule` (escape time check using the measured speeds), `StaggerMeter`, `PhaseTable` |
| `Zones/` | `ZoneShape` (circle, ring, line, cone, cross), tile rasterising, edge masks for the zone art |
| `Bosses/` | `BossDef` (stats, attacks, phases, drops), `BossBrain` (picks the next attack from range and phase; a pure state machine stepped by elapsed ms) |
| `Scaling/` | `Difficulty` (Relaxed, Normal, Souls multipliers), multiplayer health scaling |
| `Loot/` | Drop tables and rolls with a seeded random |
| `Data/` | Loading and validating boss JSON |

**`src/StardewBaddies/` (the SMAPI mod)**

| File or folder | Contents |
| --- | --- |
| `ModEntry.cs` | Wires everything up |
| `assets/bosses/mudmaw.json` | Mudmaw's stats, attacks and phases |
| `Bosses/BossRegistry.cs` | Loads boss data; finds live bosses by `modData` tag |
| `Bosses/BossController.cs` | Host-side: steps `BossBrain`, moves the monster, applies damage in zones, spawns adds and projectiles, writes state to `modData` |
| `Bosses/MineBossSpawner.cs` | On entering floor 10 (later 20 ... 120): spawns the boss if due, seals the chest, restores it on kill |
| `Patches/SlimePatches.cs` | Harmony: skip vanilla AI for tagged slimes, block the vanilla big-slime split, feed hits to the stagger meter |
| `Rendering/TelegraphRenderer.cs` | Draws danger zones on the ground from the synced state |
| `Rendering/BossRenderer.cs` | Draws the boss sprite strips, or the placeholder |
| `UI/BossBar.cs` | Health and stagger bar, name banner |
| `Content/ItemInjector.cs` | Adds Mudmaw's Core, Elite Essence, Bogslosh Mace and its recipe to the game data |
| `DebugCommands.cs` | Console commands for testing (below) |

## Mudmaw: the floor 10 fight

A two-minute lesson in the rhythm: see the mark, step out, hit it while it's stuck, step back. Times below are at Normal; Relaxed (the default) holds 1.5x longer.

**Stats (Relaxed):** 900 health (raised from 180 after the first play-test on 2026-11-28, where he died far too soon, then halved the same day because he is the first boss and should stay easy), contact damage 5, stagger after about 12 hits. Players at floor 10 have about 100 health, so three belly-flops in a row are needed to pass out.

**Flow**

1. The player arrives on floor 10. The chest is gone, replaced by a sealed-mud mound. Mudmaw sleeps in the open middle of the room.
2. Walking within 6 tiles wakes it: name banner, boss bar, short wake animation (1.2 s, harmless).
3. Between attacks it hops slowly toward the player (contact damage only) and pauses 1 s, so there is always breathing room.
4. It picks an attack: Mud spit if the player is more than 5 tiles away, otherwise Belly-flop, never the same one three times running.
5. At 50% health: phase roar (1.5 s, invulnerable, pushes players back), three slimelets hop out, and attacks come a little quicker (Normal and Souls only).
6. On death: deflates into a puddle, drops Mudmaw's Core and 1-2 Elite Essence, the mud mound pops and the vanilla chest reappears. First kill also sends a letter the next morning with the Bogslosh Mace recipe.
7. Leaving the floor resets the fight. After the first kill, Mudmaw returns in a later week (setting).

| Attack | Zone | Wind-up | Hold | Strike | Recovery | Damage |
| --- | --- | --- | --- | --- | --- | --- |
| Belly-flop | Circle, 3 x 3 tiles; follows the player for 0.8 s, then locks | 500 ms | 0.8 s tracking + 1.0 s locked | 200 ms | 1.5 s, stuck in mud, takes +25% | 15 |
| Mud spit | 3 single tiles: one on the player, two nearby | 400 ms | 700 ms | 300 ms | 0.9 s | 8 each |
| Phase roar | Push-back ring, 2 tiles | 300 ms | 1.2 s | 0 ms | 0.5 s | 0, knockback only |

**Fairness check.** After a zone locks, a player standing at its centre must be able to walk out: 0.35 s reaction, up to 0.4 s at swing speed (2 px a frame), then 5 px a frame. For the belly-flop that needs 0.89 s; the locked hold gives 1.0 s at Normal and 1.5 s at Relaxed.

## Milestones

Each milestone ends with a build you can play. Art batches run in parallel; code uses placeholders until each batch lands.

| Milestone | Ships | Done when | Art needed |
| --- | --- | --- | --- |
| **M0 Framework core** (now) | Core: attack timeline, fairness rule, stagger meter, phases, difficulty, zone shapes, boss brain, Mudmaw data; tests | Tests pass in CI; every attack passes the fairness test | None |
| **M1 Mudmaw playable** (now) | Floor 10 spawn, sealed chest, host AI, danger zones, boss bar, slimelets, trophy drop, chest restore, debug commands | You beat Mudmaw on the PC with placeholders | None (placeholders) |
| **M2 Mudmaw finished** | Real sprites, Bogslosh Mace and recipe letter, Elite Essence, weekly respawn, settings menu | Fight with real art on PC and Decks | Batch 1 (45 files) |
| **M3 Elites** (built 2026-11-30) | Affix framework, 10 affixes (Volatile, Bulwark, Brutal, Swift, Molten, Frost, Vampiric, Splitter, Warded, Summoner), retints, effects, icons, depth tables, rares with names and minions | Elites appear at the listed rates | [elite-art-list.md](elite-art-list.md) |
| **M4 Elite packs** | Champion packs, remaining affixes (Rockwall, Pinning, Lobber, Lantern, Blight, Mirror), Danger levels | A pack fight feels distinct from a lone elite | Remaining affix effects |
| **M5 Mine bosses 20-40** | Rootmother, Rustvow, Rimeback; combos and delayed strikes | Each boss passes fairness tests and a play test | Boss batches 2-4 |
| **M6 World boss framework** | Warning mail, clues, breakable parts, moods, relocation, day-end cleanup; Bartholomew first | Bartholomew fight in Cindersap, save stays clean | Bartholomew batch |
| **M7 The rest** | Mine bosses 50-120, other world bosses, Skull Cavern ideas, Danger levels | Content complete | Remaining batches |

## Testing

**Unit tests (CI, no game):** beat timeline edges, fairness for every attack in every boss file at every difficulty, stagger fill and decay, phase thresholds firing once, zone rasterising and edge masks, brain choices by range, drop rolls with a fixed seed, and boss JSON validation.

**Debug commands (SMAPI console):**

- `baddies` shows version and status
- `baddies_floor10` warps you to mine floor 10 with the boss reset
- `baddies_spawn mudmaw` spawns Mudmaw next to you in any mine floor
- `baddies_boss hp <n>` sets the live boss's health (to test phase 2 or the kill fast)
- `baddies_boss reset` clears the kill record so Mudmaw comes back
- `baddies_zones` toggles a debug overlay of zone tiles and timers

**In-game checklist for M1 (on the PC):**

- [ ] Floor 10: chest is sealed, Mudmaw is asleep in the middle
- [ ] Walking close wakes it with a banner and boss bar
- [ ] Belly-flop: the circle follows you, then locks; walking out avoids the hit
- [ ] Standing in the circle when it lands hurts (about 15)
- [ ] Mud spit: three marked tiles, blobs land on them
- [ ] Hitting it during recovery shows the bigger hit spark
- [ ] Enough hits stagger it (wobble) for a short time
- [ ] At half health: roar, push back, three slimelets
- [ ] Killing it drops Mudmaw's Core and the chest comes back
- [ ] Leaving and coming back the same day: no boss, chest open
- [ ] SMAPI console shows no red errors

## Risks

| Risk | Plan |
| --- | --- |
| Floor 10's room is small, so big zones may cover most of it | Measure the open area on load; zone sizes are data and can shrink. Spawn Mudmaw on the most open tile |
| Vanilla slime code fights our control (jumping, splitting when big) | Harmony prefixes skip it for tagged slimes; the split is tested in M1 |
| Farmhands see poses late or zones flicker | State in `modData` carries the start time, so each player draws from the same clock; checked in a two-player test in M2 |
| Game update changes the methods we patch | Patches are few and log a clear warning if they fail; the mod then leaves bosses off rather than crashing |
| Fights feel too hard for Stardew | Relaxed default, a test that enforces the escape window, and numbers in JSON so tuning is quick |
| Save problems from world bosses (M6) | World bosses are removed at day end and on save; a test save is checked before every release |
