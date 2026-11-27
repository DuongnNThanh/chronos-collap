"""Ve binh thi nghiem kieu 2D ve tay (giong anh phong giua): mau phang, khong bong,
vien muc den day hoi run, bong chi la 1 mang mau toi. Ve o 4x roi thu nho cho net muot.
Chay: python tools/gen_2d_flask.py <thu_muc_ra>"""
import os, sys, random
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(__file__))
from gen_room_right import wob

OUT = sys.argv[1] if len(sys.argv) > 1 else r"d:\tools\blender_out\flat2d"
os.makedirs(OUT, exist_ok=True)
S = 4
W, H = 320, 440
INK = (28, 24, 28, 255)
FONT = r"C:\Windows\Fonts\palab.ttf"

def P(pts): return [(x * S, y * S) for x, y in pts]

def ink(d, pts, w=6, closed=True, amp=1.1):
    p = wob(P(pts), amp * S, step=12 * S, closed=closed)
    d.line(p + ([p[0]] if closed else []), fill=INK, width=w * S, joint="curve")

def fill(d, pts, col, amp=0.6):
    d.polygon(wob(P(pts), amp * S, step=12 * S), fill=col)

# hinh dang binh (toa do 320x440)
NECK_L, NECK_R, NECK_T, NECK_B = 126, 194, 60, 168
BOT = 392
def body_pts():
    return [(NECK_L, NECK_B), (NECK_R, NECK_B), (282, 372), (288, 384), (280, BOT), (40, BOT), (32, 384), (38, 372)]
def x_at(y, side):   # canh than non tai do cao y
    t = (y - NECK_B) / (372 - NECK_B)
    return NECK_L - (NECK_L - 38) * t if side < 0 else NECK_R + (282 - NECK_R) * t

def flask(name, label, liquid=None, level=0.45, shade=None, gas=None, sediment=None):
    random.seed(hash(name) % 1000)
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    # --- lop kinh (mau phang ban trong) + mang toi ben phai
    glass = Image.new("RGBA", im.size, (0, 0, 0, 0)); g = ImageDraw.Draw(glass)
    fill(g, body_pts(), (214, 222, 224, 120)); fill(g, [(NECK_L, NECK_T), (NECK_R, NECK_T), (NECK_R, NECK_B + 2), (NECK_L, NECK_B + 2)], (214, 222, 224, 120))
    fill(g, [(170, NECK_T), (NECK_R, NECK_T), (NECK_R, NECK_B), (x_at(380, 1) - 4, 380), (232, 380), (170, NECK_B)], (170, 182, 188, 90))
    im.alpha_composite(glass); d = ImageDraw.Draw(im)
    # --- khi nau do day binh
    if gas:
        fill(d, body_pts() + [], gas)
        fill(d, [(NECK_L, NECK_T + 20), (NECK_R, NECK_T + 20), (NECK_R, NECK_B + 2), (NECK_L, NECK_B + 2)], gas)
        for (x, y, r) in [(120, 250, 26), (190, 300, 22), (150, 200, 18), (210, 350, 20)]:   # cuon khi
            d.arc([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], 200, 470, fill=(110, 50, 25, 255), width=3 * S)
    # --- chat long: mang phang + mang toi ben phai + mat chat long
    if liquid:
        top = BOT - int((BOT - NECK_B) * level)
        xl, xr = x_at(top, -1) + 5, x_at(top, 1) - 5
        fill(d, [(xl, top), (xr, top), (x_at(372, 1) - 4, 372), (282, 384), (276, BOT - 4), (44, BOT - 4), (36, 384), (x_at(372, -1) + 4, 372)], liquid)
        sx = xl + (xr - xl) * 0.68
        fill(d, [(sx, top + 6), (xr, top + 4), (x_at(372, 1) - 4, 372), (282, 384), (276, BOT - 4), (sx + 40, BOT - 4)], shade)
        d.ellipse([xl * S, (top - 7) * S, xr * S, (top + 7) * S], fill=tuple(min(255, c + 28) for c in liquid[:3]) + (255,))
        ink(d, [(xl + 2, top), (xr - 2, top)], 3, closed=False, amp=0.6)
    if sediment:
        fill(d, [(36, 376), (284, 376), (280, BOT - 3), (40, BOT - 3)], sediment)
        for _ in range(14):
            x = random.randint(50, 270); y = random.randint(379, 388)
            d.ellipse([(x - 3) * S, (y - 2) * S, (x + 3) * S, (y + 2) * S], fill=(30, 70, 40, 255))
    # --- nut ban + vanh mieng
    fill(d, [(128, 6), (192, 6), (188, 52), (132, 52)], (150, 104, 66, 255))
    fill(d, [(170, 6), (192, 6), (188, 52), (172, 52)], (118, 78, 48, 255))
    for y in (20, 34): ink(d, [(131, y), (189, y)], 2, closed=False, amp=0.5)
    ink(d, [(128, 6), (192, 6), (188, 52), (132, 52)], 5)
    fill(d, [(114, 46), (206, 46), (206, 64), (114, 64)], (196, 204, 206, 255))
    fill(d, [(176, 46), (206, 46), (206, 64), (176, 64)], (166, 176, 180, 255))
    ink(d, [(114, 46), (206, 46), (206, 64), (114, 64)], 5)
    # --- nhan giay + so
    fill(d, [(116, 268), (204, 266), (206, 334), (118, 336)], (232, 222, 196, 255))
    fill(d, [(176, 267), (204, 266), (206, 334), (178, 335)], (210, 198, 168, 255))
    ink(d, [(116, 268), (204, 266), (206, 334), (118, 336)], 4)
    f = ImageFont.truetype(FONT, 50 * S)
    d.text((161 * S, 302 * S), label, font=f, fill=INK, anchor="mm")
    # --- vien muc ngoai cua binh (ve cuoi)
    ink(d, [(NECK_L, 64), (NECK_L, NECK_B)] + body_pts()[2:][::-1][::-1][:0] + [], 6, closed=False)
    ink(d, [(NECK_L, 64), (NECK_L, NECK_B), (38, 372), (32, 384), (40, BOT), (280, BOT), (288, 384), (282, 372), (NECK_R, NECK_B), (NECK_R, 64)], 6, closed=False)
    ink(d, [(42, 384), (278, 384)], 2, closed=False, amp=0.5)   # nep day binh
    im = im.resize((W, H), Image.LANCZOS)
    im.save(os.path.join(OUT, name + ".png")); print(name)
    return im

JOBS = [
    ("flask_1_yellow", "1", dict(liquid=(226, 184, 70, 255), shade=(190, 146, 46, 255), level=0.42)),
    ("flask_1_clear", "1", {}),
    ("flask_1_brown", "1", dict(gas=(160, 78, 36, 150))),
    ("flask_2_purple", "2", dict(liquid=(116, 56, 120, 255), shade=(86, 38, 92, 255), level=0.40)),
    ("flask_2_white", "2", dict(liquid=(228, 226, 216, 255), shade=(196, 194, 184, 255), level=0.30, sediment=(62, 120, 78, 255))),
    ("flask_3_water", "3", dict(liquid=(170, 196, 206, 255), shade=(140, 168, 180, 255), level=0.42)),
    ("flask_3_hno3", "3", dict(liquid=(226, 206, 118, 255), shade=(196, 174, 86, 255), level=0.44)),
]
if __name__ == "__main__":
    for n, lab, kw in JOBS: flask(n, lab, **kw)
