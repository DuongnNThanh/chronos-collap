"""Anh nho the Man 3 tren menu chon man: Assets/Resources/Menu/thumb_3.png (640x360).
Ghep tu chinh cac sprite cua phong giua Man 3 (Assets/Sprites/man_3/placeholder) theo dung vi tri trong canh,
them anh den do nhu trong game. Thay sprite bang anh that roi chay lai la anh nho cap nhat theo.
Chay:  python tools/gen_man3_thumb.py
"""
import os, math
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SPR = os.path.join(ROOT, "Assets", "Sprites", "man_3", "placeholder")
OUT = os.path.join(ROOT, "Assets", "Resources", "Menu", "thumb_3.png")

VIEW_W, VIEW_H = 28.44, 16.0      # khung camera (ortho size 8, 16:9)
CX = -1.5                         # tam phong (lech trai vi thanh tui do)
U = 96                            # diem anh / don vi khi ghep (ghep to roi thu nho cho net)
W, H = int(VIEW_W * U), int(VIEW_H * U)

# (ten sprite, x, y, ppu, sx, sy, goc xoay) - lay tu Man3SceneBuilder (phong giua)
LAYERS = [
    ("bg_wall", 0, 0, 2752 / 28.67, 1, 1, 0),
    ("crack", -8.0, -7.0, 100, .35, 1, 160),
    ("crack", 6.0, -6.6, 100, .35, 1, 0),
    ("door_closed", -10.2, -0.9, 100, 1, 1, 0),
    ("clock_face", -10.2, 5.2, 100, 1, 1, 0),
    ("window", 7.2, 2.3, 100, 1, 1, 0),
    ("portrait_intact", CX, 1.6, 150, 1, 1, 0),
    ("nameplate", CX, -1.95, 100, 1, 1, 0),
]


def place(canvas, name, x, y, ppu, sx, sy, rot):
    im = Image.open(os.path.join(SPR, name + ".png")).convert("RGBA")
    w = max(1, int(im.width / ppu * U * sx)); h = max(1, int(im.height / ppu * U * sy))
    im = im.resize((w, h), Image.LANCZOS)
    if rot: im = im.rotate(rot, expand=True, resample=Image.BICUBIC)
    canvas.alpha_composite(im, (int(W / 2 + x * U - im.width / 2), int(H / 2 - y * U - im.height / 2)))


def main():
    img = Image.new("RGBA", (W, H), (10, 4, 4, 255))
    for layer in LAYERS: place(img, *layer)

    # kim dong ho (10:10 kieu u am)
    d = ImageDraw.Draw(img)
    cx, cy = W / 2 + -10.2 * U, H / 2 - 5.2 * U
    for ang, ln, wd in ((-60, .35, 10), (60, .55, 7)):
        a = math.radians(ang - 90)
        d.line([(cx, cy), (cx + math.cos(a) * ln * U, cy + math.sin(a) * ln * U)], fill=(18, 12, 12, 255), width=wd)

    # anh sang: toi chung + quang den do tren chan dung (giong Light2D trong game)
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gx, gy, r = W / 2 + CX * U, H / 2 - 4.5 * U, 10.5 * U
    gd.ellipse([gx - r, gy - r, gx + r, gy + r], fill=(255, 40, 25, 70))
    glow = glow.filter(ImageFilter.GaussianBlur(r * 0.45))
    img = Image.alpha_composite(img, glow)

    vig = Image.new("L", (W, H), 0)
    ImageDraw.Draw(vig).ellipse([-W * .15, -H * .2, W * 1.15, H * 1.2], fill=255)
    vig = vig.filter(ImageFilter.GaussianBlur(H * .18))
    dark = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    img = Image.composite(img, dark, vig.point(lambda v: int(90 + v * 165 / 255)))

    # cat khung 16:9 quanh tam phong (bo bot mep trai cua) va thu nho
    crop_w = int(W * 0.86); crop_h = int(crop_w * 9 / 16)
    left = int(W / 2 + CX * U - crop_w / 2); left = max(0, min(W - crop_w, left))
    top = int((H - crop_h) / 2)
    img = img.crop((left, top, left + crop_w, top + crop_h)).convert("RGB").resize((640, 360), Image.LANCZOS)
    img = img.filter(ImageFilter.UnsharpMask(radius=1.2, percent=60, threshold=2))

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    img.save(OUT)
    print("Da ghi", OUT, img.size)


if __name__ == "__main__":
    main()
