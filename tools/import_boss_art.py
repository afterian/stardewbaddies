"""Brings a boss's newest art round into the game in one step.

    python tools/import_boss_art.py rootmother

1. Finds the newest artwork/review/<boss>-production-NN folder (the highest NN).
2. Copies the PNGs in its runtime-preview/artwork/exports/ (or, if there is none, the boss PNGs in the folder itself)
   into artwork/exports/, checking each one against production-manifest.json when the folder has one.
3. Rebuilds the art JSON: tools/build_mine_boss_art.py for mine bosses, tools/build_<boss>_art.py for world bosses.

The fight data, hitboxes and rewards are not touched. Run the tests afterwards (dotnet test tests/StardewBaddies.Tests).
"""
import glob
import hashlib
import json
import os
import shutil
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REVIEW = os.path.join(ROOT, "artwork", "review")
EXPORTS = os.path.join(ROOT, "artwork", "exports")
TOOLS = os.path.join(ROOT, "tools")


def newest_round(boss):
    rounds = []
    for d in glob.glob(os.path.join(REVIEW, f"*{boss}-production-*")):
        tail = os.path.basename(d).rsplit("-", 1)[-1]
        if os.path.isdir(d) and tail.isdigit():
            rounds.append((int(tail), d))
    if not rounds:
        raise SystemExit(f"no artwork/review/{boss}-production-NN folder")
    return max(rounds)[1]


def main():
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    boss = sys.argv[1].lower()
    folder = newest_round(boss)
    source = os.path.join(folder, "runtime-preview", "artwork", "exports")
    if not os.path.isdir(source):
        source = folder
    pngs = sorted(glob.glob(os.path.join(source, "*.png")))
    if source == folder:
        # Loose review folders also hold boards and previews: only take the boss's own strips.
        pngs = [p for p in pngs if os.path.basename(p).lower().startswith(boss + "-")]
    if not pngs:
        raise SystemExit(f"no PNGs to import in {os.path.relpath(source, ROOT)}")

    manifest = {}
    mpath = os.path.join(folder, "production-manifest.json")
    if os.path.exists(mpath):
        with open(mpath, encoding="utf-8") as f:
            manifest = json.load(f)
    for p in pngs:
        name = os.path.basename(p)
        want = manifest.get(name, {}).get("sha256")
        if want:
            with open(p, "rb") as f:
                got = hashlib.sha256(f.read()).hexdigest()
            if got != want:
                raise SystemExit(f"{name} doesn't match production-manifest.json; re-export it")
        shutil.copy2(p, os.path.join(EXPORTS, name))
    print(f"copied {len(pngs)} PNGs from {os.path.relpath(source, ROOT)}")

    builder = os.path.join(TOOLS, f"build_{boss}_art.py")
    if not os.path.exists(builder):
        builder = os.path.join(TOOLS, "build_mine_boss_art.py")
    subprocess.run([sys.executable, builder], check=True)


if __name__ == "__main__":
    main()
