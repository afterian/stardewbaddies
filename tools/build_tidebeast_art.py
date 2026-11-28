"""Builds src/StardewBaddies/assets/art/tidebeast.json from the artist's layout files.

Re-run after a new Tidebeast art delivery:

    python3 tools/build_tidebeast_art.py

Frame times, head points and part sockets come from artwork/review/tidebeast-production-01; which strip plays when
(states, attack beats, moods, parts, effects) is set below.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REVIEW = os.path.join(ROOT, "artwork", "review", "tidebeast-production-01")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "art", "tidebeast.json")

SOCKETS = {
    "big_eye": "big_eye", "sea_star": "sea_star",
    "tentacle_upper_left": "tentacle_upper_left", "tentacle_upper_right": "tentacle_upper_right",
    "tentacle_lower_left": "tentacle_lower_left", "tentacle_lower_right": "tentacle_lower_right",
}

# Effects: anchor (the pixel that sits on the spot it's played at), frame time, and any extra size.
FX = {
    "tidebeast-tentacle-burst": ((8, 46), 110, 1),
    "tidebeast-sand-spray": ((16, 14), 90, 1),
    "tidebeast-gaze-beam": ((8, 8), 90, 1),
    "tidebeast-rock": ((16, 30), 130, 1),
    "tidebeast-ink-ring": ((48, 48), 110, 1.7),
    "tidebeast-bubbles": ((16, 12), 140, 1),
    "tidebeast-splash": ((32, 28), 100, 1),
    "tidebeast-tentacle-sweep": ((24, 8), 80, 1),
    "tidebeast-grab": ((16, 46), 140, 1),
    "tidebeast-grab-free": ((16, 46), 100, 1),
    "tidebeast-ink-wave": ((16, 8), 120, 1),
    "tidebeast-tide-line": ((8, 8), 260, 1),
    "tidebeast-tide-shimmer": ((8, 8), 120, 1),
    "tidebeast-fish-grab": ((8, 46), 160, 1),
    "tidebeast-part-break": ((16, 16), 80, 1),
    "tidebeast-eyeball-move": ((8, 14), 110, 1),
    "tidebeast-eyeball-poof": ((8, 14), 80, 1),
    "clue-wet-slime": ((8, 12), 1000, 1),
    "clue-sea-star": ((8, 12), 1000, 1),
    "tidebeast-mood-fx-enraged": ((8, 16), 130, 1),
    "tidebeast-mood-fx-exhausted": ((8, 16), 160, 1),
}

PARTS = {
    "tidebeast-tentacle": 1000, "tidebeast-tentacle-broken": 1000,
    "tidebeast-big-eye": 1000, "tidebeast-big-eye-broken": 1000,
    "sea-star-point": 1000, "sea-star-free": 90, "sea-star-head": 220,
}


def short(name):
    name = name[:-4] if name.endswith(".png") else name
    return name.replace("tidebeast-", "")


def main():
    body = json.load(open(os.path.join(REVIEW, "body", "tidebeast-body-layout.json")))
    parts = json.load(open(os.path.join(REVIEW, "parts", "tidebeast-part-layout.json")))
    fx = json.load(open(os.path.join(REVIEW, "fx", "tidebeast-fx-layout.json")))
    clips = body["clips"]
    if isinstance(clips, str):
        clips = json.loads(clips)
    ax, ay = body["origin"]
    w, h = body["cell"]

    strips = {}
    for file, c in clips.items():
        cels = c["cels"]
        sockets = {}
        for key, name in SOCKETS.items():
            sockets[name] = [{"X": cel["sockets"][key][0], "Y": cel["sockets"][key][1], "Pose": cel["sockets"][key][2],
                              "Visible": bool(cel.get("parts_visible", True))} for cel in cels]
        strips[short(file)] = {
            "File": file[:-4], "FrameWidth": w, "FrameHeight": h, "AnchorX": ax, "AnchorY": ay,
            "FrameMs": c["frame_ms"], "Loop": bool(c["loop"]),
            "Head": [cel["head"] for cel in cels],
            "Sockets": sockets,
        }
    for name in list(strips):
        if not name.endswith("-side") and name + "-side" in strips:
            strips[name]["Side"] = name + "-side"

    for file, a in parts["assets"].items():
        name = file[:-4]
        cw, ch = a["cell"]
        strips[short(name)] = {"File": name, "FrameWidth": cw, "FrameHeight": ch, "AnchorX": cw // 2, "AnchorY": ch // 2,
                               "FrameMs": [PARTS.get(name, 120)] * a["frames"], "Loop": name in ("sea-star-head",)}
    strips["sea-star-head"]["AnchorY"] = 14

    for file, a in fx["assets"].items():
        name = file[:-4]
        cw, ch = a["cell"]
        anchor, ms, scale = FX[name]
        s = {"File": name, "FrameWidth": cw, "FrameHeight": ch, "AnchorX": anchor[0], "AnchorY": anchor[1],
             "FrameMs": [ms] * a["frames"], "Loop": bool(a["loop"])}
        if scale != 1:
            s["Scale"] = scale
        strips[short(name)] = s
    # The rock rises and stays up while it shields you.
    strips["rock"]["Loop"] = False

    comp = parts["compositing"]["origins"]

    def tentacle(pid, socket, behind, mirror=False, rotation=0):
        return {"Id": pid, "Strip": "tentacle", "Broken": "tentacle-broken", "BreakEffect": "part-break",
                "Socket": socket, "RootX": comp["tentacle"][0], "RootY": comp["tentacle"][1],
                "Behind": behind, "Mirror": mirror, "Rotation": rotation}

    def beats(name, recovery=None):
        b = {"Windup": name + "-windup", "Hold": name + "-hold", "Strike": name + "-strike"}
        if recovery:
            b["Recovery"] = recovery
        return b

    roar = {"Beats": {"Windup": "phase-roar", "Hold": "phase-roar", "Strike": "phase-roar", "Recovery": "phase-roar"}, "Impact": "splash"}
    art = {
        "Boss": "Tidebeast",
        "Scale": 4,
        "States": {
            "Asleep": "graze", "Waking": "startled", "Idle": "idle", "Moving": "walk",
            "Staggered": "stagger", "Flinching": "flinch", "Dead": "death",
        },
        # Act 2 is still calm; Act 3 enraged; Act 4 exhausted.
        "PhaseStates": {
            "2": {"Idle": "enraged-idle", "Moving": "enraged-walk"},
            "3": {"Idle": "exhausted-idle", "Moving": "exhausted-walk"},
        },
        "Mood": {"2": "mood-fx-enraged", "3": "mood-fx-exhausted"},
        "Hurt": "hurt",
        "Attacks": {
            "tentacle-burst": {"Beats": beats("tentacle-burst"), "Impact": "tentacle-burst"},
            "tentacle-sweep": {"Beats": beats("tentacle-sweep"), "Sweep": "tentacle-sweep"},
            "grab": {"Beats": beats("grab", recovery="grab-hold")},
            "gaze-beam": {"Beats": beats("gaze-beam"), "TileFx": "gaze-beam"},
            "dive": {"Beats": {"Windup": "dive-windup", "Track": "dive-hold", "Hold": "dive-hold", "Strike": "dive-strike"},
                     "ZoneFx": "bubbles", "Impact": "splash"},
            "ink-ring": {"Beats": beats("ink-ring"), "Impact": "ink-ring", "ImpactTurns": True},
            "ink-ring-double": {"Beats": beats("ink-ring"), "Impact": "ink-ring", "ImpactTurns": True},
            "ink-ring-back": {"Beats": beats("ink-ring"), "Impact": "ink-ring", "ImpactTurns": True},
            "ink-wave": {"Beats": beats("ink-wave"), "TileFx": "ink-wave"},
            "gaze-roar": roar, "spawn-roar": roar, "dark-roar": roar,
        },
        "Parts": [
            tentacle("tentacle-upper-left", "tentacle_upper_left", True),
            tentacle("tentacle-upper-right", "tentacle_upper_right", True, mirror=True),
            tentacle("tentacle-lower-left", "tentacle_lower_left", False, rotation=-90),
            tentacle("tentacle-lower-right", "tentacle_lower_right", False, mirror=True, rotation=90),
            {"Id": "big-eye", "Strip": "big-eye", "Broken": "big-eye-broken", "BreakEffect": "part-break",
             "Socket": "big_eye", "RootX": comp["eye"][0], "RootY": comp["eye"][1]},
            {"Id": "sea-star", "Strip": "sea-star-point", "BrokenHidden": True, "Leaving": "sea-star-free",
             "Socket": "sea_star", "RootX": comp["star"][0], "RootY": comp["star"][1], "Flinch": "confused"},
        ],
        "Holds": {"stranded": "stranded", "eat": "grab-hold", "sniff": "idle"},
        "EatEffect": "fish-grab",
        "Marks": {"rock": "rock", "rock-v": "rock"},
        "TideLine": "tide-line", "TideShimmer": "tide-shimmer",
        "Grab": "grab", "GrabFree": "grab-free",
        "Rider": "sea-star-head", "RiderPart": "sea-star",
        "Adds": {"Idle": "eyeball-move", "Hop": "eyeball-move", "Hurt": "eyeball-move", "Vanish": "eyeball-poof", "Hover": 6},
        "AddSpawn": "splash",
        "Clues": ["clue-wet-slime", "clue-wet-slime", "clue-sea-star"],
        "Strips": dict(sorted(strips.items())),
    }
    with open(OUT, "w", newline="\n") as f:
        f.write("// Generated by tools/build_tidebeast_art.py from the artist's layout files. Edit the script, not this file.\n")
        json.dump(art, f, indent=1)
        f.write("\n")
    print("Wrote", OUT, "with", len(strips), "strips")


if __name__ == "__main__":
    main()
