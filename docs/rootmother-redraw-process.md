# Rootmother redraw and animation process

V04 Floor 20, after approval of the larger V03 scale. Art only. The local build candidate is in `artwork/review/rootmother-production-02/runtime-preview`. The earlier production and the project's active exports are unchanged.

## Process to repeat for the other mine bosses

1. Review the existing animation in motion next to the approved concept, then agree on what the new silhouette and acting need to communicate.
2. Establish size using the farmer, floor tiles and a shared nearest-neighbor 4x zoom. Measure opaque artwork, not the image canvas. Rootmother's full-body poses use 56x48 cells, with ground anchor (28,46). Her approved neutral front artwork is 38x37; eruption spreads to 48x42. Keep both in the full set.
3. Generate newly drawn full-body sequences against the approved concept and approved pose study. Give each cel a specific pose and weight shift before generation. Separate sets by action and facing, use a flat key color, and keep margins. Never reconstruct an attack by sliding, rotating or recoloring a cut-up neutral sprite.
4. Remove the key color, hold a controlled palette, and register at native resolution with one scale per source batch (never fit each silhouette independently). Keep the owner-approved keys at their original size. `masters/` retains the five locally saved indexed source boards; `native/` contains the registered source cels. The approved review keys referenced by the packer are under `rootmother-scale-v03/native-56x48`.
5. Review the exported cels in motion as well as a still grid. Check feet, crop margins, the crown and shell motif, anticipation/recovery contrast, and how the figure reads at 1x and 4x.

## Candidate handoff

- 23 body strips plus the standalone tracked burrow mound, 75 cels total. Preserves original frame counts, directions, pose-to-beat mappings, and frame durations. It does not touch other bosses, VFX, grub animations, rewards, stats or hitboxes.
- Bodies: 56x48, origin (28,46), still drawn at scale 4. Mound: 56x24, origin (28,20). The game draws the mound through the separate AirStrip while the main body is hidden.
- Do not install with PNGs alone: the matching candidate `src/StardewBaddies/assets/art/rootmother.json` changes frame geometry and ground anchors. When making this the default, update the art builder's selected Rootmother manifest and anchor overrides as well, so rebuilding does not restore the old 32x32 contract. The candidate JSON already pairs with the candidate textures for a local test.
- First playtest on Floor 20: compare with a geared farmer, check lid/feet anchoring and depth, read the dig/eruption rings, and verify contact behavior with the unchanged 1.5 x 1.2-tile hitbox. Test both facings through burrow and acid. No game build, playtest or publish was done in the art pass.

