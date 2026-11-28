## Batch 2b: Bartholomew's deeper fight (additions)

New strips for his Act 2 and Act 3 (see `docs/world-boss-fights.md`). Same rules as Batch 2: 96 x 64 body cels without antlers or nest, a `head` point per cel in the manifest, side strips named `-side`. Also the shared hunter's kit, which comes with the first world boss kill.

### Attack 4, Antler sweep (Act 2) (teaches: go behind him)

He lowers his head and swings his antlers back; a half circle in front is marked. Needs at least one antler.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 2b.1 | `bartholomew-antler-sweep-windup.png` | front + side | 3 | No | Head low, antlers swung back to one side |
| 2b.2 | `bartholomew-antler-sweep-hold.png` | front + side | 2 | Yes | Holding, antlers trembling, nose low (nest exposed) |
| 2b.3 | `bartholomew-antler-sweep-strike.png` | front + side | 3 | No | Big sweep across the front |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 2b.4 | `bartholomew-sweep-arc.png` | 96 x 48 | 4 | No | Dust arc along the sweep |

### Attack 5, Mud wallow (Act 2) (teaches: stay off the mud)

He flops onto his side and rolls; mud patches appear; when he gets up he shakes off a ring of splats.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 2b.5 | `bartholomew-mud-wallow-windup.png` | front + side | 3 | No | Flops onto his side with a happy grunt |
| 2b.6 | `bartholomew-mud-wallow-hold.png` | front + side | 2 | Yes | Rolling back and forth, legs in the air |
| 2b.7 | `bartholomew-mud-wallow-strike.png` | front + side | 3 | No | Stands and shakes like a wet dog |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 2b.8 | `bartholomew-mud-patch.png` | 16 x 16 | 2 | Yes | Mud patch that slows (fades after 6 s) |
| 2b.9 | `bartholomew-mud-shake.png` | 64 x 64 | 4 | No | Ring of mud splats flung off |

### Attack 6, The Big Flop (Act 3, once) (teaches: run to the safe spot)

He climbs onto a log, wobbles, and flops: a huge ring with a safe spot right under his nose. Then he's stuck on his back for 5 s.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 2b.10 | `bartholomew-big-flop-windup.png` | front + side | 3 | No | Clambers onto a log, wobbling |
| 2b.11 | `bartholomew-big-flop-hold.png` | front + side | 2 | Yes | Balancing on the log, eyes wide |
| 2b.12 | `bartholomew-big-flop-strike.png` | front + side | 3 | No | Huge flop |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 2b.13 | `bartholomew-big-shockwave.png` | 128 x 96 | 5 | No | Big shockwave ring |

### Double charge, the tree trick, lures and rests

The double charge reuses the charge strips plus a turn. Gerald's warning is the fight's built-in tell while the nest is intact.

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 2b.14 | `bartholomew-charge-turn.png` | 96 x 64 | 4 | No | Front + side. Skids at the end of a lane, spins round for the second charge (Act 2) |
| 2b.15 | `bartholomew-stuck-tree.png` | 96 x 64 | 4 | Yes | Front + side. Antlers jammed in a tree trunk, legs scrabbling, leaves falling (4 s) |
| 2b.16 | `bartholomew-sniff.png` | 96 x 64 | 3 | Yes | Front + side. Nose up, sniffing: he's smelled fruit (lure) |
| 2b.17 | `bartholomew-eat.png` | 96 x 64 | 6 | Yes | Front + side. Munching fruit happily, back to you, tail wagging (5 s) |
| 2b.18 | `bartholomew-sit.png` | 96 x 64 | 4 | Yes | Front. Sits down with a thump, tongue out, panting (Act 3 rest, 3 s) |
| 2b.19 | `bartholomew-on-back.png` | 96 x 64 | 4 | Yes | Front. On his back after the Big Flop, legs paddling (5 s) |
| 2b.20 | `bartholomew-leaves-fall.png` | 32 x 32 | 4 | No | Leaves shaken down from the tree he hit |
| 2b.21 | `bartholomew-river-splash.png` | 32 x 32 | 4 | No | Splash puddle from a belly-flop by the river (slows 2 s) |
| 2b.22 | `bartholomew-fruit-crunch.png` | 16 x 16 | 4 | No | Crumbs and juice as he eats |
| 2b.23 | `gerald-alert.png` | 16 x 16 | 3 | No | Gerald pops up from the nest with a "!" before each attack |
| 2b.24 | `gerald-leaves.png` | 16 x 16 | 6 | No | Gerald flies off in a huff when the nest breaks |

### Hunter's kit (shared by every world boss)

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 2b.25 | `item-snare.png` | 16 x 16 | Item: **Snare**. A loop of fiber rope on a hardwood peg |
| 2b.26 | `item-smelly-lure.png` | 16 x 16 | Item: **Smelly Lure**. A sticky ball of fruit and sap with stink lines |
| 2b.27 | `snare-placed.png` | 16 x 16 | Snare on the ground (1 cel, plus a 3-cel snap when triggered: `snare-snap.png`) |
| 2b.28 | `snare-hold.png` | 48 x 32 | Rope wrapped round a boss's feet (4-cel loop, drawn over any boss) |

**Batch 2b total:** about 28 rows, plus side copies of the front + side strips.

