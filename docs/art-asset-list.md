# Stardew Baddies - Art asset list

Living copy (source of truth): https://claude.ai/artifact/1fmPfn9h9FJnYQd8jFkGVB

- Native Stardew pixel art at 1x, PNG with transparency, one strip per animation, frames left to right.
- Mine bosses 32 x 32 (floors 10-40) or 48 x 48; world bosses 64 x 64 or 96 x 64; items 16 x 16; danger zone tiles 16 x 16 with edge masks 0-15 (N=1, E=2, S=4, W=8).
- File names `<boss>-<animation>.png`, final PNGs in `artwork/exports/` (the build copies them into the mod).
- **Batch 1 (45 files):** Mudmaw (floor 10) body, belly-flop, mud spit, slimelets, effects; shared danger zones, boss bar, stagger bar, banner, elite icons, effects; Elite Essence, Mudmaw's Core, Bogslosh Mace.
- Until art exists the code draws placeholders (tinted vanilla slime with squash-and-stretch poses, plain coloured zone tiles).
