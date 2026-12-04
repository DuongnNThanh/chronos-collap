"""Ghep do tren ban phong phai cho khop nen man_phai_3 (2752x1536).
Mat ban trong man_phai_3.png (2752x1536): y 921..999, x 819..1960.
Ghi de Assets/Sprites/man_1/chem_ban_props.png. Chay: python tools/compose_right_room.py
"""
import os, sys
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
from install_2d import P, trim, meta_for

W, H = 2752, 1536
BASE_Y = 968                      # chan do dat tren mat ban (man_phai_3: y 921..999)
ITEMS = [                         # (sprite, tam x, chieu cao px) - cung thu tu voi cap ban trong panel zoom: khay | 3 binh | den con
    ("chem_tray", 1030, 78),
    ("flask_2_purple", 1285, 132),
    ("flask_1_yellow", 1390, 132),
    ("flask_3_water", 1495, 132),
    ("chem_burner", 1750, 190),
]


def main():
    c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for name, cx, h in ITEMS:
        im = trim(Image.open(P(name)).convert("RGBA"))
        w = int(im.width * h / im.height)
        im = im.resize((w, h), Image.LANCZOS)
        sh = Image.new("RGBA", c.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse([cx - w * 0.45, BASE_Y - 7, cx + w * 0.45, BASE_Y + 7], fill=(0, 0, 0, 95))
        c.alpha_composite(sh.filter(ImageFilter.GaussianBlur(4)))
        c.alpha_composite(im, (cx - w // 2, BASE_Y - h))
    c.save(P("chem_ban_props"))
    meta_for("chem_ban_props")
    print("chem_ban_props", c.size)


if __name__ == "__main__":
    main()
