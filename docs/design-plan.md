# Stardew Baddies - Design plan

This file is the full, shareable copy. Open it on GitHub or in `E:\Projects\stardewbaddies\docs\`. The Claude Docs version is a private working copy, so share this file instead.

Last updated 2026-11-28 by afterian.

## Vision and pillars

Stardew Baddies makes combat harder and more interesting the further you get: tougher elite monsters in the mines, a hand-made boss every 10 floors, and rare world bosses (giant moose, deranged beavers, Sasquatch, rogue superheroes, eldritch horrors) that turn a day in the valley into a raid. Every tough fight pays out in a unique trophy that crafts a weapon matching that point in the game.

1. **Fair, not cheap.** Every big hit is telegraphed long enough to walk out of it at normal speed. Dying should feel like the player's mistake.
2. **Readable at a glance.** An elite is recognisable by colour and a small marker; a boss attack shows its shape on the ground before it lands.
3. **Built on a framework.** Elites, mine bosses and world bosses are all made from the same parts: stat modifiers, abilities and telegraphed attacks. New content is mostly data, not new code.
4. **Optional and tunable.** World bosses can be ignored. Difficulty, spawn rates and telegraph length are settings.
5. **Rewards stay in band.** Boss weapons are as strong as the best weapon you could have at that depth, with a unique twist, not a jump past it.
6. **Pack friendly.** Works in multiplayer and on the Steam Decks through the existing mod pack.

**Souls-like mechanics, Stardew mood.** The fights borrow the rhythm (read the tell, step away, hit back in the opening, step away again), not the punishment. Early bosses are generous: long holds, small zones, light hits, and a boss that waits for you to recover. Pressure ramps slowly: floors 10-40 are a gentle lesson, 50-90 ask for real timing, and only floor 100+, the late world bosses and the optional higher difficulties are truly hard. The default difficulty is **Relaxed**; Normal and Souls are opt-in.

## Stardew combat today, and what limits us

Vanilla combat is mostly walk in, swing, walk out. The mod has to add danger without a dodge roll, so time and space are the player's only defence. Figures below were checked against the Stardew 1.6.15 code.

| Fact | What it means for the design |
| --- | --- |
| Player walks 5.3 px per frame, about 5 tiles a second, and only 2 px per frame mid-swing; speed buffs add about 1 px per frame each | A 1-second hold lets a player walk 4 to 5 tiles. Attack zones can be 2 to 3 tiles wide and still be fair. |
| No dodge roll; after a hit the player is invincible for about 1.2 seconds | Big hits replace the dodge with distance. Multi-hit attacks must space hits past the invincible window or they feel unfair. |
| Monsters are classes like `GreenSlime`, `Bat`, `Skeleton`, `ShadowBrute`, each with its own movement code | Elites keep the vanilla monster and add parts on top. Bosses need their own movement and attack code. |
| Monster stats (`Health`, `DamageToFarmer`, `resilience`, `Speed`) are plain fields | Tougher and harder-hitting elites are cheap: change fields when the monster spawns. |
| Mine floors are generated each visit and never saved | Nothing in the mines reaches the save file. Bosses still use vanilla monster classes underneath, because custom classes break multiplayer sync. |
| Town and other outdoor maps are saved | World bosses must be removed before the day ends, or the save breaks for players without the mod. |
| Monsters run on the host; farmhands see synced positions | All AI and attack timing runs on the host. Telegraph effects use the game's synced temporary sprites so everyone sees them. |
| `modData` on any monster is synced and saved | Elite tags ("this is a Volatile elite") live in `modData`, so farmhands can draw the right colour and marker. |

## The framework: how enemies get stronger

Every tough enemy is a vanilla or custom monster plus a **profile**: a tier, stat modifiers, and a list of abilities. Profiles are data (JSON), so adding an elite type or a boss attack is mostly a new entry, not new code. This is the first thing we build.

**Parts**

- **Tier:** Normal, Elite, Champion (a rarer, two-affix elite), Boss, World Boss. The tier sets base multipliers and the drop table.
- **Stat modifiers:** health, damage, defence, speed, knockback resistance, size. Applied once when the monster spawns.
- **Affixes:** named bundles for elites, such as Volatile (chain lightning) or Bulwark (more health). Each is a colour, a marker and one or more abilities.
- **Abilities:** small behaviours with a trigger (on timer, on hit, on low health, on death, aura) and an effect (lightning, projectile, ground zone, summon, heal, shield).
- **Attack patterns (bosses):** an ordered set of telegraphed attacks with wind-up, hold, strike and recovery times, chosen by range and phase.
- **Phases:** health thresholds that change a boss's attack set, speed or arena.

**Depth scaling.** Elite chance and multipliers grow with mine floor and Skull Cavern depth, so floor 15 elites are a step up and floor 150 elites are a real threat. Each band has a table (section below).

**Where the code goes.** Rules that don't need the game (scaling maths, attack timing, the dodge-window check, drop rolls, profile loading and validation) live in `StardewBaddies.Core` with tests. The game side applies profiles to monsters, runs abilities on the host, and draws tints, markers and telegraphs.

## Elite variants

Any vanilla mine monster can roll an affix when it spawns. Elites are tinted in the affix colour, a little larger (110%), and show a small icon over the head, so they read at a glance with no new monster art. Champions roll two affixes and get a gold outline.

| Affix | Colour | What it does | Counterplay |
| --- | --- | --- | --- |
| Volatile | Electric blue | Every 6 s charges for 1 s (crackle, flashing), then chain lightning jumps to the player and up to 2 more targets within 4 tiles | Walk out of range during the charge; spread out in multiplayer |
| Bulwark | Stone grey | +150% health, +3 defence, no knockback | Take your time; bombs and crits |
| Brutal | Red | +75% damage; its normal attack has a short 0.4 s wind-up flash | Hit and step back |
| Swift | Yellow | +50% speed, leaves a faint trail | Fight near walls; slingshot |
| Molten | Orange | Leaves burning tiles behind it for 3 s; explodes in a small ring on death after a 1 s warning | Don't chase directly behind it; step away from the body |
| Frost | Pale cyan | Hits slow the player 30% for 2 s | Keep distance |
| Vampiric | Crimson | Heals 25% of the damage it deals | Burst it down |
| Splitter | Green | Splits into two normal copies at 50% size on death | Have room to back off |
| Warded | Purple | A shield that blocks one hit, refreshes after 5 s out of combat | Two quick hits |
| Summoner | Dark teal | Calls 2 normal monsters of its kind once, at 50% health, with a 1 s rune telegraph | Kill it fast or clear the adds |

**Spawn rates (updated 2026-11-30; data in `assets/elites/spawns.json`)**

Elites stay out of the early game. They show up rarely in the regular mines from floor 80 and are a main feature of Skull Cavern and the Volcano. Affixes roll at random, so the mix can be trivial (a Swift bat) or brutal (a Bulwark + Vampiric + Volatile golem): that swing is the point.

| Depth | Elite chance per monster | Affix count weights (1 / 2 / 3 / 4) | Health / damage |
| --- | --- | --- | --- |
| Mines 1-79 | 0% | none | none |
| Mines 80-99 | 1.5% rising to 2.5% | 92 / 8 | x1.3 / x1.1 |
| Mines 100-120 | 3% rising to 4% | 85 / 14 / 1 | x1.4 / x1.15 |
| Dangerous mines (Qi) 1-120 | 6% rising to 11% | 70 / 25 / 5 | x1.5 / x1.25 |
| Skull Cavern 1-24 | 10% rising to 12% | 70 / 25 / 5 | x1.5 / x1.2 |
| Skull Cavern 25-74 | 13% rising to 17% | 55 / 32 / 11 / 2 | x1.7 / x1.3 |
| Skull Cavern 75+ | 17% rising to 30% (cap) | 45 / 35 / 16 / 4 | x1.9 / x1.4 |
| Volcano 1-4 | 12% rising to 15% | 60 / 30 / 9 / 1 | x1.6 / x1.25 |
| Volcano 6-9 | 18% rising to 21% | 45 / 35 / 16 / 4 | x1.8 / x1.35 |

Difficulty scales the chance (Relaxed x0.8, Normal x1, Souls x1.3), and the `EliteChance` setting multiplies it again. Two affixes make a Champion (gold outline); three or more make a named Rare that brings 1-2 nearby monsters along as minions, each sharing one of its affixes.

**Touch never hurts.** Like the bosses, an elite's body is harmless. Every elite has a basic slam (it braces for a moment, then hits the 3x3 tiles around it, marked on the ground), and every affix attack is marked too. Vanilla projectiles (skeleton bones, shaman bolts) are unchanged.

Elites drop one extra roll from their monster's loot table and a small chance of **Elite Essence**, a crafting material for weapon upgrades.

## Telegraphs: the dance without a dodge roll

Every big attack runs in four beats, and the hold beat is long enough for a player at base speed to walk out of the danger zone. That rule is enforced by a test on every attack in the data, so no attack can ship unfair.

1. **Wind-up (0.3-0.5 s):** the pose starts, such as a sword rising, a chest glowing or a head pulling back. A sound cue plays.
2. **Hold (0.8-1.5 s):** the pose freezes and the danger zone is drawn on the ground: a red outline that fills in as the strike nears. This is the moment to move.
3. **Strike (0.1-0.3 s):** damage applies only inside the zone, once per player.
4. **Recovery (0.6-1.5 s):** the boss is open. This is the player's moment to hit back, and bosses take +25% damage here.

**Fairness rule.** For every attack, the time from the zone appearing to the strike must cover a reaction time plus the walk out of the zone at base speed:

```latex
t_{wind\text{-}up} + t_{hold} \geq 0.35\,s + \frac{d_{escape}}{4.95\ \text{tiles/s}}
```

where the escape distance is the furthest a player standing in the zone must walk to leave it. The code version also counts half the player's body and up to 0.4 s at swing speed, so a 3-tile-wide slam centred on the player needs 0.95 s.

**Telegraph shapes:** circle, ring (safe in the middle), line, cone, cross, and "follows the player, then locks" markers. Projectiles (fireballs) are slow enough to sidestep and show their path for 0.5 s before launch.

**Difficulty setting** scales hold time: Relaxed x1.5 (default), Normal x1.0, Souls x0.8 (never below the fairness rule).

## Combat depth

Three layers sit on top of the framework, each borrowing a proven idea: Souls-style reads for boss attacks, Monster Hunter-style hunts for world bosses, and Diablo-style packs for elites. All of them are data on the same parts, so a mine boss can use a world boss idea later.

**Measured from the game code (Stardew 1.6.15):** base walk speed is 5 px per frame, about 5 tiles a second (diagonal x0.707). While a tool or weapon swing is in progress the player only moves 2 px per frame. After a hit the player is invincible for 1.2 s (1.6 s with the Yoba ring effect). The fairness rule therefore assumes the first 0.4 s of an escape may be at swing speed.

### Boss reads (Souls-like)

- **Stagger meter.** Every boss has a hidden poise bar under its health bar. Hits fill it, bombs and charged special attacks fill it fast. When it breaks the boss is staggered for 2.5 s and takes +50% damage: the riposte window.
- **Delayed strikes.** Some attacks hold for a random 0.8-1.6 s. A one-frame flash and sound 0.3 s before release tell the player when, so impatient players get punished and patient ones don't.
- **Combos.** Strings of two or three attacks. Each hit's zone is different, and hits are at least 1.3 s apart so the player's invincibility after a hit never hides the next one.
- **Tracking then lock.** Some zones follow the player, then lock in place 0.5 s before the strike. Keep moving and you are safe.
- **Punish windows.** Recovery after a big attack is long and readable (the boss pants, sinks or glows dim). Bosses take +25% damage in recovery.
- **Phase change roar.** At each phase threshold the boss becomes invulnerable for 1.5 s and pushes players back, so phases start clean.

### World boss hunts (Monster Hunter-like)

- **Tracking.** The morning letter names the area, not the spot. Clues (footprints, gnawed stumps, slime trails) lead to the boss. Finding it wakes it.
- **Breakable parts.** Antlers, tail, tentacles and gadgets have their own health. Breaking one makes the boss flinch for 1.5 s, removes or weakens the attack that uses that part, and adds a part-specific drop.
- **Moods.** Bosses cycle between Calm, Enraged (glowing, faster, harder hits) and Exhausted (slow, drooling, long recovery windows). The mood shows on the boss and in the name bar.
- **Moving areas.** After losing about a third of its health the boss runs or flies to the next spot in the same map (2 or 3 spots each). Players follow it, and it recovers a little health if left alone.
- **Rewards by effort.** Base reward for the kill, plus one roll for each broken part, plus a bonus if no one in the group passed out.
- **Day limit.** The boss leaves at 2 AM, keeping its broken parts until then.

### Elite packs (Diablo-like)

- **Pack types.** Elites usually spawn in packs: a **Rare** leader with 2-3 affixes and a generated name ("Gloomtooth the Swift") plus 2-4 minions sharing one of its affixes; or a **Champion** pack of 3-4 monsters all sharing 1-2 affixes. Lone elites still appear.
- **Name bar.** Elites show a health bar with their name and affix icons, so the player can read the threat before engaging.
- **More affixes:** Rockwall (raises short stone walls with a 1 s outline), Pinning (a marked circle that roots the player for 1 s if they stay in it), Lobber (arcing rocks with landing marks), Lantern (an orbiting light beam around the pack that slowly turns), Blight (leaves poison pools), Mirror (two decoys until hit).
- **Banned combos.** Some pairs are never rolled together because they become unfair (Swift + Pinning, Frost + Pinning, Vampiric + Warded).
- **Loot burst.** Rares guarantee Elite Essence and an extra loot roll; champion packs drop extra coal, bars and gems for their depth.
- **Danger levels.** Above Souls difficulty, optional Danger 1-5 settings add more packs, more affixes per rare and more loot, for players who want an endgame ladder.

## Mine bosses every 10 floors

Floors 10, 20 ... 120 each get a unique boss the first time the player arrives. The floor's vanilla treasure chest stays sealed until it dies; the ladder down stays open. After the first kill, the boss returns once a week (on by default) for another trophy.

**Arena flow.** The player arrives on a cleared, open floor with the boss asleep in the middle. Walking within 6 tiles wakes it with a name banner and music. Leaving by the ladder up resets the fight with the boss at full health. Dying is the normal Stardew mine death.

**Boss stats** sit just above the strongest normal monster of that band: roughly 8 to 12 times its health, with big hits doing 25-40% of a typical player's health at that depth.

| Floor | Boss (working name) | Theme | Signature attacks |
| --- | --- | --- | --- |
| 10 | Mudmaw, the Bog Slime | Giant slime | Belly-flop circle (1.0 s hold), splits into slimelets at 50% |
| 20 | Rootmother | Cave beetle-queen | Burrows and erupts under a marked circle; spits a line of acid |
| 30 | Sir Rustvow, the Empty Armour | Animated armour | Raises sword and holds 1 s, then a cone cleave; three-hit combo at 50% with gaps past the invincibility window |
| 40 | Rimeback | Frost bear-thing | Ice ring (safe in the centre), charge in a marked line |
| 50 | Glasswing Matriarch | Giant ice moth | Diving cross pattern, frost dust cone |
| 60 | The Frozen Choir | Three linked ghosts | Take turns; a beam sweeps between two of them |
| 70 | Old Grindstone | Living boulder golem | Ground slam shockwave rings, rolls across marked lanes |
| 80 | Cindershell | Lava tortoise | Fireball volleys with drawn paths, shell spin |
| 90 | The Ember Twins | Fire imp pair | Mirror each other; a fire cross between them |
| 100 | Magma Wyrmling | Young drake | Breath cone, tail sweep, flight-and-land circle |
| 110 | Obsidian Warden | Stone sentinel | Pillars fall in marked tiles; phase 2 arena shrinks |
| 120 | The Deep Heart | Pulsing crystal core | Every earlier mechanic, one at a time, then two at once |
| SC 25/50/75/100 | Desert bosses (later) | Sand and void | To design after the mines |

All names and looks are original; none copy another game.

## World bosses

A few times a season, something big, weird and angry shows up somewhere in the valley for one day: a giant moose, a deranged beaver, a Sasquatch, a caped hero gone rogue, or a horror from beyond the tide. The fight is optional. Ignore it and the boss leaves at 2 AM with nothing lost.

**The warning.** The morning letter (Lewis, Marlon or the town newspaper) names the boss and the place: "Someone has seen a moose the size of the community center in Cindersap Forest. Robin says it ate her fence plans." The TV also mentions it.

**Harmless to the world.** Attacks only hurt players and the boss's own adds. No crops, buildings, animals, trees or villagers are touched. Falling logs, boulders and tentacles are effects, not real objects, and everything is removed before the day ends so the save stays clean. Villagers near the spot stay indoors that day.

**Unlocks.** Each world boss has its own unlock, so they arrive through the game instead of all at the end. Only one appears at a time, about twice a season by default.

| World boss | Where | Unlocks after | Signature mechanics |
| --- | --- | --- | --- |
| Bartholomew, the Unreasonably Large Moose | Cindersap Forest | Mine floor 40 | **Lure and stick:** bait his charge into a tree and he's stuck for 4 s. Double charges, antler sweep and mud wallow in Act 2; sits down to pant and does one Big Flop in Act 3. Gerald the bird warns of every attack until the nest breaks |
| The Dam Foreman, a deranged beaver | Mountain lake | Mine floor 40 | **The dam meter:** apprentices build a dam; drop his own falling trees on it to knock it back, or he Floods the low ground. Log rolls and gnaw dashes in Act 2, coffee breaks in Act 3 |
| Old Mossfoot, the Sasquatch | Secret Woods edge, then Backwoods | Mine floor 80 | **Hide and seek:** he hides in one of several shaking bushes; follow the footprints and hit the right one to flush him out (wrong ones pop out a squirrel). Rock slides and a bush shell-game in Act 2, naps and a giant boulder in Act 3 |
| Captain Calamity, the hero gone rogue | Town square | Mine floor 100 | **The fame meter:** hits, monologues and cheering fans fill it; interrupt him and scatter fans to drain it, down to an identity crisis. Meteor dives and a laser grid from the roof in Act 2, an interruptible ultimate in Act 3 |
| Doctor Drizzle and the Weather Engine | Town square (rainy days) | Mine floor 100 | **The weather dial:** Rain, Storm, Wind and Sun in turn, always shown ahead; spread out in Storm, hit hard in Sun. Two targets: hit Drizzle to stop his repairs; whichever falls first changes Act 3 |
| The Thing Beneath the Tide | Beach, at night | Mine floor 120 | **The tide:** low tide strands the body for direct hits, high tide leaves only tentacles. Free the sea star that points at the next tentacle. Grabs your friends free you from; ink rings and the Deep Dark later |
| The Many-Eyed Guest | Calico Desert, at night | Skull Cavern floor 50 | **Don't look back:** before a Stare its eyes glow and a chime rings; face away or be frozen. Blinks are free hits. Reflections (find the one with a shadow), an eye orbit and a double stare in Act 2 |

Each fight has three acts, five to eight abilities, rests and a lure, and one signature mechanic you can turn against the boss. The full designs are in [world-boss-fights.md](world-boss-fights.md), along with the shared Hunter's kit (a Snare and a Smelly Lure).

All seven are original characters. Captain Calamity and Doctor Drizzle are a superhero parody pair, not copies of any existing hero.

**Raid-style phases (showcase: The Thing Beneath the Tide)**

| Phase | Health | Mechanics |
| --- | --- | --- |
| 1. Surfacing | 100-70% | Tentacle bursts on marked tiles near players; tentacles can be hit to damage the boss |
| 2. The Gaze | 70-40% | The body rises; a gaze beam sweeps across the beach (1.5 s hold); hide behind summoned rocks |
| 3. Spawn | 40-20% | Eyeball adds of elite tier; a ring of ink spreads outward with one marked gap |
| 4. Deep Dark | 20-0% | Screen darkens to a light circle per player; tentacles and beam alternate faster, recovery windows stay the same length |

In multiplayer, world boss health scales with the number of players present (+60% per extra player).

## Loot and crafting

Every boss drops its own **trophy** (Mudmaw's Core, Rustvow's Broken Oath, Bartholomew's Antler ...) and, on the first kill, a letter with the recipe for that boss's weapon. The weapon is crafted from the trophy, bars and Elite Essence at the crafting menu, and its damage matches the best vanilla weapon found at that depth, plus one unique effect.

| Source | Damage band (approximate vanilla equivalent) | Example weapon and twist |
| --- | --- | --- |
| Bosses 10-30 | Like the Cutlass or Iron Edge tier | Bogslosh Mace: hits leave a slowing puddle |
| Bosses 40-70 | Like the Claymore or Tempered Broadsword tier | Rimefang Dagger: every 5th hit freezes for 1 s |
| Bosses 80-120 | Like the Obsidian Edge or Lava Katana tier | Cinderguard Sword: blocking reflects fireballs |
| World bosses | Between the Galaxy and Infinity tiers | Moosebreaker Hammer: special attack is a short antler charge that knocks enemies back |

**Every boss's reward set** (decided 2026-11-28): a wall trophy (a painting you hang up), the weapon, boots with defense and immunity in the boss's band, and a cosmetic hat. All four are crafted from the trophy; the first kill teaches all four recipes and a letter from Marlon lists them. Mudmaw: Mounted Mudmaw, Bogslosh Mace (12-24, slowing mud), Bogstomper Boots (2 defense, 1 immunity), Lily Pad Hat. Bartholomew: Mounted Bartholomew, Moosebreaker Hammer (85-105), Moosehide Boots (5 defense, 4 immunity), Antler Helm.

The rest of the roster's reward sets (the frame-by-frame art for each is in the art asset list, Batches 4-20). Weapon damage climbs with the floor; world boss weapons sit above the floor 120 one. Each weapon has one small twist, and part drops from world bosses go into their recipes.

| Where | Boss | Trophy (and part drops) | Wall trophy | Weapon (damage): twist | Boots (defense/immunity) | Hat |
| --- | --- | --- | --- | --- | --- | --- |
| Floor 20 | Rootmother | Rootmother's Crown | Mounted Rootmother | Rootsnare Whip-Sword (14-26): Hits have a 20% chance to root a monster in place for 1 s | Rootwalker Boots (2/2) | Mushroom Crown |
| Floor 30 | Sir Rustvow, the Empty Armour | Rustvow's Broken Oath | Mounted Rustvow | Oathkeeper Blade (16-30): Every third hit in a row does double damage | Clanking Sabatons (3/1) | Too-Big Helm |
| Floor 40 | Rimeback | Rimeback Icicle | Mounted Rimeback | Rimefang Dagger (22-38): Every 5th hit freezes a monster for 1 s | Snowpaw Boots (3/2) | Rimeback Earmuff Hood |
| Floor 50 | Glasswing Matriarch | Glasswing Scale | Mounted Glasswing | Frostwing Rapier (26-42): Critical hits throw out a small frost cone | Glasswing Slippers (3/3) | Moth Antennae Headband |
| Floor 60 | The Frozen Choir | Choir Candle | Mounted Choir | Hymnal Halberd (30-46): Hits ring a note; every 4th hit sends a small sound ring that pushes monsters back | Choirstep Boots (4/2) | Candle Crown |
| Floor 70 | Old Grindstone | Grindstone Heart | Mounted Grindstone | Millstone Maul (34-52): Hits on a staggered or stunned monster do +50% damage | Gravel Treads (4/3) | Mossy Brow Cap |
| Floor 80 | Cindershell | Cindershell Plate | Mounted Cindershell | Cinderguard Sword (40-56): Blocking with the special move reflects fireballs | Cinderstep Boots (5/2) | Little Volcano Hat |
| Floor 90 | The Ember Twins | Twin Embers | Mounted Ember Twins | Twinflame Daggers (44-60): Every hit alternates fire and spark; a matching pair deals a small burst | Twinstep Boots (4/4) | Imp Horns |
| Floor 100 | Magma Wyrmling | Wyrmling Horn | Mounted Wyrmling | Wyrmfang Glaive (50-66): The special move breathes a short fire cone | Drakescale Boots (5/3) | Wyrmling Horns |
| Floor 110 | Obsidian Warden | Warden's Eye | Mounted Warden | Obsidian Watchblade (54-70): Hits leave a violet mark; marked monsters take +20% damage for 3 s | Obsidian Greaves (6/3) | Sentinel Visor |
| Floor 120 | The Deep Heart | Deep Heart Shard | Mounted Deep Heart | Heartroot Blade (58-74): Each hit takes the colour (and a small effect) of a random earlier boss | Heartroot Boots (6/4) | Crystal Circlet |
| World | The Dam Foreman | Foreman's Hard Hat; parts: Hard Hat Lamp, Paddle Scale | Mounted Dam Foreman | Dambreaker Axe (80-100): Hits fell a phantom tree on a marked line every 8 hits | Wader Boots (5/5) | Foreman's Hard Hat |
| World | Old Mossfoot, the Sasquatch | Mossfoot Tuft; parts: Moss Clump, Boulder Chip | Mounted Mossfoot | Bigfoot Club (88-108): The special move is a ground pound ring | Mossfoot Boots (6/4) | Moss Wig |
| World | Captain Calamity, the hero gone rogue | Calamity's Cape Scrap; parts: Cape Tatter, Lightning Buckle | Mounted Calamity | Heroic Gauntlet Blade (78-98): The special move is a short flying punch dash | Hero Boots (6/4) | Hero Mask |
| World | Doctor Drizzle and the Weather Engine | Drizzle's Gear; parts: Rain Dish, Copper Rod | Mounted Weather Engine | Stormcaller Rod (82-102): Every 6th hit calls a small lightning chain | Galoshes of Doom (6/5) | Weather Goggles |
| World | The Thing Beneath the Tide | Tidebeast Eye; parts: Tentacle Tip, Big Eye Lens | Mounted Tidebeast | Abyssal Trident (92-112): Hits spawn a small ink ring that slows monsters | Tidewalker Boots (7/5) | Sea Star Hat |
| World | The Many-Eyed Guest | Guest's Eyelash; parts: Closed Eye | Mounted Guest | Oculus Blade (95-115): Every 5th hit opens an eye on the target that marks it for +25% damage | Stargazer Boots (7/5) | Third Eye Band |

Repeat kills drop the trophy again, so a player can craft a second copy or use trophies in later recipes (world boss weapons need a few mine trophies too). Exact damage numbers are set from the game's weapon data in the implementation spike, so the bands stay true if the game is patched.

## Settings, compatibility and multiplayer

**Settings** (config.json, and Generic Mod Config Menu if installed):

- Difficulty: Relaxed (default), Normal, Souls (scales hold time, boss damage and elite chance)
- Elite chance multiplier, and each affix on or off
- Mine bosses on or off; weekly respawn on or off
- World bosses on or off, each one on or off; how often (rare, normal, frequent)
- Show danger zones: always, bosses only
- Accessibility: larger telegraph outlines, colour-blind palette for affix tints and zones

**Compatibility.** Vanilla monsters stay vanilla classes, so other mods that touch monsters keep working. Custom bosses exist only in the mines or for one day outdoors, and are removed before saving. Changes to other monster mods (Content Patcher monster packs) are tested once the base works.

**Multiplayer.** The host runs all AI, attack timing and spawn rolls. Telegraphs, tints and markers are synced so every player sees the same zones. Boss health scales with players in the fight. Every player in the fight gets a trophy roll.

## Open questions for afterian

- [ ] **Boss floors:** floors 10, 20 ... 120 already hold vanilla treasure chests. Decided 2026-11-28: the chest stays sealed until the boss dies.
- [ ] **Skull Cavern:** bosses every 25 floors there too, or mines only for now?
- [ ] **World boss unlocks and frequency:** each unlocks at a mine depth (table above), about twice a season. Earlier, rarer, or tied to something else?
- [ ] **Death in a world boss fight:** normal outdoor pass-out (lose some money and items) or a softer penalty?
- [ ] **Who sends the warning letter:** Lewis, Marlon, or someone new?
- [ ] **World boss roster: keep these seven, cut any, or add your own ideas (more heroes or villains, more giant animals, more horrors)?**
- [ ] **Boss roster:** keep these 12 themes and working names, or do you have bosses in mind?
- [ ] **Elite look:** tint plus an icon over the head, or would you rather have hand-drawn elite sprites for some monsters later?
- [ ] **Difficulty default:** decided 2026-11-28: Relaxed by default, hard only later or by choice.
- [ ] **Weekly boss respawn:** on by default?
- [ ] **Weapons:** one weapon per boss (19 in total: 12 mine, 7 world), or fewer, stronger ones?
