# Stardew Baddies - Art asset list

This file is the source of truth and the shareable copy. Open it on GitHub or in `E:\Projects\stardewbaddies\docs\`. (An older private Claude Docs copy exists; this file is newer.)

Last updated 2026-11-28 by afterian.

## Style guide

Every asset must read as native Stardew Valley pixel art: cosy, a little silly, never grim. Bosses are big and characterful rather than scary; the eldritch ones are weird and wobbly, not gory. Design plan: [Stardew Baddies design plan](design-plan.md).

- **Pixels.** Hard pixels, no anti-aliasing or blur, a dark coloured outline (never pure black), light from the upper left. Draw at 1x; the game scales by 4.
- **Readable poses.** Every attack has a wind-up pose that is obvious in silhouette alone: arms up, body squashed, head pulled back. The hold frame exaggerates it. A player should know "something big is coming" without seeing the ground marker.
- **Telegraph colour language.** Danger zones are warm red-orange (outline, then a fill that grows). Safe spots are soft mint green. Boss-only effects use the boss's own accent colour so two effects never look alike. A colour-blind variant swaps red for a striped magenta.
- **Elite tints.** Elites reuse vanilla monster sprites with a runtime tint, so no per-monster elite art. Only the affix icons and the gold champion outline are drawn.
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
| 34 | `elite-icons.png` | 9 x 9 | 16 | One icon per affix: Volatile bolt, Bulwark shield, Brutal fist, Swift wing, Molten flame, Frost flake, Vampiric fang, Splitter split-blob, Warded rune, Summoner horn, Rockwall brick, Pinning nail, Lobber rock, Lantern lamp, Blight drop, Mirror pane |
| 35 | `elite-crown.png` | 9 x 9 | 2 | Gold crown for a Rare pack leader, glints on frame 2 |
| 36 | `champion-outline.png` | n/a | n/a | No file: drawn by code as a 1 px gold outline |
| 37 | `chain-lightning.png` | 16 x 16 | 4 | Lightning segment tiles for Volatile chains, flickering |
| 38 | `charge-sparks.png` | 16 x 16 | 4 | Crackle around a Volatile elite while it charges |
| 39 | `burning-tile.png` | 16 x 16 | 4 | Molten trail ground fire |
| 40 | `poison-pool.png` | 16 x 16 | 4 | Blight ground pool |
| 41 | `stone-wall.png` | 16 x 32 | 3 | Rockwall pillar: rising, standing, crumbling |
| 42 | `ward-bubble.png` | 32 x 32 | 3 | Warded shield bubble: up, hit, popped |

## Mine bosses, floors 20-120 (later batches)

Each boss gets the standard set plus the attack strips below (windup, hold, strike each). Exact frame lists are written when that boss is next in line, using Mudmaw as the template.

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

Rough count: about 30-45 strips per boss, so the mine roster is roughly 400 strips. Batch order follows floor order.

## World bosses (later batches)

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

## Items: trophies, essence and weapons (16 x 16, one frame each)

Batch 1 needs only the first four rows. The rest follow their boss.

| # | File | Item | Description |
| --- | --- | --- | --- |
| 43 | `elite-essence.png` | Elite Essence | Small glass vial of swirling violet-gold smoke, cork stopper |
| 44 | `trophy-mudmaw.png` | Mudmaw's Core | The lily pad wrapped around a glowing green pebble |
| 45 | `weapon-bogslosh-mace.png` | Bogslosh Mace | Club with a mud-caked stone head and a lily pad tied on with string |
| 46 | `weapon-bogslosh-mace-swing.png` | Bogslosh Mace (swing) | Only if the swing needs a different look; otherwise the item sprite is used |
| 47-57 | `trophy-<boss>.png` | One trophy per mine boss 20-120 | Rootmother's Crown, Rustvow's Broken Oath (a cracked seal), Rimeback Icicle, Glasswing Scale, Choir Candle, Grindstone Heart, Cindershell Plate, Twin Embers, Wyrmling Horn, Warden's Eye, Deep Heart Shard |
| 58-68 | `weapon-<name>.png` | One weapon per mine boss 20-120 | Each themed on its trophy; names in the design plan |
| 69-75 | `trophy-<boss>.png` | One trophy per world boss | Bartholomew's Antler, Foreman's Hard Hat, Mossfoot Tuft, Calamity's Cape Scrap, Drizzle's Gear, Tidebeast Eye, Guest's Eyelash |
| 76-82 | `weapon-<name>.png` | One weapon per world boss | Moosebreaker Hammer and six more |
| 83-100 | `part-<boss>-<part>.png` | Part drops from breaking world boss parts | Antler shard, nest twig, tentacle tip and so on |

## Letters, portraits and banners (optional, later)

Vanilla letter paper and the shared name banner cover batch 1. These are nice to have once the bosses work.

| # | File | Size | Description |
| --- | --- | --- | --- |
| 101 | `letter-wanted.png` | 320 x 180 | "Sighting!" notice paper for world boss warnings, with a doodle space |
| 102-108 | `wanted-<boss>.png` | 64 x 48 | A sketchy doodle of each world boss for the letter, like a hand-drawn wanted poster |
| 109 | `bestiary-frame.png` | 9-slice, 4 px corners | Frame for a later boss journal page |

**Batch 1 total: 45 files** (rows 1-35 and 37-45, row 36 is code). That is everything needed to play the floor 10 fight with real art; until then the code uses tinted vanilla slime sprites as placeholders.
