"""Builds src/StardewBaddies/assets/art/mossfoot.json from the artist's manifest.

Re-run after a new Old Mossfoot art delivery:

    python3 tools/build_mossfoot_art.py

Frame times, roots and the head, boulder and log sockets come from artwork/review/mossfoot-production-01; which
strip plays when (states, attack beats, moods, parts, effects) is set below.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REVIEW = os.path.join(ROOT, "artwork", "review", "mossfoot-production-01")
EXPORTS = os.path.join(ROOT, "artwork", "exports")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "art", "mossfoot.json")

SKIP_FOLDERS = {"items"}


def short(name):
    name = name[:-4] if name.endswith(".png") else name
    return name.replace("mossfoot-", "")


def exported(file):
    """The export's file name (the relocate strip is exported without its -side suffix)."""
    name = file[:-4]
    if os.path.exists(os.path.join(EXPORTS, file)):
        return name
    if name.endswith("-side") and os.path.exists(os.path.join(EXPORTS, name[:-5] + ".png")):
        return name[:-5]
    raise SystemExit(f"missing export for {file}")


def main():
    m = json.load(open(os.path.join(REVIEW, "mossfoot-animation-manifest.json")))
    w, h = m["cell"]
    ax, ay = m["origin"]
    strips = {}
    for file, b in m["body"].items():
        sockets = {}
        for key in ("head", "boulder", "log"):
            cels = []
            for s in b["sockets"]:
                p = s.get(key)
                cels.append({"X": p[0], "Y": p[1], "Pose": p[2]} if p else {"X": 0, "Y": 0, "Pose": 0, "Visible": False})
            sockets[key] = cels
        name = short(file)
        strips[name] = {
            "File": exported(file), "FrameWidth": w, "FrameHeight": h, "AnchorX": ax, "AnchorY": ay,
            "FrameMs": b["times_ms"], "Loop": bool(b["loop"]),
            "Head": b["head"],
            "Sockets": sockets,
        }
    for name in list(strips):
        if not name.endswith("-side") and name + "-side" in strips:
            strips[name]["Side"] = name + "-side"

    for file, o in m["other"].items():
        if o["folder"] in SKIP_FOLDERS or file.startswith("wanted-"):
            continue
        cw, ch = o["cell"]
        root = o.get("root") or [cw // 2, ch // 2]
        strips[short(file)] = {"File": exported(file), "FrameWidth": cw, "FrameHeight": ch, "AnchorX": root[0], "AnchorY": root[1],
                               "FrameMs": o["times_ms"], "Loop": bool(o["loop"])}
    # The held log is one still cel of the spinning log.
    strips["log-held"] = dict(strips["log-spin"], FrameMs=[1000], Loop=False)
    # The big boulder sitting as cover doesn't roll.
    strips["big-boulder-still"] = dict(strips["big-boulder"], FrameMs=[1000], Loop=False)

    comp = m["compositing"]

    def beats(name, recovery=None):
        b = {"Windup": name + "-windup", "Hold": name + "-hold", "Strike": name + "-strike"}
        if recovery:
            b["Recovery"] = recovery
        return b

    roar = {"Beats": {"Windup": "phase-roar", "Hold": "phase-roar", "Strike": "phase-roar", "Recovery": "phase-roar"}, "Impact": "leaf-ring"}
    hide = {"Beats": beats("hide")}
    pound = {"Beats": beats("ground-pound"), "Impact": "leaf-ring"}
    art = {
        "Boss": "Mossfoot",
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
            "boulder-throw": {"Beats": beats("boulder-throw"), "Projectile": "boulder", "Impact": "boulder-land"},
            "ground-pound": pound, "big-pound": pound,
            "hide": hide, "bush-shuffle": hide,
            "leap": {"Beats": {"Windup": "leap-out", "Track": "leap-out", "Hold": "leap-out", "Strike": "ground-pound-strike"}, "Impact": "leaf-ring"},
            "rock-slide": {"Beats": beats("rock-slide"), "StrikeTiles": "rolling-rock"},
            "log-hurl": {"Beats": beats("log-hurl"), "Impact": "log-bounce"},
            "yawn": {"Beats": beats("yawn"), "Cast": "yawn-cone"},
            "big-boulder": {"Beats": beats("big-boulder"), "Impact": "boulder-land"},
            "spooked-roar": roar, "sleepy-roar": roar,
        },
        "Parts": [
            {"Id": "moss-cloak", "Strip": "moss-cloak", "Broken": "moss-cloak-broken", "BreakEffect": "part-break", "Socket": "head",
             "RootX": comp["cloak_origin_down"][0], "RootY": comp["cloak_origin_down"][1],
             "Side": "moss-cloak-side", "SideBroken": "moss-cloak-broken-side",
             "SideRootX": comp["cloak_origin_right"][0], "SideRootY": comp["cloak_origin_right"][1]},
            {"Id": "boulder", "Strip": "boulder", "Broken": "boulder-broken", "BrokenHidden": True, "BreakEffect": "part-break", "Socket": "boulder",
             "RootX": comp["boulder_origin"][0], "RootY": comp["boulder_origin"][1]},
            {"Id": "log", "Strip": "log-held", "Socket": "log", "RootX": 24, "RootY": 8, "Prop": True},
        ],
        "Holds": {"rest": "nap", "sniff": "idle", "lure-walk": "walk", "eat": "eat-berries",
                  "flushed": "flushed", "dig": "dig"},
        "Marks": {"bush": "bush-hide", "bush-s": "bush-shuffle", "print": "footprint", "cover": "big-boulder-still"},
        "WrongBush": "squirrel-pop",
        "NapEffect": "zzz",
        "Fog": "fog",
        "Clues": ["clue-giant-footprint", "clue-berry-trail", "clue-moss-tuft"],
        "Strips": dict(sorted(strips.items())),
    }
    with open(OUT, "w", newline="\n") as f:
        f.write("// Generated by tools/build_mossfoot_art.py from the artist's manifest. Edit the script, not this file.\n")
        json.dump(art, f, indent=1)
        f.write("\n")
    print("Wrote", OUT, "with", len(strips), "strips")


if __name__ == "__main__":
    main()
