"""Vat pham 2D ve tay cho cau do 3 (Ky vat cua con gai): lo thuy tinh niem phong sap do,
nhiet ke 41C, van den con, cai toc, don thuoc trong.
Ky thuat: net muc run (wob) + mau phang ve 4x roi thu nho, sau do phu lop mau nuoc / bui ban /
han giay (numpy) cho khop nen man_phai.png, va chua vien trong suot de shader glow khong bi cat.
Chay: python tools/gen_2d_fever_props.py      (ghi thang vao Assets/Sprites/man_1 + tao .meta)
"""
import os, sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
from gen_2d_flask import P, ink, fill, S, INK
from gen_room_right import wob
from install_2d import put

random.seed(41)
FONT_B = r"C:\Windows\Fonts\palab.ttf"
FONT_I = r"C:\Windows\Fonts\palai.ttf"
PAD = 28                                   # vien trong suot (px) quanh moi sprite

# bang mau WWI giam bao hoa (theo goi y Gemini)
GLASS, GLASS_D = (170, 186, 186, 120), (122, 138, 139, 120)
WAX, WAX_D, WAX_L = (150, 42, 36, 255), (108, 26, 26, 255), (190, 74, 62, 255)
PAPER, PAPER_D = (229, 219, 193, 255), (196, 179, 142, 255)
BRASS, BRASS_D, BRASS_L = (166, 130, 56, 255), (110, 84, 32, 255), (201, 168, 92, 255)
RUST = (133, 46, 37)
PRESCRIPTION_TEXT = "thuốc còn lại chỉ dành cho quân đội. Con bé không qua khỏi."   # nội dung tờ giấy trong lọ niêm phong


# ---------------------------------------------------------------- tien ich ve
def canvas(w, h):
    return Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))


def finish(im, w, h):
    return im.resize((w, h), Image.LANCZOS)


def circle(d, cx, cy, r, col, outline=None, w=4):
    box = [(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S]
    if outline:
        d.ellipse(box, fill=outline)
        r2 = r - w
        d.ellipse([(cx - r2) * S, (cy - r2) * S, (cx + r2) * S, (cy + r2) * S], fill=col)
    else:
        d.ellipse(box, fill=col)


def thick(d, pts, col, w, amp=0.8):
    p = wob(P(pts), amp * S, step=14 * S, closed=False)
    d.line(p, fill=col, width=int(w * S), joint="curve")


# ---------------------------------------------------------------- lop "ban + tran" bang numpy
def _noise(h, w, scale, rng):
    small = rng.random((max(2, h // scale), max(2, w // scale))).astype(np.float32)
    im = Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(im, dtype=np.float32) / 255.0


def weather(im, specks=0, scratches=0, color=RUST, seed=3):
    """Dom gi set / vet bui + vach xuoc mong, chi len cho dac (alpha cao)."""
    rng = random.Random(seed)
    w, h = im.size
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    for _ in range(specks):
        x, y, r = rng.randint(0, w), rng.randint(0, h), rng.randint(2, 7)
        d.ellipse([x, y, x + r * rng.uniform(1, 2.2), y + r], fill=color + (rng.randint(60, 130),))
    for _ in range(scratches):
        x, y = rng.randint(0, w), rng.randint(0, h)
        ln, a = rng.randint(12, 40), rng.uniform(0, math.pi)
        d.line([x, y, x + math.cos(a) * ln, y + math.sin(a) * ln], fill=(28, 25, 26, 110), width=1)
    la = np.asarray(layer).copy()
    la[..., 3] = (la[..., 3] * (np.asarray(im.getchannel("A")) > 200)).astype(np.uint8)
    out = im.copy(); out.alpha_composite(Image.fromarray(la))
    return out


def grunge(im, ao=0.28, grain=0.10, mottle=0.07, seed=7):
    """Mau nuoc loang (nhieu tan so thap), toi nhe sat vien (ambient occlusion), han giay ~10%."""
    rng = np.random.default_rng(seed)
    a = np.asarray(im, dtype=np.float32).copy()
    h, w = a.shape[:2]
    m = _noise(h, w, 36, rng) * 0.6 + _noise(h, w, 10, rng) * 0.4
    a[..., :3] *= (1 + mottle * (m - 0.5) * 2)[..., None]
    if ao > 0:
        solid = im.getchannel("A").point(lambda v: 255 if v > 5 else 0).filter(ImageFilter.GaussianBlur(7))
        edge = np.clip(1 - np.asarray(solid, dtype=np.float32) / 255.0, 0, 1)
        a[..., :3] *= (1 - ao * np.clip(edge * 2, 0, 1))[..., None]
    g = np.asarray(Image.fromarray((rng.normal(0.5, 0.18, (h, w)).clip(0, 1) * 255).astype(np.uint8))
                   .filter(ImageFilter.GaussianBlur(0.6)), dtype=np.float32) / 255.0
    a[..., :3] += (grain * 120 * (g - 0.5) * 2)[..., None]
    a[..., :3] = a[..., :3].clip(0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def pad(im, p=PAD):
    out = Image.new("RGBA", (im.width + 2 * p, im.height + 2 * p), (0, 0, 0, 0))
    out.paste(im, (p, p))
    return out


# ============================================================== lo thuy tinh niem phong
def jar(state, inv=False):
    """state: 'solid' = sap con cung | 'soft' = sap dang nhao ra, chay xe | 'open' = da mo nap | 'empty' = rong.
    inv=True: lo UP NGUOC (nap sap quay xuong ngon lua), dung cho cau do dot lo tren kieng den con"""
    W, H = 420, 560
    im = canvas(W, H); d = ImageDraw.Draw(im)
    body = [(166, 92), (254, 92), (256, 172), (332, 220), (338, 480), (322, 506), (98, 506), (82, 480), (88, 220), (164, 172)]
    if state != "empty":
        # cuon giay ben trong (ve truoc de kinh phu len)
        roll = [(122, 340), (290, 304), (302, 360), (134, 400)]
        fill(d, roll, PAPER, 0.5)
        fill(d, [(210, 322), (290, 304), (302, 360), (222, 381)], PAPER_D, 0.5)
        ink(d, roll, 4, amp=0.7)
        for (a, b) in [((142, 352), (226, 333)), ((146, 368), (230, 349))]:
            ink(d, [a, b], 2, closed=False, amp=0.6)
        d.ellipse([108 * S, 340 * S, 142 * S, 402 * S], fill=PAPER_D, outline=INK, width=4 * S)   # dau cuon
        d.ellipse([118 * S, 358 * S, 132 * S, 384 * S], outline=INK, width=2 * S)                   # long cuon
    # kinh
    glass = canvas(W, H); g = ImageDraw.Draw(glass)
    fill(g, body, GLASS)
    fill(g, [(286, 206), (332, 220), (338, 480), (322, 506), (262, 506), (256, 100), (256, 172)], GLASS_D)
    im.alpha_composite(glass); d = ImageDraw.Draw(im)
    d.line([P([(110, 250), (104, 450)])[0], P([(110, 250), (104, 450)])[1]], fill=(240, 244, 238, 170), width=7 * S)
    d.line([P([(182, 108), (182, 160)])[0], P([(182, 108), (182, 160)])[1]], fill=(240, 244, 238, 170), width=5 * S)
    ink(d, body, 6)
    ink(d, [(96, 496), (324, 496)], 2, closed=False, amp=0.5)
    if inv:
        return _jar_inverted(im, state, W, H)
    if state in ("open", "empty"):
        # mieng lo da mo: vanh thuy tinh + vai vet sap kho con sot lai tren co lo
        lip = [(150, 78), (270, 78), (272, 104), (148, 104)]
        fill(d, lip, (176, 190, 190, 255), 0.5)
        fill(d, [(236, 78), (270, 78), (272, 104), (238, 104)], (140, 156, 156, 255), 0.4)
        ink(d, lip, 5, amp=0.7)
        for (x, y, r) in [(176, 114, 7), (246, 120, 9), (214, 126, 5)]:
            circle(d, x, y, r, WAX, INK, 2)
        return finish(im, W, H)
    # sap do
    if state == "solid":
        wax = [(140, 56), (210, 44), (280, 56), (294, 92), (288, 120), (282, 146), (272, 178), (258, 148), (244, 130),
               (194, 134), (180, 160), (170, 130), (140, 124), (130, 90)]
        shade = [(238, 52), (280, 56), (294, 92), (288, 120), (282, 146), (272, 178), (258, 148), (244, 130), (236, 100)]
        hi = [(152, 62), (198, 52), (192, 66), (154, 82)]
        seal_c, seal_r = (212, 88), 26
    else:
        wax = [(146, 58), (210, 50), (274, 58), (298, 96), (308, 140), (304, 184), (292, 228), (280, 196), (268, 160),
               (240, 180), (226, 236), (208, 182), (188, 156), (172, 210), (160, 160), (126, 192), (112, 144), (122, 96)]
        shade = [(240, 58), (274, 58), (298, 96), (308, 140), (304, 184), (292, 228), (280, 196), (268, 160), (240, 180), (242, 110)]
        hi = [(150, 66), (204, 56), (198, 72), (152, 92)]
        seal_c, seal_r = (208, 94), 26
    fill(d, wax, WAX, 0.8)
    fill(d, shade, WAX_D, 0.6)
    fill(d, hi, WAX_L, 0.4)
    ink(d, wax, 5, amp=1.0)
    circle(d, seal_c[0], seal_c[1], seal_r, WAX_D, INK, 3)               # dau trien tron
    ink(d, [(seal_c[0] - 12, seal_c[1]), (seal_c[0] + 12, seal_c[1])], 3, closed=False, amp=0.4)
    ink(d, [(seal_c[0], seal_c[1] - 12), (seal_c[0], seal_c[1] + 12)], 3, closed=False, amp=0.4)
    if state == "soft":          # giot sap nong chay
        for (x, y, r) in [(226, 252, 7), (170, 228, 6)]:
            circle(d, x, y, r, WAX, INK, 2)
    return finish(im, W, H)


def _jar_inverted(im, state, W, H):
    """Lo up nguoc: than lo (da ve o dang thang) xoay 180 do, roi ve nap sap / mieng lo o phia DUOI.
    Sap nong chay nho xuong phia duoi (huong ra ngon lua). Canvas cao 660 de co cho cho giot sap."""
    HH = 660
    rot = im.rotate(180)
    out = Image.new("RGBA", (W * S, HH * S), (0, 0, 0, 0))
    off = 0 if state in ("solid", "soft") else 38          # lo da mo nap ha thap 38px de mieng lo van cham kiềng nhu luc con nap
    out.alpha_composite(rot, (0, off * S))
    d = ImageDraw.Draw(out)
    if state in ("open", "empty"):
        lip = [(270, 482 + off), (150, 482 + off), (148, 456 + off), (272, 456 + off)]
        fill(d, lip, (176, 190, 190, 255), 0.5)
        fill(d, [(184, 456 + off), (150, 456 + off), (148, 482 + off), (182, 482 + off)], (140, 156, 156, 255), 0.4)
        ink(d, lip, 5, amp=0.7)
        for (x, y, r) in [(244, 446 + off, 7), (174, 440 + off, 9), (206, 434 + off, 5)]:
            circle(d, x, y, r, WAX, INK, 2)
        return out.resize((W, HH), Image.LANCZOS)
    if state == "solid":
        wax = [(146, 442), (274, 442), (290, 472), (296, 498), (288, 522), (266, 528), (254, 548), (242, 530), (192, 534),
               (180, 552), (170, 532), (140, 524), (128, 496), (134, 468)]
        shade = [(182, 448), (146, 442), (134, 468), (128, 496), (140, 524), (170, 532), (180, 552), (192, 534), (184, 500)]
        hi = [(250, 450), (206, 444), (210, 456), (248, 470)]
        seal = (208, 484)
    else:
        wax = [(142, 444), (278, 444), (298, 476), (306, 510), (302, 550), (292, 596), (280, 560), (268, 530), (240, 552),
               (226, 612), (208, 556), (188, 530), (172, 586), (160, 530), (128, 556), (116, 512), (126, 470)]
        shade = [(182, 448), (142, 444), (126, 470), (116, 512), (128, 556), (160, 530), (172, 586), (188, 530), (182, 490)]
        hi = [(252, 452), (200, 446), (204, 460), (250, 476)]
        seal = (208, 484)
    fill(d, wax, WAX, 0.8)
    fill(d, shade, WAX_D, 0.6)
    fill(d, hi, WAX_L, 0.4)
    ink(d, wax, 5, amp=1.0)
    circle(d, seal[0], seal[1], 26, WAX_D, INK, 3)
    ink(d, [(seal[0] - 12, seal[1]), (seal[0] + 12, seal[1])], 3, closed=False, amp=0.4)
    ink(d, [(seal[0], seal[1] - 12), (seal[0], seal[1] + 12)], 3, closed=False, amp=0.4)
    if state == "soft":           # giot sap nong roi xuong ngon lua
        for (x, y, r) in [(226, 636, 7), (172, 610, 6)]:
            circle(d, x, y, r, WAX, INK, 2)
    return out.resize((W, HH), Image.LANCZOS)


# ============================================================== nhiet ke 30-50C
T_MIN, T_MAX = 30.0, 50.0
Y_MIN, Y_MAX = 610, 70          # toa do y (1x, truoc khi pad) cua 30C va 50C tren canvas 170x780
TW, TH = 170, 780
BULB = (81, 692)


def y_of(t):
    return Y_MIN + (Y_MAX - Y_MIN) * (t - T_MIN) / (T_MAX - T_MIN)


def thermo_back():
    im = canvas(TW, TH); d = ImageDraw.Draw(im)
    plate = [(14, 14), (156, 12), (160, 766), (12, 768)]
    fill(d, plate, (206, 194, 160, 255), 0.8)
    fill(d, [(118, 14), (156, 12), (160, 766), (122, 767)], (182, 168, 134, 255), 0.6)
    ink(d, plate, 6, amp=1.0)
    for (x, y) in [(30, 30), (140, 30), (30, 750), (140, 750)]:         # dinh tan
        circle(d, x, y, 6, (110, 84, 32, 255), INK, 2)
    glass = (236, 238, 232, 255)
    fill(d, [(66, 44), (96, 44), (96, 640), (66, 640)], glass, 0.4)
    circle(d, BULB[0], BULB[1], 38, glass, INK, 5)
    fill(d, [(66, 620), (96, 620), (96, 700), (66, 700)], glass, 0.2)  # che vien phan noi bau-ong
    ink(d, [(66, 640), (66, 44), (96, 44), (96, 640)], 5, closed=False, amp=0.7)
    f = ImageFont.truetype(FONT_B, 17 * S)
    t = T_MIN
    while t <= T_MAX + 1e-6:
        y = y_of(t)
        major = abs(t - round(t)) < 1e-6
        ink(d, [(100, y), (126 if major else 114, y)], 3 if major else 2, closed=False, amp=0.3)
        if major:
            d.text((130 * S, y * S), str(int(round(t))), font=f,
                   fill=(133, 46, 37, 255) if round(t) == 41 else INK, anchor="lm")
        t += 0.5
    y41 = y_of(41.0)                                                    # vach do tu than 41C
    red = (150, 38, 32, 255)
    fill(d, [(24, y41 - 4), (100, y41 - 4), (100, y41 + 4), (24, y41 + 4)], red, 0.3)
    ink(d, [(24, y41 - 4), (100, y41 - 4), (100, y41 + 4), (24, y41 + 4)], 3, amp=0.4)
    fill(d, [(22, y41), (40, y41 - 13), (40, y41 + 13)], red, 0.3)
    ink(d, [(22, y41), (40, y41 - 13), (40, y41 + 13)], 3, amp=0.4)
    d.text((136 * S, 48 * S), "°C", font=ImageFont.truetype(FONT_B, 18 * S), fill=INK, anchor="mm")
    return finish(im, TW, TH)


def thermo_mercury():
    """Cot thuy ngan bac, cung canvas voi thermo_back (Unity cat bang RectMask2D theo hang pixel, khong dung fillAmount)."""
    im = canvas(TW, TH); d = ImageDraw.Draw(im)
    top = y_of(T_MAX)
    fill(d, [(72, top), (90, top), (90, 674), (72, 674)], (190, 196, 202, 255), 0.2)
    fill(d, [(81, top), (90, top), (90, 674), (81, 674)], (140, 146, 154, 255), 0.2)
    circle(d, BULB[0], BULB[1], 28, (190, 196, 202, 255))
    d.pieslice([(BULB[0] - 28) * S, (BULB[1] - 28) * S, (BULB[0] + 28) * S, (BULB[1] + 28) * S], -80, 100, fill=(140, 146, 154, 255))
    d.line([(76 * S, (top + 8) * S), (76 * S, 674 * S)], fill=(236, 240, 244, 255), width=3 * S)
    circle(d, BULB[0] - 7, BULB[1] - 6, 6, (240, 244, 248, 255))
    return finish(im, TW, TH)


# ============================================================== van den con
def valve():
    W = 220
    im = canvas(W, W); d = ImageDraw.Draw(im)
    cx = cy = 110
    for k in range(8):                      # 8 canh van (tay quay)
        a = k * math.pi / 4
        circle(d, cx + math.cos(a) * 84, cy + math.sin(a) * 84, 20, BRASS_D, INK, 4)
    circle(d, cx, cy, 80, BRASS, INK, 6)
    d.pieslice([(cx - 74) * S, (cy - 74) * S, (cx + 74) * S, (cy + 74) * S], -30, 130, fill=BRASS_D)
    circle(d, cx, cy, 52, BRASS_L, INK, 5)
    d.pieslice([(cx - 47) * S, (cy - 47) * S, (cx + 47) * S, (cy + 47) * S], -30, 130, fill=BRASS)
    circle(d, cx, cy, 18, BRASS_D, INK, 4)
    ink(d, [(cx, cy), (cx, cy - 74)], 8, closed=False, amp=0.4)       # vach chi vi tri van
    return finish(im, W, W)


# ============================================================== cai toc (kep tam + bong hoa)
def hairpin():
    W, H = 340, 150
    im = canvas(W, H); d = ImageDraw.Draw(im)
    METAL, METAL_D = (168, 150, 126, 255), (118, 98, 78, 255)
    # kep tam: day kim loai gap doi, dau tron o ben phai
    outer = [(86, 70), (170, 60), (262, 52), (300, 62), (304, 78)]
    inner = [(304, 78), (298, 90), (262, 90), (170, 96), (92, 98)]
    for pts in (outer + inner,):
        thick(d, pts, INK, 14, 0.5)
    thick(d, outer, METAL, 8, 0.4)
    thick(d, inner, METAL_D, 8, 0.4)
    for (x, y) in [(150, 66), (200, 60), (240, 56)]:               # dom gi set
        circle(d, x, y, 3, RUST + (255,))
    cx, cy = 70, 84                                                  # bong hoa dau kep
    for k in range(5):
        a = -math.pi / 2 + k * 2 * math.pi / 5
        circle(d, cx + math.cos(a) * 30, cy + math.sin(a) * 30, 21, (200, 150, 148, 255), INK, 4)
    circle(d, cx, cy, 15, (222, 190, 116, 255), INK, 4)
    return finish(im, W, H)


# ============================================================== don thuoc trong
def prescription(body=None):
    """body: dong chu viet tay tren cac dong ke (noi dung to giay trong lo niem phong)"""
    W, H = 560, 760
    im = canvas(W, H); d = ImageDraw.Draw(im)
    sheet = [(22, 22), (538, 30), (534, 736), (26, 730)]
    fill(d, sheet, PAPER, 1.0)
    fill(d, [(470, 28), (538, 30), (534, 736), (474, 733)], PAPER_D, 0.8)
    for _ in range(26):                                                  # vet am
        x, y, r = random.randint(60, 480), random.randint(60, 700), random.randint(8, 26)
        d.ellipse([x * S, y * S, (x + r) * S, (y + r * 0.7) * S], fill=(188, 164, 118, 70))
    ink(d, sheet, 6, amp=1.2)
    fb, fi = ImageFont.truetype(FONT_B, 44 * S), ImageFont.truetype(FONT_I, 28 * S)
    d.text((280 * S, 84 * S), "PHIẾU THUỐC", font=fb, fill=(50, 38, 40, 255), anchor="mm")
    ink(d, [(80, 120), (480, 122)], 4, closed=False, amp=1.0)
    ink(d, [(80, 130), (480, 131)], 2, closed=False, amp=1.0)
    for i, label in enumerate(["Họ tên:", "Tuổi:", "Chẩn đoán:"]):       # truong de trong
        y = 180 + i * 62
        d.text((70 * S, y * S), label, font=fi, fill=(60, 48, 48, 255), anchor="lm")
        ink(d, [(70 + 24 * len(label) * 0.62 + 20, y + 12), (488, y + 12)], 2, closed=False, amp=0.9)
    ys = list(range(392, 560, 44))
    for y in ys:                                                         # o ke
        ink(d, [(70, y), (490, y + random.uniform(-2, 2))], 2, closed=False, amp=0.8)
    if body:                                                             # chu viet tay tren cac dong ke
        fh = ImageFont.truetype(FONT_I, 31 * S)
        words, lines, cur = body.split(" "), [], ""
        for w_ in words:
            t = (cur + " " + w_).strip()
            if d.textlength(t, font=fh) <= 410 * S: cur = t
            else: lines.append(cur); cur = w_
        lines.append(cur)
        for i, ln in enumerate(lines[:len(ys)]):
            d.text((78 * S, (ys[i] - 6) * S), ln, font=fh, fill=(30, 28, 52, 255), anchor="ls")
    st = canvas(W, H); sd = ImageDraw.Draw(st)                           # con dau do nghieng
    f1 = ImageFont.truetype(FONT_B, 25 * S)
    box = [60 * S, 600 * S, 500 * S, 700 * S]
    RED = (150, 38, 32, 215)
    sd.rounded_rectangle(box, radius=10 * S, outline=RED, width=7 * S)
    sd.rounded_rectangle([box[0] + 12 * S, box[1] + 12 * S, box[2] - 12 * S, box[3] - 12 * S], radius=6 * S, outline=RED, width=3 * S)
    sd.text((280 * S, 650 * S), "CHỈ ƯU TIÊN CHO QUÂN ĐỘI", font=f1, fill=RED, anchor="mm")
    for _ in range(160):                                                 # mon muc dau
        x, y = random.randint(60, 500) * S, random.randint(600, 700) * S
        sd.ellipse([x, y, x + random.randint(2, 6) * S, y + random.randint(2, 5) * S], fill=(0, 0, 0, 0))
    st = st.rotate(-5, center=(280 * S, 650 * S), resample=Image.BICUBIC)
    im.alpha_composite(st)
    return finish(im, W, H)


# ============================================================== nut bam tang/giam lua + den bao tien do
def push_button(up):
    """Nut bam chi co mui ten tang/giam, KHONG ghi so (nguoi choi tu tim quy luat +3 / -2)."""
    W = 120
    im = canvas(W, W); d = ImageDraw.Draw(im)
    plate = [(12, 14), (108, 12), (110, 108), (10, 110)]
    fill(d, plate, BRASS, 0.8)
    fill(d, [(60, 14), (108, 12), (110, 108), (62, 110)], BRASS_D, 0.6)
    ink(d, plate, 6, amp=1.0)
    tri = [(60, 28), (92, 84), (28, 84)] if up else [(28, 36), (92, 36), (60, 92)]
    fill(d, tri, (46, 36, 32, 255), 0.3)
    ink(d, tri, 4, amp=0.4)
    return finish(im, W, W)


def lamp(on):
    W = 72
    im = canvas(W, W); d = ImageDraw.Draw(im)
    if on:
        circle(d, 36, 36, 32, (240, 150, 60, 110))                   # quang
        circle(d, 36, 36, 22, (232, 168, 70, 255), INK, 4)
        circle(d, 30, 29, 6, (252, 232, 170, 255))
    else:
        circle(d, 36, 36, 22, (70, 62, 58, 255), INK, 4)
        circle(d, 30, 29, 5, (110, 100, 94, 255))
    return finish(im, W, W)


def main():
    put("fever_btn_up", pad(grunge(weather(push_button(True), 6, 6, seed=8), seed=8)))
    put("fever_btn_down", pad(grunge(weather(push_button(False), 6, 6, seed=9), seed=9)))
    put("fever_lamp_off", pad(grunge(lamp(False), ao=0.1, seed=10), 8))
    put("fever_lamp_on", pad(grunge(lamp(True), ao=0.0, mottle=0.03, grain=0.04, seed=11), 8))
    put("item_lo_sap",pad(grunge(weather(jar("solid"), 8, 14, seed=1), seed=1)))
    put("item_lo_sap_mo", pad(grunge(weather(jar("open"), 8, 14, seed=12), seed=12)))
    put("item_lo_rong", pad(grunge(weather(jar("empty"), 8, 14, seed=13), seed=13)))
    put("item_lo_sap_nguoc", pad(grunge(weather(jar("solid", True), 8, 14, seed=21), seed=21)))
    put("item_lo_sap_mem_nguoc", pad(grunge(weather(jar("soft", True), 8, 14, seed=22), seed=22)))
    put("item_lo_sap_mo_nguoc", pad(grunge(weather(jar("open", True), 8, 14, seed=23), seed=23)))
    put("item_lo_rong_nguoc", pad(grunge(weather(jar("empty", True), 8, 14, seed=24), seed=24)))
    put("item_lo_sap_mem", pad(grunge(weather(jar("soft"), 8, 14, seed=2), seed=2)))
    put("fever_thermo_back", pad(grunge(weather(thermo_back(), 14, 20, seed=3), ao=0.22, seed=3)))
    put("fever_thermo_mercury", pad(grunge(thermo_mercury(), ao=0, mottle=0.03, grain=0.06, seed=4)))
    put("fever_valve", pad(grunge(weather(valve(), 24, 24, seed=5), seed=5)))
    put("item_cai_toc", pad(grunge(weather(hairpin(), 10, 6, seed=6), seed=6)))
    put("item_don_thuoc", pad(grunge(weather(prescription(PRESCRIPTION_TEXT), 0, 0, color=(150, 120, 80), seed=7), ao=0.20, seed=7)))
    TP = TH + 2 * PAD
    print("Mapping cot thuy ngan (cao do mat na / chieu cao nhiet ke, da tinh voi pad %d):" % PAD)
    print("  fillAtMin(%dC) = %.5f   fillPerDegree = %.5f" % (T_MIN, (TP - (Y_MIN + PAD)) / TP, (Y_MIN - Y_MAX) / (T_MAX - T_MIN) / TP))


if __name__ == "__main__":
    main()
