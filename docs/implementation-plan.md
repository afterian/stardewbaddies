# Stardew Baddies - Implementation plan

Living copy (source of truth): https://claude.ai/artifact/EueB8rz4W2nauukWnjAbip

## Key choices

1. Bosses are vanilla monsters underneath (Mudmaw is a `GreenSlime` tagged in `modData`); Harmony patches skip its vanilla AI, movement and drawing. Custom monster classes would break multiplayer sync and could break saves.
2. The host runs the fight. Boss state (attack, beat time, zones) is written to `modData` so farmhands draw the same thing.
3. Attacks are JSON (`src/StardewBaddies/assets/bosses/*.json`); a test checks every attack against the fairness rule at every difficulty.
4. Timing and rules live in `StardewBaddies.Core` (no game references): `Combat/` (AttackDef, AttackTimeline, FairnessRule, StaggerMeter, PhaseTable, PlayerMovement), `Zones/`, `Bosses/` (BossDef, BossBrain), `Scaling/`, `Loot/`, `Data/`.

## Milestones

| Milestone | Ships |
| --- | --- |
| M0 Framework core | Core rules and tests (done 2026-11-28) |
| M1 Mudmaw playable | Floor 10 boss with placeholder art, sealed chest, zones, boss bar, adds, drops, debug commands (code done 2026-11-28, waiting for in-game test) |
| M2 Mudmaw finished | Real sprites, Bogslosh Mace + recipe letter, weekly respawn, settings menu |
| M3 Elites | Affix framework, first 6 affixes |
| M4 Elite packs | Rares, champions, name bars, more affixes |
| M5 Mine bosses 20-40 | Rootmother, Rustvow, Rimeback |
| M6 World boss framework | Mail, clues, parts, moods, relocation; Bartholomew first |
| M7 The rest | Remaining bosses and Danger levels |
