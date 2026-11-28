# Mine boss animation redraw workflow

This is the standard for the one-by-one StardewBaddies art review. See [the Rootmother example and exact build contract](rootmother-redraw-process.md).

1. **Review before replacing.** Bring the approved concept and existing exported art into a short, labeled motion preview. Keep game files untouched. Identify what is already good and which poses lack weight, readable anticipation, follow-through or fidelity to the concept. Get art direction before redrawing a full pack.
2. **Lock scale.** Align the boss and farmer to the same floor line and compare at the same 4× game scale on a 16-native-pixel tile grid. Specify the boss's visible width and height, canvas, and anchor independently. Don't force every boss into 32×32 or reuse Rootmother's size as a rule. Leave enough space for raised weapons and spread appendages. Art scale is not a hitbox change.
3. **Generate genuinely new poses.** Start with the approved character sheet as the reference. Assign a different body silhouette, weight shift and expression to each key pose, and generate action groups by facing. Design a readable windup, impact and recovery. Do not mimic animation by shifting, rotating or swapping pieces of the old idle sprite. Verify the signature moves as a short loop before producing all the cels.
4. **Register and check.** Keep the generation source separate from the native exports. Key out the background, check opacity and palette against the art direction, keep a common scale and foot anchor across each group, and pack the frame order and timings from the actual build. Review motion at 4× and key shapes at 1×. Inspect clipped silhouettes, empty or duplicate cells, gear and actor layers, and front/side/rear mappings where the game calls for them.
5. **Stage the matching build contract.** Package the verified strips with frame widths, heights, origin, counts and durations, plus the matching art map. Pay particular attention to attacks played in chunks (Rustvow's 3×3 combo) and separate drawn layers (Rootmother's hidden burrow mound). Archive the previous art; don't publish or replace active assets during a review. To adopt a round, run `python tools/import_boss_art.py <boss>`: the builder reads the newest production round's `production-manifest.json`. Then check the visuals and check the visuals in a disposable game save.

## Review queue

- Floor 20, Rootmother: V04 adopted in the game 2026-11-28 (`tools/import_boss_art.py rootmother`); pending in-game check.
- Floor 30, Sir Rustvow: redraw adopted in the game 2026-11-28 (`tools/import_boss_art.py rustvow`); pending in-game check.

