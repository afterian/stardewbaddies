"""Draws stand-in sprites for reward items whose real art hasn't been delivered yet.

Output: src/StardewBaddies/assets/placeholders/<file>.png. The mod uses artwork/exports/<file>.png instead as soon as
that exists, so these never overwrite or replace the artist's work. Re-run after changing a shape:

    python3 tools/make_placeholders.py
"""
import json
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EXPORTS = os.path.join(ROOT, "artwork", "exports")
OUT = os.path.join(ROOT, "src", "StardewBaddies", "assets", "placeholders")

OUTLINE = (52, 32, 28, 255)
WOOD = (150, 96, 52, 255)
WOOD_DARK = (106, 64, 36, 255)
MUD = (122, 92, 52, 255)
MUD_DARK = (84, 62, 36, 255)
LILY = (98, 160, 72, 255)
LILY_DARK = (60, 110, 48, 255)
BONE = (232, 220, 190, 255)
BONE_DARK = (180, 164, 132, 255)
FUR = (138, 86, 50, 255)
FUR_DARK = (96, 58, 34, 255)
VIOLET = (150, 100, 210, 255)
GOLD = (236, 196, 92, 255)
GLASS = (200, 230, 240, 200)


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"))


def exported(name):
    path = os.path.join(EXPORTS, name + ".png")
    return Image.open(path).convert("RGBA") if os.path.exists(path) else None


def trophy_mudmaw():
    im = canvas(16, 16)
    d = ImageDraw.Draw(im)
    d.ellipse([1, 3, 14, 14], fill=LILY, outline=LILY_DARK)
    d.polygon([(8, 8), (14, 4), (15, 9)], fill=(0, 0, 0, 0))
    d.ellipse([5, 6, 10, 11], fill=(150, 220, 120, 255), outline=OUTLINE)
    d.point((6, 7), fill=(230, 255, 210, 255))
    return im


def elite_essence():
    im = canvas(16, 16)
    d = ImageDraw.Draw(im)
    d.rectangle([6, 1, 9, 3], fill=WOOD, outline=OUTLINE)
    d.ellipse([3, 4, 12, 14], fill=GLASS, outline=OUTLINE)
    d.ellipse([5, 7, 10, 12], fill=VIOLET)
    d.point([(7, 8), (8, 10)], fill=GOLD)
    return im


def mace():
    im = canvas(16, 16)
    d = ImageDraw.Draw(im)
    d.line([(2, 14), (9, 7)], fill=WOOD_DARK, width=2)
    d.ellipse([8, 1, 15, 8], fill=MUD, outline=OUTLINE)
    d.point([(10, 3), (12, 5), (13, 3)], fill=MUD_DARK)
    d.ellipse([6, 6, 10, 9], fill=LILY, outline=LILY_DARK)
    return im


def boots(main, dark, trim):
    im = canvas(16, 16)
    d = ImageDraw.Draw(im)
    d.rectangle([4, 2, 9, 11], fill=main, outline=OUTLINE)
    d.rectangle([4, 10, 13, 14], fill=main, outline=OUTLINE)
    d.line([(5, 12), (12, 12)], fill=dark)
    d.rectangle([4, 2, 9, 4], fill=trim, outline=OUTLINE)
    return im


def hat_strip(draw_one):
    """Hats are 20 x 80: facing down, right, left, up."""
    im = canvas(20, 80)
    for row, facing in enumerate(["down", "right", "left", "up"]):
        tile = canvas(20, 20)
        draw_one(ImageDraw.Draw(tile), facing)
        im.paste(tile, (0, row * 20))
    return im


def lily_pad_hat(d, facing):
    d.ellipse([1, 9, 18, 15], fill=LILY, outline=LILY_DARK)
    d.ellipse([5, 5, 14, 12], fill=LILY, outline=LILY_DARK)
    if facing == "down":
        d.polygon([(10, 12), (8, 15), (12, 15)], fill=(0, 0, 0, 0))
    d.point((13 if facing != "left" else 6, 6), fill=(240, 120, 160, 255))


def antler_helm(d, facing):
    d.ellipse([4, 8, 15, 15], fill=FUR, outline=OUTLINE)
    left = [(5, 10), (1, 4), (2, 1), (4, 5), (5, 2)]
    right = [(14, 10), (18, 4), (17, 1), (15, 5), (14, 2)]
    if facing in ("down", "up"):
        d.line(left, fill=BONE, width=2)
        d.line(right, fill=BONE, width=2)
    else:
        d.line(left if facing == "left" else right, fill=BONE, width=2)
        d.line([(9, 9), (9, 3), (11, 1)], fill=BONE_DARK, width=2)


def plaque(w, h):
    im = canvas(w, h)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([1, h // 3, w - 2, h - 2], radius=3, fill=WOOD, outline=OUTLINE)
    d.line([(3, h - 4), (w - 4, h - 4)], fill=WOOD_DARK)
    return im


def fit(sprite, w, h):
    """Scale pixel art down to fit w x h, nearest neighbour."""
    box = sprite.getbbox()
    if box:
        sprite = sprite.crop(box)
    s = min(w / sprite.width, h / sprite.height, 1)
    return sprite.resize((max(1, int(sprite.width * s)), max(1, int(sprite.height * s))), Image.NEAREST)


def wall_trophy_mudmaw():
    im = plaque(32, 32)
    idle = exported("mudmaw-idle")
    if idle:
        frame = fit(idle.crop((0, 0, 32, 32)), 26, 22)
        im.alpha_composite(frame, ((32 - frame.width) // 2, 26 - frame.height))
    return im


def bartholomew_head():
    """Body frame 0 of the idle strip with both antlers and the nest, composited the way the manifest says."""
    body = exported("bartholomew-idle")
    if not body:
        return None
    manifest = json.load(open(os.path.join(ROOT, "artwork", "review", "bartholomew-production-02", "bartholomew-v02-animation-manifest.json")))
    comp = manifest["compositing"]
    hx, hy, pose = manifest["body"]["bartholomew-idle.png"]["head"][0]
    pad = 40
    full = canvas(96 + pad * 2, 64 + pad * 2)

    def part(name, w, h, offset=(0, 0)):
        img = exported("bartholomew-" + name)
        if not img:
            return
        cel = img.crop((pose * w, 0, pose * w + w, h))
        rx, ry = comp[name]
        full.alpha_composite(cel, (pad + hx - rx + offset[0], pad + hy - ry + offset[1]))

    part("antler-left", 48, 32)
    part("antler-right", 48, 32)
    full.alpha_composite(body.crop((0, 0, 96, 64)), (pad, pad))
    part("nest", 32, 24, tuple(comp["nest_offset"]))
    # Keep the head and antlers: everything above the body's head point plus a little below.
    return full.crop((pad + hx - 44, 0, pad + hx + 44, pad + hy + 14))


def wall_trophy_bartholomew():
    im = plaque(48, 32)
    head = bartholomew_head()
    if head:
        head = fit(head, 46, 30)
        im.alpha_composite(head, ((48 - head.width) // 2, 30 - head.height))
    return im


def main():
    save(trophy_mudmaw(), "trophy-mudmaw")
    save(elite_essence(), "elite-essence")
    save(mace(), "weapon-bogslosh-mace")
    save(boots(MUD, MUD_DARK, LILY), "boots-bogstomper")
    save(boots(FUR, FUR_DARK, BONE), "boots-moosehide")
    save(hat_strip(lily_pad_hat), "hat-lily-pad")
    save(hat_strip(antler_helm), "hat-antler-helm")
    save(wall_trophy_mudmaw(), "wall-trophy-mudmaw")
    save(wall_trophy_bartholomew(), "wall-trophy-bartholomew")
    print("Placeholders written to", OUT)


if __name__ == "__main__":
    main()
