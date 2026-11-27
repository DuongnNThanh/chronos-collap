"""Cac anh lon kieu 2D ve tay (cung phong cach binh/den con): khay, nen zoom, nen khay nhin tu tren, phong phai, giay.
Ve o 2x roi thu nho. Chay: python tools/gen_2d_scene.py <thu_muc_ra> [tray|zoom|reward|room|papers|all]"""
import os, sys, random, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
from gen_room_right import wob

OUT = sys.argv[1] if len(sys.argv) > 1 else r"d:\tools\blender_out\flat2d"
os.makedirs(OUT, exist_ok=True)
INK = (28, 24, 28, 255)
WALL_T, WALL_B = (190, 186, 187), (176, 172, 173)
WOOD_TOP, WOOD_TOP_D, WOOD_FACE, WOOD_LEG = (62, 52, 48, 255), (52, 43, 40, 255), (46, 39, 36, 255), (40, 34, 32, 255)
METAL, METAL_D, METAL_L, METAL_DD = (128, 132, 136, 255), (98, 102, 106, 255), (156, 160, 164, 255), (78, 82, 86, 255)

class Pen:
    def __init__(self, size, s=2):
        self.s = s; self.im = Image.new("RGBA", (size[0] * s, size[1] * s), (0, 0, 0, 0)); self.d = ImageDraw.Draw(self.im)
    def P(self, pts): return [(x * self.s, y * self.s) for x, y in pts]
    def fill(self, pts, col, amp=0.8):
        self.d.polygon(wob(self.P(pts), amp * self.s, step=14 * self.s), fill=col)
    def ink(self, pts, w=7, closed=True, amp=1.4):
        p = wob(self.P(pts), amp * self.s, step=14 * self.s, closed=closed)
        self.d.line(p + ([p[0]] if closed else []), fill=INK, width=int(w * self.s), joint="curve")
    def shape(self, pts, col, w=7, amp=1.2):
        self.fill(pts, col, amp * 0.6); self.ink(pts, w, True, amp)
    def rect(self, x1, y1, x2, y2, col, w=7, shade=None, shade_frac=0.0, shade_side="r"):
        self.fill([(x1, y1), (x2, y1), (x2, y2), (x1, y2)], col)
        if shade:
            if shade_side == "r": sx = x2 - (x2 - x1) * shade_frac; self.fill([(sx, y1), (x2, y1), (x2, y2), (sx, y2)], shade)
            else: sy = y2 - (y2 - y1) * shade_frac; self.fill([(x1, sy), (x2, sy), (x2, y2), (x1, y2)], shade)
        self.ink([(x1, y1), (x2, y1), (x2, y2), (x1, y2)], w)
    def line(self, a, b, w=3, col=None, amp=0.8):
        p = wob(self.P([a, b]), amp * self.s, step=14 * self.s, closed=False)
        self.d.line(p, fill=col or INK, width=int(w * self.s), joint="curve")
    def out(self, size): return self.im.resize(size, Image.LANCZOS)

def save(im, name): im.save(os.path.join(OUT, name + ".png")); print(name, im.size)

# ------------------------------------------------------------------ KHAY (nhin cheo tu tren)
def tray():
    random.seed(21); W, H = 1000, 400; p = Pen((W, H), 3)
    p.shape([(30, 60), (970, 60), (985, 300), (15, 300)], METAL, 8)            # mat vanh tren
    p.fill([(15, 300), (985, 300), (985, 360), (15, 360)], METAL_D); p.ink([(15, 300), (985, 300), (985, 360), (15, 360)], 8)  # mat truoc
    p.fill([(15, 340), (985, 340), (985, 360), (15, 360)], METAL_DD)
    p.shape([(80, 95), (920, 95), (930, 270), (70, 270)], METAL_DD, 6)          # long khay (toi)
    p.fill([(80, 95), (920, 95), (918, 130), (82, 130)], METAL_L)                # thanh trong phia sau (sang)
    p.ink([(82, 130), (918, 130)], 3, False)
    p.fill([(70, 250), (930, 250), (930, 270), (70, 270)], (66, 70, 74, 255))
    for x in (230, 560, 800): p.line((x, 165), (x + 60, 162), 2, (100, 104, 108, 255))   # vet xuoc
    save(p.out((W, H)), "chem_tray")

# ------------------------------------------------------------------ NEN ZOOM: tuong + ke chai, mat ban go
def wall_grad(d, s, x1, y1, x2, y2):
    for y in range(y1 * s, y2 * s):
        t = (y - y1 * s) / max(1, (y2 - y1) * s)
        d.line([(x1 * s, y), (x2 * s, y)], fill=tuple(int(WALL_T[i] + (WALL_B[i] - WALL_T[i]) * t) for i in range(3)) + (255,))

def bottle(p, x, base, h, col, shade):
    w = h * 0.42
    p.fill([(x - w / 2, base - h * 0.62), (x + w / 2, base - h * 0.62), (x + w / 2, base), (x - w / 2, base)], col)
    p.fill([(x + w * 0.12, base - h * 0.62), (x + w / 2, base - h * 0.62), (x + w / 2, base), (x + w * 0.12, base)], shade)
    p.ink([(x - w / 2, base), (x - w / 2, base - h * 0.62), (x - w * 0.18, base - h * 0.78), (x - w * 0.18, base - h),
           (x + w * 0.18, base - h), (x + w * 0.18, base - h * 0.78), (x + w / 2, base - h * 0.62), (x + w / 2, base)], 6)
    p.fill([(x - w * 0.16, base - h * 0.98), (x + w * 0.16, base - h * 0.98), (x + w * 0.16, base - h * 0.8), (x - w * 0.16, base - h * 0.8)], (200, 206, 208, 255))
    p.rect(x - w * 0.2, base - h - h * 0.12, x + w * 0.2, base - h, (150, 104, 66, 255), 4)

BOTTLE_COLS = [((206, 168, 70, 255), (172, 136, 46, 255)), ((116, 70, 120, 255), (88, 50, 94, 255)),
               ((150, 184, 196, 255), (122, 156, 170, 255)), ((96, 134, 104, 255), (72, 108, 80, 255)), ((170, 84, 70, 255), (138, 62, 52, 255))]

def zoom_bg():
    random.seed(31); W, H = 2752, 1536; p = Pen((W, H), 2)
    wall_grad(p.d, 2, 0, 0, W, 800)
    # ke tuong + chai
    for i in range(9):
        c = BOTTLE_COLS[i % 5]; bottle(p, 520 + i * 215, 400, random.randint(170, 230), *c)
    p.rect(380, 400, 2380, 440, (82, 66, 58, 255), 7, (64, 52, 46, 255), 0.4, "b")
    p.fill([(420, 440), (2340, 440), (2300, 470), (460, 470)], (150, 146, 148, 255))    # bong ke tren tuong
    # mat ban go
    p.fill([(0, 780), (W, 780), (W, H), (0, H)], WOOD_TOP)
    for y in (930, 1100, 1290, 1470):
        p.line((0, y), (W, y + random.randint(-8, 8)), 4, (40, 33, 31, 255), 2)
    for _ in range(70):
        x, y = random.randint(0, W), random.randint(800, H); l = random.randint(60, 220)
        p.line((x, y), (x + l, y + random.randint(-4, 4)), 2, (50, 42, 39, 255), 1)
    p.fill([(0, 780), (W, 780), (W, 830), (0, 830)], (48, 40, 37, 255))   # vung toi sat tuong
    p.line((0, 780), (W, 780), 8, None, 2)
    save(p.out((W, H)).convert("RGB"), "chem_zoom_bg")

# ------------------------------------------------------------------ NEN KHAY NHIN TU TREN
def reward_bg():
    random.seed(41); W, H = 2752, 1536; p = Pen((W, H), 2)
    p.fill([(0, 0), (W, 0), (W, H), (0, H)], WOOD_TOP)
    for x in range(0, W, 330):
        p.line((x + random.randint(-6, 6), 0), (x + random.randint(-6, 6), H), 4, (40, 33, 31, 255), 2)
    for _ in range(90):
        x, y = random.randint(0, W), random.randint(0, H); l = random.randint(80, 260)
        p.line((x, y), (x + random.randint(-4, 4), y + l), 2, (50, 42, 39, 255), 1)
    x1, y1, x2, y2 = 360, 230, 2392, 1300
    p.fill([(x1 + 30, y1 + 40), (x2 + 40, y1 + 40), (x2 + 40, y2 + 45), (x1 + 30, y2 + 45)], (34, 28, 26, 255))   # bong khay
    p.shape([(x1, y1), (x2, y1), (x2, y2), (x1, y2)], METAL, 9)
    p.fill([(x1, y2 - 60), (x2, y2 - 60), (x2, y2), (x1, y2)], METAL_D)   # vanh duoi toi
    p.fill([(x2 - 60, y1), (x2, y1), (x2, y2), (x2 - 60, y2)], METAL_D)   # vanh phai toi
    p.shape([(x1 + 80, y1 + 80), (x2 - 80, y1 + 80), (x2 - 80, y2 - 80), (x1 + 80, y2 - 80)], METAL_DD, 6)
    p.fill([(x1 + 80, y1 + 80), (x2 - 80, y1 + 80), (x2 - 80, y1 + 120), (x1 + 80, y1 + 120)], (66, 70, 74, 255))   # bong vanh tren
    for _ in range(12):
        x = random.randint(x1 + 150, x2 - 300); y = random.randint(y1 + 150, y2 - 150)
        p.line((x, y), (x + random.randint(60, 180), y + random.randint(-10, 10)), 2, (100, 104, 108, 255))
    save(p.out((W, H)).convert("RGB"), "chem_reward_bg")

# ------------------------------------------------------------------ PHONG PHAI (ve moi, kieu phong giua)
TABLE = dict(back_y=905, front_y=1015, bx1=830, bx2=1920, fx1=705, fx2=2045)

def room():
    random.seed(51); W, H = 2752, 1536; p = Pen((W, H), 2)
    LX, RX, BASE_Y, FLOOR_Y = 140, 2525, 1405, 1440
    # tuong sau + 2 tuong ben + goc phong
    wall_grad(p.d, 2, 0, 0, W, BASE_Y)
    p.fill([(0, 0), (LX, 0), (LX, BASE_Y), (0, BASE_Y + 130)], (162, 159, 160, 255))
    p.fill([(RX, 0), (W, 0), (W, BASE_Y + 130), (RX, BASE_Y)], (162, 159, 160, 255))
    p.line((LX, 0), (LX, BASE_Y), 7, None, 2); p.line((RX, 0), (RX, BASE_Y), 7, None, 2)
    # len chan tuong + san go
    p.fill([(LX, BASE_Y), (RX, BASE_Y), (RX, FLOOR_Y), (LX, FLOOR_Y)], (44, 40, 42, 255))
    p.fill([(0, FLOOR_Y), (W, FLOOR_Y), (W, H), (0, H)], (56, 54, 56, 255))
    p.fill([(0, BASE_Y + 130), (LX, BASE_Y), (LX, FLOOR_Y), (0, H)], (56, 54, 56, 255))
    p.fill([(RX, BASE_Y), (W, BASE_Y + 130), (W, H), (RX, FLOOR_Y)], (56, 54, 56, 255))
    p.line((LX, BASE_Y), (RX, BASE_Y), 6, None, 1); p.line((0, FLOOR_Y), (W, FLOOR_Y), 6, None, 1)
    p.line((LX, BASE_Y), (0, BASE_Y + 130), 6); p.line((RX, BASE_Y), (W, BASE_Y + 130), 6)
    for xb in range(-400, W + 400, 150):     # van san hoi toa
        xt = 1376 + (xb - 1376) * 0.82
        p.line((xt, FLOOR_Y), (xb, H), 3, (34, 32, 34, 255), 1.5)
    # ---- tu go dung lo (trai)
    cx1, cx2, cy1, cy2 = 250, 650, 420, 1470
    p.rect(cx1, cy1, cx2, cy2, (78, 62, 52, 255), 8, (62, 49, 41, 255), 0.18)
    p.rect(cx1 + 40, cy1 + 50, cx2 - 40, cy2 - 120, (52, 44, 40, 255), 5)
    for r, sy in enumerate([640, 880, 1120, 1340]):
        p.rect(cx1 + 40, sy, cx2 - 40, sy + 22, (82, 66, 58, 255), 4)
        for k in range(4):
            c = BOTTLE_COLS[(r + k) % 5]; bottle(p, cx1 + 95 + k * 72, sy, random.randint(120, 150), *c)
    p.rect(cx1 - 15, cy1 - 30, cx2 + 15, cy1, (88, 70, 60, 255), 7)
    # ---- ke tuong + chai (sau ban)
    for k in range(5):
        c = BOTTLE_COLS[k]; bottle(p, 1110 + k * 130, 560, random.randint(150, 190), *c)
    p.rect(1020, 560, 1740, 590, (82, 66, 58, 255), 7)
    p.fill([(1040, 590), (1720, 590), (1700, 615), (1060, 615)], (160, 156, 157, 255))
    # ---- khung tranh: ky hoa binh thi nghiem (khong chu)
    p.rect(1990, 360, 2330, 700, (92, 72, 60, 255), 8, (74, 58, 48, 255), 0.12)
    p.rect(2030, 400, 2290, 660, (214, 198, 164, 255), 5)
    p.ink([(2135, 440), (2135, 510), (2075, 610), (2245, 610), (2185, 510), (2185, 440)], 4, False)
    p.ink([(2125, 440), (2195, 440)], 4, False)
    p.line((2085, 590), (2235, 590), 3, (160, 120, 70, 255))
    # ---- bong toi duoi gam ban tren tuong (kieu phong giua)
    t = TABLE
    p.fill([(t["bx1"] + 40, 1100), (t["bx2"] - 40, 1100), (t["bx2"] - 40, BASE_Y), (t["bx1"] + 40, BASE_Y)], (140, 138, 140, 255))
    # ---- ban thi nghiem
    leg_w = 60
    for x in (t["bx1"] + 70, t["bx2"] - 70 - leg_w):          # chan sau
        p.rect(x, 1100, x + leg_w - 15, 1430, (34, 29, 27, 255), 6)
    p.rect(t["fx1"] + 70, t["front_y"] + 40, t["fx2"] - 70, 1150, WOOD_FACE, 7, (40, 34, 31, 255), 0.35, "b")   # yem ban
    for x in (t["fx1"] + 70, t["fx2"] - 70 - leg_w):          # chan truoc
        p.rect(x, t["front_y"] + 40, x + leg_w, 1500, WOOD_LEG, 7, (32, 27, 25, 255), 0.35)
    p.shape([(t["bx1"], t["back_y"]), (t["bx2"], t["back_y"]), (t["fx2"], t["front_y"]), (t["fx1"], t["front_y"])], WOOD_TOP, 8)
    p.fill([(t["fx1"], t["front_y"]), (t["fx2"], t["front_y"]), (t["fx2"] - 5, t["front_y"] + 42), (t["fx1"] + 5, t["front_y"] + 42)], WOOD_TOP_D)
    p.ink([(t["fx1"], t["front_y"]), (t["fx2"], t["front_y"]), (t["fx2"] - 5, t["front_y"] + 42), (t["fx1"] + 5, t["front_y"] + 42)], 8)
    for _ in range(8):
        x = random.randint(t["bx1"] + 40, t["bx2"] - 200); y = random.randint(t["back_y"] + 20, t["front_y"] - 20)
        p.line((x, y), (x + random.randint(60, 160), y + random.randint(-3, 3)), 2, (46, 38, 35, 255))
    # ---- ghe dau (phai)
    p.rect(2215, 1230, 2240, 1490, WOOD_LEG, 5); p.rect(2395, 1230, 2420, 1490, WOOD_LEG, 5)
    p.rect(2250, 1215, 2270, 1440, (32, 27, 25, 255), 4); p.rect(2365, 1215, 2385, 1440, (32, 27, 25, 255), 4)
    p.shape([(2195, 1180), (2440, 1180), (2455, 1230), (2180, 1230)], WOOD_TOP, 7)
    save(p.out((W, H)).convert("RGB"), "phong_phai_bg")

# ------------------------------------------------------------------ GIAY / SO TAY (dan lop chu da tao boi make_textures.py)
TEX = r"d:\tools\blender_out\tex"
def paper(name, size, tex, rot=0.0, col=(226, 210, 172, 255)):
    random.seed(len(name)); W, H = size; p = Pen((W, H), 2)
    p.fill([(14, 16), (W - 14, 10), (W - 10, H - 14), (12, H - 12)], col)
    p.fill([(W - 80, H - 12), (W - 10, H - 14), (W - 12, H - 90)], (196, 178, 138, 255))   # goc giay sam
    for _ in range(6):
        x, y = random.randint(40, W - 120), random.randint(40, H - 80)
        p.d.ellipse([x * 2, y * 2, (x + random.randint(30, 80)) * 2, (y + random.randint(20, 50)) * 2], fill=(214, 196, 156, 255))
    t = Image.open(os.path.join(TEX, tex)).convert("RGBA").resize((W * 2, H * 2), Image.LANCZOS)
    p.im.alpha_composite(t)
    p.ink([(14, 16), (W - 14, 10), (W - 10, H - 14), (12, H - 12)], 6)
    im = p.out((W, H))
    if rot: im = im.rotate(rot, expand=True, resample=Image.BICUBIC)
    save(im, name)

def book():
    random.seed(7); W, H = 1500, 970; p = Pen((W, H), 2)
    p.shape([(20, 40), (W - 20, 40), (W - 20, H - 20), (20, H - 20)], (58, 46, 52, 255), 8)
    for side in (-1, 1):
        x1, x2 = (60, W // 2 - 8) if side < 0 else (W // 2 + 8, W - 60)
        p.fill([(x1, 70), (x2, 70), (x2, H - 60), (x1, H - 60)], (196, 182, 150, 255))   # mep giay day
        p.fill([(x1, 62), (x2, 64), (x2, H - 70), (x1, H - 68)], (232, 220, 190, 255))
        t = Image.open(os.path.join(TEX, "tex_book_l.png" if side < 0 else "tex_book_r.png")).convert("RGBA")
        t = t.resize(((x2 - x1) * 2, (H - 140) * 2), Image.LANCZOS); p.im.alpha_composite(t, (x1 * 2, 70 * 2))
        p.ink([(x1, 62), (x2, 64), (x2, H - 70), (x1, H - 68)], 5)
    p.line((W // 2, 60), (W // 2, H - 60), 8)
    save(p.out((W, H)), "chem_book_note")

def papers():
    paper("chem_recipe_note", (1100, 800), "tex_recipe.png")
    paper("chem_recipe_icon", (300, 360), "tex_icon.png", rot=-6)
    paper("item_to_giay", (760, 1030), "tex_giay.png", rot=1.5)
    book()

if __name__ == "__main__":
    w = sys.argv[2] if len(sys.argv) > 2 else "all"
    for name, fn in [("tray", tray), ("zoom", zoom_bg), ("reward", reward_bg), ("room", room), ("papers", papers)]:
        if w in (name, "all"): fn()
