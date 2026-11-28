"""Builds src/StardewBaddies/assets/art/drizzle.json from the artist's manifest.

Re-run after a new Doctor Drizzle art delivery:

    python3 tools/build_drizzle_art.py

Frame times, head points and the rain dish, lightning rod and dial sockets come from
artwork/review/drizzle-production-01; which strip plays when (states, attack beats, moods, parts, the doctor's own
strips, effects) is set below. The Weather Engine is the body; Doctor Drizzle's strips end in -doctor.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REVIEW = os.path.join(ROOT, "artwork", "review", "drizzle-production-01")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "art", "drizzle.json")

# Effect anchors (the pixel that sits on the spot it's played at).
FX = {
    "drizzle-lightning": (8, 63),
    "drizzle-rain-burst": (16, 24),
    "drizzle-twister": (16, 46),
    "drizzle-puddle-bomb": (8, 8),
    "drizzle-big-puddle": (24, 16),
    "drizzle-jet-puff": (8, 8),
    "drizzle-wind-arrows": (8, 8),
    "drizzle-sun-glare": (32, 40),
    "drizzle-puddle": (8, 8),
    "drizzle-repair-sparkle": (8, 8),
    "drizzle-part-break": (16, 16),
    "drizzle-raincloud": (24, 30),
    "drizzle-mood-fx-enraged": (8, 16),
    "drizzle-mood-fx-exhausted": (8, 16),
    "clue-puddle": (8, 12),
    "clue-wet-footprint": (8, 12),
}
SKIP = {"trophy-drizzle", "part-drizzle-dish", "part-drizzle-rod", "weapon-stormcaller-rod", "boots-galoshes-of-doom",
        "hat-weather-goggles", "wall-trophy-drizzle", "wanted-drizzle"}


def short(name):
    return name[len("drizzle-"):] if name.startswith("drizzle-") else name


def main():
    m = json.load(open(os.path.join(REVIEW, "drizzle-manifest.json")))
    strips = {}
    for name, a in m["assets"].items():
        if name in SKIP:
            continue
        folder = a["file"].split("/")[0]
        cw, ch = a["cell"]
        s = {"File": name, "FrameWidth": cw, "FrameHeight": ch, "FrameMs": a["frame_ms"], "Loop": bool(a["loop"])}
        cels = a.get("cels")
        if folder == "engine":
            s["AnchorX"], s["AnchorY"] = m["engine_origin"]
            s["Head"] = [c["head"] for c in cels]
            sockets = {}
            for part in ("rain-dish", "lightning-rod"):
                sockets[part] = [{"X": c["parts"][part][0], "Y": c["parts"][part][1], "Pose": c["parts"][part][2]} for c in cels]
            sockets["dial"] = [{"X": c["dial"][0], "Y": c["dial"][1], "Pose": 0} for c in cels]
            s["Sockets"] = sockets
        elif folder == "doctor":
            s["AnchorX"], s["AnchorY"] = m["doctor_origin"]
        elif folder == "parts":
            s["AnchorX"], s["AnchorY"] = a["part_root"]
            s["FrameMs"] = [1000] * a["frames"]
        elif name in FX:
            s["AnchorX"], s["AnchorY"] = FX[name]
        elif name == "drizzle-weather-dial":
            s["AnchorX"], s["AnchorY"] = 16, 16
            s["FrameMs"] = [1000] * a["frames"]
        else:
            raise SystemExit(f"no anchor for {name}")
        strips[short(name)] = s
    for name in list(strips):
        if not name.endswith("-side") and name + "-side" in strips:
            strips[name]["Side"] = name + "-side"

    def beats(name, recovery=None):
        b = {"Windup": name + "-windup", "Hold": name + "-hold", "Strike": name + "-strike"}
        if recovery:
            b["Recovery"] = recovery
        return b

    roar = {"Beats": {"Windup": "phase-roar", "Hold": "phase-roar", "Strike": "phase-roar", "Recovery": "phase-roar"}}
    gadget = {"Beats": beats("gadget-swap")}
    art = {
        "Boss": "Drizzle",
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
            "rain-call": {"Beats": beats("rain-call"), "ZoneFx": "raincloud", "Impact": "rain-burst"},
            "lightning-chain": {"Beats": beats("lightning-chain"), "Impact": "lightning"},
            "umbrella": gadget,
            "fan": dict(gadget, StrikeTiles="wind-arrows"),
            "puddle-bomb": {"Beats": beats("puddle-bomb"), "Projectile": "puddle-bomb", "Impact": "rain-burst"},
            "twister": {"Beats": beats("twister"), "StrikeTiles": "twister"},
            "umbrella-flight": {"Beats": beats("umbrella-flight"), "Trail": "jet-puff", "Impact": "rain-burst"},
            "warning-roar": roar, "plan-b-roar": roar,
        },
        "Parts": [
            {"Id": "rain-dish", "Strip": "rain-dish", "Broken": "rain-dish-broken", "BreakEffect": "part-break", "Socket": "rain-dish",
             "RootX": strips["rain-dish"]["AnchorX"], "RootY": strips["rain-dish"]["AnchorY"]},
            {"Id": "lightning-rod", "Strip": "lightning-rod", "Broken": "lightning-rod-broken", "BreakEffect": "part-break", "Socket": "lightning-rod",
             "RootX": strips["lightning-rod"]["AnchorX"], "RootY": strips["lightning-rod"]["AnchorY"]},
            {"Id": "dial", "Strip": "weather-dial", "Socket": "dial", "RootX": 16, "RootY": 16, "Prop": True},
        ],
        "PartnerHolds": {"repair": "repair", "pocket": "pocket", "hop": "hop"},
        "WeatherStates": {"Sun": "engine-overheat"},
        "Haywire": "engine-haywire",
        "Dial": "weather-dial",
        "WindFx": "wind-arrows",
        "SunFx": "sun-glare",
        "RepairFx": "repair-sparkle",
        "Marks": {"puddle": "puddle", "big-puddle": "big-puddle"},
        "Clues": ["clue-puddle", "clue-wet-footprint", "clue-puddle"],
        "Strips": dict(sorted(strips.items())),
    }
    with open(OUT, "w", newline="\n") as f:
        f.write("// Generated by tools/build_drizzle_art.py from the artist's manifest. Edit the script, not this file.\n")
        json.dump(art, f, indent=1)
        f.write("\n")
    print("Wrote", OUT, "with", len(strips), "strips")


if __name__ == "__main__":
    main()
