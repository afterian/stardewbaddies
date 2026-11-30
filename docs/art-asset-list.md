# Stardew Baddies - Art asset list

This file is the source of truth and the shareable copy. Open it on GitHub or in `E:\Projects\stardewbaddies\docs\`. (An older private Claude Docs copy exists; this file is newer.)

Last updated 2026-11-28 by afterian.

## Style guide

Every asset must read as native Stardew Valley pixel art: cosy, a little silly, never grim. Bosses are big and characterful rather than scary; the eldritch ones are weird and wobbly, not gory. Design plan: [Stardew Baddies design plan](design-plan.md).

- **Pixels.** Hard pixels, no anti-aliasing or blur, a dark coloured outline (never pure black), light from the upper left. Draw at 1x; the game scales by 4.
- **Readable poses.** Every attack has a wind-up pose that is obvious in silhouette alone: arms up, body squashed, head pulled back. The hold frame exaggerates it. A player should know "something big is coming" without seeing the ground marker.
- **Telegraph colour language.** Danger zones are warm red-orange (outline, then a fill that grows). Safe spots are soft mint green. Boss-only effects use the boss's own accent colour so two effects never look alike. A colour-blind variant swaps red for a striped magenta.
- **Elite tints.** Elites reuse vanilla monster sprites with a runtime tint, so no per-monster elite art. Only the affix icons and small effects are drawn; the gold champion outline is drawn by code. The elite effect list is in [elite-art-list.md](elite-art-list.md).
- **States are readable.** Recovery = slumped, panting, dimmer. Stagger = dizzy stars. Enraged = glowing eyes and steam. Exhausted = drooping and drool.
- **Originals only.** No sprites, shapes or names from other games or vanilla bosses. The superhero pair is a parody of the genre, not of a real hero.

## Sprite specs

| Asset kind | Size per frame (px) | On screen | Notes |
| --- | --- | --- | --- |
| Mine boss, small (floors 10-40) | 32 x 32 | 2 x 2 tiles | Like the vanilla Big Slime |
| Mine boss, large (floors 50-120) | 48 x 48 | 3 x 3 tiles | Feet on the bottom row of pixels |
| World boss | 64 x 64 (some 96 x 64) | 4 x 4 tiles or wider | Moose, Sasquatch, Thing Beneath the Tide |
| Boss add (minion) | 16 x 16 or 16 x 24 | 1 tile | Like vanilla small monsters |
| Breakable part overlay | Same as its boss | Same | Drawn on top of the body; one strip intact, one broken |
| Danger zone tile | 16 x 16 | 1 tile | Edge masks 0-15 (N=1, E=2, S=4, W=8), 3 fill stages |
| Projectile | 16 x 16 | 1 tile | 4-frame spin or flicker |
| Effect (splash, shockwave, dust) | 16 x 16 to 64 x 64 | As drawn | One strip per effect |
| Inventory item (trophy, essence) | 16 x 16 | Inventory | One frame |
| Weapon | 16 x 16 | Inventory and swing | Same layout as vanilla weapons |
| UI icon | 9 x 9 | Over heads, name bars | Affix and mood icons |
| Boss health bar | 9-slice, 4 px corners | Top of screen | Stretches to width |
| Name banner | 160 x 24 | Top centre | Scroll ribbon, text drawn by code |
| Letter background | 320 x 180 | Mail | Optional; vanilla letter paper is the fallback |

- PNG with transparency, no background, no colour profile, never upscaled.
- Frames left to right in one strip per animation, all the same size, no padding.
- Bosses face down by default. Left-facing frames are mirrored by code; draw separate up-facing frames only where noted.
- File names lower-case with dashes: `<boss>-<animation>.png`, such as `mudmaw-belly-flop-windup.png`.
- Editable sources in `artwork/source/`, review sheets in `artwork/review/`, final PNGs in `artwork/exports/`. The build copies every export into the mod. Missing art uses a placeholder (a tinted vanilla sprite), so code never waits on art.

## Standard boss animation set

Every boss, mine or world, needs these strips. Each attack then adds its own wind-up, hold and strike strips (listed per boss). Frame counts are minimums; more frames are welcome if timing stays the same.

| Animation | Frames | Loops | What it shows |
| --- | --- | --- | --- |
| `idle` | 4 | Yes | Breathing, blinking; the boss's personality |
| `sleep` | 2 | Yes | Before the fight; slow breathing, "z" drawn by code |
| `wake` | 4 | No | Startled into the fight, ends in the idle pose |
| `move` | 4 | Yes | Walk, hop, slither or fly |
| `hurt` | 2 | No | Flinch when hit (short, so attacks still read) |
| `recovery` | 3 | Yes | Open to attack: slumped, panting, dimmer colours |
| `stagger` | 3 | Yes | Stagger meter broken: wobbling, dizzy; stars drawn by code |
| `phase-roar` | 4 | No | Phase change: big pose, used with a push-back ring |
| `death` | 6 | No | Comic, not grim: deflates, topples, poofs |

Per attack, three strips: `<attack>-windup` (2-3 frames, plays once), `<attack>-hold` (1-2 frames, loops while the danger zone fills) and `<attack>-strike` (2-3 frames). The strike's last frame flows into `recovery`.

## Batch 1: Mudmaw, the floor 10 boss

Mudmaw is the tutorial boss: a big, friendly-looking bog slime with a lily pad stuck on its head, a wide gummy mouth and little pebbles floating inside its body. Body colour muddy olive green with a lighter belly; accent colour (its effects) warm brown mud. Every attack teaches one rule: leave the marked circle, watch several marks, hit it while it's stuck, deal with adds.

**Body, 32 x 32 per frame**

| # | File | Frames | Description |
| --- | --- | --- | --- |
| 1 | `mudmaw-idle.png` | 4 | Gentle wobble, pebbles drift inside, blinks on frame 3 |
| 2 | `mudmaw-sleep.png` | 2 | Flattened, eyes shut, slow puff of the lily pad |
| 3 | `mudmaw-wake.png` | 4 | Jolts upright, eyes pop open, lily pad flips, settles to idle |
| 4 | `mudmaw-move.png` | 4 | Short hop: squash, stretch up, airborne, land |
| 5 | `mudmaw-hurt.png` | 2 | Jiggles sideways, one eye squints |
| 6 | `mudmaw-recovery.png` | 3 | Half sunk in its own mud, panting, tongue out, darker colour |
| 7 | `mudmaw-stagger.png` | 3 | Lopsided, eyes spiralling, wobbling side to side |
| 8 | `mudmaw-phase-roar.png` | 4 | Puffs up huge, mouth wide, body ripples outward |
| 9 | `mudmaw-death.png` | 6 | Deflates like a balloon, pebbles and lily pad pop out, ends as a puddle |

**Attack 1, Belly-flop** (teaches: leave the circle). Mudmaw leaps; a shadow follows the player, locks, and it lands there.

| # | File | Frames | Description |
| --- | --- | --- | --- |
| 10 | `mudmaw-belly-flop-windup.png` | 3 | Squashes very low, wiggles, eyes narrow |
| 11 | `mudmaw-belly-flop-air.png` | 2 | Small high-up view while airborne, belly showing, arms (blobs) spread |
| 12 | `mudmaw-belly-flop-strike.png` | 3 | Slams flat, mud bursting out of the sides |
| 13 | `mudmaw-shadow.png` | 2 | 32 x 16 soft dark oval; frame 2 slightly larger |

**Attack 2, Mud spit** (teaches: several marks at once). Puffs its cheeks and lobs 3 mud blobs that land on marked tiles.

| # | File | Frames | Description |
| --- | --- | --- | --- |
| 14 | `mudmaw-spit-windup.png` | 2 | Cheeks swell, body leans back |
| 15 | `mudmaw-spit-hold.png` | 1 | Full puffed cheeks, eyes watering |
| 16 | `mudmaw-spit-strike.png` | 2 | Mouth pops open, spray of mud |
| 17 | `mud-blob.png` | 4 | 16 x 16 projectile, spinning gloopy ball |

**Attack 3, Slimelets** (teaches: adds). At 50% health, once: the phase roar shakes off three small slimes.

| # | File | Frames | Description |
| --- | --- | --- | --- |
| 18 | `slimelet-move.png` | 4 | 16 x 16 tiny mud slime with a leaf, hopping |
| 19 | `slimelet-death.png` | 3 | 16 x 16 pops into a splat |

**Effects**

| # | File | Size | Frames | Description |
| --- | --- | --- | --- | --- |
| 20 | `mud-splash-ring.png` | 48 x 48 | 4 | Ring of mud flying out from a landing |
| 21 | `mud-puddle.png` | 32 x 32 | 2 | Harmless puddle left after a belly-flop (slows walking a little for 3 s); gentle shimmer |
| 22 | `mud-blob-splat.png` | 16 x 16 | 3 | Blob hitting the ground |

## Batch 1: shared combat art

Every boss and elite uses these, so they ship with Mudmaw.

| # | File | Size | Frames | Description |
| --- | --- | --- | --- | --- |
| 23 | `zone-danger.png` | 16 x 16 | 48 (16 masks x 3 fills) | Danger tiles. Masks 0-15 set which edges get the outline (N=1, E=2, S=4, W=8). Fill stages: outline only, half-filled, full warm red-orange with a soft pulse |
| 24 | `zone-danger-cb.png` | 16 x 16 | 48 | Colour-blind version: magenta with diagonal stripes |
| 25 | `zone-safe.png` | 16 x 16 | 16 | Mint green edge masks for safe spots inside a big attack |
| 26 | `zone-lock.png` | 16 x 16 | 2 | Small cross-hair that appears when a tracking zone locks |
| 27 | `boss-bar.png` | 9-slice, 4 px corners | 1 | Boss health bar frame: wood and brass like vanilla UI, room for a name above |
| 28 | `boss-bar-fill.png` | 4 x 8 | 3 | Fill: health red, damage-taken pale, recovery-window gold shimmer |
| 29 | `stagger-bar-fill.png` | 4 x 4 | 2 | Thin poise bar under the health bar, filling white to yellow |
| 30 | `name-banner.png` | 160 x 24 | 1 | Scroll ribbon for the boss name on wake |
| 31 | `stagger-stars.png` | 16 x 8 | 4 | Circling stars over a staggered boss |
| 32 | `shockwave-ring.png` | 64 x 64 | 4 | Generic push-back ring for phase roars |
| 33 | `hit-spark-big.png` | 16 x 16 | 3 | Extra-big hit flash for recovery-window hits |
| 34 | `elite-icons.png` (delivered as `ui-elite-icons.png`, 16 x 16, 10 icons; see [elite-art-list.md](elite-art-list.md)) | 9 x 9 | 16 | One icon per affix: Volatile bolt, Bulwark shield, Brutal fist, Swift wing, Molten flame, Frost flake, Vampiric fang, Splitter split-blob, Warded rune, Summoner horn, Rockwall brick, Pinning nail, Lobber rock, Lantern lamp, Blight drop, Mirror pane |
| 35 | `elite-crown.png` | 9 x 9 | 2 | Gold crown for a Rare pack leader, glints on frame 2 |
| 36 | `champion-outline.png` | n/a | n/a | No file: drawn by code as a 1 px gold outline |
| 37 | `chain-lightning.png` | 16 x 16 | 4 | Lightning segment tiles for Volatile chains, flickering |
| 38 | `charge-sparks.png` | 16 x 16 | 4 | Crackle around a Volatile elite while it charges |
| 39 | `burning-tile.png` | 16 x 16 | 4 | Molten trail ground fire |
| 40 | `poison-pool.png` | 16 x 16 | 4 | Blight ground pool |
| 41 | `stone-wall.png` | 16 x 32 | 3 | Rockwall pillar: rising, standing, crumbling |
| 42 | `ward-bubble.png` | 32 x 32 | 3 | Warded shield bubble: up, hit, popped |

## Every other boss at a glance

Full frame lists for all of them are in Batches 4-20 further down, one batch per boss in floor order, then the world bosses. Draw them in batch order. Each batch ends with that boss's reward art (trophy, weapon, boots, hat, wall trophy, and part drops for world bosses).

| Batch | Boss | Rows |
| --- | --- | --- |
| 2b | Bartholomew additions and the hunter's kit | 28 |
| 4 | Rootmother (floor 20) | 27 |
| 5 | Sir Rustvow, the Empty Armour (floor 30) | 28 |
| 6 | Rimeback (floor 40) | 27 |
| 7 | Glasswing Matriarch (floor 50) | 28 |
| 8 | The Frozen Choir (floor 60) | 26 |
| 9 | Old Grindstone (floor 70) | 27 |
| 10 | Cindershell (floor 80) | 29 |
| 11 | The Ember Twins (floor 90) | 27 |
| 12 | Magma Wyrmling (floor 100) | 27 |
| 13 | Obsidian Warden (floor 110) | 27 |
| 14 | The Deep Heart (floor 120) | 24 |
| 15 | The Dam Foreman (world) | 68 |
| 16 | Old Mossfoot, the Sasquatch (world) | 72 |
| 17 | Captain Calamity, the hero gone rogue (world) | 73 |
| 18 | Doctor Drizzle and the Weather Engine (world) | 66 |
| 19 | The Thing Beneath the Tide (world) | 72 |
| 20 | The Many-Eyed Guest (world) | 62 |

### Mine bosses, floors 20-120


| Floor | Boss | Size | Look | Attack strips | Adds and effects |
| --- | --- | --- | --- | --- | --- |
| 20 | Rootmother | 32 x 32 | Round cave beetle-queen, bark-brown shell, root tendrils for legs, tiny crown of mushrooms | burrow, erupt, acid-line | `rootmother-burrow-mound` (32 x 16, 3), `acid-line` tiles, beetle grub add |
| 30 | Sir Rustvow, the Empty Armour | 32 x 32 (plus up-facing) | Rusty suit of armour, too-big helmet, a moth living in the visor, big chipped sword | sword-raise, cone-cleave, three-hit combo (3 strips) | `cleave-arc` (48 x 48, 3), moth add |
| 40 | Rimeback | 32 x 32 | Shaggy frost bear-badger, icicles on its back, rosy cheeks | ice-ring, charge, back-shake | `ice-ring` (80 x 80, 4), `ice-shard` projectile, frost trail tiles |
| 50 | Glasswing Matriarch | 48 x 48 | Huge pale moth with frosted-glass wings, fluffy collar | dive-cross, dust-cone, wing-shield | `frost-dust` cone (48 x 48, 4), mothling add |
| 60 | The Frozen Choir | 3 x 32 x 32 | Three small ghosts in choir robes holding candles, each a different pitch colour | sing (per ghost), beam-link, solo-swoop | `choir-beam` tiles (16 x 16, 4), music note effect |
| 70 | Old Grindstone | 48 x 48 | Grumpy boulder golem with a millstone belly and mossy eyebrows | slam, shockwave-ring, roll | `rock-ring` (96 x 96, 4), `pebble` projectile, dust cloud |
| 80 | Cindershell | 48 x 48 | Lava tortoise, cracked glowing shell, sleepy eyes, tiny volcano on its back | fireball-volley, shell-spin, eruption | `fireball` projectile, `lava-crack` tiles, ember add |
| 90 | The Ember Twins | 2 x 32 x 32 | Two fire imps, one tall and grumpy, one short and gleeful | mirror-dash, fire-cross, swap | `fire-cross` tiles, twin tether effect |
| 100 | Magma Wyrmling | 48 x 48 | Young drake, round belly, stubby wings, oversized horns | breath-cone, tail-sweep, fly-land | `breath-cone` (64 x 48, 4), landing shadow (48 x 24) |
| 110 | Obsidian Warden | 48 x 48 (plus up-facing) | Tall stone sentinel, obsidian shards, one glowing eye | pillar-call, arena-shrink, gaze | `obsidian-pillar` (16 x 32, 4), arena edge tiles |
| 120 | The Deep Heart | 48 x 48 | Floating crystal core in a cage of roots, pulsing with every colour of the mines | pulse, plus one mini-strip per earlier boss (11) | Crystal shard adds, colour pulse ring (96 x 96, 4) |


### World bosses

Every world boss now has a three-act fight with a signature mechanic, rests and a lure; the full design is in `docs/world-boss-fights.md`. The table below is the short version; the batches have every strip.

World bosses add three things on top of the standard set: **breakable parts** (an intact and a broken overlay per part, matching every body frame), **mood variants** (Enraged and Exhausted versions of idle and move; Enraged can be a palette swap plus steam, Exhausted needs drooping frames), and **clues** that lead players to them.

| World boss | Size | Look | Breakable parts | Attack strips | Clues and effects |
| --- | --- | --- | --- | --- | --- |
| Bartholomew, the Unreasonably Large Moose | 96 x 64 | Enormous round moose, tiny legs, magnificent antlers, a bird nest in them | Left antler, right antler, bird nest | antler-charge, belly-flop, bellow | Hoof prints, snapped twigs, `bellow-cone` (64 x 48, 4), angry bird add |
| The Dam Foreman | 64 x 64 | Beaver in a hard hat and safety vest, twitchy eye, huge teeth | Hard hat, tail | gnaw, tree-fall, wall-build, tail-slap | Gnawed stumps, wood chips, `phantom-tree` (32 x 64, 4), log wall (16 x 32, 3) |
| Old Mossfoot | 64 x 64 | Shaggy Sasquatch covered in moss and berries, shy, big feet | Moss cloak, boulder in hand | boulder-throw, hide, ground-pound | Giant footprints, berry trail, bush hide overlay (32 x 32, 3), boulder projectile (32 x 32) |
| Captain Calamity | 32 x 48 (plus up-facing) | Caped hero with a chin bigger than his helmet, cape far too long, gone rogue | Cape, power belt | fly-punch, eye-laser, monologue, flex | Scorch marks, "fan club" add (16 x 24), laser beam tiles |
| Doctor Drizzle and the Weather Engine | 32 x 48 and 48 x 64 | Mad scientist in a raincoat; a clanking cloud machine on legs | Engine's rain dish, Engine's lightning rod | lightning-chain, rain-call, gadget-swap | Puddles, wet footprints, raincloud overlay (48 x 32, 4) |
| The Thing Beneath the Tide | 96 x 64 body, 16 x 48 tentacles | Purple-green blob with too many eyes and a sea-star stuck on it, mostly underwater | Four tentacles, the big eye | tentacle-burst, gaze-beam, ink-ring, dive | Bubbles, wet slime trail, `ink-ring` (96 x 96, 4), eyeball add (16 x 16), darkness light circle drawn by code |
| The Many-Eyed Guest | 64 x 64 | Floating sand-coloured shape covered in blinking eyes of different sizes | Each of five eyes | eye-open (per eye), eye-line, pull, blink-teleport | Glowing sand ripples, eye-line tiles, pull vortex (64 x 64, 4) |

## Batch 2: Bartholomew, the Unreasonably Large Moose (first world boss)

An enormous, perfectly round moose on tiny legs, with magnificent antlers and a bird nest (with a grumpy bird) wedged in them. He isn't evil, just very offended that you're in his forest. Body colours: warm chestnut brown with a cream muzzle and belly; antlers pale bone; accent colour (his effects) dusty tan and leaf green. Every attack teaches one hunt rule: step off the lane, leave the ring, don't stand in front of him, and break his parts.

How he's built, so the art fits the code:

- **Body frame 96 x 64**, anchor bottom centre (48, 63), same anchor on every cel. Body strips are drawn **without antlers or nest**: those are separate part layers (below) placed at a per-frame head point, so breaking a part never needs new body art.
- **Two facings:** down (front) and right (side; mirrored for left). Strips marked "front + side" need both, as two files: the side one adds -side (bartholomew-walk-side.png). The rest are front only. Up-facing uses the side strips.
- **Manifest:** like Mudmaw's, a JSON with frame times, loop flags and, for every body cel, `head` = \[x, y, pose\] (pose 0-3 picks the part sprite angle: 0 level, 1 lowered, 2 raised, 3 tilted back).
- Frame times below are the Normal-mode lengths the code uses. One-shot strips are stretched to fit, so frame counts are minimums.

### Body, 96 x 64 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| B1 | bartholomew-graze.png | front + side | 4 | Yes | Found by tracking: head down chewing, ears flick (his "asleep" state) |
| B2 | bartholomew-startled.png | front | 5 | No | Head snaps up, chews stop mid-bite, huffs, settles into idle (1.5 s) |
| B3 | bartholomew-idle.png | front + side | 4 | Yes | Breathing, belly rises, one ear twitches |
| B4 | bartholomew-walk.png | front + side | 6 | Yes | Tiny legs paddling under a huge body, belly bounces |
| B5 | bartholomew-hurt.png | front | 2 | No | Short flinch, eyes squeeze shut |
| B6 | bartholomew-flinch.png | front | 4 | No | Part broken: rocks back, shakes head, dazed blink (1.5 s) |
| B7 | bartholomew-stagger.png | front | 4 | Yes | Poise broken: wobbly, eyes crossed, legs splay (2.5 s) |
| B8 | bartholomew-phase-roar.png | front | 6 | No | Rears onto back legs, big honk, slams down (2 s) |
| B9 | bartholomew-relocate.png | side | 6 | Yes | Trots off to his next spot, tail up, looking back over his shoulder |
| B10 | bartholomew-death.png | front | 8 | No | Comic: sways, tips over onto his back with legs in the air, a bird circles, he lies there sulking |

### Moods

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| B11 | bartholomew-enraged-idle.png | front + side | 4 | Yes | Redder palette, nostrils flared, steam from the nose (or palette swap of B3 plus effect E6) |
| B12 | bartholomew-enraged-walk.png | front + side | 6 | Yes | Faster, stompier version of B4 |
| B13 | bartholomew-exhausted-idle.png | front + side | 4 | Yes | Head drooping, tongue out, drool, belly sagging |
| B14 | bartholomew-exhausted-walk.png | front + side | 6 | Yes | Plodding, head low |

### Attack 1, Antler charge (teaches: step off the lane)

A long lane (3 tiles wide) is marked from him toward a player; he paws the ground, then thunders down it and skids. If the antlers are intact they get stuck in the ground at the end: the big punish window.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| B15 | bartholomew-charge-windup.png | front + side | 4 | No | Paws the ground twice, head lowers, eyes narrow (0.6 s) |
| B16 | bartholomew-charge-hold.png | front + side | 2 | Yes | Head down, rear end wiggling, ready to go (while the lane fills, 1 s) |
| B17 | bartholomew-charge-run.png | front + side | 4 | Yes | Full gallop, ears back, dust kicking up (0.5 s) |
| B18 | bartholomew-charge-skid.png | front + side | 3 | No | Skids to a stop, body squashing forward |
| B19 | bartholomew-antlers-stuck.png | front + side | 4 | Yes | Antlers jammed in the ground, legs scrabbling, very embarrassed (2 s recovery) |
| B20 | bartholomew-charge-recover.png | front | 3 | No | Charge with no antlers left: just a dizzy head shake instead of B19 (1 s) |

### Attack 2, Belly flop (teaches: leave the ring)

He hops (with effort) and lands on his belly; a shockwave ring spreads out with a safe gap right under him and safe ground outside the ring.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| B21 | bartholomew-flop-windup.png | front | 4 | No | Crouches, tiny legs trembling, cheeks puffed (0.7 s) |
| B22 | bartholomew-flop-air.png | front | 2 | Yes | In the air, legs tucked, perfectly round (code lifts him) |
| B23 | bartholomew-flop-land.png | front | 3 | No | Belly slam, body flattens and ripples |
| B24 | bartholomew-flop-recovery.png | front | 4 | No | Lying on his belly, legs kicking, rolls back up (1.5 s) |

### Attack 3, Bellow (teaches: don't stand in front of him)

A cone in front of him; the blast pushes players back and stuns for a moment, but deals little damage. Breaking the nest makes the bird stop joining in.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| B25 | bartholomew-bellow-windup.png | front + side | 3 | No | Huge inhale, chest and belly swell (0.5 s) |
| B26 | bartholomew-bellow-hold.png | front + side | 2 | Yes | Holding his breath, eyes watering (while the cone fills, 1 s) |
| B27 | bartholomew-bellow.png | front + side | 3 | No | Mouth wide, honking, head thrust forward (0.4 s) |

### Breakable parts (layers drawn by code at the head point)

Each part needs the 4 head poses (0 level, 1 lowered, 2 raised, 3 tilted back), side by side in one strip. Mirrored by code for left.

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| B28 | bartholomew-antler-left.png | 48 x 32 | 4 | Left antler, intact, one per pose |
| B29 | bartholomew-antler-left-broken.png | 48 x 32 | 4 | Snapped stump with a jagged end |
| B30 | bartholomew-antler-right.png | 48 x 32 | 4 | Right antler, intact |
| B31 | bartholomew-antler-right-broken.png | 48 x 32 | 4 | Snapped stump |
| B32 | bartholomew-nest.png | 32 x 24 | 4 | Bird nest with the bird's head poking out |
| B33 | bartholomew-nest-broken.png | 32 x 24 | 4 | Empty, flattened nest with a few twigs |

### Add: the angry bird (from the nest)

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| B34 | angry-bird-fly.png | 16 x 16 | 4 | Yes | Small furious bird flapping, eyebrows angled |
| B35 | angry-bird-swoop.png | 16 x 16 | 3 | No | Dives at a marked tile, beak first |
| B36 | angry-bird-hurt.png | 16 x 16 | 2 | No | Feathers puff out |
| B37 | angry-bird-poof.png | 16 x 16 | 4 | No | Pops into feathers and flies off home |

### Effects

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| E1 | bartholomew-dust-trail.png | 32 x 16 | 4 | No | Dust puffs left behind during the charge |
| E2 | bartholomew-skid-dirt.png | 48 x 32 | 4 | No | Clods of dirt sprayed at the end of the charge |
| E3 | bartholomew-shockwave-ring.png | 64 x 64 | 5 | No | Ring of dust and leaves rolling outward from the belly flop (cosmetic; the zone shows the danger) |
| E4 | bartholomew-bellow-cone.png | 64 x 48 | 4 | No | Visible sound blast: curved lines, flying leaves, pointing right (rotated by code) |
| E5 | bartholomew-antler-break.png | 32 x 32 | 5 | No | Bone chips and a crack flash when an antler snaps |
| E6 | bartholomew-steam.png | 16 x 16 | 4 | Yes | Nose steam for the Enraged mood |
| E7 | bartholomew-drool.png | 8 x 8 | 3 | No | Drool drip for the Exhausted mood |
| E8 | bartholomew-feathers.png | 16 x 16 | 4 | No | Feathers and twigs when the nest breaks |

### Clues (the hunt)

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| C1 | clue-hoofprints.png | 16 x 16 | 2 | Two variants of big hoof prints in the dirt, drawn on the ground layer |
| C2 | clue-snapped-twigs.png | 16 x 16 | 2 | Broken branches at moose-head height |
| C3 | clue-nibbled-bush.png | 16 x 16 | 1 | A bush with a moose-sized bite out of it |

### Items and mail

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| I1 | trophy-bartholomew.png | 16 x 16 | 1 | Bartholomew's Antler: a polished antler tip |
| I2 | part-bartholomew-antler-shard.png | 16 x 16 | 1 | Antler shard from breaking an antler |
| I3 | part-bartholomew-nest-twig.png | 16 x 16 | 1 | A twig with a feather tied on, from the nest |
| I4 | weapon-moosebreaker-hammer.png | 16 x 16 | 1 | Moosebreaker Hammer: a club with an antler head |
| I5 | wanted-bartholomew.png | 64 x 48 | 1 | Sketchy doodle of him for the sighting letter |

**Batch 2 total:** 68 files (53 rows, plus 15 side-facing copies of the front + side strips). Until they land, the code can show a tinted, scaled vanilla sprite as a placeholder, as it did for Mudmaw.

Rough count: about 50-70 strips per world boss including parts and moods, so roughly 400 strips for the seven.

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

## Batch 3: boss rewards (Mudmaw and Bartholomew)

Every boss gives four craftable rewards: a **wall trophy** you hang on a wall, a **weapon**, **boots** (the only vanilla armor with stats) and a **hat**. The recipes arrive by letter after the first kill. All of these are in the game now with stand-in sprites drawn by code (`src/StardewBaddies/assets/placeholders/`). Drop a finished PNG into `artwork/exports/` with the exact file name below and the next build uses it instead; nothing else needs to change.

Sizes and layouts the game expects:

- **Items, weapons and boots:** 16 x 16, one frame. A weapon's swing uses the same sprite, pointing up and right like vanilla weapons (handle bottom left).
- **Hats:** 20 x 80, four 20 x 20 cels stacked top to bottom: facing down, right, left, up. Drawn on the farmer's head like vanilla hats, so leave the bottom 4-5 px mostly empty for the face.
- **Wall trophies:** paintings, 16 px per tile. Hang on a wall (the top of the wall is out of view, so keep the plaque in the lower two thirds). One frame.
- **Boots on the farmer** are tinted from the game's shoe colour sheet; only the inventory icon is ours.

### Mudmaw (floor 10)

| # | File | Size | What it shows | Status |
| --- | --- | --- | --- | --- |
| R1 | `trophy-mudmaw.png` | 16 x 16 | Mudmaw's Core: the lily pad wrapped around a glowing green pebble (same as row 44) | Stand-in |
| R2 | `elite-essence.png` | 16 x 16 | Elite Essence: small glass vial of violet-gold smoke, cork stopper (same as row 43) | Stand-in |
| R3 | `weapon-bogslosh-mace.png` | 16 x 16 | Bogslosh Mace: club with a mud-caked stone head and a lily pad tied on with string (same as row 45). Its hits leave a mud splat (uses `mudmaw-mud-splat.png`, already delivered) | Stand-in |
| R4 | `boots-bogstomper.png` | 16 x 16 | Bogstomper Boots: squelchy mud-brown boots with a slime-green cuff, a drip on the toe | Stand-in |
| R5 | `hat-lily-pad.png` | 20 x 80 | Lily Pad Hat: Mudmaw's lily pad as a jaunty cap with a small pink flower, 4 facings | Stand-in |
| R6 | `wall-trophy-mudmaw.png` | 32 x 32 (2 x 2 tiles) | Mounted Mudmaw: Mudmaw's grinning face on a wooden plaque, a bit shiny, lily pad on top | Stand-in |

### Bartholomew (world boss)

| # | File | Size | What it shows | Status |
| --- | --- | --- | --- | --- |
| R7 | `trophy-bartholomew.png` | 16 x 16 | Bartholomew's Antler (row I1) | Delivered |
| R8 | `part-bartholomew-antler-shard.png` | 16 x 16 | Antler Shard (row I2) | Delivered |
| R9 | `part-bartholomew-nest-twig.png` | 16 x 16 | Nest Twig (row I3) | Delivered |
| R10 | `weapon-moosebreaker-hammer.png` | 16 x 16 | Moosebreaker Hammer (row I4) | Delivered |
| R11 | `boots-moosehide.png` | 16 x 16 | Moosehide Boots: big fuzzy chestnut boots with cream trim and a hoof-shaped sole | Stand-in |
| R12 | `hat-antler-helm.png` | 20 x 80 | Antler Helm: a brown fur cap with two pale-bone antlers, 4 facings (side views show one antler in front of the other) | Stand-in |
| R13 | `wall-trophy-bartholomew.png` | 48 x 32 (3 x 2 tiles) | Mounted Bartholomew: his head on a plaque, full antlers spread wide, the nest with the grumpy bird glaring out | Stand-in |

**Batch 3 total:** 9 new files to draw (R1-R6 and R11-R13); R7-R10 are already in.

## Batch 4: Rootmother, the floor 20 boss

A round cave beetle-queen with a bark-brown shell, root tendrils for legs and a tiny crown of glowing mushrooms. Bossy and proud, a bit of a show-off. Body bark brown and moss green; accent colour (her effects) acid lime.

- **Body frame 32 x 32**, anchor bottom centre (16, 31), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 32 x 32 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 4.1 | `rootmother-idle.png` | front + side | 4 | Yes | Shell rises and falls, crown mushrooms glow in turn, one root taps impatiently |
| 4.2 | `rootmother-sleep.png` | front | 2 | Yes | Tucked into her shell, roots curled, mushrooms dim and pulse slowly |
| 4.3 | `rootmother-wake.png` | front | 4 | No | Shell pops open, roots unfurl, crown lights up, she preens |
| 4.4 | `rootmother-move.png` | front + side | 4 | Yes | Root legs scuttle in a ripple, shell bobs |
| 4.5 | `rootmother-hurt.png` | front | 2 | No | Shell snaps shut for a moment |
| 4.6 | `rootmother-recovery.png` | front | 3 | Yes | Upside down on her shell, roots waving, mushrooms flickering |
| 4.7 | `rootmother-stagger.png` | front | 3 | Yes | Spinning slowly on her shell like a top, dizzy eyes |
| 4.8 | `rootmother-phase-roar.png` | front | 4 | No | Rears up, mushroom crown flares, roots spread wide |
| 4.9 | `rootmother-death.png` | front | 6 | No | Rolls onto her back, roots wave goodbye, the crown pops off and she curls up asleep |

### Attack 1, Burrow and erupt (teaches: watch the ground move)

She digs in; a mound of dirt follows the player, locks, and she bursts up under it.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 4.10 | `rootmother-burrow-windup.png` | front + side | 3 | No | Roots dig, shell tilts nose-down, dirt flies |
| 4.11 | `rootmother-burrow-hold.png` | front + side | 2 | Yes | Only the crown and a mound visible, wiggling (code moves the mound) |
| 4.12 | `rootmother-burrow-strike.png` | front + side | 3 | No | Bursts up out of the ground, roots wide, dirt raining |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 4.13 | `rootmother-burrow-mound.png` | 32 x 16 | 3 | Yes | Moving mound of dirt with the crown poking out (tracks the player) |
| 4.14 | `rootmother-erupt-dirt.png` | 48 x 48 | 4 | No | Dirt and pebbles exploding up from the eruption |

### Attack 2, Acid line (teaches: step off the line)

She rears and spits a straight line of acid that splashes along the marked lane.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 4.15 | `rootmother-acid-line-windup.png` | front + side | 3 | No | Leans back, abdomen glows lime |
| 4.16 | `rootmother-acid-line-hold.png` | front + side | 2 | Yes | Mouth full and glowing, drips falling |
| 4.17 | `rootmother-acid-line-strike.png` | front + side | 3 | No | Spits forward, recoils a little |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 4.18 | `rootmother-acid-splash.png` | 16 x 16 | 4 | No | Acid splash on each lane tile |
| 4.19 | `rootmother-acid-puddle.png` | 16 x 16 | 2 | Yes | Harmless fizzing puddle that fades (cosmetic) |

### Adds and extra effects

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 4.20 | `beetle-grub-move.png` | 16 x 16 | 4 | Yes | Chubby pale grub inching along (phase 2 add) |
| 4.21 | `beetle-grub-hurt.png` | 16 x 16 | 2 | No | Grub curls up |
| 4.22 | `beetle-grub-poof.png` | 16 x 16 | 4 | No | Grub pops into a puff of dirt |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Rootmother** (wall trophy), **Rootsnare Whip-Sword** (slashing sword, 14-26 damage; Hits have a 20% chance to root a monster in place for 1 s), **Rootwalker Boots** (2 defense, 2 immunity), **Mushroom Crown** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 4.23 | `trophy-rootmother.png` | 16 x 16 | Trophy: **Rootmother's Crown**. A ring of tiny glowing mushrooms on a root band |
| 4.24 | `weapon-rootsnare-whip-sword.png` | 16 x 16 | Weapon: **Rootsnare Whip-Sword** (slashing sword). A slim sword whose blade is a twisted root, mushroom on the pommel |
| 4.25 | `boots-rootwalker-boots.png` | 16 x 16 | Boots: **Rootwalker Boots**. Bark boots with little roots for laces |
| 4.26 | `hat-mushroom-crown.png` | 20 x 80 | Hat: **Mushroom Crown**. A crown of three glowing cave mushrooms. 4 facings stacked: down, right, left, up |
| 4.27 | `wall-trophy-rootmother.png` | 32 x 32 | Wall trophy: **Mounted Rootmother**. Her shell on a plaque, crown on top, roots curling round the edges |

**Batch 4 total:** about 27 rows (39 files counting side copies).

## Batch 5: Sir Rustvow, the Empty Armour, the floor 30 boss

A rusty suit of armour with a helmet two sizes too big and a moth living in the visor. Nobody is inside; he still thinks he's on duty. Body rust orange and dull steel; accent colour (his effects) pale gold.

- **Body frame 32 x 32**, anchor bottom centre (16, 31), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only. This boss also needs up-facing idle and move (`-up`).
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 32 x 32 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 5.1 | `rustvow-idle.png` | front + side | 4 | Yes | Stands to attention, wobbles, the moth peeks out of the visor and back in |
| 5.2 | `rustvow-sleep.png` | front | 2 | Yes | Slumped against nothing, helmet tipped over the eyes, moth snoring |
| 5.3 | `rustvow-wake.png` | front | 4 | No | Clanks upright, salutes, helmet falls over his eyes and he pushes it up |
| 5.4 | `rustvow-move.png` | front + side | 4 | Yes | Stiff clanking march, sword over the shoulder |
| 5.5 | `rustvow-hurt.png` | front | 2 | No | Helmet spins round once |
| 5.6 | `rustvow-recovery.png` | front | 3 | Yes | Bent over, sword stuck in the floor, catching breath he doesn't have |
| 5.7 | `rustvow-stagger.png` | front | 3 | Yes | Pieces float apart and wobble back together |
| 5.8 | `rustvow-phase-roar.png` | front | 4 | No | Raises the sword high, the moth flies a lap round his head |
| 5.9 | `rustvow-death.png` | front | 6 | No | Falls apart into a pile of armour; the helmet rolls, the moth flies out and waves |

### Attack 1, Raised-sword cleave (teaches: get out of the cone)

He raises the sword and holds it for a full second, then cleaves a cone in front of him.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 5.10 | `rustvow-cleave-windup.png` | front + side | 3 | No | Lifts the sword with both hands, heavy and slow |
| 5.11 | `rustvow-cleave-hold.png` | front + side | 2 | Yes | Sword high, shaking with effort, the moth hides |
| 5.12 | `rustvow-cleave-strike.png` | front + side | 3 | No | Big downward cleave, sparks where it hits |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 5.13 | `rustvow-cleave-arc.png` | 48 x 48 | 3 | No | Pale-gold arc of the cleave, pointing down (rotated by code) |

### Attack 2, Three-hit combo (phase 2) (teaches: count to three)

From 50% health: three short marked swings in a row, each with its own zone and a gap after each hit.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 5.14 | `rustvow-combo-windup.png` | front + side | 3 | No | Steps in, sword drawn back to the right |
| 5.15 | `rustvow-combo-hold.png` | front + side | 2 | Yes | Each swing's ready pose (code holds it) |
| 5.16 | `rustvow-combo-strike.png` | front + side | 3 | No | Three swings: right-to-left, left-to-right, overhead (one strip, 3 key frames per swing) |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 5.17 | `rustvow-combo-strike.png` | 32 x 32 | 9 | No | All three swings in one strip, 3 frames each (code plays a third at a time) |

### Attack 3, Shield shove (teaches: step aside)

Raises his shield and shoves forward down a short lane.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 5.18 | `rustvow-shield-charge-windup.png` | front + side | 3 | No | Shield up, feet planted |
| 5.19 | `rustvow-shield-charge-hold.png` | front + side | 2 | Yes | Leaning in behind the shield |
| 5.20 | `rustvow-shield-charge-strike.png` | front + side | 3 | No | Lunges forward, shield first |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 5.21 | `rustvow-skid-sparks.png` | 32 x 16 | 3 | No | Sparks under his feet at the end of the shove |

### Adds and extra effects

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 5.22 | `rust-moth-fly.png` | 16 x 16 | 4 | Yes | His visor moth, cross, fluttering at you (phase 2 add) |
| 5.23 | `rust-moth-poof.png` | 16 x 16 | 4 | No | Moth puffs into rust dust |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Rustvow** (wall trophy), **Oathkeeper Blade** (slashing sword, 16-30 damage; Every third hit in a row does double damage), **Clanking Sabatons** (3 defense, 1 immunity), **Too-Big Helm** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 5.24 | `trophy-rustvow.png` | 16 x 16 | Trophy: **Rustvow's Broken Oath**. A cracked wax seal on a rusty ribbon |
| 5.25 | `weapon-oathkeeper-blade.png` | 16 x 16 | Weapon: **Oathkeeper Blade** (slashing sword). A straight knightly sword, rust on the edge, gold on the hilt |
| 5.26 | `boots-clanking-sabatons.png` | 16 x 16 | Boots: **Clanking Sabatons**. Rusty armoured boots with pointy toes |
| 5.27 | `hat-too-big-helm.png` | 20 x 80 | Hat: **Too-Big Helm**. Sir Rustvow's helmet, slightly too big, visor up, the moth peeking out. 4 facings stacked: down, right, left, up |
| 5.28 | `wall-trophy-rustvow.png` | 32 x 32 | Wall trophy: **Mounted Rustvow**. His helmet on a plaque, crossed sword behind it, the moth sitting on top |

**Batch 5 total:** about 28 rows (40 files counting side copies).

## Batch 6: Rimeback, the floor 40 boss

A shaggy frost bear-badger with icicles down its back and rosy cheeks. Grumpy until you see it sneeze. Body snow white and slate blue; accent colour (its effects) icy cyan.

- **Body frame 32 x 32**, anchor bottom centre (16, 31), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 32 x 32 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 6.1 | `rimeback-idle.png` | front + side | 4 | Yes | Breath puffs, scratches an ear, icicles clink |
| 6.2 | `rimeback-sleep.png` | front | 2 | Yes | Curled in a ball, snoring frost |
| 6.3 | `rimeback-wake.png` | front | 4 | No | Unrolls with a big yawn, shakes snow off |
| 6.4 | `rimeback-move.png` | front + side | 4 | Yes | Lumbering four-legged trot |
| 6.5 | `rimeback-hurt.png` | front | 2 | No | Flinches, a puff of snow falls off |
| 6.6 | `rimeback-recovery.png` | front | 3 | Yes | Sitting down, panting, a sneeze builds |
| 6.7 | `rimeback-stagger.png` | front | 3 | Yes | Sliding on its own ice, legs splayed |
| 6.8 | `rimeback-phase-roar.png` | front | 4 | No | Stands on hind legs, icicles flare out |
| 6.9 | `rimeback-death.png` | front | 6 | No | Sneezes itself over, rolls into a snowball and stops |

### Attack 1, Ice ring (teaches: stand in the middle)

It stamps; a ring of ice spikes rises around it, safe in the centre and outside.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 6.10 | `rimeback-ice-ring-windup.png` | front + side | 3 | No | Lifts both front paws high |
| 6.11 | `rimeback-ice-ring-hold.png` | front + side | 2 | Yes | Paws up, frost gathering below |
| 6.12 | `rimeback-ice-ring-strike.png` | front + side | 3 | No | Stamps down, frost bursts out |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 6.13 | `rimeback-ice-ring.png` | 80 x 80 | 4 | No | Ring of ice spikes rising and shattering |

### Attack 2, Belly slide (teaches: step off the lane)

It flops on its belly and slides down a marked lane, leaving frost behind.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 6.14 | `rimeback-charge-windup.png` | front + side | 3 | No | Crouches low, wiggles |
| 6.15 | `rimeback-charge-hold.png` | front + side | 2 | Yes | Belly down, back legs paddling |
| 6.16 | `rimeback-charge-strike.png` | front + side | 3 | No | Sliding, arms out, cheeks puffed |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 6.17 | `rimeback-frost-trail.png` | 16 x 16 | 3 | No | Frost left on each tile of the slide (fades) |

### Attack 3, Back shake (teaches: watch the falling shards)

It shakes like a wet dog; icicles fly off and land on several marked tiles.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 6.18 | `rimeback-back-shake-windup.png` | front + side | 3 | No | Body twists one way, fur bunching |
| 6.19 | `rimeback-back-shake-hold.png` | front + side | 2 | Yes | Twisted and trembling |
| 6.20 | `rimeback-back-shake-strike.png` | front + side | 3 | No | Shakes hard, icicles flying |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 6.21 | `ice-shard.png` | 16 x 16 | 4 | Yes | Spinning icicle projectile |
| 6.22 | `ice-shard-shatter.png` | 16 x 16 | 3 | No | Icicle shattering on the ground |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Rimeback** (wall trophy), **Rimefang Dagger** (dagger, 22-38 damage; Every 5th hit freezes a monster for 1 s), **Snowpaw Boots** (3 defense, 2 immunity), **Rimeback Earmuff Hood** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 6.23 | `trophy-rimeback.png` | 16 x 16 | Trophy: **Rimeback Icicle**. A thick, glowing icicle with a tuft of white fur |
| 6.24 | `weapon-rimefang-dagger.png` | 16 x 16 | Weapon: **Rimefang Dagger** (dagger). A dagger of blue ice in a fur-wrapped grip |
| 6.25 | `boots-snowpaw-boots.png` | 16 x 16 | Boots: **Snowpaw Boots**. Furry white boots with blue claws on the toes |
| 6.26 | `hat-rimeback-earmuff-hood.png` | 20 x 80 | Hat: **Rimeback Earmuff Hood**. A fluffy white hood with round bear ears. 4 facings stacked: down, right, left, up |
| 6.27 | `wall-trophy-rimeback.png` | 32 x 32 | Wall trophy: **Mounted Rimeback**. Its rosy-cheeked head on a plaque, icicles along the top |

**Batch 6 total:** about 27 rows (39 files counting side copies).

## Batch 7: Glasswing Matriarch, the floor 50 boss

A huge pale moth with frosted-glass wings and a fluffy collar. Elegant and a little vain. Body pearl white and lilac; accent colour (her effects) frosty silver-blue.

- **Body frame 48 x 48**, anchor bottom centre (24, 47), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 48 x 48 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 7.1 | `glasswing-idle.png` | front + side | 4 | Yes | Hovering, wings slowly opening and closing, antennae twitching |
| 7.2 | `glasswing-sleep.png` | front | 2 | Yes | Wings folded like a tent, resting on the floor |
| 7.3 | `glasswing-wake.png` | front | 4 | No | Wings snap open with a shimmer, she fluffs her collar |
| 7.4 | `glasswing-move.png` | front + side | 4 | Yes | Fluttering drift, body bobbing |
| 7.5 | `glasswing-hurt.png` | front | 2 | No | Wings jerk shut for a moment |
| 7.6 | `glasswing-recovery.png` | front | 3 | Yes | Landed, wings drooped and dusty, breathing hard |
| 7.7 | `glasswing-stagger.png` | front | 3 | Yes | Spiralling down in a wobbly loop |
| 7.8 | `glasswing-phase-roar.png` | front | 4 | No | Wings flare to full size, glitter bursts off them |
| 7.9 | `glasswing-death.png` | front | 6 | No | Flutters down like a falling leaf, wings fold, she sneezes out a puff of dust |

### Attack 1, Diving cross (teaches: leave the cross)

She flies up off screen; a cross of marked lanes appears and she dives into its centre.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 7.10 | `glasswing-dive-cross-windup.png` | front + side | 3 | No | Wings beat hard, she rises |
| 7.11 | `glasswing-dive-cross-hold.png` | front + side | 2 | Yes | Out of sight; only her shadow, circling (code) |
| 7.12 | `glasswing-dive-cross-strike.png` | front + side | 3 | No | Dives down wings-first, frost bursting along the cross |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 7.13 | `glasswing-shadow.png` | 48 x 24 | 2 | Yes | Moth-shaped shadow on the ground while she's up high |

### Attack 2, Frost dust (teaches: don't stand in front of her)

She fans her wings; a cone of frost dust blows forward.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 7.14 | `glasswing-dust-cone-windup.png` | front + side | 3 | No | Wings drawn back |
| 7.15 | `glasswing-dust-cone-hold.png` | front + side | 2 | Yes | Wings fully back, glittering |
| 7.16 | `glasswing-dust-cone-strike.png` | front + side | 3 | No | Big forward fan of the wings |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 7.17 | `glasswing-frost-dust.png` | 48 x 48 | 4 | No | Cone of glittering frost dust, pointing right (rotated by code) |

### Attack 3, Wing shield (teaches: wait for it)

She wraps her wings round herself; hits glance off until the shield drops (no zone).

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 7.18 | `glasswing-wing-shield-windup.png` | front + side | 3 | No | Wings sweep inward |
| 7.19 | `glasswing-wing-shield-hold.png` | front + side | 2 | Yes | Wrapped in glassy wings, faint shine |
| 7.20 | `glasswing-wing-shield-strike.png` | front + side | 3 | No | Wings flick open, she's dizzy for a moment |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 7.21 | `glasswing-shield-glint.png` | 32 x 32 | 3 | No | Glint when a hit bounces off the shield |

### Adds and extra effects

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 7.22 | `mothling-fly.png` | 16 x 16 | 4 | Yes | Little fluffy moth, buzzing at you (phase 2 add) |
| 7.23 | `mothling-poof.png` | 16 x 16 | 4 | No | Mothling bursts into glitter |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Glasswing** (wall trophy), **Frostwing Rapier** (stabbing sword, 26-42 damage; Critical hits throw out a small frost cone), **Glasswing Slippers** (3 defense, 3 immunity), **Moth Antennae Headband** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 7.24 | `trophy-glasswing.png` | 16 x 16 | Trophy: **Glasswing Scale**. A frosted-glass wing scale, catching the light |
| 7.25 | `weapon-frostwing-rapier.png` | 16 x 16 | Weapon: **Frostwing Rapier** (stabbing sword). A thin stabbing blade like a moth's antenna, glass guard |
| 7.26 | `boots-glasswing-slippers.png` | 16 x 16 | Boots: **Glasswing Slippers**. Silvery slippers with tiny wings at the heels |
| 7.27 | `hat-moth-antennae-headband.png` | 20 x 80 | Hat: **Moth Antennae Headband**. Two fluffy feathered antennae on a band. 4 facings stacked: down, right, left, up |
| 7.28 | `wall-trophy-glasswing.png` | 48 x 32 | Wall trophy: **Mounted Glasswing**. Her wings spread wide in a frame, like a pinned butterfly but smiling |

**Batch 7 total:** about 28 rows (40 files counting side copies).

## Batch 8: The Frozen Choir, the floor 60 boss

Three small ghosts in choir robes, each holding a candle and singing at a different pitch: tall blue (low), middle teal (mid), tiny pink (high). Earnest, off-key, very proud. Accent colour (their effects) candle gold.

This boss is **3 characters**: every body strip is needed once per character, as separate files with the suffix shown in the look above. Each is 32 x 32.

- **Body frame 32 x 32**, anchor bottom centre (16, 31), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 32 x 32 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 8.1 | `choir-idle.png` | front + side | 4 | Yes | Swaying while humming, candle flames flicker (one strip per ghost: -low, -mid, -high) |
| 8.2 | `choir-sleep.png` | front | 2 | Yes | Candles out, heads bowed, faint z's |
| 8.3 | `choir-wake.png` | front | 4 | No | Candles light one by one, they clear their throats |
| 8.4 | `choir-move.png` | front + side | 4 | Yes | Floating glide, robes trailing |
| 8.5 | `choir-hurt.png` | front | 2 | No | Candle gutters, ghost blinks |
| 8.6 | `choir-recovery.png` | front | 3 | Yes | Out of breath, candle drooping, hand on chest |
| 8.7 | `choir-stagger.png` | front | 3 | Yes | Spinning on the spot, hymn sheet flying |
| 8.8 | `choir-phase-roar.png` | front | 4 | No | All three hit one big note together, flames flare |
| 8.9 | `choir-death.png` | front | 6 | No | Each takes a bow and fades out, candles last |

### Attack 1, Solo note (teaches: watch who's singing)

One ghost at a time sings; rings of sound pulse out around that ghost only.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 8.10 | `choir-sing-windup.png` | front + side | 3 | No | Ghost takes a big breath, chest puffs |
| 8.11 | `choir-sing-hold.png` | front + side | 2 | Yes | Mouth open in an O, note symbol forming (code) |
| 8.12 | `choir-sing-strike.png` | front + side | 3 | No | Belts the note, robes blown back |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 8.13 | `choir-note-ring.png` | 48 x 48 | 4 | No | Ring of gold music notes rippling outward |

### Attack 2, Harmony beam (teaches: don't stand between two of them)

Two ghosts sing together; a beam links them and sweeps across the floor.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 8.14 | `choir-beam-link-windup.png` | front + side | 3 | No | Two ghosts turn to face each other |
| 8.15 | `choir-beam-link-hold.png` | front + side | 2 | Yes | Holding a long note, a thin line between them |
| 8.16 | `choir-beam-link-strike.png` | front + side | 3 | No | Full harmony, beam blazing |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 8.17 | `choir-beam.png` | 16 x 16 | 4 | Yes | Beam segment tile, gold and wavy (code tiles it along the line) |

### Attack 3, Solo swoop (teaches: step off the lane)

The smallest ghost swoops down a marked lane, singing all the way.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 8.18 | `choir-solo-swoop-windup.png` | front + side | 3 | No | Tiny ghost rises, eyes shining |
| 8.19 | `choir-solo-swoop-hold.png` | front + side | 2 | Yes | Hovering, leaning forward |
| 8.20 | `choir-solo-swoop-strike.png` | front + side | 3 | No | Swoops forward, a trail of notes |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 8.21 | `choir-note-trail.png` | 16 x 16 | 3 | No | Music notes left along the swoop |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Choir** (wall trophy), **Hymnal Halberd** (stabbing sword, 30-46 damage; Hits ring a note; every 4th hit sends a small sound ring that pushes monsters back), **Choirstep Boots** (4 defense, 2 immunity), **Candle Crown** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 8.22 | `trophy-choir.png` | 16 x 16 | Trophy: **Choir Candle**. A cold-burning candle with a blue flame and a ribbon of sheet music |
| 8.23 | `weapon-hymnal-halberd.png` | 16 x 16 | Weapon: **Hymnal Halberd** (stabbing sword). A long stabbing spear with a little bell on the head |
| 8.24 | `boots-choirstep-boots.png` | 16 x 16 | Boots: **Choirstep Boots**. Soft robed boots that leave faint music notes |
| 8.25 | `hat-candle-crown.png` | 20 x 80 | Hat: **Candle Crown**. A ring of three little cold candles, one of each ghost's colour. 4 facings stacked: down, right, left, up |
| 8.26 | `wall-trophy-choir.png` | 48 x 32 | Wall trophy: **Mounted Choir**. The three ghosts' candles on a long plaque with a sheet of music behind |

**Batch 8 total:** about 26 rows (38 files counting side copies).

## Batch 9: Old Grindstone, the floor 70 boss

A grumpy boulder golem with a millstone for a belly and mossy eyebrows. Slow, stubborn, secretly soft-hearted. Body grey granite and moss green; accent colour (his effects) sandy dust.

- **Body frame 48 x 48**, anchor bottom centre (24, 47), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 48 x 48 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 9.1 | `grindstone-idle.png` | front + side | 4 | Yes | Breathing gravel, eyebrows twitching, the millstone turns a notch |
| 9.2 | `grindstone-sleep.png` | front | 2 | Yes | Looks exactly like a big rock, a snore gap in the middle |
| 9.3 | `grindstone-wake.png` | front | 4 | No | Eyes open in the rock, it unfolds with a crunch |
| 9.4 | `grindstone-move.png` | front + side | 4 | Yes | Heavy stomping walk, dust under each foot |
| 9.5 | `grindstone-hurt.png` | front | 2 | No | A chip of stone flies off |
| 9.6 | `grindstone-recovery.png` | front | 3 | Yes | Leaning on one fist, millstone spinning slowly to a stop |
| 9.7 | `grindstone-stagger.png` | front | 3 | Yes | Spinning like a top on the millstone |
| 9.8 | `grindstone-phase-roar.png` | front | 4 | No | Pounds its chest, moss shakes loose |
| 9.9 | `grindstone-death.png` | front | 6 | No | Crumbles into a neat pile of stones with the eyebrows on top |

### Attack 1, Ground slam (teaches: leave the rings)

Lifts both fists and slams; shockwave rings roll out one after another.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 9.10 | `grindstone-slam-windup.png` | front + side | 3 | No | Raises both fists overhead |
| 9.11 | `grindstone-slam-hold.png` | front + side | 2 | Yes | Fists high, rocks trickling down |
| 9.12 | `grindstone-slam-strike.png` | front + side | 3 | No | Slam, the floor cracks |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 9.13 | `grindstone-rock-ring.png` | 96 x 96 | 4 | No | Ring of rocks and dust rolling out |

### Attack 2, Lane roll (teaches: step off the lane)

Curls into a boulder and rolls across marked lanes, bouncing off the wall.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 9.14 | `grindstone-roll-windup.png` | front + side | 3 | No | Tucks in limbs, becoming round |
| 9.15 | `grindstone-roll-hold.png` | front + side | 2 | Yes | Fully round, rocking in place |
| 9.16 | `grindstone-roll-strike.png` | front + side | 3 | No | Rolling ball, the millstone a blur |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 9.17 | `grindstone-roll-dust.png` | 32 x 16 | 4 | No | Dust kicked up while rolling |

### Attack 3, Pebble toss (teaches: watch the landing marks)

Scoops up gravel and tosses pebbles onto several marked tiles.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 9.18 | `grindstone-pebble-toss-windup.png` | front + side | 3 | No | Scoops gravel from its millstone |
| 9.19 | `grindstone-pebble-toss-hold.png` | front + side | 2 | Yes | Arm back, fist full of gravel |
| 9.20 | `grindstone-pebble-toss-strike.png` | front + side | 3 | No | Throws, pebbles spraying |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 9.21 | `grindstone-pebble.png` | 16 x 16 | 4 | Yes | Tumbling pebble projectile |
| 9.22 | `grindstone-pebble-land.png` | 16 x 16 | 3 | No | Pebble bounce and dust |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Grindstone** (wall trophy), **Millstone Maul** (club or hammer, 34-52 damage; Hits on a staggered or stunned monster do +50% damage), **Gravel Treads** (4 defense, 3 immunity), **Mossy Brow Cap** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 9.23 | `trophy-grindstone.png` | 16 x 16 | Trophy: **Grindstone Heart**. A small round millstone with a heart-shaped crack, mossy edge |
| 9.24 | `weapon-millstone-maul.png` | 16 x 16 | Weapon: **Millstone Maul** (club or hammer). A huge stone hammer with a millstone head |
| 9.25 | `boots-gravel-treads.png` | 16 x 16 | Boots: **Gravel Treads**. Heavy stone boots with moss tufts |
| 9.26 | `hat-mossy-brow-cap.png` | 20 x 80 | Hat: **Mossy Brow Cap**. A stone cap with two big mossy eyebrows. 4 facings stacked: down, right, left, up |
| 9.27 | `wall-trophy-grindstone.png` | 48 x 32 | Wall trophy: **Mounted Grindstone**. His grumpy stone face on a plaque, moss eyebrows hanging over the edge |

**Batch 9 total:** about 27 rows (39 files counting side copies).

## Batch 10: Cindershell, the floor 80 boss

A lava tortoise with a cracked, glowing shell, sleepy eyes and a tiny volcano on its back. Very slow, unbothered, accidentally dangerous. Body charcoal and ember orange; accent colour (its effects) lava orange and yellow.

- **Body frame 48 x 48**, anchor bottom centre (24, 47), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 48 x 48 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 10.1 | `cindershell-idle.png` | front + side | 4 | Yes | Slow blink, the little volcano puffs smoke |
| 10.2 | `cindershell-sleep.png` | front | 2 | Yes | Head and legs pulled in, shell glowing softly |
| 10.3 | `cindershell-wake.png` | front | 4 | No | Head pokes out, yawns a puff of smoke |
| 10.4 | `cindershell-move.png` | front + side | 4 | Yes | Very slow plod, shell rocking |
| 10.5 | `cindershell-hurt.png` | front | 2 | No | Head pops back into the shell for a moment |
| 10.6 | `cindershell-recovery.png` | front | 3 | Yes | Head drooping out of the shell, volcano sputtering out |
| 10.7 | `cindershell-stagger.png` | front | 3 | Yes | Flipped onto its back, legs paddling |
| 10.8 | `cindershell-phase-roar.png` | front | 4 | No | Volcano erupts in a big plume, cracks blaze |
| 10.9 | `cindershell-death.png` | front | 6 | No | Shell cools to grey, it settles down for a nap and the volcano puffs one last smoke ring |

### Attack 1, Fireball volley (teaches: follow the drawn paths)

The volcano spits fireballs that fly along drawn paths to marked tiles.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 10.10 | `cindershell-fireball-volley-windup.png` | front + side | 3 | No | Volcano rumbles, cracks brighten |
| 10.11 | `cindershell-fireball-volley-hold.png` | front + side | 2 | Yes | Volcano glowing at the top, shaking |
| 10.12 | `cindershell-fireball-volley-strike.png` | front + side | 3 | No | Fireballs burst out of the volcano |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 10.13 | `cindershell-fireball.png` | 16 x 16 | 4 | Yes | Flickering fireball projectile |
| 10.14 | `cindershell-fire-splash.png` | 32 x 32 | 4 | No | Fireball landing splash |

### Attack 2, Shell spin (teaches: leave the ring)

Pulls into its shell and spins; a ring of heat around it.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 10.15 | `cindershell-shell-spin-windup.png` | front + side | 3 | No | Pulls head and legs in |
| 10.16 | `cindershell-shell-spin-hold.png` | front + side | 2 | Yes | Shell starts turning, sparks |
| 10.17 | `cindershell-shell-spin-strike.png` | front + side | 3 | No | Spinning shell, a ring of fire |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 10.18 | `cindershell-heat-ring.png` | 64 x 64 | 4 | No | Ring of heat shimmer and embers |

### Attack 3, Eruption (teaches: watch the cracks)

Lava cracks spread across marked tiles, then flare up.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 10.19 | `cindershell-eruption-windup.png` | front + side | 3 | No | Stamps one foot slowly |
| 10.20 | `cindershell-eruption-hold.png` | front + side | 2 | Yes | Cracks glowing in the ground (zone) |
| 10.21 | `cindershell-eruption-strike.png` | front + side | 3 | No | Lava flares up out of the cracks |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 10.22 | `cindershell-lava-crack.png` | 16 x 16 | 3 | No | Cracked floor tile that glows then flares (code places one per tile) |

### Adds and extra effects

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 10.23 | `ember-sprite-move.png` | 16 x 16 | 4 | Yes | Little hopping ember with a face (phase 2 add) |
| 10.24 | `ember-sprite-poof.png` | 16 x 16 | 4 | No | Ember puffs into smoke |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Cindershell** (wall trophy), **Cinderguard Sword** (slashing sword, 40-56 damage; Blocking with the special move reflects fireballs), **Cinderstep Boots** (5 defense, 2 immunity), **Little Volcano Hat** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 10.25 | `trophy-cindershell.png` | 16 x 16 | Trophy: **Cindershell Plate**. A glowing hexagon of lava shell |
| 10.26 | `weapon-cinderguard-sword.png` | 16 x 16 | Weapon: **Cinderguard Sword** (slashing sword). A broad sword with a shell-plate guard and a glowing crack down the blade |
| 10.27 | `boots-cinderstep-boots.png` | 16 x 16 | Boots: **Cinderstep Boots**. Charcoal boots with glowing cracks; they leave tiny embers |
| 10.28 | `hat-little-volcano-hat.png` | 20 x 80 | Hat: **Little Volcano Hat**. A tiny smoking volcano that sits on your head. 4 facings stacked: down, right, left, up |
| 10.29 | `wall-trophy-cindershell.png` | 48 x 32 | Wall trophy: **Mounted Cindershell**. Its sleepy face and shell plate on a plaque, the volcano puffing |

**Batch 10 total:** about 29 rows (41 files counting side copies).

## Batch 11: The Ember Twins, the floor 90 boss

Two fire imps: Fen is tall and grumpy, Pip is short and gleeful. They mirror each other's moves and bicker. Bodies red and orange (Fen) and yellow and orange (Pip); accent colour (their effects) bright flame orange. One file per twin: -fen and -pip.

This boss is **2 characters**: every body strip is needed once per character, as separate files with the suffix shown in the look above. Each is 32 x 32.

- **Body frame 32 x 32**, anchor bottom centre (16, 31), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 32 x 32 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 11.1 | `embertwins-idle.png` | front + side | 4 | Yes | Fen arms crossed, tapping a foot; Pip bouncing on the spot |
| 11.2 | `embertwins-sleep.png` | front | 2 | Yes | Back to back, tiny flames low |
| 11.3 | `embertwins-wake.png` | front | 4 | No | Jump up, high five, flames whoosh |
| 11.4 | `embertwins-move.png` | front + side | 4 | Yes | Fen strides, Pip skips |
| 11.5 | `embertwins-hurt.png` | front | 2 | No | Flame on the head sputters |
| 11.6 | `embertwins-recovery.png` | front | 3 | Yes | Hands on knees, flames small, glaring at each other |
| 11.7 | `embertwins-stagger.png` | front | 3 | Yes | Spinning in a little fire whirl |
| 11.8 | `embertwins-phase-roar.png` | front | 4 | No | Both stomp at once, flames double in size |
| 11.9 | `embertwins-death.png` | front | 6 | No | They bump into each other, argue and fizzle out into two little smoke clouds |

### Attack 1, Mirror dash (teaches: step out of both lanes)

Each twin dashes down its own marked lane at the same time, mirrored.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 11.10 | `embertwins-mirror-dash-windup.png` | front + side | 3 | No | Crouch, flames trail back |
| 11.11 | `embertwins-mirror-dash-hold.png` | front + side | 2 | Yes | Leaning forward, matching poses |
| 11.12 | `embertwins-mirror-dash-strike.png` | front + side | 3 | No | Dash, a streak of fire |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 11.13 | `ember-twins-dash-trail.png` | 32 x 16 | 4 | No | Fire streak left behind a dash |

### Attack 2, Fire cross (teaches: leave the cross)

They hold hands across the arena; a cross of fire forms between them.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 11.14 | `embertwins-fire-cross-windup.png` | front + side | 3 | No | Reach toward each other |
| 11.15 | `embertwins-fire-cross-hold.png` | front + side | 2 | Yes | Flames joining in the middle (zone fills) |
| 11.16 | `embertwins-fire-cross-strike.png` | front + side | 3 | No | Fire bursts along the cross |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 11.17 | `ember-twins-fire-tile.png` | 16 x 16 | 4 | No | Flame tile for the cross (code places one per tile) |

### Attack 3, Swap (teaches: keep track of them)

They swap places in a puff; the one you were hitting is now over there.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 11.18 | `embertwins-swap-windup.png` | front + side | 3 | No | Wink at each other |
| 11.19 | `embertwins-swap-hold.png` | front + side | 2 | Yes | Spinning in place |
| 11.20 | `embertwins-swap-strike.png` | front + side | 3 | No | Poof |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 11.21 | `ember-twins-swap-puff.png` | 32 x 32 | 4 | No | Smoke puff with sparks |

### Adds and extra effects

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 11.22 | `ember-twins-tether.png` | 16 x 16 | 4 | Yes | Wavy flame tether between the twins (tiled by code) |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Ember Twins** (wall trophy), **Twinflame Daggers** (dagger, 44-60 damage; Every hit alternates fire and spark; a matching pair deals a small burst), **Twinstep Boots** (4 defense, 4 immunity), **Imp Horns** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 11.23 | `trophy-embertwins.png` | 16 x 16 | Trophy: **Twin Embers**. Two little flames in a glass bauble, one red, one yellow |
| 11.24 | `weapon-twinflame-daggers.png` | 16 x 16 | Weapon: **Twinflame Daggers** (dagger). A dagger with two blades, one red, one yellow |
| 11.25 | `boots-twinstep-boots.png` | 16 x 16 | Boots: **Twinstep Boots**. Mismatched boots, one red and one yellow |
| 11.26 | `hat-imp-horns.png` | 20 x 80 | Hat: **Imp Horns**. Two little flame-tipped horns. 4 facings stacked: down, right, left, up |
| 11.27 | `wall-trophy-embertwins.png` | 48 x 32 | Wall trophy: **Mounted Ember Twins**. Fen and Pip's faces side by side on a plaque, one scowling, one grinning |

**Batch 11 total:** about 27 rows (39 files counting side copies).

## Batch 12: Magma Wyrmling, the floor 100 boss

A young drake with a round belly, stubby wings and horns far too big for its head. Not evil, just a toddler with fire breath. Body deep red and gold; accent colour (its effects) orange flame.

- **Body frame 48 x 48**, anchor bottom centre (24, 47), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 48 x 48 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 12.1 | `wyrmling-idle.png` | front + side | 4 | Yes | Tail swishes, wings flutter, a puff of smoke from the nose |
| 12.2 | `wyrmling-sleep.png` | front | 2 | Yes | Curled round itself, tail over its nose, smoke rings |
| 12.3 | `wyrmling-wake.png` | front | 4 | No | Uncurls, stretches like a cat, tiny roar |
| 12.4 | `wyrmling-move.png` | front + side | 4 | Yes | Waddling walk, wings out for balance |
| 12.5 | `wyrmling-hurt.png` | front | 2 | No | Squeezes eyes shut, wings fold |
| 12.6 | `wyrmling-recovery.png` | front | 3 | Yes | Belly up for a moment, panting smoke |
| 12.7 | `wyrmling-stagger.png` | front | 3 | Yes | Stumbles in a circle chasing its tail |
| 12.8 | `wyrmling-phase-roar.png` | front | 4 | No | Rears up, a proper roar for once, horns glowing |
| 12.9 | `wyrmling-death.png` | front | 6 | No | Topples over, a final hiccup of smoke, falls asleep |

### Attack 1, Fire breath (teaches: don't stand in front of it)

It takes a deep breath and breathes fire in a cone.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 12.10 | `wyrmling-breath-cone-windup.png` | front + side | 3 | No | Rears back, belly glows |
| 12.11 | `wyrmling-breath-cone-hold.png` | front + side | 2 | Yes | Cheeks puffed, sparks at the mouth |
| 12.12 | `wyrmling-breath-cone-strike.png` | front + side | 3 | No | Breathes fire forward |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 12.13 | `wyrmling-breath-cone.png` | 64 x 48 | 4 | No | Fire cone pointing right (rotated by code) |

### Attack 2, Tail sweep (teaches: leave the half circle)

Turns round and sweeps its tail through a marked half circle behind it.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 12.14 | `wyrmling-tail-sweep-windup.png` | front + side | 3 | No | Turns, tail lifts |
| 12.15 | `wyrmling-tail-sweep-hold.png` | front + side | 2 | Yes | Tail held high, tip glowing |
| 12.16 | `wyrmling-tail-sweep-strike.png` | front + side | 3 | No | Big sweep of the tail |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 12.17 | `wyrmling-tail-arc.png` | 64 x 32 | 3 | No | Arc of the tail swipe with dust |

### Attack 3, Fly and land (teaches: leave the circle)

Flaps up out of sight; a circle follows the player, locks, and it lands there.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 12.18 | `wyrmling-fly-land-windup.png` | front + side | 3 | No | Wings beat, feet leave the ground |
| 12.19 | `wyrmling-fly-land-hold.png` | front + side | 2 | Yes | Up high (code); only its shadow |
| 12.20 | `wyrmling-fly-land-strike.png` | front + side | 3 | No | Lands with a thump, dust and sparks |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 12.21 | `wyrmling-landing-shadow.png` | 48 x 24 | 2 | Yes | Drake-shaped shadow while it's flying |
| 12.22 | `wyrmling-land-burst.png` | 64 x 64 | 4 | No | Landing burst of dust and embers |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Wyrmling** (wall trophy), **Wyrmfang Glaive** (slashing sword, 50-66 damage; The special move breathes a short fire cone), **Drakescale Boots** (5 defense, 3 immunity), **Wyrmling Horns** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 12.23 | `trophy-wyrmling.png` | 16 x 16 | Trophy: **Wyrmling Horn**. A curled red-gold horn, slightly singed |
| 12.24 | `weapon-wyrmfang-glaive.png` | 16 x 16 | Weapon: **Wyrmfang Glaive** (slashing sword). A curved blade shaped like a drake's tooth |
| 12.25 | `boots-drakescale-boots.png` | 16 x 16 | Boots: **Drakescale Boots**. Red scaly boots with little claws |
| 12.26 | `hat-wyrmling-horns.png` | 20 x 80 | Hat: **Wyrmling Horns**. A pair of big curly drake horns. 4 facings stacked: down, right, left, up |
| 12.27 | `wall-trophy-wyrmling.png` | 48 x 32 | Wall trophy: **Mounted Wyrmling**. Its head on a plaque, oversized horns, a puff of smoke from the nose |

**Batch 12 total:** about 27 rows (39 files counting side copies).

## Batch 13: Obsidian Warden, the floor 110 boss

A tall stone sentinel made of obsidian shards with one glowing eye. Serious, quiet, takes its job very seriously. Body glossy black and purple; accent colour (its effects) violet glow.

- **Body frame 48 x 48**, anchor bottom centre (24, 47), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only. This boss also needs up-facing idle and move (`-up`).
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 48 x 48 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 13.1 | `warden-idle.png` | front + side | 4 | Yes | Standing still, shards slowly orbiting, eye scanning left and right |
| 13.2 | `warden-sleep.png` | front | 2 | Yes | Eye closed, shards settled into a pillar |
| 13.3 | `warden-wake.png` | front | 4 | No | Eye opens, shards lift and lock into place |
| 13.4 | `warden-move.png` | front + side | 4 | Yes | Glides without walking, shards drifting |
| 13.5 | `warden-hurt.png` | front | 2 | No | Shards scatter a little and snap back |
| 13.6 | `warden-recovery.png` | front | 3 | Yes | Shards drooping, eye dim, leaning |
| 13.7 | `warden-stagger.png` | front | 3 | Yes | Shards spinning wildly round the dazed eye |
| 13.8 | `warden-phase-roar.png` | front | 4 | No | Shards fly out wide and slam back, eye flares |
| 13.9 | `warden-death.png` | front | 6 | No | Shards fall one by one into a neat pile; the eye blinks out last |

### Attack 1, Pillar call (teaches: watch the marked tiles)

Raises an arm; obsidian pillars fall onto marked tiles.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 13.10 | `warden-pillar-call-windup.png` | front + side | 3 | No | Arm lifts, eye glows brighter |
| 13.11 | `warden-pillar-call-hold.png` | front + side | 2 | Yes | Arm high, pillars forming above (code) |
| 13.12 | `warden-pillar-call-strike.png` | front + side | 3 | No | Brings the arm down |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 13.13 | `warden-obsidian-pillar.png` | 16 x 32 | 4 | No | Pillar falling and cracking into the floor |
| 13.14 | `warden-pillar-shadow.png` | 16 x 8 | 2 | Yes | Shadow under a falling pillar |

### Attack 2, Gaze (teaches: step out of its sight line)

Its eye charges, then fires a beam down a marked line.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 13.15 | `warden-gaze-windup.png` | front + side | 3 | No | Eye narrows, shards turn to point forward |
| 13.16 | `warden-gaze-hold.png` | front + side | 2 | Yes | Eye glowing white-hot |
| 13.17 | `warden-gaze-strike.png` | front + side | 3 | No | Beam fires |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 13.18 | `warden-gaze-beam.png` | 16 x 16 | 4 | Yes | Beam segment (tiled by code) |

### Attack 3, Arena shrink (phase 2) (teaches: stay inside)

From 50%: the edges of the floor darken and close in, then reopen.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 13.19 | `warden-arena-shrink-windup.png` | front + side | 3 | No | Spreads both arms |
| 13.20 | `warden-arena-shrink-hold.png` | front + side | 2 | Yes | Arms out, eye pulsing |
| 13.21 | `warden-arena-shrink-strike.png` | front + side | 3 | No | Claps, the edge rushes in |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 13.22 | `warden-arena-edge.png` | 16 x 16 | 4 | Yes | Dark violet edge tile with drifting shards (code tiles the border) |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Warden** (wall trophy), **Obsidian Watchblade** (stabbing sword, 54-70 damage; Hits leave a violet mark; marked monsters take +20% damage for 3 s), **Obsidian Greaves** (6 defense, 3 immunity), **Sentinel Visor** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 13.23 | `trophy-warden.png` | 16 x 16 | Trophy: **Warden's Eye**. A smooth violet gem with a slit pupil |
| 13.24 | `weapon-obsidian-watchblade.png` | 16 x 16 | Weapon: **Obsidian Watchblade** (stabbing sword). A long black glass sword with a violet eye in the hilt |
| 13.25 | `boots-obsidian-greaves.png` | 16 x 16 | Boots: **Obsidian Greaves**. Glossy black boots with violet edges |
| 13.26 | `hat-sentinel-visor.png` | 20 x 80 | Hat: **Sentinel Visor**. A black visor with a single glowing slit. 4 facings stacked: down, right, left, up |
| 13.27 | `wall-trophy-warden.png` | 48 x 32 | Wall trophy: **Mounted Warden**. Its eye set in a ring of obsidian shards on a dark plaque |

**Batch 13 total:** about 27 rows (39 files counting side copies).

## Batch 14: The Deep Heart, the floor 120 boss

A floating crystal core in a cage of roots, pulsing with every colour of the mines. It's the mines' heart, and it remembers every boss you beat. Body shifting crystal colours; accent colour (its effects) whatever boss it's copying.

- **Body frame 48 x 48**, anchor bottom centre (24, 47), same anchor on every frame.
- **Facing:** strips marked "front + side" need a front (down) file and a side (right, mirrored for left) file named `-side`. Everything else is front only.
- **Manifest:** like Mudmaw's and Bartholomew's: frame times and loop flags for every strip.
- One-shot strips are stretched to fit their beat in code, so frame counts are minimums.

### Body, 48 x 48 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 14.1 | `deepheart-idle.png` | front + side | 4 | Yes | Pulsing like a heartbeat, roots tightening and loosening |
| 14.2 | `deepheart-sleep.png` | front | 2 | Yes | Dim, slow pulse |
| 14.3 | `deepheart-wake.png` | front | 4 | No | Lights up colour by colour |
| 14.4 | `deepheart-move.png` | front + side | 4 | Yes | Drifts, roots trailing |
| 14.5 | `deepheart-hurt.png` | front | 2 | No | Cracks flash white |
| 14.6 | `deepheart-recovery.png` | front | 3 | Yes | Dim and cracked, pulse irregular |
| 14.7 | `deepheart-stagger.png` | front | 3 | Yes | Spinning slowly, roots unravelling |
| 14.8 | `deepheart-phase-roar.png` | front | 4 | No | All colours flare at once |
| 14.9 | `deepheart-death.png` | front | 6 | No | Cracks open, the light floats out as little sparkles; roots settle into an empty cage |

### Attack 1, Heart pulse (teaches: leave the ring)

A big pulse; a colour ring rolls outward.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 14.10 | `deepheart-pulse-windup.png` | front + side | 3 | No | Contracts, colours gather |
| 14.11 | `deepheart-pulse-hold.png` | front + side | 2 | Yes | Squeezed tight, glowing |
| 14.12 | `deepheart-pulse-strike.png` | front + side | 3 | No | Pulses out |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 14.13 | `deepheart-pulse-ring.png` | 96 x 96 | 4 | No | Rainbow pulse ring |

### Attack 2, Echoes (teaches: remember each boss)

It copies one earlier boss's signature move at a time, then two at once. Each echo is a short tinted body strip in that boss's colour; the attack zones reuse that boss's effects.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 14.14 | `deepheart-echo-windup.png` | front + side | 3 | No | Glows in the boss's colour |
| 14.15 | `deepheart-echo-hold.png` | front + side | 2 | Yes | Holds the colour |
| 14.16 | `deepheart-echo-strike.png` | front + side | 3 | No | Fires the copied move |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 14.17 | `deepheart-echo-<boss>.png` | 48 x 48 | 3 | No | One per earlier boss (11 files): the core reshaped to hint at that boss, e.g. a slime blob, a helmet, a moth wing |

### Adds and extra effects

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 14.18 | `crystal-shard-move.png` | 16 x 16 | 4 | Yes | Floating crystal shard add |
| 14.19 | `crystal-shard-poof.png` | 16 x 16 | 4 | No | Shard shatters into sparkles |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Deep Heart** (wall trophy), **Heartroot Blade** (slashing sword, 58-74 damage; Each hit takes the colour (and a small effect) of a random earlier boss), **Heartroot Boots** (6 defense, 4 immunity), **Crystal Circlet** (cosmetic hat).

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 14.20 | `trophy-deepheart.png` | 16 x 16 | Trophy: **Deep Heart Shard**. A rainbow crystal shard with a root wrapped round it |
| 14.21 | `weapon-heartroot-blade.png` | 16 x 16 | Weapon: **Heartroot Blade** (slashing sword). A crystal sword growing out of a root hilt, colours shifting |
| 14.22 | `boots-heartroot-boots.png` | 16 x 16 | Boots: **Heartroot Boots**. Root-wrapped boots with crystal toes |
| 14.23 | `hat-crystal-circlet.png` | 20 x 80 | Hat: **Crystal Circlet**. A thin root band with a pulsing rainbow crystal. 4 facings stacked: down, right, left, up |
| 14.24 | `wall-trophy-deepheart.png` | 48 x 48 | Wall trophy: **Mounted Deep Heart**. The crystal core in its root cage, mounted like a lantern on a plaque |

**Batch 14 total:** about 24 rows (36 files counting side copies).

## Batch 15: The Dam Foreman (world boss)

Appears in **Mountain lake**, unlocks after **Mine floor 40**. A deranged beaver in a hard hat and a safety vest, with a twitchy eye and huge orange teeth. He's building a dam whether the valley likes it or not. Body chestnut brown and cream; accent colour (his effects) safety orange and sawdust yellow.

- **Body frame 64 x 64**, anchor bottom centre (32, 63). Built like Bartholomew: body strips are drawn **without** the breakable parts; the parts are separate layers placed at a per-frame attach point.
- **Manifest:** like Bartholomew's: frame times, loop flags, and for every body frame `head` = [x, y, pose] (pose 0-3: 0 level, 1 lowered, 2 raised, 3 tilted back) where part layers attach, plus each part's root pixel and offsets.
- **Facing:** "front + side" means a front (down) file and a side (right, mirrored for left) file named `-side`; up-facing uses the side strips.
- One-shot strips are stretched to fit their beat, so frame counts are minimums.

### Body and moods, 64 x 64 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.1 | `foreman-graze.png` | front + side | 4 | Yes | Found by tracking: busy with its own thing (its "asleep" state) |
| 15.2 | `foreman-startled.png` | front | 5 | No | Notices you, startled into the fight (1.5 s) |
| 15.3 | `foreman-idle.png` | front + side | 4 | Yes | Breathing, personality |
| 15.4 | `foreman-walk.png` | front + side | 6 | Yes | Moving |
| 15.5 | `foreman-hurt.png` | front | 2 | No | Short flinch |
| 15.6 | `foreman-flinch.png` | front | 4 | No | A part broke: rocks back, dazed (1.5 s) |
| 15.7 | `foreman-stagger.png` | front | 4 | Yes | Poise broken: wobbly and dizzy (2.5 s) |
| 15.8 | `foreman-phase-roar.png` | front | 6 | No | Phase change: big pose (2 s) |
| 15.9 | `foreman-relocate.png` | side | 6 | Yes | Leaves for its next spot, looking back over its shoulder |
| 15.10 | `foreman-death.png` | front | 8 | No | Comic defeat, ends sulking or asleep, never grim |
| 15.11 | `foreman-enraged-idle.png` | front + side | 4 | Yes | Enraged mood (from 50%): sawdust puffs (Enraged); can be a palette swap of idle plus an effect |
| 15.12 | `foreman-enraged-walk.png` | front + side | 6 | Yes | Faster, stompier walk |
| 15.13 | `foreman-exhausted-idle.png` | front + side | 4 | Yes | Exhausted mood (from 20%): sweat drop (Exhausted) |
| 15.14 | `foreman-exhausted-walk.png` | front + side | 6 | Yes | Plodding walk |

### Attack 1, Gnaw and tree fall (teaches: step off the line)

He gnaws a phantom tree; it falls along a marked line.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.15 | `foreman-gnaw-windup.png` | front + side | 3 | No | Grabs a tree trunk, teeth bared |
| 15.16 | `foreman-gnaw-hold.png` | front + side | 2 | Yes | Gnawing furiously, wood chips flying |
| 15.17 | `foreman-gnaw-strike.png` | front + side | 3 | No | Pushes; tree falls |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.18 | `foreman-phantom-tree.png` | 32 x 64 | 4 | No | See-through tree falling (an effect, never a real tree) |
| 15.19 | `foreman-wood-chips.png` | 16 x 16 | 3 | No | Wood chips spraying |

### Attack 2, Log wall (teaches: go round)

He slaps down a short log wall that splits the arena for a while (blocks movement, no damage).

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.20 | `foreman-wall-build-windup.png` | front + side | 3 | No | Picks up a log |
| 15.21 | `foreman-wall-build-hold.png` | front + side | 2 | Yes | Log held overhead |
| 15.22 | `foreman-wall-build-strike.png` | front + side | 3 | No | Slams it down |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.23 | `foreman-log-wall.png` | 16 x 32 | 3 | No | One wall section rising (code places several) |

### Attack 3, Tail slap (teaches: leave the splash circle)

He whacks the ground with his tail; a splash circle around the impact point.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.24 | `foreman-tail-slap-windup.png` | front + side | 3 | No | Turns away, tail up |
| 15.25 | `foreman-tail-slap-hold.png` | front + side | 2 | Yes | Tail raised high, quivering |
| 15.26 | `foreman-tail-slap-strike.png` | front + side | 3 | No | Slaps down, water splash |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.27 | `foreman-splash.png` | 48 x 48 | 4 | No | Muddy water splash ring |

### Attack 4, Log roll (Act 2) (teaches: stand in a gap)

He lines up three logs on the dam and shoves them down three lanes in order, left to right, with gaps.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.28 | `foreman-log-roll-windup.png` | front + side | 3 | No | Lines up logs at the top of the dam |
| 15.29 | `foreman-log-roll-hold.png` | front + side | 2 | Yes | Paws on the logs, eye twitching |
| 15.30 | `foreman-log-roll-strike.png` | front + side | 3 | No | Shoves; logs roll |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.31 | `foreman-rolling-log.png` | 48 x 16 | 4 | Yes | Log rolling down a lane |

### Attack 5, Gnaw dash (Act 2) (teaches: step off each segment)

Teeth chatter, then he buzzes along a zigzag of three short marked lines and ends dizzy.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.32 | `foreman-gnaw-dash-windup.png` | front + side | 3 | No | Teeth chatter, crouches |
| 15.33 | `foreman-gnaw-dash-hold.png` | front + side | 2 | Yes | Teeth a blur, whole body vibrating |
| 15.34 | `foreman-gnaw-dash-strike.png` | front + side | 3 | No | Spins forward like a buzzsaw |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.35 | `foreman-sawdust-trail.png` | 16 x 16 | 3 | No | Sawdust left along each segment |

### Attack 6, Flood (only if the dam is finished) (teaches: get to high ground)

Whistle blast; the dam glows; the low ground is marked and high-ground circles glow. Then the dam bursts.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.36 | `foreman-flood-windup.png` | front + side | 3 | No | Blows a whistle, hard hat wobbling |
| 15.37 | `foreman-flood-hold.png` | front + side | 2 | Yes | Dam glowing, water bulging |
| 15.38 | `foreman-flood-strike.png` | front + side | 3 | No | Dam bursts; he rides the wave on a log |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.39 | `foreman-flood-wave.png` | 64 x 32 | 4 | No | Wave rolling over the low ground (tiled by code) |
| 15.40 | `foreman-high-ground.png` | 32 x 32 | 2 | Yes | Glowing safe high-ground circle |

### Signature mechanic, rests and lures (from the world boss fight design)

The dam meter, the Act 3 coffee break and the lure each need their own poses. The dam is drawn in sections by code.

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.41 | `foreman-dam-section.png` | 48 x 32 | 4 | No | One dam section at 4 build stages (one cel each: sticks, half, nearly, finished) |
| 15.42 | `foreman-dam-smash.png` | 48 x 48 | 5 | No | A felled tree smashing a dam section, sticks flying |
| 15.43 | `foreman-sulk.png` | 64 x 64 | 4 | Yes | Front. Sulking after his dam is smashed, arms crossed, tail thumping (3 s) |
| 15.44 | `foreman-coffee-break.png` | 64 x 64 | 6 | Yes | Front. Sits on a log, pours from a thermos, sips (Act 3 rest) |
| 15.45 | `foreman-coffee-spill.png` | 64 x 64 | 4 | No | Front. Mug knocked out of his paws, he jumps up cross |
| 15.46 | `foreman-drag-wood.png` | 64 x 64 | 6 | Yes | Side. Drags a dropped piece of wood toward the dam (lure) |
| 15.47 | `beaver-apprentice-carry.png` | 16 x 16 | 4 | Yes | Apprentice carrying a big stick to the dam |
| 15.48 | `beaver-apprentice-drop.png` | 16 x 16 | 3 | No | Apprentice drops its stick, startled |
| 15.49 | `meter-dam.png` | 16 x 16 | 1 | No | Little dam icon for the name bar meter |

### Breakable parts (layers drawn by code at the attach point)

Breaking the hard hat stops the falling-tree attack (he won't work without safety gear); breaking the tail weakens the tail slap.

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| 15.50 | `foreman-hard-hat.png` | 32 x 24 | 4 | His yellow hard hat with a little lamp, intact, one cel per pose |
| 15.51 | `foreman-hard-hat-broken.png` | 32 x 24 | 4 | Broken version, one cel per pose |
| 15.52 | `foreman-tail.png` | 32 x 32 | 4 | Big flat paddle tail, intact, one cel per pose |
| 15.53 | `foreman-tail-broken.png` | 32 x 32 | 4 | Broken version, one cel per pose |
| 15.54 | `foreman-part-break.png` | 32 x 32 | 5 | Effect when a part breaks |

### Adds

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 15.55 | `beaver-apprentice-move.png` | 16 x 16 | 4 | Yes | Small beaver in a too-big hard hat, carrying a stick |
| 15.56 | `beaver-apprentice-poof.png` | 16 x 16 | 4 | No | Runs off in a puff of sawdust |

### Clues, mood effects and mail

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 15.57 | `clue-gnawed-stump.png` | 16 x 16 | Gnawed tree stump (1 frame) |
| 15.58 | `clue-wood-chips.png` | 16 x 16 | Pile of wood chips (2 variants) |
| 15.59 | `clue-safety-cone.png` | 16 x 16 | A tiny orange safety cone (1 frame) |
| 15.60 | `foreman-mood-fx.png` | 16 x 16 | 4-frame loop for the moods: sawdust puffs (Enraged), sweat drop (Exhausted) (two strips: `-enraged` and `-exhausted`) |
| 15.61 | `wanted-foreman.png` | 64 x 48 | Sketchy doodle for the sighting letter, like a hand-drawn wanted poster |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Dam Foreman** (wall trophy), **Dambreaker Axe** (club or hammer, 80-100 damage; Hits fell a phantom tree on a marked line every 8 hits), **Wader Boots** (5 defense, 5 immunity), **Foreman's Hard Hat** (cosmetic hat). Each broken part also drops its part item.

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 15.62 | `trophy-foreman.png` | 16 x 16 | Trophy: **Foreman's Hard Hat**. His dented yellow hard hat with teeth marks |
| 15.63 | `part-foreman-lamp.png` | 16 x 16 | Part drop: **Hard Hat Lamp**. The little lamp from his hard hat |
| 15.64 | `part-foreman-tail-scale.png` | 16 x 16 | Part drop: **Paddle Scale**. A leathery scale from his tail |
| 15.65 | `weapon-dambreaker-axe.png` | 16 x 16 | Weapon: **Dambreaker Axe** (club or hammer). A big wooden club-axe with beaver tooth marks |
| 15.66 | `boots-wader-boots.png` | 16 x 16 | Boots: **Wader Boots**. Tall rubber waders with a safety stripe |
| 15.67 | `hat-foremans-hard-hat.png` | 20 x 80 | Hat: **Foreman's Hard Hat**. Yellow hard hat with a working lamp. 4 facings stacked: down, right, left, up |
| 15.68 | `wall-trophy-foreman.png` | 48 x 32 | Wall trophy: **Mounted Dam Foreman**. His head on a plaque, hard hat on, twitchy eye, a little sign: 'Under construction' |

**Batch 15 total:** about 68 rows, plus side copies of the front + side strips.

## Batch 16: Old Mossfoot, the Sasquatch (world boss)

Appears in **Secret Woods edge, then Backwoods**, unlocks after **Mine floor 80**. A huge, shy Sasquatch covered in moss and berries, with enormous feet. He'd rather not be seen and throws things when he is. Body mossy green-brown with berry red spots; accent colour (his effects) leaf green.

- **Body frame 64 x 64**, anchor bottom centre (32, 63). Built like Bartholomew: body strips are drawn **without** the breakable parts; the parts are separate layers placed at a per-frame attach point.
- **Manifest:** like Bartholomew's: frame times, loop flags, and for every body frame `head` = [x, y, pose] (pose 0-3: 0 level, 1 lowered, 2 raised, 3 tilted back) where part layers attach, plus each part's root pixel and offsets.
- **Facing:** "front + side" means a front (down) file and a side (right, mirrored for left) file named `-side`; up-facing uses the side strips.
- One-shot strips are stretched to fit their beat, so frame counts are minimums.

### Body and moods, 64 x 64 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.1 | `mossfoot-graze.png` | front + side | 4 | Yes | Found by tracking: busy with its own thing (its "asleep" state) |
| 16.2 | `mossfoot-startled.png` | front | 5 | No | Notices you, startled into the fight (1.5 s) |
| 16.3 | `mossfoot-idle.png` | front + side | 4 | Yes | Breathing, personality |
| 16.4 | `mossfoot-walk.png` | front + side | 6 | Yes | Moving |
| 16.5 | `mossfoot-hurt.png` | front | 2 | No | Short flinch |
| 16.6 | `mossfoot-flinch.png` | front | 4 | No | A part broke: rocks back, dazed (1.5 s) |
| 16.7 | `mossfoot-stagger.png` | front | 4 | Yes | Poise broken: wobbly and dizzy (2.5 s) |
| 16.8 | `mossfoot-phase-roar.png` | front | 6 | No | Phase change: big pose (2 s) |
| 16.9 | `mossfoot-relocate.png` | side | 6 | Yes | Leaves for its next spot, looking back over its shoulder |
| 16.10 | `mossfoot-death.png` | front | 8 | No | Comic defeat, ends sulking or asleep, never grim |
| 16.11 | `mossfoot-enraged-idle.png` | front + side | 4 | Yes | Enraged mood (from 50%): flying leaves (Enraged); can be a palette swap of idle plus an effect |
| 16.12 | `mossfoot-enraged-walk.png` | front + side | 6 | Yes | Faster, stompier walk |
| 16.13 | `mossfoot-exhausted-idle.png` | front + side | 4 | Yes | Exhausted mood (from 20%): drooping moss drip (Exhausted) |
| 16.14 | `mossfoot-exhausted-walk.png` | front + side | 6 | Yes | Plodding walk |

### Attack 1, Boulder throw (teaches: watch the landing circles)

He throws boulders that land on drawn circles.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.15 | `mossfoot-boulder-throw-windup.png` | front + side | 3 | No | Lifts the boulder overhead |
| 16.16 | `mossfoot-boulder-throw-hold.png` | front + side | 2 | Yes | Arms back, aiming |
| 16.17 | `mossfoot-boulder-throw-strike.png` | front + side | 3 | No | Throws |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.18 | `mossfoot-boulder.png` | 32 x 32 | 4 | Yes | Tumbling boulder projectile |
| 16.19 | `mossfoot-boulder-land.png` | 48 x 48 | 4 | No | Boulder smashing into dust and leaves |

### Attack 2, Hide (teaches: track the footprints)

He ducks into a bush and moves unseen; footprints show where he goes, then he leaps out.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.20 | `mossfoot-hide-windup.png` | front + side | 3 | No | Crouches toward a bush |
| 16.21 | `mossfoot-hide-hold.png` | front + side | 2 | Yes | Hidden; only the bush overlay wiggles |
| 16.22 | `mossfoot-hide-strike.png` | front + side | 3 | No | Leaps out with arms wide |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.23 | `mossfoot-bush-hide.png` | 32 x 32 | 3 | Yes | Bush shaking with his eyes peeking out |
| 16.24 | `mossfoot-footprint.png` | 16 x 16 | 2 | No | Big footprint that appears where he steps while hidden |

### Attack 3, Ground pound (teaches: leave the ring)

Jumps and lands on both feet; a ring of leaves and dirt.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.25 | `mossfoot-ground-pound-windup.png` | front + side | 3 | No | Squats low |
| 16.26 | `mossfoot-ground-pound-hold.png` | front + side | 2 | Yes | In the air, knees up |
| 16.27 | `mossfoot-ground-pound-strike.png` | front + side | 3 | No | Lands, ground shakes |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.28 | `mossfoot-leaf-ring.png` | 96 x 96 | 4 | No | Ring of leaves and dirt |

### Attack 4, Rock slide (Act 2) (teaches: stand in the gap)

On the Backwoods slope he kicks a rock pile; lanes of rolling rocks with one gap.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.29 | `mossfoot-rock-slide-windup.png` | front + side | 3 | No | Plants a foot on a rock pile |
| 16.30 | `mossfoot-rock-slide-hold.png` | front + side | 2 | Yes | Leaning on it, rocks wobbling |
| 16.31 | `mossfoot-rock-slide-strike.png` | front + side | 3 | No | Kicks; rocks tumble downhill |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.32 | `mossfoot-rolling-rock.png` | 32 x 32 | 4 | Yes | Rolling rock |

### Attack 5, Log hurl (Act 2) (teaches: stand between the marks)

He hurls a log; it bounces twice, and each landing spot is marked.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.33 | `mossfoot-log-hurl-windup.png` | front + side | 3 | No | Grabs a fallen log |
| 16.34 | `mossfoot-log-hurl-hold.png` | front + side | 2 | Yes | Log over his shoulder, aiming |
| 16.35 | `mossfoot-log-hurl-strike.png` | front + side | 3 | No | Hurls it |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.36 | `mossfoot-log-spin.png` | 48 x 16 | 4 | Yes | Spinning log in the air |
| 16.37 | `mossfoot-log-bounce.png` | 48 x 32 | 3 | No | Dust and leaves where it bounces |

### Attack 6, The big boulder (Act 3, once) (teaches: stay off the path)

He uproots a boulder twice his size and sends it bouncing along a drawn path. It stops in the middle as cover.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.38 | `mossfoot-big-boulder-windup.png` | front + side | 3 | No | Strains to uproot a huge boulder, face red |
| 16.39 | `mossfoot-big-boulder-hold.png` | front + side | 2 | Yes | Boulder overhead, legs shaking |
| 16.40 | `mossfoot-big-boulder-strike.png` | front + side | 3 | No | Heaves it |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.41 | `mossfoot-big-boulder.png` | 64 x 64 | 4 | Yes | Giant boulder rolling and bouncing |
| 16.42 | `mossfoot-big-boulder-crack.png` | 64 x 64 | 4 | No | Cracks in half (if his held boulder was broken) |

### Attack 7, Waking yawn (Act 3) (teaches: back off)

Woken from his nap, he stretches and yawns a soft cone that pushes you back.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.43 | `mossfoot-yawn-windup.png` | front + side | 3 | No | Stirs, one eye open, grumbles |
| 16.44 | `mossfoot-yawn-hold.png` | front + side | 2 | Yes | Huge stretch, arms up |
| 16.45 | `mossfoot-yawn-strike.png` | front + side | 3 | No | Yawns |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.46 | `mossfoot-yawn-cone.png` | 48 x 48 | 4 | No | Soft puff of leaves and breath |

### Signature mechanic, rests and lures (from the world boss fight design)

Hide and seek needs bushes that move, a flushed-out tumble, a squirrel for wrong guesses, and the Act 3 nap.

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 16.47 | `mossfoot-leap-out.png` | 64 x 64 | 5 | No | Front + side. Leaps out of a bush, arms wide (nobody found him in time) |
| 16.48 | `mossfoot-flushed.png` | 64 x 64 | 5 | No | Front. Tumbles out of the right bush, dizzy, leaves in his fur (2.5 s) |
| 16.49 | `mossfoot-eat-berries.png` | 64 x 64 | 6 | Yes | Front. Sitting, sheepishly eating berries (lure) |
| 16.50 | `mossfoot-nap.png` | 64 x 64 | 4 | Yes | Front. Curled under a tree, snoring, belly rising (Act 3) |
| 16.51 | `mossfoot-dig.png` | 64 x 64 | 4 | Yes | Front. Digging up a new boulder (8 s, open) |
| 16.52 | `mossfoot-bush-shuffle.png` | 32 x 32 | 4 | Yes | A bush sliding along the ground (shell game, code moves it) |
| 16.53 | `squirrel-pop.png` | 16 x 16 | 6 | No | A squirrel pops out of the wrong bush, chatters, runs off |
| 16.54 | `mossfoot-zzz.png` | 16 x 16 | 3 | Yes | Zzz bubbles over his nap |
| 16.55 | `mossfoot-fog.png` | 64 x 64 | 4 | Yes | Light fog overlay that tiles (Act 2) |

### Breakable parts (layers drawn by code at the attach point)

Breaking the moss cloak stops him hiding in bushes; breaking the boulder stops the throws until he finds a new one.

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| 16.56 | `mossfoot-moss-cloak.png` | 64 x 32 | 4 | Thick moss over his shoulders, intact, one cel per pose |
| 16.57 | `mossfoot-moss-cloak-broken.png` | 64 x 32 | 4 | Broken version, one cel per pose |
| 16.58 | `mossfoot-boulder.png` | 32 x 32 | 4 | Boulder held in one hand, intact, one cel per pose |
| 16.59 | `mossfoot-boulder-broken.png` | 32 x 32 | 4 | Broken version, one cel per pose |
| 16.60 | `mossfoot-part-break.png` | 32 x 32 | 5 | Effect when a part breaks |

### Clues, mood effects and mail

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 16.61 | `clue-giant-footprint.png` | 16 x 16 | Giant footprint (2 variants) |
| 16.62 | `clue-berry-trail.png` | 16 x 16 | Squashed berries (2 variants) |
| 16.63 | `clue-moss-tuft.png` | 16 x 16 | Tuft of moss on a branch (1 frame) |
| 16.64 | `mossfoot-mood-fx.png` | 16 x 16 | 4-frame loop for the moods: flying leaves (Enraged), drooping moss drip (Exhausted) (two strips: `-enraged` and `-exhausted`) |
| 16.65 | `wanted-mossfoot.png` | 64 x 48 | Sketchy doodle for the sighting letter, like a hand-drawn wanted poster |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Mossfoot** (wall trophy), **Bigfoot Club** (club or hammer, 88-108 damage; The special move is a ground pound ring), **Mossfoot Boots** (6 defense, 4 immunity), **Moss Wig** (cosmetic hat). Each broken part also drops its part item.

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 16.66 | `trophy-mossfoot.png` | 16 x 16 | Trophy: **Mossfoot Tuft**. A big tuft of moss with a berry in it |
| 16.67 | `part-mossfoot-moss.png` | 16 x 16 | Part drop: **Moss Clump**. A soft clump of his moss cloak |
| 16.68 | `part-mossfoot-boulder-chip.png` | 16 x 16 | Part drop: **Boulder Chip**. A chip off his favourite boulder |
| 16.69 | `weapon-bigfoot-club.png` | 16 x 16 | Weapon: **Bigfoot Club** (club or hammer). A mossy log club with a footprint burned in the end |
| 16.70 | `boots-mossfoot-boots.png` | 16 x 16 | Boots: **Mossfoot Boots**. Huge furry boots; your footprints look giant |
| 16.71 | `hat-moss-wig.png` | 20 x 80 | Hat: **Moss Wig**. A big mossy wig with berries in it. 4 facings stacked: down, right, left, up |
| 16.72 | `wall-trophy-mossfoot.png` | 48 x 32 | Wall trophy: **Mounted Mossfoot**. His shy face peeking out from a mossy plaque, one eye covered by a leaf |

**Batch 16 total:** about 72 rows, plus side copies of the front + side strips.

## Batch 17: Captain Calamity, the hero gone rogue (world boss)

Appears in **Town square**, unlocks after **Mine floor 100**. A caped hero with a chin bigger than his helmet and a cape far too long. He used to save the valley; now he wants it to admire him. Original character, not a copy of any hero. Body bright blue suit, red cape, gold belt; accent colour (his effects) gold and white.

- **Body frame 32 x 48**, anchor bottom centre (16, 47). Built like Bartholomew: body strips are drawn **without** the breakable parts; the parts are separate layers placed at a per-frame attach point.
- **Manifest:** like Bartholomew's: frame times, loop flags, and for every body frame `head` = [x, y, pose] (pose 0-3: 0 level, 1 lowered, 2 raised, 3 tilted back) where part layers attach, plus each part's root pixel and offsets.
- **Facing:** "front + side" means a front (down) file and a side (right, mirrored for left) file named `-side`; up-facing uses the side strips. This boss also needs up-facing idle and move (`-up`).
- One-shot strips are stretched to fit their beat, so frame counts are minimums.

### Body and moods, 32 x 48 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.1 | `calamity-graze.png` | front + side | 4 | Yes | Found by tracking: busy with its own thing (its "asleep" state) |
| 17.2 | `calamity-startled.png` | front | 5 | No | Notices you, startled into the fight (1.5 s) |
| 17.3 | `calamity-idle.png` | front + side | 4 | Yes | Breathing, personality |
| 17.4 | `calamity-walk.png` | front + side | 6 | Yes | Moving |
| 17.5 | `calamity-hurt.png` | front | 2 | No | Short flinch |
| 17.6 | `calamity-flinch.png` | front | 4 | No | A part broke: rocks back, dazed (1.5 s) |
| 17.7 | `calamity-stagger.png` | front | 4 | Yes | Poise broken: wobbly and dizzy (2.5 s) |
| 17.8 | `calamity-phase-roar.png` | front | 6 | No | Phase change: big pose (2 s) |
| 17.9 | `calamity-relocate.png` | side | 6 | Yes | Leaves for its next spot, looking back over its shoulder |
| 17.10 | `calamity-death.png` | front | 8 | No | Comic defeat, ends sulking or asleep, never grim |
| 17.11 | `calamity-enraged-idle.png` | front + side | 4 | Yes | Enraged mood (from 50%): angry sparkle (Enraged); can be a palette swap of idle plus an effect |
| 17.12 | `calamity-enraged-walk.png` | front + side | 6 | Yes | Faster, stompier walk |
| 17.13 | `calamity-exhausted-idle.png` | front + side | 4 | Yes | Exhausted mood (from 20%): sweat and flopping cape (Exhausted) |
| 17.14 | `calamity-exhausted-walk.png` | front + side | 6 | Yes | Plodding walk |

### Attack 1, Flying punch (teaches: step off the lane)

He crouches, then flies fist-first down a marked line.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.15 | `calamity-fly-punch-windup.png` | front + side | 3 | No | Crouch, cape billowing |
| 17.16 | `calamity-fly-punch-hold.png` | front + side | 2 | Yes | Fist forward, eyes narrowed |
| 17.17 | `calamity-fly-punch-strike.png` | front + side | 3 | No | Flies, cape streaming |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.18 | `calamity-speed-lines.png` | 32 x 16 | 3 | No | Speed lines behind him |

### Attack 2, Eye laser (teaches: keep moving)

His eyes glow and a beam sweeps slowly across the square.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.19 | `calamity-eye-laser-windup.png` | front + side | 3 | No | Hands on hips, eyes glowing |
| 17.20 | `calamity-eye-laser-hold.png` | front + side | 2 | Yes | Eyes blazing |
| 17.21 | `calamity-eye-laser-strike.png` | front + side | 3 | No | Laser beam |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.22 | `calamity-laser-beam.png` | 16 x 16 | 4 | Yes | Beam segment (tiled by code) |
| 17.23 | `calamity-scorch.png` | 16 x 16 | 2 | No | Scorch mark left on the ground (fades) |

### Attack 3, Monologue (teaches: interrupt him)

He stops to give a speech. Hitting him enough interrupts it; if he finishes, he gets a power-up.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.24 | `calamity-monologue-windup.png` | front + side | 3 | No | Strikes a pose, finger raised |
| 17.25 | `calamity-monologue-hold.png` | front + side | 2 | Yes | Talking, speech bubble drawn by code |
| 17.26 | `calamity-monologue-strike.png` | front + side | 3 | No | Triumphant flex |

### Attack 4, Flex (teaches: back off)

He flexes; a ring of gold light pushes players back.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.27 | `calamity-flex-windup.png` | front + side | 3 | No | Arms up |
| 17.28 | `calamity-flex-hold.png` | front + side | 2 | Yes | Muscles bulging, sparkles |
| 17.29 | `calamity-flex-strike.png` | front + side | 3 | No | Flex |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.30 | `calamity-flex-ring.png` | 64 x 64 | 4 | No | Ring of gold sparkles |

### Attack 5, Meteor dive (Act 2) (teaches: leave the circle when it locks)

He leaps off the community center roof; his shadow chases a player, locks, and he crashes down fist-first, stuck for 2.5 s.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.31 | `calamity-meteor-dive-windup.png` | front + side | 3 | No | Crouches on the roof edge, cape flapping |
| 17.32 | `calamity-meteor-dive-hold.png` | front + side | 2 | Yes | High in the air, only his shadow (code) |
| 17.33 | `calamity-meteor-dive-strike.png` | front + side | 3 | No | Crashes down fist-first |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.34 | `calamity-crater.png` | 48 x 32 | 4 | No | Cracked paving and dust (fades) |
| 17.35 | `calamity-stuck.png` | 32 x 48 | 4 | Yes | Stuck head-first in the paving, legs kicking |

### Attack 6, Laser grid (Act 2) (teaches: stand in a corner square)

From the roof his eyes mark two crossing lines, then both beams fire.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.36 | `calamity-laser-grid-windup.png` | front + side | 3 | No | Eyes glow from the roof |
| 17.37 | `calamity-laser-grid-hold.png` | front + side | 2 | Yes | Head turning side to side, eyes blazing |
| 17.38 | `calamity-laser-grid-strike.png` | front + side | 3 | No | Two beams fire |

### Attack 7, Cardboard sidekick (Act 2) (teaches: don't let fans gather)

He plants a cardboard cut-out of "Kid Calamity"; fans crowd round it and cheer (fame).

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.39 | `calamity-sidekick-windup.png` | front + side | 3 | No | Reaches behind his cape |
| 17.40 | `calamity-sidekick-hold.png` | front + side | 2 | Yes | Holds the cut-out up proudly |
| 17.41 | `calamity-sidekick-strike.png` | front + side | 3 | No | Plants it and poses next to it |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.42 | `calamity-cardboard-kid.png` | 16 x 32 | 2 | Yes | Cardboard Kid Calamity cut-out, wobbling |
| 17.43 | `calamity-cardboard-flat.png` | 16 x 32 | 3 | No | Cut-out falls flat when bonked |

### Attack 8, Ultimate move (Act 3) (teaches: interrupt him, or find a corner)

A long charging monologue; a cross-shaped beam with four safe corners. Interrupted with the cape intact, he trips on it.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.44 | `calamity-ultimate-windup.png` | front + side | 3 | No | Big pose, starting to glow |
| 17.45 | `calamity-ultimate-hold.png` | front + side | 2 | Yes | Charging, golden aura, speech bubble |
| 17.46 | `calamity-ultimate-strike.png` | front + side | 3 | No | Cross beam blasts out |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.47 | `calamity-cross-beam.png` | 16 x 16 | 4 | Yes | Golden beam tile for the cross (tiled by code) |
| 17.48 | `calamity-aura.png` | 48 x 64 | 4 | Yes | Golden charging aura |

### Signature mechanic, rests and lures (from the world boss fight design)

The fame meter, the identity crisis and the cape trip are his big moments: worth extra polish.

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.49 | `calamity-crisis.png` | 32 x 48 | 6 | Yes | Front. Sits on the fountain edge, head in hands, tiny rain cloud overhead (identity crisis, 5 s) |
| 17.50 | `calamity-photo-pose.png` | 32 x 48 | 3 | No | Front. Stops for a photo: thumbs up, sparkly teeth (lure) |
| 17.51 | `calamity-trip.png` | 32 x 48 | 6 | No | Front + side. Trips on his own cape and face-plants (4 s) |
| 17.52 | `calamity-run.png` | 32 x 48 | 6 | Yes | Side. Running instead of flying, embarrassed (cape broken) |
| 17.53 | `fan-club-cheer.png` | 16 x 24 | 4 | Yes | Fan cheering, foam hand up (+fame) |
| 17.54 | `meter-fame.png` | 16 x 16 | 2 | No | Gold star for the fame meter (empty, full) |
| 17.55 | `calamity-main-character.png` | 48 x 64 | 4 | Yes | Glow overlay at full fame |

### Breakable parts (layers drawn by code at the attach point)

Breaking the cape stops the flying punch; breaking the belt dims the eye laser.

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| 17.56 | `calamity-cape.png` | 48 x 48 | 4 | His very long red cape, intact, one cel per pose |
| 17.57 | `calamity-cape-broken.png` | 48 x 48 | 4 | Broken version, one cel per pose |
| 17.58 | `calamity-power-belt.png` | 32 x 16 | 4 | Gold belt with a lightning buckle, intact, one cel per pose |
| 17.59 | `calamity-power-belt-broken.png` | 32 x 16 | 4 | Broken version, one cel per pose |
| 17.60 | `calamity-part-break.png` | 32 x 32 | 5 | Effect when a part breaks |

### Adds

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 17.61 | `fan-club-move.png` | 16 x 24 | 4 | Yes | Villager-ish fan in a Calamity T-shirt, waving a foam hand (fan club add) |
| 17.62 | `fan-club-poof.png` | 16 x 24 | 4 | No | Fan runs off embarrassed |

### Clues, mood effects and mail

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 17.63 | `clue-scorch-mark.png` | 16 x 16 | Scorched footprint (2 variants) |
| 17.64 | `clue-autograph.png` | 16 x 16 | A dropped signed photo of himself (1 frame) |
| 17.65 | `calamity-mood-fx.png` | 16 x 16 | 4-frame loop for the moods: angry sparkle (Enraged), sweat and flopping cape (Exhausted) (two strips: `-enraged` and `-exhausted`) |
| 17.66 | `wanted-calamity.png` | 64 x 48 | Sketchy doodle for the sighting letter, like a hand-drawn wanted poster |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Calamity** (wall trophy), **Heroic Gauntlet Blade** (dagger, 78-98 damage; The special move is a short flying punch dash), **Hero Boots** (6 defense, 4 immunity), **Hero Mask** (cosmetic hat). Each broken part also drops its part item.

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 17.67 | `trophy-calamity.png` | 16 x 16 | Trophy: **Calamity's Cape Scrap**. A torn corner of a red cape |
| 17.68 | `part-calamity-cape.png` | 16 x 16 | Part drop: **Cape Tatter**. A strip of red cape |
| 17.69 | `part-calamity-buckle.png` | 16 x 16 | Part drop: **Lightning Buckle**. The gold buckle of his power belt |
| 17.70 | `weapon-heroic-gauntlet-blade.png` | 16 x 16 | Weapon: **Heroic Gauntlet Blade** (dagger). A dagger with a gold gauntlet guard and a lightning bolt |
| 17.71 | `boots-hero-boots.png` | 16 x 16 | Boots: **Hero Boots**. Tall red boots with gold wings |
| 17.72 | `hat-hero-mask.png` | 20 x 80 | Hat: **Hero Mask**. A blue domino mask with a little lightning bolt. 4 facings stacked: down, right, left, up |
| 17.73 | `wall-trophy-calamity.png` | 32 x 32 | Wall trophy: **Mounted Calamity**. His helmet and giant chin on a plaque, cape draped underneath |

**Batch 17 total:** about 73 rows, plus side copies of the front + side strips.

## Batch 18: Doctor Drizzle and the Weather Engine (world boss)

Appears in **Town square, rainy days**, unlocks after **Mine floor 100**. A mad scientist in a raincoat (32 x 48) and his clanking cloud machine on legs (48 x 64). Calamity's arch-enemy, and annoyed you beat him to it. Original characters. Drizzle: yellow raincoat, goggles; the Engine: copper and grey with a raincloud on top; accent colour (their effects) electric blue and rain grey. Doctor Drizzle has his own small standard set (-doctor files) and the Engine has the body set.

- **Body frame 48 x 64**, anchor bottom centre (24, 63). Built like Bartholomew: body strips are drawn **without** the breakable parts; the parts are separate layers placed at a per-frame attach point.
- **Manifest:** like Bartholomew's: frame times, loop flags, and for every body frame `head` = [x, y, pose] (pose 0-3: 0 level, 1 lowered, 2 raised, 3 tilted back) where part layers attach, plus each part's root pixel and offsets.
- **Facing:** "front + side" means a front (down) file and a side (right, mirrored for left) file named `-side`; up-facing uses the side strips.
- One-shot strips are stretched to fit their beat, so frame counts are minimums.

### Body and moods, 48 x 64 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.1 | `drizzle-graze.png` | front + side | 4 | Yes | Found by tracking: busy with its own thing (its "asleep" state) |
| 18.2 | `drizzle-startled.png` | front | 5 | No | Notices you, startled into the fight (1.5 s) |
| 18.3 | `drizzle-idle.png` | front + side | 4 | Yes | Breathing, personality |
| 18.4 | `drizzle-walk.png` | front + side | 6 | Yes | Moving |
| 18.5 | `drizzle-hurt.png` | front | 2 | No | Short flinch |
| 18.6 | `drizzle-flinch.png` | front | 4 | No | A part broke: rocks back, dazed (1.5 s) |
| 18.7 | `drizzle-stagger.png` | front | 4 | Yes | Poise broken: wobbly and dizzy (2.5 s) |
| 18.8 | `drizzle-phase-roar.png` | front | 6 | No | Phase change: big pose (2 s) |
| 18.9 | `drizzle-relocate.png` | side | 6 | Yes | Leaves for its next spot, looking back over its shoulder |
| 18.10 | `drizzle-death.png` | front | 8 | No | Comic defeat, ends sulking or asleep, never grim |
| 18.11 | `drizzle-enraged-idle.png` | front + side | 4 | Yes | Enraged mood (from 50%): steam vents (Enraged); can be a palette swap of idle plus an effect |
| 18.12 | `drizzle-enraged-walk.png` | front + side | 6 | Yes | Faster, stompier walk |
| 18.13 | `drizzle-exhausted-idle.png` | front + side | 4 | Yes | Exhausted mood (from 20%): sputtering smoke (Exhausted) |
| 18.14 | `drizzle-exhausted-walk.png` | front + side | 6 | Yes | Plodding walk |

### Attack 1, Lightning chain (teaches: spread out)

The rod charges; lightning jumps between players and adds near each other.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.15 | `drizzle-lightning-chain-windup.png` | front + side | 3 | No | Rod sparks, Drizzle cackles |
| 18.16 | `drizzle-lightning-chain-hold.png` | front + side | 2 | Yes | Rod glowing, crackling |
| 18.17 | `drizzle-lightning-chain-strike.png` | front + side | 3 | No | Lightning bolts |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.18 | `drizzle-lightning.png` | 16 x 64 | 4 | No | Lightning bolt segment (code stretches it between targets) |

### Attack 2, Rain of circles (teaches: watch the circles)

The dish points up; rain falls in marked circles all over.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.19 | `drizzle-rain-call-windup.png` | front + side | 3 | No | Dish turns upward |
| 18.20 | `drizzle-rain-call-hold.png` | front + side | 2 | Yes | Cloud swelling |
| 18.21 | `drizzle-rain-call-strike.png` | front + side | 3 | No | Heavy rain bursts |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.22 | `drizzle-rain-burst.png` | 32 x 32 | 4 | No | Rain splash in a circle |

### Attack 3, Gadget swap (teaches: watch what he picks)

Drizzle pulls a new gadget from his coat (umbrella shield, puddle bomb, fan).

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.23 | `drizzle-gadget-swap-windup.png` | front + side | 3 | No | Rummages in his coat |
| 18.24 | `drizzle-gadget-swap-hold.png` | front + side | 2 | Yes | Holding up a gadget (one frame per gadget, 3) |
| 18.25 | `drizzle-gadget-swap-strike.png` | front + side | 3 | No | Uses it |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.26 | `drizzle-doctor-gadgets.png` | 32 x 48 | 3 | No | Drizzle holding each gadget: umbrella, bomb, fan |

### Attack 4, Twister (Act 2) (teaches: stay off the path)

A small twister walks a drawn path, soaking up puddles on the way.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.27 | `drizzle-twister-windup.png` | front + side | 3 | No | The Engine's fan spins up |
| 18.28 | `drizzle-twister-hold.png` | front + side | 2 | Yes | Twister forming, Drizzle cackles |
| 18.29 | `drizzle-twister-strike.png` | front + side | 3 | No | Releases the twister |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.30 | `drizzle-twister.png` | 32 x 48 | 6 | Yes | Small twister, moved along its path by code |

### Attack 5, Puddle bomb (Act 2) (teaches: leave the circle)

Drizzle lobs a bomb at a marked circle; it leaves a big puddle that Storm loves.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.31 | `drizzle-puddle-bomb-windup.png` | front + side | 3 | No | Drizzle winds up a throw |
| 18.32 | `drizzle-puddle-bomb-hold.png` | front + side | 2 | Yes | Bomb held, fuse fizzing |
| 18.33 | `drizzle-puddle-bomb-strike.png` | front + side | 3 | No | Lobs it |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.34 | `drizzle-puddle-bomb.png` | 16 x 16 | 4 | Yes | Bomb in flight |
| 18.35 | `drizzle-big-puddle.png` | 48 x 32 | 2 | Yes | Big puddle (code adds sparks in Storm) |

### Attack 6, Umbrella jetpack (Act 3, if the Engine falls) (teaches: wait for the landing)

Drizzle floats about under a jet-powered umbrella dropping gadgets, then lands out of breath.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.36 | `drizzle-umbrella-flight-windup.png` | front + side | 3 | No | Opens the umbrella, jets sputter |
| 18.37 | `drizzle-umbrella-flight-hold.png` | front + side | 2 | Yes | Floating, legs dangling |
| 18.38 | `drizzle-umbrella-flight-strike.png` | front + side | 3 | No | Lands with a bump, panting |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.39 | `drizzle-jet-puff.png` | 16 x 16 | 3 | No | Puff from the umbrella jets |

### Signature mechanic, rests and lures (from the world boss fight design)

The weather dial drives the fight: four clear dial cels and a ground look for each weather. Drizzle's own body strips (32 x 48) follow the same list as the Engine's where they apply.

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.40 | `drizzle-weather-dial.png` | 32 x 32 | 4 | No | The Engine's dial pointing at Rain, Storm, Wind, Sun (one cel each) |
| 18.41 | `drizzle-wind-arrows.png` | 16 x 16 | 4 | Yes | Wind arrow tile on the ground |
| 18.42 | `drizzle-sun-glare.png` | 64 x 64 | 2 | Yes | Warm light overlay for Sun turns |
| 18.43 | `drizzle-puddle.png` | 16 x 16 | 2 | Yes | Rain puddle (code adds sparks in Storm) |
| 18.44 | `drizzle-engine-overheat.png` | 48 x 64 | 4 | Yes | Front. Engine with its panel open, steaming (Sun: double damage) |
| 18.45 | `drizzle-engine-haywire.png` | 48 x 64 | 4 | Yes | Front. Engine with no Drizzle: dial spinning, sparks |
| 18.46 | `drizzle-repair.png` | 32 x 48 | 4 | Yes | Side. Drizzle fixing the Engine with a giant wrench |
| 18.47 | `drizzle-repair-sparkle.png` | 16 x 16 | 4 | Yes | Sparkles over the Engine while it's being repaired |
| 18.48 | `drizzle-pocket.png` | 32 x 48 | 4 | No | Front. Pockets a battery: "Ooh, a spare!" (lure) |
| 18.49 | `drizzle-hop.png` | 32 x 48 | 4 | No | Front + side. Hops away under his umbrella |

### Breakable parts (layers drawn by code at the attach point)

The Engine is a second target with its own health. Breaking the rain dish stops the rain of circles; breaking the rod stops lightning chains.

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| 18.50 | `drizzle-rain-dish.png` | 32 x 16 | 4 | Satellite dish on the Engine, intact, one cel per pose |
| 18.51 | `drizzle-rain-dish-broken.png` | 32 x 16 | 4 | Broken version, one cel per pose |
| 18.52 | `drizzle-lightning-rod.png` | 16 x 32 | 4 | Copper rod on the Engine, intact, one cel per pose |
| 18.53 | `drizzle-lightning-rod-broken.png` | 16 x 32 | 4 | Broken version, one cel per pose |
| 18.54 | `drizzle-part-break.png` | 32 x 32 | 5 | Effect when a part breaks |

### Adds

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 18.55 | `drizzle-raincloud.png` | 48 x 32 | 4 | Yes | Small angry raincloud overlay that follows a player |

### Clues, mood effects and mail

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 18.56 | `clue-puddle.png` | 16 x 16 | Odd puddle with sparks (2 variants) |
| 18.57 | `clue-wet-footprint.png` | 16 x 16 | Wet boot prints (2 variants) |
| 18.58 | `drizzle-mood-fx.png` | 16 x 16 | 4-frame loop for the moods: steam vents (Enraged), sputtering smoke (Exhausted) (two strips: `-enraged` and `-exhausted`) |
| 18.59 | `wanted-drizzle.png` | 64 x 48 | Sketchy doodle for the sighting letter, like a hand-drawn wanted poster |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Weather Engine** (wall trophy), **Stormcaller Rod** (stabbing sword, 82-102 damage; Every 6th hit calls a small lightning chain), **Galoshes of Doom** (6 defense, 5 immunity), **Weather Goggles** (cosmetic hat). Each broken part also drops its part item.

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 18.60 | `trophy-drizzle.png` | 16 x 16 | Trophy: **Drizzle's Gear**. A brass gear with a tiny raincloud stuck to it |
| 18.61 | `part-drizzle-dish.png` | 16 x 16 | Part drop: **Rain Dish**. A small brass dish |
| 18.62 | `part-drizzle-rod.png` | 16 x 16 | Part drop: **Copper Rod**. A crackling copper rod |
| 18.63 | `weapon-stormcaller-rod.png` | 16 x 16 | Weapon: **Stormcaller Rod** (stabbing sword). A copper stabbing rod with a tiny cloud on top |
| 18.64 | `boots-galoshes-of-doom.png` | 16 x 16 | Boots: **Galoshes of Doom**. Yellow rain boots with lightning bolts |
| 18.65 | `hat-weather-goggles.png` | 20 x 80 | Hat: **Weather Goggles**. Brass goggles with a little spinning anemometer. 4 facings stacked: down, right, left, up |
| 18.66 | `wall-trophy-drizzle.png` | 48 x 32 | Wall trophy: **Mounted Weather Engine**. The Engine's cloud and dish on a brass plaque, raining a little |

**Batch 18 total:** about 66 rows, plus side copies of the front + side strips.

## Batch 19: The Thing Beneath the Tide (world boss)

Appears in **Beach, at night**, unlocks after **Mine floor 120**. A purple-green blob with too many eyes and a sea star stuck on it, mostly underwater. Weird and wobbly, never gory. Tentacles are separate 16 x 48 sprites. Body purple and sea green with pale eyes; accent colour (its effects) ink black and glowing teal.

- **Body frame 96 x 64**, anchor bottom centre (48, 63). Built like Bartholomew: body strips are drawn **without** the breakable parts; the parts are separate layers placed at a per-frame attach point.
- **Manifest:** like Bartholomew's: frame times, loop flags, and for every body frame `head` = [x, y, pose] (pose 0-3: 0 level, 1 lowered, 2 raised, 3 tilted back) where part layers attach, plus each part's root pixel and offsets.
- **Facing:** "front + side" means a front (down) file and a side (right, mirrored for left) file named `-side`; up-facing uses the side strips.
- One-shot strips are stretched to fit their beat, so frame counts are minimums.

### Body and moods, 96 x 64 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.1 | `tidebeast-graze.png` | front + side | 4 | Yes | Found by tracking: busy with its own thing (its "asleep" state) |
| 19.2 | `tidebeast-startled.png` | front | 5 | No | Notices you, startled into the fight (1.5 s) |
| 19.3 | `tidebeast-idle.png` | front + side | 4 | Yes | Breathing, personality |
| 19.4 | `tidebeast-walk.png` | front + side | 6 | Yes | Moving |
| 19.5 | `tidebeast-hurt.png` | front | 2 | No | Short flinch |
| 19.6 | `tidebeast-flinch.png` | front | 4 | No | A part broke: rocks back, dazed (1.5 s) |
| 19.7 | `tidebeast-stagger.png` | front | 4 | Yes | Poise broken: wobbly and dizzy (2.5 s) |
| 19.8 | `tidebeast-phase-roar.png` | front | 6 | No | Phase change: big pose (2 s) |
| 19.9 | `tidebeast-relocate.png` | side | 6 | Yes | Leaves for its next spot, looking back over its shoulder |
| 19.10 | `tidebeast-death.png` | front | 8 | No | Comic defeat, ends sulking or asleep, never grim |
| 19.11 | `tidebeast-enraged-idle.png` | front + side | 4 | Yes | Enraged mood (from 50%): extra eyes opening (Enraged); can be a palette swap of idle plus an effect |
| 19.12 | `tidebeast-enraged-walk.png` | front + side | 6 | Yes | Faster, stompier walk |
| 19.13 | `tidebeast-exhausted-idle.png` | front + side | 4 | Yes | Exhausted mood (from 20%): droopy eyelids (Exhausted) |
| 19.14 | `tidebeast-exhausted-walk.png` | front + side | 6 | Yes | Plodding walk |

### Attack 1, Tentacle burst (teaches: leave the marked tiles)

Tentacles burst out of the sand on marked tiles.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.15 | `tidebeast-tentacle-burst-windup.png` | front + side | 3 | No | Bubbles under the sand (body sinks a little) |
| 19.16 | `tidebeast-tentacle-burst-hold.png` | front + side | 2 | Yes | Sand bulging (zone) |
| 19.17 | `tidebeast-tentacle-burst-strike.png` | front + side | 3 | No | Tentacle bursts up |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.18 | `tidebeast-tentacle-burst.png` | 16 x 48 | 4 | No | Tentacle rising out of sand and wiggling |
| 19.19 | `tidebeast-sand-spray.png` | 32 x 16 | 3 | No | Sand spray |

### Attack 2, Gaze beam (teaches: hide behind the rocks)

The body rises; the big eye sweeps a beam across the beach. Summoned rocks block it.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.20 | `tidebeast-gaze-beam-windup.png` | front + side | 3 | No | Rises out of the water, eyes opening one by one |
| 19.21 | `tidebeast-gaze-beam-hold.png` | front + side | 2 | Yes | Big eye glowing teal |
| 19.22 | `tidebeast-gaze-beam-strike.png` | front + side | 3 | No | Beam sweeps |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.23 | `tidebeast-gaze-beam.png` | 16 x 16 | 4 | Yes | Beam segment (tiled by code) |
| 19.24 | `tidebeast-rock.png` | 32 x 32 | 3 | No | Rock rising out of the sand to hide behind |

### Attack 3, Ink ring (teaches: find the gap)

A ring of ink spreads outward with one marked gap.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.25 | `tidebeast-ink-ring-windup.png` | front + side | 3 | No | Body squeezes |
| 19.26 | `tidebeast-ink-ring-hold.png` | front + side | 2 | Yes | Ink pooling |
| 19.27 | `tidebeast-ink-ring-strike.png` | front + side | 3 | No | Ink bursts out |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.28 | `tidebeast-ink-ring.png` | 96 x 96 | 4 | No | Expanding ink ring |

### Attack 4, Dive (teaches: watch the bubbles)

It sinks and comes up somewhere else; bubbles show where.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.29 | `tidebeast-dive-windup.png` | front + side | 3 | No | Sinks |
| 19.30 | `tidebeast-dive-hold.png` | front + side | 2 | Yes | Only bubbles |
| 19.31 | `tidebeast-dive-strike.png` | front + side | 3 | No | Surfaces with a splash |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.32 | `tidebeast-bubbles.png` | 32 x 16 | 4 | Yes | Bubbles on the water |
| 19.33 | `tidebeast-splash.png` | 64 x 32 | 4 | No | Big splash |

### Attack 5, Tentacle sweep (teaches: leave the arc)

A tentacle lies flat and sweeps a marked arc, then stays open.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.34 | `tidebeast-tentacle-sweep-windup.png` | front + side | 3 | No | A tentacle lies down along the sand |
| 19.35 | `tidebeast-tentacle-sweep-hold.png` | front + side | 2 | Yes | Pulled back, quivering |
| 19.36 | `tidebeast-tentacle-sweep-strike.png` | front + side | 3 | No | Sweeps the arc |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.37 | `tidebeast-tentacle-sweep.png` | 48 x 16 | 4 | No | Tentacle lying flat, sweeping |

### Attack 6, Grab (Act 2) (teaches: step out, then free your friends)

A circle grows under a player for 1.5 s; a tentacle grabs anyone still inside. Hits on it (or wriggling) free them.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.38 | `tidebeast-grab-windup.png` | front + side | 3 | No | Sand bulges under a player |
| 19.39 | `tidebeast-grab-hold.png` | front + side | 2 | Yes | Circle growing, tip poking out |
| 19.40 | `tidebeast-grab-strike.png` | front + side | 3 | No | Tentacle wraps up |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.41 | `tidebeast-grab.png` | 32 x 48 | 4 | Yes | Tentacle holding a player (player drawn inside by code) |
| 19.42 | `tidebeast-grab-free.png` | 32 x 48 | 4 | No | Tentacle lets go and flops down |

### Attack 7, Ink wave (high tide, Act 3+) (teaches: stand between the lanes)

The water darkens and lanes of ink roll up the beach. Ink slows, it doesn't hit hard.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.43 | `tidebeast-ink-wave-windup.png` | front + side | 3 | No | Body sinks, water darkens |
| 19.44 | `tidebeast-ink-wave-hold.png` | front + side | 2 | Yes | Ink building at the water line |
| 19.45 | `tidebeast-ink-wave-strike.png` | front + side | 3 | No | Lanes of ink roll in |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.46 | `tidebeast-ink-wave.png` | 32 x 16 | 4 | Yes | Ink wave front (tiled by code) |

### Signature mechanic, rests and lures (from the world boss fight design)

The tide and the sea star make this fight: the water line has to read clearly in the dark.

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.47 | `tidebeast-tide-line.png` | 16 x 16 | 4 | Yes | Foamy water-line tile that creeps in and out |
| 19.48 | `tidebeast-tide-shimmer.png` | 16 x 16 | 3 | Yes | Shimmer on the water line 3 s before the tide turns |
| 19.49 | `tidebeast-stranded.png` | 96 x 64 | 4 | Yes | Front. Body stranded at low tide, flopping, eyes rolling |
| 19.50 | `tidebeast-confused.png` | 96 x 64 | 4 | Yes | Front. Eyes crossed, looking for its sea star (it's freed) |
| 19.51 | `tidebeast-fish-grab.png` | 16 x 48 | 4 | No | Tentacle snatching a dropped fish (lure) |
| 19.52 | `sea-star-point.png` | 16 x 16 | 4 | Yes | The sea star pointing with one arm |
| 19.53 | `sea-star-free.png` | 16 x 16 | 6 | No | Sea star pops free and hops away |
| 19.54 | `sea-star-head.png` | 16 x 16 | 4 | Yes | The freed sea star on a player's head, glowing in Act 4 |

### Breakable parts (layers drawn by code at the attach point)

Each tentacle can be hit and broken (it retreats); breaking the big eye stops the gaze beam.

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| 19.55 | `tidebeast-tentacle.png` | 16 x 48 | 4 | One tentacle (four on the beach, code places them), intact, one cel per pose |
| 19.56 | `tidebeast-tentacle-broken.png` | 16 x 48 | 4 | Broken version, one cel per pose |
| 19.57 | `tidebeast-big-eye.png` | 32 x 32 | 4 | Its biggest eye, intact, one cel per pose |
| 19.58 | `tidebeast-big-eye-broken.png` | 32 x 32 | 4 | Broken version, one cel per pose |
| 19.59 | `tidebeast-part-break.png` | 32 x 32 | 5 | Effect when a part breaks |

### Adds

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 19.60 | `tidebeast-eyeball-move.png` | 16 x 16 | 4 | Yes | Little bouncing eyeball add |
| 19.61 | `tidebeast-eyeball-poof.png` | 16 x 16 | 4 | No | Eyeball pops into bubbles |

### Clues, mood effects and mail

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 19.62 | `clue-wet-slime.png` | 16 x 16 | Glowing slime trail (2 variants) |
| 19.63 | `clue-sea-star.png` | 16 x 16 | A sea star that blinks at you (1 frame) |
| 19.64 | `tidebeast-mood-fx.png` | 16 x 16 | 4-frame loop for the moods: extra eyes opening (Enraged), droopy eyelids (Exhausted) (two strips: `-enraged` and `-exhausted`) |
| 19.65 | `wanted-tidebeast.png` | 64 x 48 | Sketchy doodle for the sighting letter, like a hand-drawn wanted poster |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Tidebeast** (wall trophy), **Abyssal Trident** (stabbing sword, 92-112 damage; Hits spawn a small ink ring that slows monsters), **Tidewalker Boots** (7 defense, 5 immunity), **Sea Star Hat** (cosmetic hat). Each broken part also drops its part item.

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 19.66 | `trophy-tidebeast.png` | 16 x 16 | Trophy: **Tidebeast Eye**. A glowing eye in a shell, it follows you |
| 19.67 | `part-tidebeast-tentacle.png` | 16 x 16 | Part drop: **Tentacle Tip**. A curly tentacle tip |
| 19.68 | `part-tidebeast-lens.png` | 16 x 16 | Part drop: **Big Eye Lens**. A clear teal lens |
| 19.69 | `weapon-abyssal-trident.png` | 16 x 16 | Weapon: **Abyssal Trident** (stabbing sword). A trident with a sea star on the shaft |
| 19.70 | `boots-tidewalker-boots.png` | 16 x 16 | Boots: **Tidewalker Boots**. Purple boots with suction cups |
| 19.71 | `hat-sea-star-hat.png` | 20 x 80 | Hat: **Sea Star Hat**. A smiling sea star that sits on your head and blinks. 4 facings stacked: down, right, left, up |
| 19.72 | `wall-trophy-tidebeast.png` | 48 x 32 | Wall trophy: **Mounted Tidebeast**. A ring of its eyes on a driftwood plaque, the sea star in the middle |

**Batch 19 total:** about 72 rows, plus side copies of the front + side strips.

## Batch 20: The Many-Eyed Guest (world boss)

Appears in **Calico Desert, at night**, unlocks after **Skull Cavern floor 50**. A floating sand-coloured shape covered in blinking eyes of different sizes. It's very polite. It just wants to look at you. All of you. Body sand gold and dusk purple; accent colour (its effects) pale violet glow.

- **Body frame 64 x 64**, anchor bottom centre (32, 63). Built like Bartholomew: body strips are drawn **without** the breakable parts; the parts are separate layers placed at a per-frame attach point.
- **Manifest:** like Bartholomew's: frame times, loop flags, and for every body frame `head` = [x, y, pose] (pose 0-3: 0 level, 1 lowered, 2 raised, 3 tilted back) where part layers attach, plus each part's root pixel and offsets.
- **Facing:** "front + side" means a front (down) file and a side (right, mirrored for left) file named `-side`; up-facing uses the side strips.
- One-shot strips are stretched to fit their beat, so frame counts are minimums.

### Body and moods, 64 x 64 per frame

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.1 | `guest-graze.png` | front + side | 4 | Yes | Found by tracking: busy with its own thing (its "asleep" state) |
| 20.2 | `guest-startled.png` | front | 5 | No | Notices you, startled into the fight (1.5 s) |
| 20.3 | `guest-idle.png` | front + side | 4 | Yes | Breathing, personality |
| 20.4 | `guest-walk.png` | front + side | 6 | Yes | Moving |
| 20.5 | `guest-hurt.png` | front | 2 | No | Short flinch |
| 20.6 | `guest-flinch.png` | front | 4 | No | A part broke: rocks back, dazed (1.5 s) |
| 20.7 | `guest-stagger.png` | front | 4 | Yes | Poise broken: wobbly and dizzy (2.5 s) |
| 20.8 | `guest-phase-roar.png` | front | 6 | No | Phase change: big pose (2 s) |
| 20.9 | `guest-relocate.png` | side | 6 | Yes | Leaves for its next spot, looking back over its shoulder |
| 20.10 | `guest-death.png` | front | 8 | No | Comic defeat, ends sulking or asleep, never grim |
| 20.11 | `guest-enraged-idle.png` | front + side | 4 | Yes | Enraged mood (from 50%): all eyes bloodshot pink (Enraged); can be a palette swap of idle plus an effect |
| 20.12 | `guest-enraged-walk.png` | front + side | 6 | Yes | Faster, stompier walk |
| 20.13 | `guest-exhausted-idle.png` | front + side | 4 | Yes | Exhausted mood (from 20%): sleepy half-closed eyes (Exhausted) |
| 20.14 | `guest-exhausted-walk.png` | front + side | 6 | Yes | Plodding walk |

### Attack 1, Eyes open (teaches: count the eyes)

Its eyes open one by one; each one fires a marked line.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.15 | `guest-eye-open-windup.png` | front + side | 3 | No | Ripple across the body |
| 20.16 | `guest-eye-open-hold.png` | front + side | 2 | Yes | Eyes opening in turn |
| 20.17 | `guest-eye-open-strike.png` | front + side | 3 | No | Each open eye flashes |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.18 | `guest-eye-line.png` | 16 x 16 | 4 | Yes | Violet line tile (tiled by code) |

### Attack 2, Pull (teaches: stand in a safe ring)

It pulls everything toward its centre; safe rings glow on the sand.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.19 | `guest-pull-windup.png` | front + side | 3 | No | Body draws in |
| 20.20 | `guest-pull-hold.png` | front + side | 2 | Yes | Spinning slowly, sand swirling |
| 20.21 | `guest-pull-strike.png` | front + side | 3 | No | Strong pull |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.22 | `guest-pull-vortex.png` | 64 x 64 | 4 | Yes | Swirling sand vortex |
| 20.23 | `guest-safe-ring.png` | 32 x 32 | 2 | Yes | Soft glowing safe ring |

### Attack 3, Blink (teaches: find it again)

Every eye blinks at once and it reappears somewhere else.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.24 | `guest-blink-teleport-windup.png` | front + side | 3 | No | All eyes squeeze shut |
| 20.25 | `guest-blink-teleport-hold.png` | front + side | 2 | Yes | Fading |
| 20.26 | `guest-blink-teleport-strike.png` | front + side | 3 | No | Pops back in |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.27 | `guest-blink-puff.png` | 48 x 48 | 4 | No | Sparkly sand puff |

### Attack 4, Stare (teaches: face away)

Every eye glows violet and a chime rings for 1.5 s. Anyone facing it at the end is frozen and dizzy for 1.5 s.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.28 | `guest-stare-windup.png` | front + side | 3 | No | Every eye turns to look |
| 20.29 | `guest-stare-hold.png` | front + side | 2 | Yes | Eyes glowing violet, body still |
| 20.30 | `guest-stare-strike.png` | front + side | 3 | No | A soft flash |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.31 | `guest-stare-glow.png` | 64 x 64 | 4 | Yes | Violet glow overlay on the body |
| 20.32 | `guest-chime-ring.png` | 32 x 32 | 4 | No | Soft ring that marks the chime |
| 20.33 | `guest-stared.png` | 16 x 16 | 4 | Yes | Dizzy swirl over a frozen player |

### Attack 5, Reflections (Act 2) (teaches: find the one with a shadow)

It splits into three; only the real one has a solid shadow. A hit on a copy pops it.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.34 | `guest-reflections-windup.png` | front + side | 3 | No | Body shimmers |
| 20.35 | `guest-reflections-hold.png` | front + side | 2 | Yes | Splits into three |
| 20.36 | `guest-reflections-strike.png` | front + side | 3 | No | Copies drift apart |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.37 | `guest-copy-pop.png` | 48 x 48 | 4 | No | A copy popping in a puff of sand |

### Attack 6, Eye orbit (Act 2) (teaches: walk with the gap)

Its eyes lift off and circle it; marked lines sweep slowly round, one way.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.38 | `guest-eye-orbit-windup.png` | front + side | 3 | No | Eyes lift off the body |
| 20.39 | `guest-eye-orbit-hold.png` | front + side | 2 | Yes | Eyes circling |
| 20.40 | `guest-eye-orbit-strike.png` | front + side | 3 | No | Lines sweep round |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.41 | `guest-orbit-eye.png` | 16 x 16 | 4 | Yes | Orbiting eye |

### Attack 7, Everything looks (Act 3, once) (teaches: keep moving between the waves)

Eyes open in the sand in waves across the arena, then the longest blink of the fight.

| # | File | Facing | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.42 | `guest-everything-looks-windup.png` | front + side | 3 | No | Sinks into the sand a little |
| 20.43 | `guest-everything-looks-hold.png` | front + side | 2 | Yes | Eyes appear in the sand |
| 20.44 | `guest-everything-looks-strike.png` | front + side | 3 | No | Waves of eyes open |

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.45 | `guest-sand-eye.png` | 16 x 16 | 5 | No | An eye opening in the sand and closing again |

### Signature mechanic, rests and lures (from the world boss fight design)

The stare is the one new rule here: its glow and chime ring must be unmistakable. The heart eyes are the lure.

| # | File | Size | Frames | Loop | What it shows |
| --- | --- | --- | --- | --- | --- |
| 20.46 | `guest-blink.png` | 64 x 64 | 3 | No | Front. Every eye shut, sleepy (2 s, open) |
| 20.47 | `guest-heart-eyes.png` | 64 x 64 | 4 | Yes | Front. All eyes heart-shaped, admiring a gem (lure) |
| 20.48 | `guest-shadow.png` | 64 x 16 | 1 | No | The real one's solid shadow |
| 20.49 | `guest-eye-closed.png` | 16 x 16 | 1 | No | An eye closed for good |

### Breakable parts (layers drawn by code at the attach point)

Each of five eyes can be closed for good by hitting it while it's open; each one closed removes one line from the eye-line attack.

| # | File | Size | Frames | What it shows |
| --- | --- | --- | --- | --- |
| 20.50 | `guest-eye.png` | 16 x 16 | 4 | One of five big eyes (code places five, one strip with open, blinking and broken), intact, one cel per pose |
| 20.51 | `guest-eye-broken.png` | 16 x 16 | 4 | Broken version, one cel per pose |
| 20.52 | `guest-part-break.png` | 32 x 32 | 5 | Effect when a part breaks |

### Clues, mood effects and mail

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 20.53 | `clue-sand-ripple.png` | 16 x 16 | Glowing sand ripples (2 variants) |
| 20.54 | `clue-tiny-eye.png` | 16 x 16 | A tiny eye in the sand that winks (2 frames) |
| 20.55 | `guest-mood-fx.png` | 16 x 16 | 4-frame loop for the moods: all eyes bloodshot pink (Enraged), sleepy half-closed eyes (Exhausted) (two strips: `-enraged` and `-exhausted`) |
| 20.56 | `wanted-guest.png` | 64 x 48 | Sketchy doodle for the sighting letter, like a hand-drawn wanted poster |

### Items and rewards

Rewards (crafted from the trophy; recipes on the first kill): **Mounted Guest** (wall trophy), **Oculus Blade** (slashing sword, 95-115 damage; Every 5th hit opens an eye on the target that marks it for +25% damage), **Stargazer Boots** (7 defense, 5 immunity), **Third Eye Band** (cosmetic hat). Each broken part also drops its part item.

| # | File | Size | What it shows |
| --- | --- | --- | --- |
| 20.57 | `trophy-guest.png` | 16 x 16 | Trophy: **Guest's Eyelash**. A single long glowing eyelash, curled |
| 20.58 | `part-guest-eye.png` | 16 x 16 | Part drop: **Closed Eye**. A small closed eye, still twitching |
| 20.59 | `weapon-oculus-blade.png` | 16 x 16 | Weapon: **Oculus Blade** (slashing sword). A sword with eyes along the blade that blink |
| 20.60 | `boots-stargazer-boots.png` | 16 x 16 | Boots: **Stargazer Boots**. Sand-gold boots with tiny eyes on the toes |
| 20.61 | `hat-third-eye-band.png` | 20 x 80 | Hat: **Third Eye Band**. A headband with one big polite eye. 4 facings stacked: down, right, left, up |
| 20.62 | `wall-trophy-guest.png` | 48 x 32 | Wall trophy: **Mounted Guest**. A plaque covered in eyes of different sizes, all looking at you |

**Batch 20 total:** about 62 rows, plus side copies of the front + side strips.

## Items: trophies, essence and weapons (16 x 16, one frame each)

Batch 1 needs only the first four rows. The later rows are a summary; the exact files are in each boss's batch.

| # | File | Item | Description |
| --- | --- | --- | --- |
| 43 | `elite-essence.png` | Elite Essence | Small glass vial of swirling violet-gold smoke, cork stopper |
| 44 | `trophy-mudmaw.png` | Mudmaw's Core | The lily pad wrapped around a glowing green pebble |
| 45 | `weapon-bogslosh-mace.png` | Bogslosh Mace | Club with a mud-caked stone head and a lily pad tied on with string |
| 46 | `weapon-bogslosh-mace-swing.png` | Bogslosh Mace (swing) | Only if the swing needs a different look; otherwise the item sprite is used |
| 47-57 | `trophy-<boss>.png` | One trophy per mine boss 20-120 | Rootmother's Crown, Rustvow's Broken Oath (a cracked seal), Rimeback Icicle, Glasswing Scale, Choir Candle, Grindstone Heart, Cindershell Plate, Twin Embers, Wyrmling Horn, Warden's Eye, Deep Heart Shard |
| 58-68 | `weapon-<name>.png` | One weapon per mine boss 20-120 | Now listed in each boss's batch (4-14) |
| 69-75 | `trophy-<boss>.png` | One trophy per world boss | Bartholomew's Antler, Foreman's Hard Hat, Mossfoot Tuft, Calamity's Cape Scrap, Drizzle's Gear, Tidebeast Eye, Guest's Eyelash |
| 76-82 | `weapon-<name>.png` | One weapon per world boss | Moosebreaker Hammer (Batch 3) and the rest in Batches 15-20 |
| 83-100 | `part-<boss>-<part>.png` | Part drops from breaking world boss parts | Now listed in each world boss's batch |

## Letters, portraits and banners (optional, later)

Vanilla letter paper and the shared name banner cover batch 1. These are nice to have once the bosses work.

| # | File | Size | Description |
| --- | --- | --- | --- |
| 101 | `letter-wanted.png` | 320 x 180 | "Sighting!" notice paper for world boss warnings, with a doodle space |
| 102-108 | `wanted-<boss>.png` | 64 x 48 | A sketchy doodle of each world boss for the letter, like a hand-drawn wanted poster |
| 109 | `bestiary-frame.png` | 9-slice, 4 px corners | Frame for a later boss journal page |

**Batch 1 total: 45 files** (rows 1-35 and 37-45, row 36 is code). That is everything needed to play the floor 10 fight with real art; until then the code uses tinted vanilla slime sprites as placeholders.
