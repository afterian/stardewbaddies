# Stardew Baddies - Elite art list

For the artist. Last updated 2026-11-30. The general style guide and sprite specs are in [art-asset-list.md](art-asset-list.md); this file only covers elites.

## How elites look in game (already working, no art needed)

Elites are **vanilla monsters, recoloured by code**. The game takes the monster's own sprite sheet and pushes every pixel toward the affix colour while keeping its shading. There is no per-monster elite art and none is wanted.

- **Elite** (1 affix): tinted in its affix colour, 10% bigger, one icon over its head.
- **Champion** (2 affixes): tinted in the first affix's colour, a 1 px gold outline (code-drawn), 15% bigger, icons plus a small health bar.
- **Rare** (3-4 affixes): like a champion, 25% bigger, a generated name ("Sootwhisker the Crackling") with a crown, and a gold health bar. It brings 1-2 nearby monsters along as minions sharing one of its affixes.
- The first time you see an elite, `shared-elite-wake.png` plays over its head (delivered).
- Touching an elite never hurts. Every elite attack is marked on the ground first with the same danger-zone tiles the bosses use.

Affixes are rolled at random, so any mix can show up. All effects below are drawn by code right now as placeholders (small pixel squares and lines). `burning-tile.png` and `ward-bubble.png` swap in automatically the moment they land in `artwork/exports/`; the others get hooked up in code when they arrive.

## Delivered

| File | Size | Notes |
| --- | --- | --- |
| `ui-elite-icons.png` | 80 x 32 (16 x 16 icons, 5 per row) | Row 1: Volatile, Bulwark, Brutal, Swift, Molten. Row 2: Frost, Vampiric, Splitter, Warded, Summoner. Used as-is, drawn at 1.5x over heads. |
| `shared-elite-wake.png` | 16 x 16, 5 frames | Plays once when you first spot an elite. |

## Wanted next (in priority order)

| # | File | Frame size | Frames | What it is | Used by |
| --- | --- | --- | --- | --- | --- |
| E1 | `burning-tile.png` | 16 x 16 | 4, loops | Ground fire on one tile, low flames, warm orange and yellow. Must read as "don't stand here" but stay cosy. | Molten trail (burns 3 s) |
| E2 | `chain-lightning.png` | 16 x 16 | 4, flicker | One straight lightning segment, drawn sideways; code tiles and rotates it along the bolt. Pale blue and white. | Volatile bolt |
| E3 | `charge-sparks.png` | 24 x 24 | 4, loops | Crackle of static around a small monster, centred, transparent middle. Blue. | Volatile while it charges (and a faint version all the time) |
| E4 | `ward-bubble.png` | 32 x 32 | 3: up, hit, popped | A soft purple bubble that fits round a 1-tile monster. | Warded |
| E5 | `elite-crown.png` | 9 x 9 | 2 (glint on frame 2) | Gold crown for a rare's name tag. | Rares |
| E6 | `summon-rune.png` | 16 x 16 | 4, loops | Teal rune circle on the floor where a summoned friend will come up. | Summoner |
| E7 | `split-mark.png` | 16 x 16 | 4, loops | Green bubbling puddle where a split copy will come up. | Splitter |
| E8 | `affix-motes.png` | 4 x 4 | 6 frames, one per mote | Tiny particles: ember (Molten), snowflake (Frost), blood drop (Vampiric), slime bubble (Splitter), pebble (Bulwark), speed streak (Swift). Code floats them round the body. | Every affix's ambient effect |
| E9 | `molten-burst.png` | 48 x 48 | 5 | Ring of fire bursting out from a dying Molten elite. | Molten death burst |

Notes for all of them:

- Keep effects small and light. A pack of three elites should not bury the screen in particles.
- Colours to match: Volatile `#4FB8FF`, Bulwark `#9AA3AD`, Brutal `#E0483C`, Swift `#F2D04B`, Molten `#FF8A2A`, Frost `#9EE8F0`, Vampiric `#B0213A`, Splitter `#6FBF5A`, Warded `#A77BE0`, Summoner `#2E8B85`.
- Effects only: never draw a monster body. The recolour covers that.

## Later (not built yet)

Icons for the second set of affixes from the design plan (Rockwall, Pinning, Lobber, Lantern, Blight, Mirror) would extend `ui-elite-icons.png` with a third and fourth row. Hold off until those affixes are built.
