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
- Mine bosses 20-120 (2026-11-28): multi-body bosses (Frozen Choir, Ember Twins) are one tagged monster drawn as several bodies with one shared health bar, so multiplayer sync and saves stay as simple as for one boss. Normal health 1500 (floor 20) to 8000 (floor 120).

- Elites (2026-11-30, afterian): retints of the vanilla monsters with code-drawn effects (static, embers, frost ...), no new monster art. Affixes roll at random so mixes can be weird and swingy, trivial to brutal; no banned pairs by default. A few in the regular mines from floor 80, mostly a Skull Cavern and Volcano feature. Touching an elite never hurts; every elite attack is marked on the ground (same rules as bosses). Vanilla projectiles stay vanilla.

## Open

See the open questions at the end of the living design plan.
