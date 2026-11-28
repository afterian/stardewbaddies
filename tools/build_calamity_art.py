"""Builds src/StardewBaddies/assets/art/calamity.json from the artist's manifest.

Re-run after a new Captain Calamity art delivery:

    python3 tools/build_calamity_art.py

Frame times, head points and part offsets come from artwork/review/calamity-production-01; which strip plays when
(states, attack beats, moods, parts, effects) is set below.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REVIEW = os.path.join(ROOT, "artwork", "review", "calamity-production-01")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "art", "calamity.json")

# Effect anchors (the pixel that sits on the spot it's played at); props and adds stand on their feet.
FX = {
    "calamity-speed-lines": (16, 8),
    "calamity-laser-beam": (8, 8),
    "calamity-scorch": (8, 12),
    "calamity-flex-ring": (32, 36),
    "calamity-crater": (24, 22),
    "calamity-cross-beam": (8, 8),
    "calamity-aura": (24, 60),
    "calamity-main-character": (24, 60),
    "calamity-part-break": (16, 16),
    "calamity-mood-fx-enraged": (8, 16),
    "calamity-mood-fx-exhausted": (8, 16),
    "calamity-cardboard-kid": (8, 31),
    "calamity-cardboard-flat": (8, 31),
    "fan-club-cheer": (8, 23),
    "fan-club-move": (8, 23),
    "fan-club-poof": (8, 23),
    "meter-fame": (8, 8),
    "clue-scorch-mark": (8, 12),
    "clue-autograph": (8, 12),
}


def short(name):
    name = name[:-4] if name.endswith(".png") else name
    return name.replace("calamity-", "")


def main():
    m = json.load(open(os.path.join(REVIEW, "calamity-animation-manifest.json")))
    w, h = m["cell"]
    ax, ay = m["origin"]
    strips = {}
    for file, b in m["body"].items():
        sockets = {}
        for part in ("cape", "power-belt"):
            cels = []
            for i, head in enumerate(b["head"]):
                off = b["part_offsets"][i][part]
                cels.append({"X": head[0] + off[0], "Y": head[1] + off[1], "Pose": head[2], "Visible": bool(b["visible"][i])})
            sockets[part] = cels
        strips[short(file)] = {
            "File": file[:-4], "FrameWidth": w, "FrameHeight": h, "AnchorX": ax, "AnchorY": ay,
            "FrameMs": b["frame_ms"], "Loop": bool(b["loop"]),
            "Head": b["head"],
            "Sockets": sockets,
        }
    for name in list(strips):
        if name.endswith("-side") or name.endswith("-up"):
            continue
        if name + "-side" in strips:
            strips[name]["Side"] = name + "-side"
        if name + "-up" in strips:
            strips[name]["Up"] = name + "-up"

    for group in ("parts", "fx", "props", "adds", "items"):
        for file, a in m[group].items():
            name = file[:-4]
            cw, ch = a["cell_size"]
            if group == "parts":
                anchor = a["root"]
                ms = [1000] * a["frames"]
            elif name in FX:
                anchor = FX[name]
                ms = a["frame_ms"]
            else:
                continue
            strips[short(name)] = {"File": name, "FrameWidth": cw, "FrameHeight": ch, "AnchorX": anchor[0], "AnchorY": anchor[1],
                                   "FrameMs": ms, "Loop": bool(a["loop"])}

    comp = m["compositing"]

    def beats(name, recovery=None):
        b = {"Windup": name + "-windup", "Hold": name + "-hold", "Strike": name + "-strike"}
        if recovery:
            b["Recovery"] = recovery
        return b

    roar = {"Beats": {"Windup": "phase-roar", "Hold": "phase-roar", "Strike": "phase-roar", "Recovery": "phase-roar"}, "Impact": "flex-ring"}
    talk = {"Beats": beats("monologue"), "Aura": "aura"}
    art = {
        "Boss": "Calamity",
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
            "fly-punch": {"Beats": beats("fly-punch"), "Trail": "speed-lines"},
            "run-punch": {"Beats": {"Windup": "fly-punch-windup", "Hold": "fly-punch-hold", "Strike": "run"}, "Trail": "speed-lines"},
            "eye-laser": {"Beats": beats("eye-laser"), "TileFx": "laser-beam"},
            "flex": {"Beats": beats("flex"), "Impact": "flex-ring"},
            "monologue": talk,
            "meteor-dive": {"Beats": {"Windup": "meteor-dive-windup", "Track": "meteor-dive-hold", "Hold": "meteor-dive-hold",
                                      "Strike": "meteor-dive-strike", "Recovery": "stuck"},
                            "Hidden": True, "Impact": "crater"},
            "laser-grid": {"Beats": beats("laser-grid"), "TileFx": "cross-beam"},
            "sidekick": {"Beats": beats("sidekick")},
            "ultimate": {"Beats": beats("ultimate"), "Aura": "aura", "TileFx": "cross-beam"},
            "comeback-roar": roar, "final-roar": roar,
        },
        "Parts": [
            {"Id": "cape", "Strip": "cape", "Broken": "cape-broken", "BreakEffect": "part-break", "Socket": "cape",
             "RootX": comp["cape"][0], "RootY": comp["cape"][1], "Behind": True},
            {"Id": "power-belt", "Strip": "power-belt", "Broken": "power-belt-broken", "BreakEffect": "part-break", "Socket": "power-belt",
             "RootX": comp["power-belt"][0], "RootY": comp["power-belt"][1]},
        ],
        "Holds": {"crisis": "crisis", "trip": "trip", "sniff": "photo-pose", "eat": "photo-pose"},
        "Marks": {"sidekick": "cardboard-kid"},
        "SidekickFlat": "cardboard-flat",
        "Empowered": "main-character",
        "Carriers": {"Idle": "fan-club-cheer", "Hop": "fan-club-move", "Hurt": "fan-club-poof", "Vanish": "fan-club-poof"},
        "CarrierDrop": "fan-club-poof",
        "MeterIcon": "meter-fame",
        "Clues": ["clue-scorch-mark", "clue-autograph", "clue-scorch-mark"],
        "Strips": dict(sorted(strips.items())),
    }
    with open(OUT, "w", newline="\n") as f:
        f.write("// Generated by tools/build_calamity_art.py from the artist's manifest. Edit the script, not this file.\n")
        json.dump(art, f, indent=1)
        f.write("\n")
    print("Wrote", OUT, "with", len(strips), "strips")


if __name__ == "__main__":
    main()
