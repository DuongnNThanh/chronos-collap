"""Ngon lua (3 khung) + hieu ung kieu hoat hinh: khoi khi, giot axit, bot. Ve 4x roi thu nho cho net muot.
Khoi/giot/bot ve mau trang -> trong game nhuom mau bang Image.color (vien muc van den)."""
import os, sys, random, math
sys.path.insert(0, os.path.dirname(__file__))
from PIL import Image, ImageDraw
from gen_room_right import wob
OUT = sys.argv[1] if len(sys.argv) > 1 else r"d:\tools\blender_out\fx"
os.makedirs(OUT, exist_ok=True)
S = 4
INK = (22, 18, 26, 255)

def ink_shape(d, pts, fill, w=5, amp=1.2):
    p = wob([(x * S, y * S) for x, y in pts], amp * S, step=10 * S)
    d.polygon(p, fill=fill); d.line(p + [p[0]], fill=INK, width=w * S, joint="curve")

def fill_only(d, pts, fill, amp=1.0):
    d.polygon(wob([(x * S, y * S) for x, y in pts], amp * S, step=10 * S), fill=fill)

def teardrop(cx, top, bottom, half_w, sway=0.0, n=28):
    """Duong vien giot/ngon lua: dinh nhon o tren, tron o duoi."""
    pts = []
    h = bottom - top
    for i in range(n + 1):
        t = i / n; a = math.pi * t
        y = top + h * (1 - math.cos(a)) / 2 if t < 0.999 else bottom
        r = half_w * math.sin(a) ** 0.8 * (0.25 + 0.75 * ((y - top) / h) ** 0.6)
        pts.append((cx + r + sway * (1 - (y - top) / h) ** 2, y))
    for i in range(n, -1, -1):
        t = i / n; a = math.pi * t
        y = top + h * (1 - math.cos(a)) / 2
        r = half_w * math.sin(a) ** 0.8 * (0.25 + 0.75 * ((y - top) / h) ** 0.6)
        pts.append((cx - r + sway * (1 - (y - top) / h) ** 2, y))
    return pts

def save(im, name, size):
    im.resize(size, Image.LANCZOS).save(os.path.join(OUT, name + ".png")); print(name)

def flames():
    w, h = 140, 220
    for k, (sway, stretch) in enumerate([(0, 0), (9, 8), (-8, 4)]):
        random.seed(10 + k)
        im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        outer = teardrop(70, 14 - stretch, 205, 50, sway)
        ink_shape(d, outer, (255, 132, 28, 255), 5, 0.8)
        # chan lua xanh: elip o day, cat theo vien ngoai
        blue = Image.new("RGBA", im.size, (0, 0, 0, 0)); ImageDraw.Draw(blue).ellipse([36 * S, 168 * S, 104 * S, 214 * S], fill=(110, 160, 235, 255))
        mask = Image.new("L", im.size, 0); ImageDraw.Draw(mask).polygon([(x * S, y * S) for x, y in teardrop(70, 14 - stretch, 199, 44, sway)], fill=255)
        im.paste(blue, (0, 0), Image.composite(blue.getchannel("A"), Image.new("L", im.size, 0), mask)); d = ImageDraw.Draw(im)
        fill_only(d, teardrop(70, 58 - stretch, 192, 33, sway * 0.7), (255, 196, 58, 255), 0.25)
        fill_only(d, teardrop(70, 108 - stretch // 2, 184, 17, sway * 0.4), (255, 244, 196, 255), 0.2)
        save(im, "chem_flame_%d" % k, (w, h))

def puff():
    """Dam khoi: hop cac hinh tron; to 2 tong bang mat na (bong = phan khoi khong bi phu khi dich len tren)."""
    from PIL import ImageChops
    W = 160 * S
    circles = [(80, 92, 40), (50, 98, 28), (110, 100, 28), (66, 62, 30), (100, 66, 26)]
    def union(dx=0, dy=0, grow=0):
        m = Image.new("L", (W, W), 0); md = ImageDraw.Draw(m)
        for x, y, r in circles:
            md.ellipse([(x - r - grow + dx) * S, (y - r - grow + dy) * S, (x + r + grow + dx) * S, (y + r + grow + dy) * S], fill=255)
        return m
    body, outline = union(), union(grow=4)
    lit = ImageChops.multiply(body, union(dy=-12))          # phan duoc chieu sang (phia tren)
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    im.paste(INK, (0, 0), outline)
    im.paste((206, 208, 212, 255), (0, 0), body)
    im.paste((246, 246, 246, 255), (0, 0), lit)
    d = ImageDraw.Draw(im)
    for x, y, r in circles[:3]:
        d.ellipse([(x - r * 0.45) * S, (y - r * 0.6) * S, (x - r * 0.1) * S, (y - r * 0.32) * S], fill=(255, 255, 255, 255))
    save(im, "chem_fx_puff", (160, 160))

def drop():
    random.seed(5)
    im = Image.new("RGBA", (70 * S, 100 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    ink_shape(d, teardrop(35, 6, 94, 26), (240, 240, 240, 255), 4, 0.6)
    fill_only(d, [(24, 58), (30, 50), (32, 70), (26, 76)], (255, 255, 255, 255), 0.3)
    save(im, "chem_fx_drop", (70, 100))

def bubble():
    im = Image.new("RGBA", (80 * S, 80 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([6 * S, 6 * S, 74 * S, 74 * S], fill=INK)
    d.ellipse([11 * S, 11 * S, 69 * S, 69 * S], fill=(236, 236, 236, 150))
    d.ellipse([20 * S, 18 * S, 36 * S, 32 * S], fill=(255, 255, 255, 255))
    save(im, "chem_fx_bubble", (80, 80))

if __name__ == "__main__":
    flames(); puff(); drop(); bubble()
