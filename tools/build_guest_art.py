"""Builds src/StardewBaddies/assets/art/guest.json from the artist's layout files.

Re-run after a new Many-Eyed Guest art delivery:

    python3 tools/build_guest_art.py

Frame times, head points and the five eye sockets (centre, size, expression) come from
artwork/review/guest-production-01; which strip plays when is set below.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REVIEW = os.path.join(ROOT, "artwork", "review", "guest-production-01")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "art", "guest.json")

EYES = ["central", "middle_left", "middle_right", "bottom_left", "bottom_right"]

# Effect anchors that aren't the cel centre.
ANCHORS = {
    "guest-shadow": (32, 8),
    "guest-stared": (8, 16),
    "guest-safe-ring": (16, 16),
    "guest-sand-eye": (8, 12),
    "clue-sand-ripple": (8, 12),
    "clue-tiny-eye": (8, 12),
    "guest-mood-fx-enraged": (8, 16),
    "guest-mood-fx-exhausted": (8, 16),
}


def short(name):
    name = name[:-4] if name.endswith(".png") else name
    return name.replace("guest-", "")


def main():
    body = json.load(open(os.path.join(REVIEW, "body", "guest-body-manifest.json")))
    eyes = json.load(open(os.path.join(REVIEW, "eyes", "guest-eye-modules.json")))
    fx = json.load(open(os.path.join(REVIEW, "fx", "guest-fx-layout.json")))
    ax, ay = body["origin"]
    w, h = body["cell"]

    strips = {}
    for name, c in body["strips"].items():
        cels = c["cels"]
        sockets = {}
        for eye in EYES:
            sockets[eye] = [{"X": cel["eyes"][eye]["center"][0], "Y": cel["eyes"][eye]["center"][1],
                             "Scale": cel["eyes"][eye]["scale"], "Visible": bool(cel["eyes"][eye]["visible"]),
                             "State": cel["eyes"][eye]["state"]} for cel in cels]
        strips[short(name)] = {
            "File": c["file"][:-4], "FrameWidth": w, "FrameHeight": h, "AnchorX": ax, "AnchorY": ay,
            "FrameMs": c["frame_ms"], "Loop": bool(c["loop"]),
            "Head": [cel["head"] for cel in cels],
            "Sockets": sockets,
        }
    for name in list(strips):
        if not name.endswith("-side") and name + "-side" in strips:
            strips[name]["Side"] = name + "-side"

    for group in (eyes["art"], fx):
        for name, a in group.items():
            if not isinstance(a, dict) or "file" not in a:
                continue
            cw, ch = a["size"]
            anchor = ANCHORS.get(name, tuple(a.get("pivot", (cw // 2, ch // 2))))
            strips[short(name)] = {"File": a["file"][:-4], "FrameWidth": cw, "FrameHeight": ch,
                                   "AnchorX": anchor[0], "AnchorY": anchor[1],
                                   "FrameMs": a["frame_ms"], "Loop": bool(a["loop"])}

    def eye(pid, socket):
        return {"Id": pid, "Strip": "eye", "Broken": "eye-broken", "BreakEffect": "part-break", "Socket": socket,
                "RootX": 8, "RootY": 8, "Animate": True,
                "States": {"blink": "eye-closed", "stare": "eye-stare-layer", "heart": "eye-heart-layer"}}

    def beats(name):
        return {"Windup": name + "-windup", "Hold": name + "-hold", "Strike": name + "-strike"}

    roar = {"Beats": {"Windup": "phase-roar", "Hold": "phase-roar", "Strike": "phase-roar", "Recovery": "phase-roar"}, "Impact": "chime-ring"}
    stare = {"Beats": beats("stare"), "Aura": "stare-glow"}
    orbit = {"Beats": beats("eye-orbit"), "TileFx": "eye-line", "Ray": "orbit-eye"}
    looks = {"Beats": beats("everything-looks"), "Impact": "sand-eye"}
    art = {
        "Boss": "Guest",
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
            "eye-open": {"Beats": beats("eye-open"), "TileFx": "eye-line"},
            "pull": {"Beats": beats("pull"), "Aura": "pull-vortex"},
            "blink-teleport": {"Beats": beats("blink-teleport"), "Impact": "blink-puff"},
            "stare": stare, "slow-stare": stare, "slow-stare-blind": stare,
            "double-stare": stare,
            "stare-behind": {"Beats": beats("stare"), "Aura": "stare-glow", "Ghost": "stare-glow"},
            "reflections": {"Beats": beats("reflections")},
            "eye-orbit": orbit, "eye-orbit-2": orbit, "eye-orbit-3": orbit,
            "everything-looks": looks, "everything-looks-2": looks, "everything-looks-3": looks,
            "hello-roar": roar, "tired-roar": roar,
        },
        "Parts": [eye("eye-" + e.replace("_", "-"), e) for e in EYES],
        "Holds": {"rest": "blink", "sniff": "heart-eyes", "eat": "heart-eyes"},
        "Marks": {"safe": "safe-ring"},
        "Stared": "stared",
        "DecoyPop": "copy-pop",
        "Clues": ["clue-sand-ripple", "clue-sand-ripple", "clue-tiny-eye"],
        "Strips": dict(sorted(strips.items())),
    }
    with open(OUT, "w", newline="\n") as f:
        f.write("// Generated by tools/build_guest_art.py from the artist's layout files. Edit the script, not this file.\n")
        json.dump(art, f, indent=1)
        f.write("\n")
    print("Wrote", OUT, "with", len(strips), "strips")


if __name__ == "__main__":
    main()
