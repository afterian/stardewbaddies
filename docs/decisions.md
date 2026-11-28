# Decisions

Confirmed decisions log. Status and next steps are in `docs/HANDOFF.md`.

## Confirmed

- Project name: Stardew Baddies; mod UniqueID `afterian.StardewBaddies`, author `afterian` (2026-11-28).
- Platform: Stardew Valley 1.6+, single C# SMAPI mod (.NET 6), same layout as afterian/stardewenergistics.
- Working root: `E:/Projects/stardewbaddies/`; GitHub repo `afterian/stardewbaddies` (private).
- Build: mod and Core target `net6.0`; tests target `net8.0`.
- Concept (2026-11-28): harder, deeper combat. Elites (Diablo-like affixes), telegraphed bosses (Souls-like mechanics), open-world bosses (Monster Hunter-like hunts).
- "Dragons" means any big weird open-world boss: giant moose, deranged beaver, Sasquatch, superhero parodies, eldritch horrors (2026-11-28).
- Souls-like means the mechanics, not the difficulty: Stardew stays relaxed; default difficulty Relaxed; hard only late or by choice (2026-11-28).
- Mine boss floors 10 ... 120: the vanilla treasure chest stays sealed until the boss dies (2026-11-28). The ladder stays open.
- First build target: the framework plus one teaching boss on floor 10 (Mudmaw) (2026-11-28).
- Technical (Proposed, 2026-11-28): bosses are tagged vanilla monsters driven by Harmony patches, host-authoritative, state synced through `modData`.

## Open

See the open questions at the end of the living design plan.
