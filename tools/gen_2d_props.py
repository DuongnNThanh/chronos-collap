"""Do vat 2D ve tay (cung kieu binh trong gen_2d_flask.py): den con + kieng 3 chan, ...
Chay: python tools/gen_2d_props.py <thu_muc_ra> [burner]"""
import os, sys, math, random
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(__file__))
from gen_2d_flask import P, ink, fill, S, INK

OUT = sys.argv[1] if len(sys.argv) > 1 else r"d:\tools\blender_out\flat2d"
os.makedirs(OUT, exist_ok=True)
METAL, METAL_D, METAL_L = (128, 132, 136, 255), (92, 96, 100, 255), (162, 166, 170, 255)
GLASS, GLASS_D = (214, 222, 224, 120), (170, 182, 188, 90)

def leg(d, a, b, w=10, col=METAL, shade=METAL_D):
    (x1, y1), (x2, y2) = a, b
    dx, dy = x2 - x1, y2 - y1; L = math.hypot(dx, dy); nx, ny = -dy / L * w / 2, dx / L * w / 2
    quad = [(x1 + nx, y1 + ny), (x2 + nx, y2 + ny), (x2 - nx, y2 - ny), (x1 - nx, y1 - ny)]
    fill(d, quad, col, 0.3)
    fill(d, [(x1, y1), (x2, y2), (x2 - nx, y2 - ny), (x1 - nx, y1 - ny)], shade, 0.3)
    ink(d, quad, 4, amp=0.6)

def bulb_pts(cx, top, bot, neck_w, max_w, bot_w, n=18):
    """Than den con: co hep o tren, phinh giua, day phang."""
    right = []
    for i in range(n + 1):
        t = i / n; y = top + (bot - top) * t
        w = neck_w + (max_w - neck_w) * math.sin(min(1, t / 0.62) * math.pi / 2) if t < 0.62 else \
            max_w - (max_w - bot_w) * ((t - 0.62) / 0.38) ** 1.6
        right.append((cx + w / 2, y))
    left = [(2 * cx - x, y) for x, y in right[::-1]]
    return right + left

def burner():
    W, H = 380, 500
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    cx = 190
    # chan sau (toi, mot phan bi den che)
    leg(d, (cx + 95, 100), (cx + 118, 440), 8, METAL_D, (70, 74, 78, 255))
    # than den con (kinh) + con ben trong
    body = bulb_pts(cx, 330, 476, 84, 214, 176)
    glass = Image.new("RGBA", im.size, (0, 0, 0, 0)); g = ImageDraw.Draw(glass)
    fill(g, body, GLASS)
    fill(g, [p for p in body if p[0] >= cx + 20] + [(cx + 20, 476), (cx + 20, 330)], GLASS_D)
    im.alpha_composite(glass); d = ImageDraw.Draw(im)
    lvl = 404
    alc = [p for p in body if p[1] >= lvl]
    alc = [(cx + (x - cx) * 0.94, y) for x, y in alc]
    xr = max(x for x, y in alc if abs(y - min(yy for _, yy in alc)) < 9)
    fill(d, [(2 * cx - xr, lvl), (xr, lvl)] + [p for p in alc if p[0] > cx][1:] + [p for p in alc if p[0] < cx][:-1], (176, 204, 214, 255))
    fill(d, [(cx + 40, lvl + 3), (xr, lvl)] + [p for p in alc if p[0] > cx + 40][1:] + [(cx + 70, 470)], (146, 176, 188, 255))
    d.ellipse([(2 * cx - xr) * S, (lvl - 6) * S, xr * S, (lvl + 6) * S], fill=(200, 222, 230, 255))
    ink(d, [(2 * cx - xr + 3, lvl), (xr - 3, lvl)], 3, closed=False, amp=0.5)
    ink(d, body, 6)
    # bac (soi trong con) + co kim loai + bac tren
    ink(d, [(cx, 336), (cx - 6, 380), (cx + 4, 420)], 3, closed=False, amp=0.8)
    fill(d, [(146, 298), (234, 298), (238, 336), (142, 336)], METAL)
    fill(d, [(204, 298), (234, 298), (238, 336), (206, 336)], METAL_D)
    ink(d, [(146, 298), (234, 298), (238, 336), (142, 336)], 5)
    ink(d, [(146, 314), (236, 314)], 2, closed=False, amp=0.4)
    fill(d, [(182, 262), (198, 262), (198, 300), (182, 300)], (232, 222, 196, 255))
    fill(d, [(192, 262), (198, 262), (198, 300), (192, 300)], (200, 188, 160, 255))
    d.ellipse([181 * S, 256 * S, 199 * S, 268 * S], fill=(60, 52, 48, 255))   # dau bac chay xem
    ink(d, [(182, 264), (198, 264), (198, 300), (182, 300)], 4)
    # 2 chan truoc
    leg(d, (62, 128), (30, 492), 11)
    leg(d, (318, 128), (350, 492), 11)
    # vong kieng (ve vien muc day roi to kim loai, chua lo giua)
    rx, ry, cy = 150, 24, 120
    for (pad, col) in [(9, INK), (6, METAL), (-6, INK)]:
        pass
    ring = Image.new("RGBA", im.size, (0, 0, 0, 0)); rd = ImageDraw.Draw(ring)
    rd.ellipse([(cx - rx - 9) * S, (cy - ry - 9) * S, (cx + rx + 9) * S, (cy + ry + 9) * S], fill=INK)
    rd.ellipse([(cx - rx - 5) * S, (cy - ry - 5) * S, (cx + rx + 5) * S, (cy + ry + 5) * S], fill=METAL)
    rd.chord([(cx - rx - 5) * S, (cy - ry - 5) * S, (cx + rx + 5) * S, (cy + ry + 5) * S], 10, 170, fill=METAL_D)
    rd.ellipse([(cx - rx + 5) * S, (cy - ry + 5) * S, (cx + rx - 5) * S, (cy + ry - 5) * S], fill=INK)
    rd.ellipse([(cx - rx + 9) * S, (cy - ry + 9) * S, (cx + rx - 9) * S, (cy + ry - 9) * S], fill=(0, 0, 0, 0))
    im.alpha_composite(ring)
    im = im.resize((W, H), Image.LANCZOS)
    im.save(os.path.join(OUT, "chem_burner.png")); print("chem_burner")
    return im

if __name__ == "__main__":
    what = sys.argv[2] if len(sys.argv) > 2 else "all"
    if what in ("burner", "all"): burner()
