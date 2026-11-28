# StardewBaddies art batch 10

Staged 40 native production PNGs across 116 cells from art list commit f8ad9e3392c4d47e87ad62c857552e5d92b470ba. All native sheets are RGBA with binary alpha and no gutters; hats are a 20 x 80 single sheet arranged down, right, left, up.

batch-contract.json records source rows. native-timing-manifest.json records timings, anchor, loop, facing and SHA-256 for each file. Side frames face right and should mirror left. Twin variants are separate -fen/-pip files with -side appended for right-facing variants. Each twin has its own sprite; the attack VFX remain shared.

Rebuild with Python + Pillow: python draw_fire_batches.py 10. Preview board shows up to four sampled frames for each front-facing strip or item. No runtime manifests, gameplay, canonical exports, or installation changed by this staging pass.
