"""Writes src/StardewBaddies/assets/art/<boss>.json for the mine bosses on floors 20-120.

Reads the artists' manifests in artwork/review/<boss>-production-NN, newest round winning (frame sizes and ground origins from the verified manifests, frame
times and loop flags from whichever timing manifest has them) and the PNGs in artwork/exports, then maps the strips
onto each boss's states and attack beats. Run it again after new art lands:

    python tools/build_mine_boss_art.py
"""
import glob
import json
import os
import struct

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EXPORTS = os.path.join(ROOT, "artwork", "exports")
REVIEW = os.path.join(ROOT, "artwork", "review")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "art")


def base(name):
    name = os.path.basename(str(name).replace("\\", "/"))
    return name[:-4] if name.endswith(".png") else name


def png_size(path):
    with open(path, "rb") as f:
        head = f.read(24)
    return struct.unpack(">II", head[16:24])


cells, timing, loops, origins = {}, {}, {}, {}


def walk(x, timing, loops, key=None):
    if isinstance(x, dict):
        name = x.get("file") or x.get("path") or key
        for tk in ("frame_ms", "times_ms"):
            if tk in x and name:
                v = x[tk]
                n = x.get("frames") if isinstance(x.get("frames"), int) else x.get("count")
                if isinstance(v, int) and n:
                    v = [v] * n
                if isinstance(v, list) and v and all(isinstance(i, (int, float)) for i in v):
                    timing.setdefault(base(name), [int(i) for i in v])
        if name and isinstance(x.get("loop"), bool):
            loops.setdefault(base(name), x["loop"])
        for k, v in x.items():
            walk(v, timing, loops, k)
    elif isinstance(x, list):
        for v in x:
            walk(v, timing, loops, key)


def production_folders():
    """Every artwork/review/<boss>-production-NN folder, oldest round first, so a newer round overrides an older one."""
    found = []
    for d in glob.glob(os.path.join(REVIEW, "*-production-*")):
        tail = os.path.basename(d).rsplit("-", 1)[-1]
        if os.path.isdir(d) and tail.isdigit():
            found.append((int(tail), d))
    return [d for _, d in sorted(found)]


def staged_art_maps(folder):
    """The art map an artist staged with a round (runtime-preview/ or candidate/ src/StardewBaddies/assets/art/*.json)."""
    for sub in ("runtime-preview", "candidate"):
        for f in sorted(glob.glob(os.path.join(folder, sub, "src", "StardewBaddies", "assets", "art", "*.json"))):
            with open(f, encoding="utf-8-sig") as fh:
                text = "\n".join(line for line in fh.read().splitlines() if not line.lstrip().startswith("//"))
            yield json.loads(text)


def as_pair(v):
    return tuple(v) if isinstance(v, (list, tuple)) and len(v) == 2 and all(isinstance(i, (int, float)) for i in v) else None


for folder in production_folders():
    c, t, l, o = {}, {}, {}, {}
    # 1. The staged art map is the frame contract the artist checked: frame size, ground anchor, timing, loop.
    for art in staged_art_maps(folder):
        for s in art.get("Strips", {}).values():
            name = base(s["File"])
            c.setdefault(name, ((s["FrameWidth"], s["FrameHeight"]), len(s["FrameMs"])))
            o.setdefault(name, (s["AnchorX"], s["AnchorY"]))
            if "Start" not in s:  # a slice of a longer strip carries only part of the timing
                t.setdefault(name, list(s["FrameMs"]))
                l.setdefault(name, bool(s.get("Loop", False)))
    # 2. The manifests fill in anything the art map doesn't cover.
    for f in sorted(glob.glob(os.path.join(folder, "*.json"))):
        with open(f, encoding="utf-8") as fh:
            d = json.load(fh)
        if "verified" in f:
            for k, v in d["assets"].items():
                c.setdefault(base(k), (tuple(v["cell"]), v["frames"]))
        elif os.path.basename(f) == "production-manifest.json" and isinstance(d, dict):
            for k, v in d.items():
                if not (isinstance(v, dict) and as_pair(v.get("cell")) and isinstance(v.get("frames"), int)):
                    continue
                c.setdefault(base(k), (as_pair(v["cell"]), v["frames"]))
                if as_pair(v.get("origin")):
                    o.setdefault(base(k), as_pair(v["origin"]))
                if isinstance(v.get("loop"), bool):
                    l.setdefault(base(k), v["loop"])
            walk(d, t, l)
        else:
            walk(d, t, l)
    cells.update(c)
    timing.update(t)
    loops.update(l)
    origins.update(o)


def strip(file, anchor=None, loop=None):
    """One strip from a PNG in artwork/exports. Anchor defaults to bottom centre (bodies)."""
    path = os.path.join(EXPORTS, file + ".png")
    if not os.path.exists(path):
        raise SystemExit(f"missing artwork/exports/{file}.png")
    w, h = png_size(path)
    (cw, ch), frames = cells.get(file, ((h, h), w // h))
    if w != cw * frames:
        frames = w // cw
    ms = timing.get(file) or [120] * frames
    if len(ms) != frames:
        ms = (ms * frames)[:frames]
    if file in origins:  # the artist's ground origin wins
        ax, ay = origins[file]
    else:
        ax, ay = anchor(cw, ch) if callable(anchor) else (anchor or (cw // 2, ch))
    s = {"File": file, "FrameWidth": cw, "FrameHeight": ch, "AnchorX": ax, "AnchorY": ay, "FrameMs": ms,
         "Loop": loops.get(file, False) if loop is None else loop}
    return s


# Anchors for effects (AnchorY is the bottom edge of the anchor pixel).
CENTRE = lambda w, h: (w // 2, h // 2)                 # projectiles, glints
GROUND = lambda w, h: (w // 2, h // 2 + 4)             # rings and shadows flat on the ground, centred on a tile
TILE = lambda w, h: (w // 2, h - 4)                    # one tile's worth (cracks, splashes): fills the tile
UPRIGHT = lambda w, h: (w // 2, h - 3)                 # things standing on a tile (pillars, puffs, bursts)
MOUTH = lambda w, h: (0, h // 2)                       # cones pointing right, starting at the mouth
SWEEP = lambda w, h: (w // 2, h // 2)                  # arcs drawn facing down in front of the body

BODY_STATES = {"Asleep": "sleep", "Waking": "wake", "Idle": "idle", "Moving": "move", "Staggered": "stagger", "Dead": "death"}


def build(boss_id, prefix, attacks, members=None, adds=None, extra=None, shield_glint=None, scale=4):
    members = members or [None]
    strips = {}

    def body(name, loop=None):
        """Body strip(s) prefix-name[-member][-side|-up]; returns the strip name to refer to."""
        for m in members:
            key = name + (f"-{m}" if m else "")
            file = f"{prefix}-{name}" + (f"-{m}" if m else "")
            if not os.path.exists(os.path.join(EXPORTS, file + ".png")):
                raise SystemExit(f"{boss_id}: missing {file}.png")
            s = strip(file, loop=loop)
            for suffix, field in (("side", "Side"), ("up", "Up")):
                if os.path.exists(os.path.join(EXPORTS, f"{file}-{suffix}.png")):
                    strips[f"{key}-{suffix}"] = strip(f"{file}-{suffix}", loop=loop)
                    s[field] = f"{key}-{suffix}"
            strips[key] = s
        return name

    def fx(file, anchor, loop=None, name=None):
        name = name or (file[len(prefix) + 1:] if file.startswith(prefix + "-") else file)
        strips[name] = strip(file, anchor, loop)
        return name

    art = {"Boss": boss_id, "Scale": scale, "States": {}, "Attacks": {}}
    for state, name in BODY_STATES.items():
        art["States"][state] = body(name)
    art["Hurt"] = body("hurt")
    recovery = body("recovery")
    art["Attacks"]["phase-roar"] = {"Beats": {b: body("phase-roar") for b in ("Windup", "Hold", "Strike", "Recovery")}}

    for attack_id, spec in attacks.items():
        spec = dict(spec)
        moves = spec.pop("strip", attack_id)
        windup = spec.pop("windup", None) or body(f"{moves}-windup")
        hold = spec.pop("hold", None) or body(f"{moves}-hold")
        strike = spec.pop("strike", None) or body(f"{moves}-strike")
        beats = {"Windup": windup, "Track": hold, "Hold": hold, "Strike": strike, "Recovery": spec.pop("recovery", recovery)}
        a = {"Beats": beats}
        for field, value in spec.items():
            if isinstance(value, tuple):  # (file, anchor[, loop])
                value = fx(*value)
            a[field] = value
        art["Attacks"][attack_id] = a

    if adds:
        a = {}
        for field, value in adds.items():
            a[field] = fx(*value) if isinstance(value, tuple) else value
        art["Adds"] = a
    if shield_glint:
        art["ShieldGlint"] = fx(*shield_glint)
    for value in extra or []:
        fx(*value)
    art["Strips"] = strips

    header = (f"// {boss_id}'s sprite strips, written by tools/build_mine_boss_art.py from the manifests in "
              f"artwork/review/{prefix}-production-*.\n// Don't edit by hand: change the script and run it again.\n")
    with open(os.path.join(OUT, boss_id.lower() + ".json"), "w", encoding="utf-8", newline="\n") as f:
        f.write(header + json.dumps(art, indent=2) + "\n")
    print(f"{boss_id}: {len(strips)} strips")
    return art


build("Rootmother", "rootmother", {
    "burrow": {"AirStrip": ("rootmother-burrow-mound", lambda w, h: (w // 2, h - 3), True), "Hidden": True,
               "Impact": ("rootmother-erupt-dirt", UPRIGHT)},
    "acid-line": {"StrikeTiles": ("rootmother-acid-splash", TILE)},
}, adds={"Idle": ("beetle-grub-move", UPRIGHT, True), "Hop": ("beetle-grub-move", UPRIGHT, True),
         "Hurt": ("beetle-grub-hurt", UPRIGHT), "Vanish": ("beetle-grub-poof", UPRIGHT)},
   extra=[("rootmother-acid-puddle", TILE, True)])

rust = build("Rustvow", "rustvow", {
    "cleave": {"Sweep": ("rustvow-cleave-arc", SWEEP)},
    "shield-shove": {"strip": "shield-charge", "Trail": ("rustvow-skid-sparks", UPRIGHT)},
    "combo-1": {"strip": "combo"},
    "combo-2": {"strip": "combo"},
    "combo-3": {"strip": "combo"},
}, adds={"Idle": ("rust-moth-fly", UPRIGHT, True), "Hop": ("rust-moth-fly", UPRIGHT, True),
         "Vanish": ("rust-moth-poof", UPRIGHT), "Hover": 10})
# The combo strike holds all three swings: split it so each swing plays its own three frames.
with open(os.path.join(OUT, "rustvow.json"), encoding="utf-8") as f:
    head, body_json = f.read().split("\n{", 1)
rust = json.loads("{" + body_json)
for i in range(3):
    for side in ("", "-side"):
        src = dict(rust["Strips"][f"combo-strike{side}"])
        src["FrameMs"] = src["FrameMs"][i * 3:i * 3 + 3]
        src["Start"] = i * 3
        src.pop("Side", None)
        rust["Strips"][f"combo-strike-{i + 1}{side}"] = src
    rust["Strips"][f"combo-strike-{i + 1}"]["Side"] = f"combo-strike-{i + 1}-side"
    rust["Attacks"][f"combo-{i + 1}"]["Beats"]["Strike"] = f"combo-strike-{i + 1}"
for side in ("", "-side"):
    del rust["Strips"][f"combo-strike{side}"]
with open(os.path.join(OUT, "rustvow.json"), "w", encoding="utf-8", newline="\n") as f:
    f.write(head + "\n" + json.dumps(rust, indent=2) + "\n")

build("Rimeback", "rimeback", {
    "ice-ring": {"Impact": ("rimeback-ice-ring", GROUND)},
    "belly-slide": {"strip": "charge", "Trail": ("rimeback-frost-trail", TILE)},
    "back-shake": {"Projectile": ("ice-shard", CENTRE, True), "Impact": ("ice-shard-shatter", TILE)},
})

build("Glasswing", "glasswing", {
    "dive-cross": {"AirStrip": ("glasswing-shadow", GROUND, True)},
    "dust-cone": {"Cast": ("glasswing-frost-dust", MOUTH)},
    "wing-shield": {},
}, adds={"Idle": ("mothling-fly", UPRIGHT, True), "Hop": ("mothling-fly", UPRIGHT, True),
         "Vanish": ("mothling-poof", UPRIGHT), "Hover": 12},
   shield_glint=("glasswing-shield-glint", CENTRE))

build("Choir", "choir", {
    "solo-note": {"strip": "sing", "Impact": ("choir-note-ring", GROUND)},
    "harmony-beam": {"strip": "beam-link", "HoldTiles": ("choir-beam", TILE, True)},
    "solo-swoop": {"Trail": ("choir-note-trail", TILE)},
}, members=["low", "mid", "high"])

build("Grindstone", "grindstone", {
    "slam": {"Impact": ("grindstone-rock-ring", GROUND)},
    "slam-wave": {"strip": "slam", "windup": "slam-hold"},
    "roll": {"Trail": ("grindstone-roll-dust", UPRIGHT)},
    "roll-bounce": {"strip": "roll", "Trail": "roll-dust"},
    "roll-back": {"strip": "roll", "Trail": "roll-dust"},
    "pebble-toss": {"Projectile": ("grindstone-pebble", CENTRE, True), "Impact": ("grindstone-pebble-land", TILE)},
})

build("Cindershell", "cindershell", {
    "fireball-volley": {"Projectile": ("cindershell-fireball", CENTRE, True), "Impact": ("cindershell-fire-splash", UPRIGHT)},
    "shell-spin": {"Impact": ("cindershell-heat-ring", GROUND)},
    "eruption": {"HoldTiles": ("cindershell-lava-crack", TILE, False)},
}, adds={"Idle": ("ember-sprite-move", UPRIGHT, True), "Hop": ("ember-sprite-move", UPRIGHT, True),
         "Vanish": ("ember-sprite-poof", UPRIGHT)})

build("EmberTwins", "embertwins", {
    "mirror-dash": {"Trail": ("ember-twins-dash-trail", UPRIGHT)},
    "dash-then-cross": {"strip": "mirror-dash", "Trail": "ember-twins-dash-trail"},
    "fire-cross": {"StrikeTiles": ("ember-twins-fire-tile", TILE)},
    "fire-cross-follow": {"strip": "fire-cross", "StrikeTiles": "ember-twins-fire-tile"},
    "swap": {"Impact": ("ember-twins-swap-puff", UPRIGHT)},
}, members=["fen", "pip"], extra=[("ember-twins-tether", TILE, True)])

build("Wyrmling", "wyrmling", {
    "breath-cone": {"Cast": ("wyrmling-breath-cone", MOUTH)},
    "tail-sweep": {"Sweep": ("wyrmling-tail-arc", SWEEP)},
    "fly-land": {"AirStrip": ("wyrmling-landing-shadow", GROUND, True), "Impact": ("wyrmling-land-burst", GROUND)},
})

build("Warden", "warden", {
    "pillar-call": {"Impact": ("warden-obsidian-pillar", UPRIGHT), "HoldTiles": ("warden-pillar-shadow", lambda w, h: (w // 2, h + 2), True)},
    "gaze": {"StrikeTiles": ("warden-gaze-beam", TILE)},
    "arena-shrink": {"HoldTiles": ("warden-arena-edge", TILE, True)},
})

# The Deep Heart borrows each earlier boss's effects for its echoes.
echo_fx = {
    "mudmaw": {"Impact": ("mudmaw-belly-impact", lambda w, h: (16, 28))},
    "rootmother": {"StrikeTiles": ("rootmother-acid-splash", TILE)},
    "rustvow": {"Sweep": ("rustvow-cleave-arc", SWEEP)},
    "rimeback": {"Impact": ("rimeback-ice-ring", GROUND)},
    "glasswing": {"Cast": ("glasswing-frost-dust", MOUTH)},
    "choir": {"HoldTiles": ("choir-beam", TILE, True)},
    "grindstone": {"Projectile": ("grindstone-pebble", CENTRE, True), "Impact": ("grindstone-pebble-land", TILE)},
    "cindershell": {"HoldTiles": ("cindershell-lava-crack", TILE, False)},
    "embertwins": {"StrikeTiles": ("ember-twins-fire-tile", TILE)},
    "wyrmling": {"Cast": ("wyrmling-breath-cone", MOUTH)},
    "warden": {"Impact": ("warden-obsidian-pillar", UPRIGHT)},
}
heart = {"pulse": {"Impact": ("deepheart-pulse-ring", GROUND)}}
seen = set()
for b, fxs in echo_fx.items():
    spec = {"strip": "echo", "windup": None}
    for field, value in fxs.items():
        # The first use of an effect defines the strip; later uses refer to it by name.
        name = value[0]
        spec[field] = name if name in seen else value
        seen.add(name)
    heart["echo-" + b] = spec
for a, b2 in (("warden", "embertwins"), ("rimeback", "glasswing"), ("mudmaw", "rootmother"), ("cindershell", "choir")):
    heart[f"pair-{a}"] = {k: (v[0] if isinstance(v, tuple) else v) for k, v in heart["echo-" + a].items()}
    heart[f"pair-{a}-{b2}"] = {k: (v[0] if isinstance(v, tuple) else v) for k, v in heart["echo-" + b2].items()}


def echo_of(attack):
    """Whose echo an attack plays: echo-<b>, pair-<a> (first of a pair) or pair-<a>-<b> (second of a pair)."""
    return attack.split("-")[-1]


def heart_build():
    # Echo windups use the per-boss echo strip ("deepheart-echo-<boss>"), the hold and strike are shared.
    specs = {}
    for attack, spec in heart.items():
        spec = dict(spec)
        if attack.startswith("echo-") or attack.startswith("pair-"):
            spec["windup"] = f"echo-{echo_of(attack)}"
        specs[attack] = spec
    return specs


art = build("DeepHeart", "deepheart", {k: {kk: vv for kk, vv in v.items() if kk != "windup"} for k, v in heart_build().items()},
            adds={"Idle": ("crystal-shard-move", UPRIGHT, True), "Hop": ("crystal-shard-move", UPRIGHT, True),
                  "Vanish": ("crystal-shard-poof", UPRIGHT), "Hover": 10},
            extra=[(f"deepheart-echo-{b}", None, False) for b in echo_fx])
# Point each echo's windup at its boss strip.
with open(os.path.join(OUT, "deepheart.json"), encoding="utf-8") as f:
    head, body_json = f.read().split("\n{", 1)
heart_art = json.loads("{" + body_json)
for attack in heart_art["Attacks"]:
    if attack.startswith(("echo-", "pair-")):
        heart_art["Attacks"][attack]["Beats"]["Windup"] = "echo-" + echo_of(attack)
with open(os.path.join(OUT, "deepheart.json"), "w", encoding="utf-8", newline="\n") as f:
    f.write(head + "\n" + json.dumps(heart_art, indent=2) + "\n")
