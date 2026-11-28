"""Builds src/StardewBaddies/assets/art/bartholomew.json from the artist's manifest.

Re-run after a new Bartholomew art delivery:

    python3 tools/build_bartholomew_art.py

Frame times and head points come from the manifest; which strip plays when (states, attack beats, moods, parts) is
set below.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MANIFEST = os.path.join(ROOT, "artwork", "review", "bartholomew-production-02", "bartholomew-v02-animation-manifest.json")
# Batch 2b (the deeper fight): more body strips, effects with their own anchors, Gerald's alert and the hunter's kit.
MANIFEST_2B = os.path.join(ROOT, "artwork", "review", "bartholomew-deeper-02b", "bartholomew-batch-2b-manifest.json")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "art", "bartholomew.json")

FX_MS = 80
# Effect anchors (pixel of the cel that sits on the spot it's played at).
FX_ANCHORS = {
    "bartholomew-dust-trail": (16, 16),
    "bartholomew-skid-dirt": (24, 32),
    "bartholomew-shockwave-ring": (32, 40),
    "bartholomew-bellow-cone": (0, 24),
    "bartholomew-antler-break": (16, 24),
    "bartholomew-feathers": (8, 12),
    "bartholomew-steam": (8, 16),
    "bartholomew-drool": (4, 8),
}
BIRD = ["angry-bird-fly", "angry-bird-swoop", "angry-bird-hurt", "angry-bird-poof"]


def short(file):
    name = file[:-4] if file.endswith(".png") else file
    return name.replace("bartholomew-", "")


def main():
    m = json.load(open(MANIFEST))
    ax, ay = m["origin"]
    strips = {}
    for file, b in m["body"].items():
        w, h = b["cell_size"]
        strips[short(file)] = {
            "File": file[:-4],
            "FrameWidth": w, "FrameHeight": h, "AnchorX": ax, "AnchorY": ay,
            "FrameMs": b["frame_ms"], "Loop": b["loop"],
            "Head": b["head"],
        }
    # Front strips with a side copy point at it.
    for name in list(strips):
        if not name.endswith("-side") and name + "-side" in strips:
            strips[name]["Side"] = name + "-side"
    for file, o in m["other"].items():
        name = file[:-4]
        w, h = o["cell_size"]
        if name.startswith("bartholomew-antler-") and "break" not in name or name.startswith("bartholomew-nest"):
            strips[short(name)] = {"File": name, "FrameWidth": w, "FrameHeight": h, "AnchorX": 0, "AnchorY": 0,
                                   "FrameMs": [1000] * o["frames"], "Loop": True}
        elif name in FX_ANCHORS:
            a = FX_ANCHORS[name]
            strips[short(name)] = {"File": name, "FrameWidth": w, "FrameHeight": h, "AnchorX": a[0], "AnchorY": a[1],
                                   "FrameMs": [FX_MS] * o["frames"], "Loop": name in ("bartholomew-steam",)}
        elif name in BIRD:
            strips[name] = {"File": name, "FrameWidth": w, "FrameHeight": h, "AnchorX": 8, "AnchorY": 16,
                            "FrameMs": [90] * o["frames"], "Loop": name == "angry-bird-fly"}
        elif name.startswith("clue-"):
            strips[name] = {"File": name, "FrameWidth": w, "FrameHeight": h, "AnchorX": 8, "AnchorY": 12,
                            "FrameMs": [1000] * o["frames"], "Loop": False}

    m2 = json.load(open(MANIFEST_2B))
    for file, b in m2["body"].items():
        w, h = b["cell_size"]
        strips[short(file)] = {
            "File": file[:-4],
            "FrameWidth": w, "FrameHeight": h, "AnchorX": ax, "AnchorY": ay,
            "FrameMs": b["frame_ms"], "Loop": b["loop"],
            "Head": b["head"],
        }
    for name in list(strips):
        if not name.endswith("-side") and name + "-side" in strips:
            strips[name]["Side"] = name + "-side"
    for file, f in m2["fx"].items():
        w, h = f["size"]
        strips[short(file)] = {"File": file[:-4], "FrameWidth": w, "FrameHeight": h, "AnchorX": f["anchor"][0], "AnchorY": f["anchor"][1],
                               "FrameMs": f["frame_ms"], "Loop": f["loop"]}
    strips["gerald-alert"] = {"File": "gerald-alert", "FrameWidth": 16, "FrameHeight": 16, "AnchorX": 8, "AnchorY": 16,
                              "FrameMs": [90, 110, 400], "Loop": False}
    strips["gerald-leaves"] = {"File": "gerald-leaves", "FrameWidth": 16, "FrameHeight": 16, "AnchorX": 8, "AnchorY": 12,
                               "FrameMs": [90] * 6, "Loop": False}

    comp = m["compositing"]
    side = comp["side_part_offsets"]

    def part(pid, behind, offset=(0, 0), effect="antler-break", leaving=None):
        p = {"Id": pid, "Strip": pid, "Broken": pid + "-broken", "BreakEffect": effect,
             "RootX": comp[pid][0], "RootY": comp[pid][1],
             "Offset": list(offset), "SideOffset": side[pid], "Behind": behind}
        if leaving:
            p["Leaving"] = leaving
        return p

    art = {
        "Boss": "Bartholomew",
        "Scale": 4,
        "States": {
            "Asleep": "graze", "Waking": "startled", "Idle": "idle", "Moving": "walk",
            "Staggered": "stagger", "Flinching": "flinch", "Dead": "death",
        },
        "PhaseStates": {
            "1": {"Idle": "enraged-idle", "Moving": "enraged-walk"},
            "2": {"Idle": "exhausted-idle", "Moving": "exhausted-walk"},
        },
        "Hurt": "hurt",
        "Attacks": {
            "antler-charge": {
                "Beats": {"Windup": "charge-windup", "Hold": "charge-hold", "Strike": "charge-run", "Recovery": "antlers-stuck"},
                "BrokenBeats": {"Recovery": "charge-recover"},
                "Trail": "dust-trail", "Impact": "skid-dirt",
            },
            # Act 2: the first lane skids to a stop, then he turns and comes back down a second lane.
            "double-charge": {
                "Beats": {"Windup": "charge-windup", "Hold": "charge-hold", "Strike": "charge-run", "Recovery": "charge-skid"},
                "Trail": "dust-trail",
            },
            "charge-back": {
                "Beats": {"Windup": "charge-turn", "Hold": "charge-hold", "Strike": "charge-run", "Recovery": "antlers-stuck"},
                "BrokenBeats": {"Recovery": "charge-recover"},
                "Trail": "dust-trail", "Impact": "skid-dirt",
            },
            "belly-flop": {
                "Beats": {"Windup": "flop-windup", "Hold": "flop-air", "Strike": "flop-land", "Recovery": "flop-recovery"},
                "Lift": 40, "Impact": "shockwave-ring", "Splash": "river-splash",
            },
            "antler-sweep": {
                "Beats": {"Windup": "antler-sweep-windup", "Hold": "antler-sweep-hold", "Strike": "antler-sweep-strike"},
                "Sweep": "sweep-arc",
            },
            "mud-wallow": {
                "Beats": {"Windup": "mud-wallow-windup", "Hold": "mud-wallow-hold", "Strike": "mud-wallow-strike"},
                "Impact": "mud-shake",
            },
            "big-flop": {
                "Beats": {"Windup": "big-flop-windup", "Hold": "big-flop-hold", "Strike": "big-flop-strike", "Recovery": "on-back"},
                "Impact": "big-shockwave",
            },
            "bellow": {
                "Beats": {"Windup": "bellow-windup", "Hold": "bellow-hold", "Strike": "bellow"},
                "Cast": "bellow-cone",
            },
            "phase-roar": {"Beats": {"Windup": "phase-roar", "Hold": "phase-roar", "Strike": "phase-roar", "Recovery": "phase-roar"}, "Impact": "shockwave-ring"},
            "tired-roar": {"Beats": {"Windup": "phase-roar", "Hold": "phase-roar", "Strike": "phase-roar", "Recovery": "phase-roar"}},
        },
        "Parts": [
            part("antler-left", True),
            part("antler-right", True),
            part("nest", False, comp["nest_offset"], effect="feathers", leaving="gerald-leaves"),
        ],
        "Holds": {"stuck-tree": "stuck-tree", "rest": "sit", "sniff": "sniff", "eat": "eat"},
        "Alert": "gerald-alert", "AlertPart": "nest",
        "StuckEffect": "leaves-fall", "EatEffect": "fruit-crunch",
        "Marks": {"mud": "mud-patch"},
        "Adds": {"Idle": "angry-bird-fly", "Hop": "angry-bird-fly", "Hurt": "angry-bird-hurt", "Vanish": "angry-bird-poof", "Hover": 40},
        "AddSpawn": "feathers",
        "Strips": dict(sorted(strips.items())),
    }
    with open(OUT, "w", newline="\n") as f:
        f.write("// Generated by tools/build_bartholomew_art.py from the artist's manifest. Edit the script, not this file.\n")
        json.dump(art, f, indent=2)
        f.write("\n")
    print("Wrote", OUT, "with", len(strips), "strips")


if __name__ == "__main__":
    main()
