"""Builds src/StardewBaddies/assets/art/foreman.json from the artist's layout files.

Re-run after a new Dam Foreman art delivery:

    python3 tools/build_foreman_art.py

Frame times, head and tail points come from artwork/review/foreman-production-01; which strip plays when (states,
attack beats, moods, parts, effects) is set below.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REVIEW = os.path.join(ROOT, "artwork", "review", "foreman-production-01")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "art", "foreman.json")

# Effects and props: anchor (the pixel that sits on the spot it's played at) and frame time.
FX = {
    "foreman-phantom-tree": ((13, 47), 160),
    "foreman-wood-chips": ((8, 12), 90),
    "foreman-log-wall": ((8, 28), 120),
    "foreman-splash": ((24, 34), 100),
    "foreman-rolling-log": ((24, 12), 90),
    "foreman-sawdust-trail": ((8, 12), 110),
    "foreman-flood-wave": ((32, 24), 140),
    "foreman-high-ground": ((16, 20), 260),
    "foreman-dam-section": ((24, 28), 1000),
    "foreman-dam-smash": ((24, 30), 90),
    "foreman-part-break": ((16, 16), 80),
    "foreman-mood-fx-enraged": ((8, 16), 130),
    "foreman-mood-fx-exhausted": ((8, 16), 160),
    "beaver-apprentice-move": ((8, 15), 110),
    "beaver-apprentice-carry": ((8, 15), 120),
    "beaver-apprentice-drop": ((8, 15), 110),
    "beaver-apprentice-poof": ((8, 14), 80),
    "clue-gnawed-stump": ((8, 12), 1000),
    "clue-wood-chips": ((8, 12), 1000),
    "clue-safety-cone": ((8, 14), 1000),
    "meter-dam": ((8, 8), 1000),
}
LOOP = {"foreman-rolling-log", "foreman-high-ground", "foreman-mood-fx-enraged", "foreman-mood-fx-exhausted",
        "beaver-apprentice-move", "beaver-apprentice-carry"}


def short(name):
    name = name[:-4] if name.endswith(".png") else name
    return name.replace("foreman-", "").replace("beaver-", "")


def main():
    body = json.load(open(os.path.join(REVIEW, "body", "foreman-body-layout.json")))
    parts = json.load(open(os.path.join(REVIEW, "parts", "foreman-part-layout.json")))
    qa = json.load(open(os.path.join(REVIEW, "foreman-qa.json")))
    clips = body["strips"]
    if isinstance(clips, str):
        import ast
        clips = ast.literal_eval(clips)
    w, h = body["frame_size"]
    ax, ay = body["anchor"]

    strips = {}
    for file, c in clips.items():
        frames = c["frames"]
        sockets = {key: [{"X": f[key][0], "Y": f[key][1], "Pose": f[key][2]} for f in frames]
                   for key in ("head", "tail")}
        strips[short(file)] = {
            "File": file[:-4], "FrameWidth": w, "FrameHeight": h, "AnchorX": ax, "AnchorY": ay,
            "FrameMs": c["frame_ms"], "Loop": bool(c["loop"]),
            "Head": [f["head"] for f in frames],
            "Sockets": sockets,
        }
    for name in list(strips):
        if not name.endswith("-side") and name + "-side" in strips:
            strips[name]["Side"] = name + "-side"

    for file, a in qa["other_sheets"].items():
        if "cell" not in a:
            continue  # the hat's inventory sheet
        name = file[:-4]
        cw, ch = a["cell"]
        if a["folder"] == "parts":
            strips[short(name)] = {"File": name, "FrameWidth": cw, "FrameHeight": ch, "AnchorX": cw // 2, "AnchorY": ch // 2,
                                   "FrameMs": [1000] * a["cels"], "Loop": False}
        elif name in FX:
            anchor, ms = FX[name]
            strips[short(name)] = {"File": name, "FrameWidth": cw, "FrameHeight": ch, "AnchorX": anchor[0], "AnchorY": anchor[1],
                                   "FrameMs": [ms] * a["cels"], "Loop": name in LOOP}

    roots = parts["part_roots"]

    def beats(name, recovery=None):
        b = {"Windup": name + "-windup", "Hold": name + "-hold", "Strike": name + "-strike"}
        if recovery:
            b["Recovery"] = recovery
        return b

    roar = {"Beats": {"Windup": "phase-roar", "Hold": "phase-roar", "Strike": "phase-roar", "Recovery": "phase-roar"}, "Impact": "wood-chips"}
    roll = {"Beats": beats("log-roll"), "StrikeTiles": "wood-chips"}
    dash = {"Beats": beats("gnaw-dash"), "Trail": "sawdust-trail"}
    art = {
        "Boss": "Foreman",
        "Scale": 4,
        "States": {
            "Asleep": "graze", "Waking": "startled", "Idle": "idle", "Moving": "walk",
            "Staggered": "stagger", "Flinching": "flinch", "Dead": "death",
        },
        "PhaseStates": {
            "1": {"Idle": "enraged-idle", "Moving": "enraged-walk"},
            "2": {"Idle": "exhausted-idle", "Moving": "exhausted-walk"},
        },
        "Mood": {"1": "mood-fx-enraged", "2": "mood-fx-exhausted"},
        "Hurt": "hurt",
        "Attacks": {
            "gnaw": {"Beats": beats("gnaw"), "Cast": "phantom-tree", "StrikeTiles": "wood-chips"},
            "log-wall": {"Beats": beats("wall-build")},
            "tail-slap": {"Beats": beats("tail-slap"), "Impact": "splash"},
            "log-roll": roll, "log-roll-2": roll, "log-roll-3": roll,
            "gnaw-dash": dash, "gnaw-dash-2": dash, "gnaw-dash-3": dash,
            "flood": {"Beats": beats("flood"), "Impact": "flood-wave"},
            "overtime-roar": roar, "break-roar": roar,
        },
        "Parts": [
            {"Id": "tail", "Strip": "tail", "Broken": "tail-broken", "BreakEffect": "part-break", "Socket": "tail",
             "RootX": roots["tail"][0], "RootY": roots["tail"][1], "Behind": True},
            {"Id": "hard-hat", "Strip": "hard-hat", "Broken": "hard-hat-broken", "BreakEffect": "part-break", "Socket": "head",
             "RootX": roots["hat"][0], "RootY": roots["hat"][1]},
        ],
        "Holds": {"rest": "coffee-break", "sniff": "idle", "lure-walk": "walk", "eat": "drag-wood",
                  "sulk": "sulk", "dizzy": "stagger"},
        "EatEffect": "wood-chips",
        "Marks": {"wall": "log-wall", "safe": "high-ground"},
        "Carriers": {"Idle": "apprentice-carry", "Hop": "apprentice-carry", "Hurt": "apprentice-drop", "Vanish": "apprentice-poof"},
        "CarrierDrop": "apprentice-drop",
        "Meter": "dam-section", "MeterSmash": "dam-smash", "MeterIcon": "meter-dam",
        "Clues": ["clue-wood-chips", "clue-gnawed-stump", "clue-safety-cone"],
        "Strips": dict(sorted(strips.items())),
    }
    with open(OUT, "w", newline="\n") as f:
        f.write("// Generated by tools/build_foreman_art.py from the artist's layout files. Edit the script, not this file.\n")
        json.dump(art, f, indent=1)
        f.write("\n")
    print("Wrote", OUT, "with", len(strips), "strips")


if __name__ == "__main__":
    main()
