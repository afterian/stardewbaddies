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

    comp = m["compositing"]
    side = comp["side_part_offsets"]

    def part(pid, behind, offset=(0, 0), effect="antler-break"):
        return {"Id": pid, "Strip": pid, "Broken": pid + "-broken", "BreakEffect": effect,
                "RootX": comp[pid][0], "RootY": comp[pid][1],
                "Offset": list(offset), "SideOffset": side[pid], "Behind": behind}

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
            "belly-flop": {
                "Beats": {"Windup": "flop-windup", "Hold": "flop-air", "Strike": "flop-land", "Recovery": "flop-recovery"},
                "Lift": 40, "Impact": "shockwave-ring",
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
            part("nest", False, comp["nest_offset"], effect="feathers"),
        ],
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
