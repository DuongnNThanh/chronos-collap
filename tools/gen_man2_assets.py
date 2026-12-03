"""Hinh cho MAN 2 (boong-ke chien tranh hoa hoc). Xem docs/Man2_ThietKe.md.
Chay:  python tools/gen_man2_assets.py            (tat ca cac phan)
       python tools/gen_man2_assets.py p1 p2 p3   (chi mot so phan)
Ket qua vao Assets/Sprites/man_2/<phong_a|phong_b|phong_c|vat_pham|panel>/ va ghi hang so vi tri vao
Assets/Scripts/man_2/Editor/Man2Layout.cs (SINH TU DONG - dung sua tay).
Cac anh Gemini goc (nen phong, gau bong nen xanh, canh tay, ban do) da copy san vao dung thu muc, KHONG bi ghi de.
"""
import os, sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance, ImageFont
sys.path.insert(0, os.path.dirname(__file__))
import gen_2d_fever_props as F
from gen_2d_fever_props import S, INK, canvas, finish, circle, ink, fill, grunge, weather, pad

ROOT = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap"
SP = os.path.join(ROOT, "Assets", "Sprites", "man_2")
LAYOUT_CS = os.path.join(ROOT, "Assets", "Scripts", "man_2", "Editor", "Man2Layout.cs")
LAYOUT = {}          # ten -> so (float); ghi ra Man2Layout.cs

STEEL, STEEL_D = (206, 210, 214, 255), (150, 154, 160, 255)
WOOD, WOOD_D = (112, 80, 54, 255), (78, 54, 38, 255)
BRASS, BRASS_D = (166, 130, 56, 255), (110, 84, 32, 255)
BLOOD, BLOOD_D = (150, 18, 26, 255), (102, 10, 18, 255)
COTTON, COTTON_D = (246, 242, 232, 255), (214, 206, 190, 255)


def path(sub, name):
    d = os.path.join(SP, sub)
    os.makedirs(d, exist_ok=True)
    return os.path.join(d, name + ".png")


def save(sub, name, im):
    im.save(path(sub, name))
    print("  ", sub + "/" + name, im.size)


def load(sub, name, mode="RGBA"):
    return Image.open(path(sub, name)).convert(mode)


def finish_item(im, seed, specks=2, scratches=2, ao=0.14, grain=0.05, p=10):
    return pad(grunge(weather(im, specks, scratches, seed=seed), ao=ao, grain=grain, seed=seed), p)


# ====================================================================== PHAN 1: gau bong, bong, dao, kim, lo tro
def key_green(img):
    """Tach nen xanh la phang (#00FF00) -> alpha; khu vien xanh bam o mep."""
    a = np.asarray(img.convert("RGB"), dtype=np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    gd = g - np.maximum(r, b)
    alpha = np.clip(1.0 - (gd - 25.0) / 70.0, 0.0, 1.0)
    a[..., 1] = np.minimum(g, np.maximum(r, b) + 6)           # despill
    out = np.dstack([a, alpha * 255.0]).clip(0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def crop_alpha(im, pad_px=10, thr=40):
    bb = im.getchannel("A").point(lambda v: 255 if v > thr else 0).getbbox()
    x0, y0, x1, y1 = bb
    x0, y0 = max(0, x0 - pad_px), max(0, y0 - pad_px)
    x1, y1 = min(im.width, x1 + pad_px), min(im.height, y1 + pad_px)
    return im.crop((x0, y0, x1, y1)), (x0, y0)


def draw_tear(im):
    """Ve vet rach doc bung gau (toa do tren anh goc 2400x1792) + bong thoi ra. Tra ve (anh, tam vet rach)."""
    W, H = im.size
    sc = 2
    layer = Image.new("RGBA", (W * sc, H * sc), (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    rng = random.Random(5)
    pts = [(1128, 1040), (1166, 1100), (1150, 1160), (1210, 1222), (1190, 1262), (1252, 1322)]
    # khe toi (long gau)
    gap = []
    for (x, y) in pts: gap.append((x - 20 + rng.uniform(-4, 4), y))
    for (x, y) in reversed(pts): gap.append((x + 20 + rng.uniform(-4, 4), y))
    d.polygon([(x * sc, y * sc) for x, y in gap], fill=(58, 38, 28, 255))
    d.line([(x * sc, y * sc) for x, y in gap] + [(gap[0][0] * sc, gap[0][1] * sc)], fill=INK, width=7 * sc, joint="curve")
    # long bong trang bung ra ngoai
    for (cx, cy, r) in [(1180, 1128, 46), (1172, 1190, 52), (1232, 1262, 42), (1206, 1230, 34)]:
        d.ellipse([(cx - r) * sc, (cy - r) * sc, (cx + r) * sc, (cy + r) * sc], fill=COTTON, outline=INK, width=6 * sc)
        d.ellipse([(cx - r * 0.5) * sc, (cy - r * 0.55) * sc, (cx + r * 0.1) * sc, (cy - r * 0.05) * sc], fill=(255, 255, 250, 255))
        for k in range(7):                                   # soi bong xu xu
            a = rng.uniform(0, math.tau)
            x0, y0 = cx + math.cos(a) * r, cy + math.sin(a) * r
            d.line([x0 * sc, y0 * sc, (x0 + math.cos(a) * 18) * sc, (y0 + math.sin(a) * 18) * sc], fill=INK, width=3 * sc)
    layer = layer.resize((W, H), Image.LANCZOS)
    out = im.copy(); out.alpha_composite(layer)
    return out, (1190, 1180)


def teddy():
    src = Image.open(os.path.join(SP, "vat_pham", "gau_bong_goc.png")).convert("RGBA")
    # anh nguyen: cat ra khoi nen
    plain, org = crop_alpha(key_green(src), 12)
    sc = 0.6
    save("vat_pham", "gau_bong", plain.resize((int(plain.width * sc), int(plain.height * sc)), Image.LANCZOS))
    # anh rach
    torn_full, slit = draw_tear(src)
    torn, org2 = crop_alpha(key_green(torn_full), 12)
    # tam khung bao co the khac nhau do bong thoi ra -> luon cat bang cung khung voi anh nguyen cho khop vi tri
    x0, y0 = org
    cropped = key_green(torn_full).crop((x0, y0, x0 + plain.width, y0 + plain.height))
    save("vat_pham", "gau_bong_rach", cropped.resize((int(plain.width * sc), int(plain.height * sc)), Image.LANCZOS))
    LAYOUT["BearW"] = int(plain.width * sc); LAYOUT["BearH"] = int(plain.height * sc)
    LAYOUT["BearSlitX"] = (slit[0] - x0) * sc; LAYOUT["BearSlitY"] = (slit[1] - y0) * sc     # tam vet rach (px, goc tren-trai)
    LAYOUT["BearTagX"] = (1640 - x0) * sc; LAYOUT["BearTagY"] = (1470 - y0) * sc            # mieng nhan o chan gau


def cotton():
    W, H = 240, 190
    im = canvas(W, H); d = ImageDraw.Draw(im)
    for (cx, cy, r) in [(70, 110, 52), (130, 80, 58), (178, 118, 48), (110, 124, 54), (150, 138, 40)]:
        circle(d, cx, cy, r, COTTON, outline=INK, w=5)
    for (cx, cy, r) in [(56, 94, 18), (116, 62, 20), (164, 102, 16)]:
        circle(d, cx, cy, r, (255, 255, 252, 255))
    save("vat_pham", "bong", finish_item(finish(im, W, H), 61, 0, 0, ao=0.08, grain=0.03))


def knife():
    W, H = 360, 100
    im = canvas(W, H); d = ImageDraw.Draw(im)
    handle = [(14, 34), (152, 28), (156, 72), (14, 68)]
    fill(d, handle, WOOD, 0.7); ink(d, handle, 4, amp=0.7)
    fill(d, [(14, 54), (154, 52), (156, 72), (14, 68)], WOOD_D, 0.5)
    for x in (44, 84, 124): circle(d, x, 50, 5, BRASS, outline=INK, w=2)       # dinh tan
    guard = [(152, 22), (172, 20), (172, 80), (152, 80)]
    fill(d, guard, BRASS, 0.4); ink(d, guard, 4, amp=0.4)
    blade = [(172, 30), (296, 30), (350, 58), (298, 76), (172, 72)]
    fill(d, blade, STEEL, 0.5); ink(d, blade, 4, amp=0.5)
    fill(d, [(172, 56), (298, 60), (350, 58), (298, 76), (172, 72)], STEEL_D, 0.4)
    ink(d, [(186, 42), (292, 42)], 2, closed=False, amp=0.3)
    save("vat_pham", "dao", finish_item(finish(im, W, H), 62, 2, 3, ao=0.15, grain=0.06))


def needle():
    W, H = 340, 84
    im = canvas(W, H); d = ImageDraw.Draw(im)
    hub = [(70, 24), (130, 22), (136, 60), (70, 62)]
    fill(d, hub, (150, 192, 218, 255), 0.5); ink(d, hub, 4, amp=0.5)
    fill(d, [(110, 24), (130, 22), (136, 60), (110, 61)], (116, 156, 186, 255), 0.4)
    wing = [(84, 62), (100, 80), (118, 62)]
    fill(d, wing, (150, 192, 218, 255), 0.4); ink(d, wing, 3, amp=0.3)
    ink(d, [(136, 40), (322, 42)], 3, closed=False, amp=0.2)                   # than kim
    d.line([(136 * S, 40 * S), (322 * S, 42 * S)], fill=STEEL, width=3 * S)
    ink(d, [(70, 40), (40, 30), (22, 44), (8, 56)], 4, closed=False, amp=0.5)  # day truyen
    save("vat_pham", "kim_truyen", finish_item(finish(im, W, H), 63, 1, 1, ao=0.1, grain=0.04))


def urn():
    W, H = 260, 340
    im = canvas(W, H); d = ImageDraw.Draw(im)
    CER, CER_D = (66, 58, 72, 255), (44, 38, 50, 255)
    body = [(74, 112), (186, 112), (226, 172), (236, 262), (210, 322), (50, 322), (24, 262), (34, 172)]
    fill(d, body, CER, 0.6); ink(d, body, 5, amp=0.6)
    fill(d, [(200, 150), (226, 172), (236, 262), (210, 322), (170, 322), (190, 250)], CER_D, 0.4)
    neck = [(94, 74), (166, 74), (186, 112), (74, 112)]
    fill(d, neck, CER, 0.5); ink(d, neck, 4, amp=0.4)
    lid = [(104, 46), (156, 46), (174, 74), (86, 74)]
    fill(d, lid, CER_D, 0.4); ink(d, lid, 4, amp=0.4)
    circle(d, 130, 36, 12, BRASS, outline=INK, w=3)                               # nu dong
    ribbon = [(74, 100), (186, 100), (188, 116), (72, 116)]
    fill(d, ribbon, (120, 36, 40, 255), 0.3); ink(d, ribbon, 3, amp=0.3)
    fill(d, [(130, 116), (150, 116), (158, 150), (140, 144)], (120, 36, 40, 255), 0.3)
    plate = [(88, 186), (172, 186), (172, 250), (88, 250)]
    fill(d, plate, (212, 198, 168, 255), 0.4); ink(d, plate, 4, amp=0.4)
    d.line([(58 * S, 150 * S), (48 * S, 250 * S)], fill=(210, 206, 214, 150), width=6 * S)
    save("vat_pham", "lo_tro_cot", finish_item(finish(im, W, H), 64, 3, 2, ao=0.14, grain=0.05))
    LAYOUT["UrnPlateX"] = 130 + 10; LAYOUT["UrnPlateY"] = 218 + 10         # tam nhan (da cong vien pad 10)


def wife_overlays():
    """Anh phu len nen phong A de doi trang thai vo: khoe lai / da chet (cat tu nen roi chinh mau), cung mau co tay va vung mau."""
    # Sau khi cam kim xong, kim truyen nuoc GAN LAI vao tay vo (nhu luc dau): anh phu khoe/chet/mau lay tu NEN GOC (tay con ong truyen).
    # Rieng vo_quan (vo quan quai luc kim da roi) cat tu nen kim_roi neu co.
    bg = load("phong_a", "nen_phong_a")
    bg_roi = load("phong_a", "nen_phong_a_kim_roi") if os.path.exists(path("phong_a", "nen_phong_a_kim_roi")) else bg
    for im_ in (bg, bg_roi):
        if im_.size != (2752, 1536): print("   canh bao: kich thuoc nen khac 2752x1536")
    x0, y0, x1, y1 = 1500, 640, 2110, 1070
    crop = bg.crop((x0, y0, x1, y1)).convert("RGB")
    crop_roi = bg_roi.crop((x0, y0, x1, y1)).convert("RGB")
    w, h = crop.size
    mask = Image.new("L", (w, h), 0)                                  # elip mem quanh vo + giuong (khong de lo vien chu nhat tren tuong)
    ImageDraw.Draw(mask).ellipse([w * 0.5 - 255, h * 0.5 - 175, w * 0.5 + 255, h * 0.5 + 175], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(34))
    def tinted(sat, bright, mul):
        im = ImageEnhance.Color(crop).enhance(sat)
        im = ImageEnhance.Brightness(im).enhance(bright)
        a = np.asarray(im, dtype=np.float32) * np.array(mul, dtype=np.float32)
        return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGB")
    out = tinted(1.35, 1.10, (1.07, 1.0, 0.95)).convert("RGBA"); out.putalpha(mask)
    save("phong_a", "vo_khoe", out)
    def dead_tint(im):
        im = ImageEnhance.Brightness(ImageEnhance.Color(im).enhance(0.30)).enhance(0.70)
        a = np.asarray(im, dtype=np.float32) * np.array((0.93, 0.98, 1.10), dtype=np.float32)
        return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGB")
    LAYOUT["WifeOvX"], LAYOUT["WifeOvY"], LAYOUT["WifeOvW"], LAYOUT["WifeOvH"] = x0, y0, w, h
    # vo_quan: CHI vung vo thay doi (so voi nen kim_roi) lay tu anh quan quai -> phu len nen voi mep mem; ca phong dung yen, khong nhap nhay
    quan_p = path("phong_a", "nen_phong_a_quan")
    if os.path.exists(quan_p):
        quan = load("phong_a", "nen_phong_a_quan")
        if quan.size != (2752, 1536): quan = quan.resize((2752, 1536), Image.LANCZOS)
        qx0, qy0, qx1, qy1 = 1470, 610, 2150, 1160
        import cv2
        # 1) CAN CHINH anh quan quai theo anh nghi (Gemini ve giuong/goi lech vai diem anh so voi anh nghi) bang ECC, chi dua tren vung TINH (ngoai than vo)
        rest_np = np.asarray(bg_roi.convert("RGB")); quan_np = np.asarray(quan.convert("RGB"))
        H_, W_ = rest_np.shape[:2]
        gr = cv2.cvtColor(rest_np, cv2.COLOR_RGB2GRAY).astype(np.float32) / 255; gq = cv2.cvtColor(quan_np, cv2.COLOR_RGB2GRAY).astype(np.float32) / 255
        stat = np.zeros((H_, W_), np.uint8); stat[520:1300, 1400:2600] = 255
        wifem = np.zeros((H_, W_), np.uint8)
        cv2.ellipse(wifem, (qx0 + 340, qy0 + 175), (250, 200), 0, 0, 360, 255, -1)
        cv2.line(wifem, (qx0 + 250, qy0 + 255), (qx0 + 105, qy0 + 440), 255, 150); cv2.circle(wifem, (qx0 + 120, qy0 + 440), 90, 255, -1)
        cv2.line(wifem, (qx0 + 335, qy0 + 305), (qx0 + 500, qy0 + 395), 255, 130); cv2.circle(wifem, (qx0 + 505, qy0 + 390), 80, 255, -1)
        stat[wifem > 0] = 0
        sc = 0.5
        warp = np.eye(2, 3, dtype=np.float32)
        try:
            _, warp = cv2.findTransformECC(cv2.resize(gr, None, fx=sc, fy=sc), cv2.resize(gq, None, fx=sc, fy=sc), warp, cv2.MOTION_AFFINE,
                                           (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-6), cv2.resize(stat, None, fx=sc, fy=sc, interpolation=cv2.INTER_NEAREST), 5)
            warp[:, 2] /= sc
            print("   can chinh anh quan quai: dich (%.1f, %.1f) px" % (warp[0, 2], warp[1, 2]))
        except cv2.error as e:
            warp = np.eye(2, 3, dtype=np.float32); print("   canh bao: khong can chinh duoc anh quan quai:", e)
        aligned = cv2.warpAffine(quan_np, warp, (W_, H_), flags=cv2.INTER_LANCZOS4 + cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REPLICATE)
        # 2) mat na = CHI cac diem thuc su doi (than vo, chan, tay) trong khung quanh vo; giuong/goi/tuong da khop nen khong dich
        cq = Image.fromarray(aligned[qy0:qy1, qx0:qx1]); cr = Image.fromarray(rest_np[qy0:qy1, qx0:qx1])
        diff = np.abs(np.asarray(cq).astype(int) - np.asarray(cr).astype(int)).sum(axis=2)
        shape = wifem[qy0:qy1, qx0:qx1]
        raw = ((diff > 110) & (shape > 0)).astype(np.uint8) * 255
        mk = cv2.morphologyEx(raw, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (25, 25)))
        mk = cv2.dilate(mk, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (35, 35)))
        m = Image.fromarray(cv2.GaussianBlur(mk, (0, 0), 14))
        outq = cq.convert("RGBA"); outq.putalpha(m)
        save("phong_a", "vo_quan", outq)
        # vo CHET: tu the TAY THONG khoi giuong (cat tu anh quan quai, da can chinh), mau xam xanh - ban tay cham san de viet mat khau bang mau
        outd = dead_tint(cq).convert("RGBA"); outd.putalpha(m)
        save("phong_a", "vo_chet", outd)
        LAYOUT["WritheOvX"], LAYOUT["WritheOvY"], LAYOUT["WritheOvW"], LAYOUT["WritheOvH"] = qx0, qy0, qx1 - qx0, qy1 - qy0
    else:
        out = crop_roi.convert("RGBA"); out.putalpha(mask); save("phong_a", "vo_quan", out)
        outd = dead_tint(crop).convert("RGBA"); outd.putalpha(mask); save("phong_a", "vo_chet", outd)
        LAYOUT["WritheOvX"], LAYOUT["WritheOvY"], LAYOUT["WritheOvW"], LAYOUT["WritheOvH"] = x0, y0, w, h
    # mau chay tu co tay (vet rach) xuong chan: ve tren khung 240x200, goc tren-trai tai (1830, 950) cua nen
    bx0, by0, bw, bh = 1830, 950, 260, 200
    S2 = 3
    im = Image.new("RGBA", (bw * S2, bh * S2), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    rng = random.Random(9)
    for (sx, sy, ln) in [(104, 40, 120), (122, 46, 96), (88, 48, 70)]:
        pts = []
        for k in range(8):
            pts.append(((sx + rng.uniform(-3, 3) + k * 1.5) * S2, (sy + ln * k / 7) * S2))
        d.line(pts, fill=BLOOD, width=9 * S2, joint="curve")
        d.line(pts, fill=(196, 34, 40, 255), width=3 * S2, joint="curve")
    d.ellipse([60 * S2, 40 * S2, 150 * S2, 74 * S2], fill=BLOOD)                      # vet mau o co tay
    d.ellipse([78 * S2, 46 * S2, 120 * S2, 58 * S2], fill=(190, 30, 38, 255))
    for (cx, cy, r) in [(96, 168, 7), (128, 150, 5)]:
        d.ellipse([(cx - r) * S2, (cy - r) * S2, (cx + r) * S2, (cy + r) * S2], fill=BLOOD)
    save("phong_a", "mau_co_tay", im.resize((bw, bh), Image.LANCZOS))
    LAYOUT["BloodWristX"], LAYOUT["BloodWristY"], LAYOUT["BloodWristW"], LAYOUT["BloodWristH"] = bx0, by0, bw, bh
    # vet mau chay tu dau ngon tay thong xuong san (vo chet)
    dw, dh = 90, 190
    dr = Image.new("RGBA", (dw * S2, dh * S2), (0, 0, 0, 0)); dd = ImageDraw.Draw(dr)
    for (x, ln) in [(30, 150), (46, 110), (60, 170)]:
        pts_ = [((x + math.sin(k * 0.7) * 2) * S2, (6 + ln * k / 7) * S2) for k in range(8)]
        dd.line(pts_, fill=BLOOD, width=7 * S2, joint="curve")
        dd.line(pts_, fill=(196, 34, 40, 255), width=2 * S2, joint="curve")
        e = pts_[-1]; dd.ellipse([e[0] - 6 * S2, e[1] - 4 * S2, e[0] + 6 * S2, e[1] + 9 * S2], fill=BLOOD)
    save("phong_a", "mau_tay_tho", dr.resize((dw, dh), Image.LANCZOS))
    # vung mau duoi san canh giuong
    W, H = 460, 150
    im = Image.new("RGBA", (W * S2, H * S2), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    pts = []
    for k in range(40):
        a = k / 40 * math.tau
        rr = 1 + 0.12 * math.sin(a * 3 + 1) + rng.uniform(-0.04, 0.04)
        pts.append(((W / 2 + math.cos(a) * 205 * rr) * S2, (H / 2 + math.sin(a) * 58 * rr) * S2))
    d.polygon(pts, fill=BLOOD_D)
    inner = [((W / 2 + (x / S2 - W / 2) * 0.8) * S2, (H / 2 + (y / S2 - H / 2) * 0.7) * S2) for x, y in pts]
    d.polygon(inner, fill=BLOOD)
    d.ellipse([(W / 2 - 150) * S2, (H / 2 - 30) * S2, (W / 2 - 70) * S2, (H / 2 - 12) * S2], fill=(198, 40, 46, 255))
    save("phong_a", "vung_mau", im.resize((W, H), Image.LANCZOS))


def window_panel():
    """Cua so nut phong to (panel 2752x1536): khung go, kinh ngả vang, ve vet nut. Khi vang phu len: khi_vang.png."""
    W, H = 2752, 1536
    rng = np.random.default_rng(11)
    wall = np.zeros((H, W, 3), np.float32)
    wall[:] = (88, 78, 94)
    n = rng.normal(0, 1, (H // 8, W // 8)).astype(np.float32)
    n = np.asarray(Image.fromarray(((n - n.min()) / (n.max() - n.min()) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    wall *= (0.85 + 0.3 * n)[..., None]
    im = Image.fromarray(wall.clip(0, 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(im)
    for _ in range(26):                                                            # ri set tren tuong
        x = rng.integers(0, W); y = rng.integers(0, 500); ln = rng.integers(120, 460)
        d.line([(x, y), (x + rng.integers(-10, 10), y + ln)], fill=(120, 66, 44, 130), width=int(rng.integers(6, 16)))
    FO = (700, 200, 2052, 1340)                                                    # khung ngoai
    FI = (800, 300, 1952, 1240)                                                    # long kinh
    d.rectangle(FO, fill=(98, 72, 52, 255), outline=INK, width=10)
    d.rectangle(FI, fill=(172, 150, 84, 255), outline=INK, width=10)
    # troi/khi mu tat ngoai kinh: gradient vang -> xanh nhat
    glass = np.zeros((FI[3] - FI[1], FI[2] - FI[0], 3), np.float32)
    gy = np.linspace(0, 1, glass.shape[0])[:, None]
    glass[...] = np.array([188, 164, 88]) * (1 - gy[..., None] * 0.35) + np.array([150, 150, 90]) * gy[..., None] * 0.35
    gl = Image.fromarray(glass.clip(0, 255).astype(np.uint8), "RGB")
    im.paste(gl, (FI[0], FI[1]))
    d = ImageDraw.Draw(im)
    # thanh chia 4 o
    cx, cy = (FI[0] + FI[2]) // 2, (FI[1] + FI[3]) // 2
    for box in [(cx - 26, FI[1], cx + 26, FI[3]), (FI[0], cy - 26, FI[2], cy + 26)]:
        d.rectangle(box, fill=(104, 76, 54, 255), outline=INK, width=8)
    # van go
    for k in range(9):
        y = FO[1] + 30 + k * 120
        d.line([(FO[0] + 10, y), (FO[0] + 90, y + 8)], fill=(70, 50, 36, 160), width=4)
    # vet nut (o tren-trai) - polyline chinh + nhanh
    main = [(1010, 330), (1080, 480), (1040, 610), (1150, 760), (1110, 900), (1190, 1060), (1160, 1200)]
    branch = [[(1040, 610), (980, 700), (960, 780)], [(1150, 760), (1260, 820), (1290, 920)], [(1080, 480), (1180, 520), (1240, 600)]]
    for pts, w in [(main, 9)] + [(b, 5) for b in branch]:
        d.line(pts, fill=INK, width=w + 4, joint="curve")
        d.line(pts, fill=(228, 224, 200, 255), width=max(2, w - 5), joint="curve")
    LAYOUT["CrackX"] = 1110.0; LAYOUT["CrackY"] = 760.0             # diem bit bong (cho rong nhat)
    LAYOUT["CrackBoxW"] = 360.0; LAYOUT["CrackBoxH"] = 920.0
    im = im.filter(ImageFilter.GaussianBlur(0.8))
    save("panel", "cua_so_nut", grunge(im, ao=0.0, grain=0.06, mottle=0.05, seed=12))
    # khi vang lot qua vet nut (lop phu trong suot)
    gas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    g = np.zeros((H, W), np.float32)
    yy, xx = np.mgrid[0:H, 0:W]
    for (px, py, s) in [(1110, 760, 150), (1180, 900, 220), (1300, 980, 280), (1500, 1060, 340), (1700, 1100, 380), (1000, 500, 160)]:
        g += np.exp(-(((xx - px) / s) ** 2 + ((yy - py) / (s * 0.8)) ** 2))
    g = np.clip(g, 0, 1)
    arr = np.zeros((H, W, 4), np.uint8)
    arr[..., 0], arr[..., 1], arr[..., 2] = 196, 188, 70
    arr[..., 3] = (g * 150).astype(np.uint8)
    save("panel", "khi_vang", Image.fromarray(arr, "RGBA"))
    # lop khi vang toan phong (phu cho phong A khi khi doc tran vao)
    small = np.zeros((384, 688, 4), np.uint8)
    yy2, xx2 = np.mgrid[0:384, 0:688]
    gg = np.clip(0.55 + 0.25 * np.sin(xx2 / 40.0) * np.cos(yy2 / 30.0), 0, 1)
    small[..., 0], small[..., 1], small[..., 2] = 190, 180, 70
    small[..., 3] = (gg * 255).astype(np.uint8)
    save("phong_a", "khi_vang_phong", Image.fromarray(small, "RGBA").resize((2752, 1536), Image.BICUBIC))



# ====================================================================== MACH MAU (anh) cho cau do Mikado cua Phase 1
LENS_X = [1000, 1100, 1200, 1300, 1400, 1500, 1600, 1700, 1800, 1900, 2000, 2100, 2200, 2300]
LENS_H = [37, 82, 127, 156, 184, 197, 190, 192, 194, 180, 168, 143, 87, 30]     # nua cao vung THIT DO DAM cua canh_tay_rach, quanh y=662
LENS_CY, VEIN_X0, VEIN_X1, LENS_INNER = 662.0, 1040.0, 2270.0, 0.84


def lens_h(x):
    if x <= LENS_X[0]: return LENS_H[0]
    for i in range(1, len(LENS_X)):
        if x <= LENS_X[i]:
            return LENS_H[i - 1] + (LENS_H[i] - LENS_H[i - 1]) * (x - LENS_X[i - 1]) / (LENS_X[i] - LENS_X[i - 1])
    return LENS_H[-1]


def lens_pt(u, v):
    x = VEIN_X0 + u * (VEIN_X1 - VEIN_X0)
    return (x, LENS_CY + v * lens_h(x) * LENS_INNER)


def catmull(ctrl, n=24):
    out = []
    for i in range(len(ctrl) - 1):
        p0, p1, p2, p3 = ctrl[max(0, i - 1)], ctrl[i], ctrl[i + 1], ctrl[min(len(ctrl) - 1, i + 2)]
        for k in range(n):
            t = k / n; t2 = t * t; t3 = t2 * t
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in range(2)))
    out.append(ctrl[-1])
    return out


def resample(pts, step):
    """Lay diem deu nhau theo do dai cung. Tra ve (diem, do dai cung tich luy)."""
    res = [pts[0]]; acc = [0.0]; carry = 0.0; total = 0.0
    for a, b in zip(pts, pts[1:]):
        seg = math.hypot(b[0] - a[0], b[1] - a[1])
        if seg < 1e-6: continue
        d = step - carry
        while d <= seg:
            t = d / seg
            res.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)); total += step; acc.append(total)
            d += step
        carry = (carry + seg) % step if seg < step else (seg - (d - step))
    return res, acc


# (u, v) cua cac diem dieu khien; z tang dan (cuoi = nam tren cung)
DEAD_CTRL = [
    [(0, -.2), (.18, .35), (.40, .55), (.62, -.25), (.82, .40), (1, .10)],
    [(0, .30), (.20, -.45), (.45, .60), (.68, .10), (.85, -.50), (1, -.15)],
    [(0, -.50), (.20, .50), (.42, -.50), (.60, .70), (.80, -.35), (1, .30)],
    [(0, .55), (.22, .05), (.45, .70), (.65, -.55), (.84, .20), (1, -.40)],
    [(0, -.10), (.25, -.70), (.50, .30), (.70, -.60), (.88, .55), (1, .05)],
    [(0, .10), (.15, .65), (.40, -.20), (.60, .45), (.80, -.70), (1, .35)],
]
LIVE_CTRL = [(0, 0.0), (.25, .30), (.50, -.15), (.75, .25), (1, 0.0)]
DEAD_COL = [(36, 38, 33), (27, 31, 29), (44, 40, 34), (31, 35, 38), (40, 33, 31), (25, 28, 24)]      # mach chet: DEN, nga mau thoi ruu (hoi xanh reu / nau), khac nhau chut de phan biet khi chong
LIVE_COL = (236, 30, 44)                                                         # mach song: DO tuoi
CUT_T = [(0.22, 0.78), (0.30, 0.70), (0.18, 0.82), (0.26, 0.74), (0.34, 0.66), (0.14, 0.86)]       # vi tri hai cham cat (theo do dai mach)
OUT_DEAD, OUT_LIVE = (206, 198, 176), (255, 228, 228)                 # vien: mach chet = trang xuong (de noi tren thit do toi), mach song = hong trang


def _stroke(draw, pts, widths, fill, S2, ox, oy, extra=0.0, dx=0.0, dy=0.0):
    for (x, y), w in zip(pts, widths):
        r = (w + extra) * 0.5 * S2
        cx, cy = (x - ox + dx) * S2, (y - oy + dy) * S2
        draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill)


def render_vein(path, widths, col, outline, live, seed):
    """Ve 1 mach mau: bong, vien muc, than (toi o duoi - sang o giua), vet sang, nhanh nho, hat; mach song them quang sang. Tra ve (anh, (x0,y0), anh_quang|None)."""
    rng = random.Random(seed)
    S2 = 2
    M = 90
    xs = [p[0] for p in path]; ys = [p[1] for p in path]
    ox, oy = int(min(xs)) - M, int(min(ys)) - M
    w, h = int(max(xs)) + M - ox, int(max(ys)) + M - oy
    # nhanh nho: bat dau tu cac diem tren mach
    branches = []
    for k in range(4 if live else 3):
        i = rng.randint(len(path) // 8, len(path) * 7 // 8)
        a = math.atan2(path[min(i + 1, len(path) - 1)][1] - path[i - 1][1], path[min(i + 1, len(path) - 1)][0] - path[i - 1][0])
        a += rng.choice((-1, 1)) * math.radians(rng.uniform(32, 68))
        ln = rng.uniform(50, 105); n = 18
        pts = [path[i]]; ang = a
        for _ in range(n):
            ang += rng.uniform(-0.18, 0.18)
            pts.append((pts[-1][0] + math.cos(ang) * ln / n, pts[-1][1] + math.sin(ang) * ln / n))
        bw = [widths[i] * 0.34 * (1 - j / n) + 1.2 for j in range(n + 1)]
        branches.append((pts, bw))
    def layer(): return Image.new("RGBA", (w * S2, h * S2), (0, 0, 0, 0))
    # bong
    sh = layer(); _stroke(ImageDraw.Draw(sh), path, widths, (0, 0, 0, 255), S2, ox, oy, extra=6, dx=4, dy=7)
    sh = sh.filter(ImageFilter.GaussianBlur(7 * S2 / 2)); sh.putalpha(sh.getchannel("A").point(lambda v: int(v * 0.5)))
    # vien + than
    ol = layer(); d = ImageDraw.Draw(ol)
    for bp, bw in branches: _stroke(d, bp, bw, outline + (255,), S2, ox, oy, extra=5)
    _stroke(d, path, widths, outline + (255,), S2, ox, oy, extra=9 if live else 8)
    body = layer(); d = ImageDraw.Draw(body)
    for bp, bw in branches: _stroke(d, bp, bw, col + (255,), S2, ox, oy)
    _stroke(d, path, widths, col + (255,), S2, ox, oy)
    mask = body.getchannel("A")
    # do bong: toi o canh duoi, sang o giua, vet sang
    dark = tuple(int(c * 0.62) for c in col); light = tuple(min(255, int(c * 1.12 + (46 if not live else 22))) for c in col)
    shade = layer(); _stroke(ImageDraw.Draw(shade), path, [x * 0.62 for x in widths], dark + (255,), S2, ox, oy, dy=widths[len(widths) // 2] * 0.20)
    core = layer(); _stroke(ImageDraw.Draw(core), path, [x * 0.50 for x in widths], light + (255,), S2, ox, oy, dy=-widths[len(widths) // 2] * 0.10)
    core = core.filter(ImageFilter.GaussianBlur(2.0 * S2))
    hi = layer(); _stroke(ImageDraw.Draw(hi), path, [x * 0.15 for x in widths], (255, 255, 255, 190), S2, ox, oy, dy=-widths[len(widths) // 2] * 0.27)
    hi = hi.filter(ImageFilter.GaussianBlur(1.0 * S2))
    for lay in (shade, core, hi):
        lay.putalpha(ImageChops_multiply(lay.getchannel("A"), mask))
    img = layer()
    img.alpha_composite(sh); img.alpha_composite(ol); img.alpha_composite(body)
    img.alpha_composite(shade); img.alpha_composite(core); img.alpha_composite(hi)
    # hat/kho nhe tren than
    arr = np.asarray(img).astype(np.float32)
    noise = np.random.default_rng(seed).normal(0, 1, arr.shape[:2]).astype(np.float32)
    noise = np.asarray(Image.fromarray(((noise - noise.min()) / (noise.max() - noise.min()) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.4)), np.float32) / 255.0
    arr[..., :3] *= (0.90 + 0.20 * noise)[..., None]
    img = Image.fromarray(arr.clip(0, 255).astype(np.uint8), "RGBA").resize((w, h), Image.LANCZOS)
    glow = None
    if live:
        g = layer(); _stroke(ImageDraw.Draw(g), path, widths, (255, 70, 84, 255), S2, ox, oy, extra=36)
        g = g.filter(ImageFilter.GaussianBlur(14 * S2 / 2)); g.putalpha(g.getchannel("A").point(lambda v: int(v * 0.75)))
        glow = g.resize((w, h), Image.LANCZOS)
    return img, (ox, oy), glow


def ImageChops_multiply(a, b):
    from PIL import ImageChops
    return ImageChops.multiply(a, b)


def veins():
    print("   -- mach mau")
    allv = [(DEAD_CTRL[i], DEAD_COL[i], False, i + 1) for i in range(len(DEAD_CTRL))] + [(LIVE_CTRL, LIVE_COL, True, 0)]
    prep = []
    for ctrl, col, live, z in allv:
        dense = catmull([lens_pt(u, v) for u, v in ctrl], 28)
        path, acc = resample(dense, 3.0)
        n = len(path)
        base = 30.0 if live else 25.0
        rng = random.Random(100 + z)
        bumps = [(rng.uniform(0.2, 0.8), rng.uniform(0.04, 0.09), rng.uniform(0.25, 0.5)) for _ in range(2)]
        widths = []
        for k in range(n):
            t = k / (n - 1)
            wv = 0.30 + 0.70 * (math.sin(math.pi * t) ** 0.55)
            for (c, sg, amp) in bumps: wv *= 1 + amp * math.exp(-((t - c) / sg) ** 2)
            wv *= 1 + 0.07 * math.sin(t * 37 + z)
            widths.append(base * wv)
        prep.append((z, live, col, path, widths))
    # chon vi tri 2 cham cat tren moi mach chet (t trong 0.14-0.40 va 0.60-0.86) sao cho moi cham cach moi cham khac >= 80 px
    deads = [pp for pp in prep if not pp[1]]
    rng = random.Random(7)
    best, bestd = None, -1.0
    for _ in range(6000):
        ts = [(rng.uniform(0.14, 0.40), rng.uniform(0.60, 0.86)) for _ in deads]
        pts = []
        for (ta, tb), pp in zip(ts, deads):
            path = pp[3]; n = len(path)
            pts += [path[int(ta * (n - 1))], path[int(tb * (n - 1))]]
        md = min(math.hypot(a[0] - b[0], a[1] - b[1]) for i, a in enumerate(pts) for b in pts[i + 1:])
        if md > bestd: best, bestd = ts, md
    print("   khoang cach nho nhat giua 2 cham cat: %.0f px" % bestd)
    cut_of = {pp[0]: t for pp, t in zip(deads, best)}
    data = []
    for z, live, col, path, widths in prep:
        img, (ox, oy), glow = render_vein(path, widths, col, OUT_LIVE if live else OUT_DEAD, live, 500 + z)
        save("panel", "ven_song" if live else "ven_%d" % z, img)
        if glow is not None: save("panel", "ven_song_quang", glow)
        ca = cb = None
        if not live:
            ta, tb = cut_of[z]; n = len(path)
            ca = path[int(ta * (n - 1))]; cb = path[int(tb * (n - 1))]
        data.append((z, live, path, ca, cb, ox, oy, img.size))
    cs = ['// SINH TU DONG boi tools/gen_man2_assets.py - dung sua tay. Mach mau cua cau do Mikado (px cua anh canh_tay_rach 2752x1536).',
          'using UnityEngine;', '', 'public static class Man2VeinData', '{',
          '    public struct Vein { public int z; public bool live; public Vector2[] path; public Vector2 cutA, cutB; public int x0, y0, w, h; public string sprite; }',
          '    public static readonly Vein[] All =', '    {']
    for z, live, path, ca, cb, ox, oy, size in sorted(data, key=lambda d: d[0]):
        pts = ", ".join("new Vector2(%.0ff, %.0ff)" % (x, y) for x, y in path[::4] + [path[-1]])
        cav = "new Vector2(%.0ff, %.0ff)" % ca if ca else "Vector2.zero"; cbv = "new Vector2(%.0ff, %.0ff)" % cb if cb else "Vector2.zero"
        cs.append('        new Vein { z = %d, live = %s, sprite = "%s", x0 = %d, y0 = %d, w = %d, h = %d, cutA = %s, cutB = %s, path = new[] { %s } },' %
                  (z, "true" if live else "false", "ven_song" if live else "ven_%d" % z, ox, oy, size[0], size[1], cav, cbv, pts))
    cs += ['    };', '}', '']
    open(os.path.join(ROOT, "Assets", "Scripts", "man_2", "Man2VeinData.cs"), "w", encoding="utf8").write(chr(10).join(cs))
    print("   Man2VeinData.cs:", len(data), "mach")


def p1():
    print("== Phan 1")
    teddy(); cotton(); knife(); needle(); urn(); wife_overlays(); window_panel(); veins()



# ====================================================================== PHAN 2: giay, hom, tu, rada, may ap suat, ban do cuon, vung mau co so
def paper(w, h, base, seed, edge=14, name="giay"):
    """Mot to giay co mep nhan, vet am, nep gap. Tra ve RGBA (w, h) nen trong suot o mep."""
    rng = np.random.default_rng(seed)
    n = rng.normal(0, 1, (h // 6, w // 6)).astype(np.float32)
    n = np.asarray(Image.fromarray(((n - n.min()) / (n.max() - n.min()) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255
    a = np.zeros((h, w, 3), np.float32); a[:] = base
    a *= (0.88 + 0.22 * n)[..., None]
    im = Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(im, "RGBA")
    for _ in range(9):                                                         # vet am / ban
        x, y, r = int(rng.integers(0, w)), int(rng.integers(0, h)), int(rng.integers(30, 110))
        d.ellipse([x - r, y - r * 0.7, x + r, y + r * 0.7], fill=(120, 84, 40, int(rng.integers(14, 34))))
    d.line([(0, h // 2), (w, h // 2 + 6)], fill=(90, 70, 40, 46), width=3)       # nep gap ngang
    d.line([(w // 2, 0), (w // 2 + 4, h)], fill=(90, 70, 40, 34), width=3)       # nep gap doc
    mask = Image.new("L", (w, h), 0)
    md = ImageDraw.Draw(mask)
    pts = []
    for x in range(0, w, 24): pts.append((x, rng.uniform(0, edge)))
    for y in range(0, h, 24): pts.append((w - rng.uniform(0, edge), y))
    for x in range(w, 0, -24): pts.append((x, h - rng.uniform(0, edge)))
    for y in range(h, 0, -24): pts.append((rng.uniform(0, edge), y))
    md.polygon(pts, fill=255)
    im.putalpha(mask)
    ImageDraw.Draw(im).line(pts + [pts[0]], fill=(50, 40, 30, 255), width=4)
    return grunge(im, ao=0.18, grain=0.05, mottle=0.04, seed=seed)


def papers():
    save("panel", "giay_thu", paper(1000, 1200, (228, 214, 182), 31))
    news = paper(1060, 1200, (204, 198, 180), 32)
    d = ImageDraw.Draw(news)
    d.line([(50, 50), (1010, 50)], fill=INK, width=7); d.line([(50, 64), (1010, 64)], fill=INK, width=3)
    d.line([(50, 190), (1010, 190)], fill=INK, width=3)
    d.line([(530, 200), (530, 1150)], fill=(40, 36, 36, 160), width=2)             # chia cot
    d.rectangle([590, 840, 990, 1130], outline=INK, width=4)                          # khung bang thay the
    save("panel", "to_bao", news)


def chest():
    W, H = 600, 440
    im = canvas(W, H); d = ImageDraw.Draw(im)
    body = [(40, 190), (560, 190), (560, 400), (40, 400)]
    fill(d, body, WOOD, 0.8); ink(d, body, 5, amp=0.8)
    for x in (40, 150, 450, 560 - 14):                                                # dai sat
        r = [(x, 190), (x + 14, 190), (x + 14, 400), (x, 400)]
        fill(d, r, (60, 58, 64, 255), 0.3); ink(d, r, 3, amp=0.3)
    lid = [(30, 100), (570, 100), (570, 190), (30, 190)]
    fill(d, lid, WOOD_D, 0.8); ink(d, lid, 5, amp=0.8)
    arc = [(30, 100), (100, 60), (300, 44), (500, 60), (570, 100)]
    fill(d, arc + [(570, 100), (30, 100)], WOOD_D, 0.6); ink(d, arc, 5, closed=False, amp=0.8)
    for x in (150, 450):
        ink(d, [(x, 60), (x, 190)], 5, closed=False, amp=0.4)
    plate = [(220, 200), (380, 200), (380, 290), (220, 290)]
    fill(d, plate, BRASS, 0.4); ink(d, plate, 5, amp=0.4)
    for i in range(4):
        x0 = 232 + i * 36
        slot = [(x0, 218), (x0 + 28, 218), (x0 + 28, 272), (x0, 272)]
        fill(d, slot, BRASS_D, 0.2); ink(d, slot, 3, amp=0.2)
    save("phong_b", "ruong", finish_item(finish(im, W, H), 71, 4, 3, ao=0.16, grain=0.06))


def drawer_cabinet():
    GREY, GREY_D = (112, 120, 122, 255), (78, 84, 90, 255)
    for opened in (False, True):
        W, H = 380, 460
        im = canvas(W, H); d = ImageDraw.Draw(im)
        body = [(40, 40), (340, 40), (340, 440), (40, 440)]
        fill(d, body, GREY, 0.6); ink(d, body, 5, amp=0.7)
        top = [(40, 40), (340, 40), (340, 60), (40, 60)]
        fill(d, top, GREY_D, 0.3); ink(d, top, 3, amp=0.3)
        up = [(60, 78), (320, 78), (320, 180), (60, 180)]
        fill(d, up, GREY_D, 0.4); ink(d, up, 4, amp=0.4)
        ink(d, [(160, 120), (220, 120)], 5, closed=False, amp=0.3)
        if not opened:
            lo = [(60, 200), (320, 200), (320, 420), (60, 420)]
            fill(d, lo, GREY_D, 0.4); ink(d, lo, 4, amp=0.4)
            plate = [(118, 232), (262, 232), (262, 300), (118, 300)]
            fill(d, plate, BRASS, 0.3); ink(d, plate, 4, amp=0.3)
            for i in range(4):
                x0 = 128 + i * 33
                slot = [(x0, 244), (x0 + 24, 244), (x0 + 24, 288), (x0, 288)]
                fill(d, slot, BRASS_D, 0.2); ink(d, slot, 3, amp=0.2)
            ink(d, [(150, 372), (230, 372)], 6, closed=False, amp=0.3)
        else:
            hole = [(60, 200), (320, 200), (320, 420), (60, 420)]
            fill(d, hole, (30, 26, 30, 255), 0.3); ink(d, hole, 4, amp=0.3)
            box = [(48, 330), (332, 330), (332, 452), (48, 452)]                          # ngan keo keo ra
            fill(d, box, GREY, 0.4); ink(d, box, 4, amp=0.4)
            inner = [(66, 340), (314, 340), (314, 420), (66, 420)]
            fill(d, inner, (44, 38, 40, 255), 0.3); ink(d, inner, 3, amp=0.3)
            ink(d, [(160, 438), (220, 438)], 5, closed=False, amp=0.3)
        save("phong_b", "tu_ngan_keo_mo" if opened else "tu_ngan_keo", finish_item(finish(im, W, H), 72 + int(opened), 3, 3, ao=0.14, grain=0.05))


def radar():
    W, H = 340, 440
    im = canvas(W, H); d = ImageDraw.Draw(im)
    OL, OL_D = (92, 100, 82, 255), (62, 70, 56, 255)
    ink(d, [(170, 40), (170, 8)], 4, closed=False, amp=0.3)                              # anten
    circle(d, 170, 8, 9, (170, 40, 40, 255), outline=INK, w=3)
    body = [(30, 60), (310, 60), (320, 100), (320, 410), (20, 410), (20, 100)]
    fill(d, body, OL, 0.7); ink(d, body, 5, amp=0.7)
    fill(d, [(240, 60), (310, 60), (320, 100), (320, 410), (270, 410)], OL_D, 0.4)
    circle(d, 170, 190, 112, (24, 36, 28, 255), outline=INK, w=6)                         # man hinh tron
    for r in (84, 56, 28):
        d.ellipse([(170 - r) * S, (190 - r) * S, (170 + r) * S, (190 + r) * S], outline=(80, 190, 110, 255), width=2 * S)
    d.line([(170 * S, 190 * S), (250 * S, 150 * S)], fill=(150, 240, 170, 255), width=3 * S)
    circle(d, 215, 160, 7, (190, 250, 200, 255))
    for (x, y) in ((70, 360), (130, 360), (190, 360)):
        circle(d, x, y, 17, OL_D, outline=INK, w=3)
        d.line([(x * S, y * S), ((x + 7) * S, (y - 9) * S)], fill=(220, 214, 190, 255), width=3 * S)
    circle(d, 262, 360, 18, (160, 38, 36, 255), outline=INK, w=3)
    save("vat_pham", "rada", finish_item(finish(im, W, H), 74, 3, 3, ao=0.14, grain=0.05))


def gauge():
    def face(W, H, cx, cy, R, hose):
        im = canvas(W, H); d = ImageDraw.Draw(im)
        if hose:
            ink(d, [(cx, cy + R), (cx, cy + R + 34)], 12, closed=False, amp=0.3)
            d.line([(cx * S, (cy + R) * S), (cx * S, (cy + R + 34) * S)], fill=(60, 58, 64, 255), width=10 * S)
            r2 = [(cx - 18, cy + R + 34), (cx + 18, cy + R + 34), (cx + 14, cy + R + 56), (cx - 14, cy + R + 56)]
            fill(d, r2, BRASS_D, 0.3); ink(d, r2, 4, amp=0.3)
        circle(d, cx, cy, R, BRASS, outline=INK, w=6)
        circle(d, cx, cy, R - 12, (232, 228, 212, 255), outline=INK, w=3)
        for k in range(0, 11):                                                         # vach chia (khong co so)
            a = math.radians(215 - k * 25.0)
            r1, r2_ = R - 18, R - 34 if k % 5 == 0 else R - 28
            d.line([((cx + math.cos(a) * r1) * S, (cy - math.sin(a) * r1) * S), ((cx + math.cos(a) * r2_) * S, (cy - math.sin(a) * r2_) * S)],
                   fill=INK, width=(4 if k % 5 == 0 else 2) * S)
        for k in range(8, 11):                                                         # vung nguy hiem (do)
            a0, a1 = math.radians(215 - k * 25.0), math.radians(215 - (k + 1) * 25.0)
            if k == 10: continue
            pts = [(cx + math.cos(a0) * (R - 18), cy - math.sin(a0) * (R - 18)), (cx + math.cos(a1) * (R - 18), cy - math.sin(a1) * (R - 18)),
                   (cx + math.cos(a1) * (R - 40), cy - math.sin(a1) * (R - 40)), (cx + math.cos(a0) * (R - 40), cy - math.sin(a0) * (R - 40))]
            d.polygon([(x * S, y * S) for x, y in pts], fill=(170, 40, 40, 255))
        circle(d, cx, cy, 8, INK)
        return im
    W, H = 240, 330
    item = face(W, H, 120, 120, 100, True)
    d = ImageDraw.Draw(item)
    d.line([(120 * S, 120 * S), (84 * S, 74 * S)], fill=INK, width=5 * S)
    save("vat_pham", "may_ap_suat", finish_item(finish(item, W, H), 75, 2, 2, ao=0.12, grain=0.04))
    big = face(640, 640, 320, 320, 290, False)
    save("panel", "mat_ap_suat", finish(big, 640, 640))


def map_roll():
    W, H = 440, 160
    im = canvas(W, H); d = ImageDraw.Draw(im)
    body = [(40, 36), (400, 36), (400, 124), (40, 124)]
    fill(d, body, (222, 208, 170, 255), 0.6); ink(d, body, 5, amp=0.6)
    fill(d, [(40, 96), (400, 96), (400, 124), (40, 124)], (190, 174, 134, 255), 0.4)
    for x in (24, 416):
        d.ellipse([(x - 22) * S, 32 * S, (x + 22) * S, 128 * S], fill=(232, 220, 184, 255), outline=INK, width=5 * S)
        d.ellipse([(x - 10) * S, 62 * S, (x + 10) * S, 98 * S], outline=INK, width=3 * S)
    band = [(200, 36), (232, 36), (232, 124), (200, 124)]
    fill(d, band, (150, 38, 38, 255), 0.3); ink(d, band, 3, amp=0.3)
    save("vat_pham", "ban_do_cuon", finish_item(finish(im, W, H), 76, 2, 2, ao=0.12, grain=0.05))


def puddle_digits():
    """Vung mau co 4 chu so 1 (mat khau ngan keo 1111) hien len khi vo mat."""
    base = load("phong_a", "vung_mau")
    W, H = base.size
    S2 = 3
    layer = Image.new("RGBA", (W * S2, H * S2), (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    rng = random.Random(21)
    for i in range(4):
        cx = 116 + i * 76
        top, bot = 38, 112
        poly = [(cx - 7, top), (cx + 7, top), (cx + 7, bot), (cx - 7, bot)]
        flag = [(cx - 7, top), (cx - 26, top + 20), (cx - 20, top + 27), (cx - 7, top + 16)]
        foot = [(cx - 22, bot), (cx + 22, bot), (cx + 22, bot + 9), (cx - 22, bot + 9)]
        for shape in (poly, flag, foot):
            p = [((x + rng.uniform(-1.2, 1.2)) * S2, (y + rng.uniform(-1.2, 1.2)) * S2) for x, y in shape]
            d.polygon(p, fill=(232, 96, 100, 255))
        for k in range(3):                                                              # giot chay xuong tu chan so
            x = cx + rng.uniform(-8, 8)
            d.line([(x * S2, (bot + 8) * S2), (x * S2, (bot + 8 + rng.uniform(5, 14)) * S2)], fill=(214, 70, 76, 255), width=3 * S2)
    layer = layer.resize((W, H), Image.LANCZOS)
    out = base.copy(); out.alpha_composite(layer)
    save("phong_a", "vung_mau_so", out)



# ====================================================================== BANG GAC (Phase 2, cau do 2): vet rach cua canh_tay_rach chia thanh 7 manh + 7 mieng gac + 2 mieng nhieu
def gauze_texture(mask, seed):
    """Mieng bang gac tu mat na (uint8 0/1): van vai det, toi o mep, duong chi may, vien. Tra ve RGBA."""
    import cv2
    h, w = mask.shape
    yy, xx = np.mgrid[0:h, 0:w]
    rng = np.random.default_rng(seed)
    weave = 0.5 + 0.25 * np.sin(xx * 0.95) + 0.25 * np.sin(yy * 0.95)
    n = rng.normal(0, 1, (max(2, h // 5), max(2, w // 5))).astype(np.float32)
    n = cv2.resize(n, (w, h), interpolation=cv2.INTER_CUBIC); n = (n - n.min()) / (n.max() - n.min())
    base = np.array([242.0, 237.0, 221.0])
    col = base[None, None, :] * (0.90 + 0.10 * weave)[..., None] * (0.95 + 0.10 * n)[..., None]
    dist = cv2.distanceTransform(mask, cv2.DIST_L2, 3)
    col *= (0.74 + 0.26 * np.clip(dist / 12.0, 0, 1))[..., None]                      # toi dan o mep -> co khoi
    stitch = ((dist > 9) & (dist < 12.5) & (((xx + yy) // 8) % 2 == 0))                # duong chi may nam trong mep
    col[stitch] = (200, 190, 168)
    er = cv2.erode(mask, np.ones((3, 3), np.uint8), iterations=2)
    edge = (mask > 0) & (er == 0)
    col[edge] = (112, 100, 82)                                                          # vien
    alpha = cv2.GaussianBlur((mask * 255).astype(np.uint8), (0, 0), 0.8)
    return Image.fromarray(np.dstack([col.clip(0, 255), alpha]).astype(np.uint8), "RGBA")


def gauze():
    import cv2
    print("   -- bang gac")
    src = np.asarray(load("panel", "canh_tay_rach", "RGB")).astype(int)
    r, g, b = src[..., 0], src[..., 1], src[..., 2]
    core = ((r > 26) & (g < 90) & (b < 90) & (r > g + 14) & (r > b + 10)).astype(np.uint8)      # thit do (ke ca phan do rat sam o hai dau)
    core = cv2.morphologyEx(core, cv2.MORPH_CLOSE, np.ones((31, 31), np.uint8))
    core = cv2.morphologyEx(core, cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
    cnts, _ = cv2.findContours(core, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    c = max(cnts, key=cv2.contourArea)
    solid = np.zeros(core.shape, np.uint8); cv2.drawContours(solid, [c], -1, 255, -1)
    solid = (cv2.GaussianBlur(solid, (0, 0), 9) > 128).astype(np.uint8)                          # lam muot mep (het rang cua)
    solid = cv2.dilate(solid, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13)))             # lon hon mot chut: gac che luon mep thit
    H, W = solid.shape
    ys, xs = np.nonzero(solid)
    rng = np.random.default_rng(1918)
    sub = rng.choice(len(xs), min(20000, len(xs)), replace=False)
    pts = np.stack([xs[sub], ys[sub]], 1).astype(np.float32)
    best = None
    for att in range(8):                                                                # chon ket qua chia dong deu nhat
        _, _, cent = cv2.kmeans(pts, 7, None, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_MAX_ITER, 40, 0.5), 3, cv2.KMEANS_PP_CENTERS)
        cent = cent[np.argsort(cent[:, 0])]
        d = np.linalg.norm(pts[:, None, :] - cent[None, :, :], axis=2).argmin(1)
        cnt = np.bincount(d, minlength=7)
        score = cnt.min() / cnt.max()
        if best is None or score > best[0]: best = (score, cent)
    cent = best[1]
    # bien gioi cong: nhieu tan so thap dich toa do truoc khi gan manh gan nhat
    def field(seed, amp):
        f = np.random.default_rng(seed).normal(0, 1, (H // 90 + 3, W // 90 + 3)).astype(np.float32)
        f = cv2.resize(f, (W, H), interpolation=cv2.INTER_CUBIC)
        return f / np.abs(f).max() * amp
    dx, dy = field(11, 70), field(12, 70)
    wx, wy = xs + dx[ys, xs], ys + dy[ys, xs]
    dist = np.sqrt((wx[:, None] - cent[None, :, 0]) ** 2 + (wy[:, None] - cent[None, :, 1]) ** 2)
    L = np.zeros((H, W), np.uint8); L[ys, xs] = dist.argmin(1) + 1
    for lab in range(1, 8):                                                             # moi manh chi giu thanh phan lon nhat
        m = (L == lab).astype(np.uint8)
        n_, cc, st, _ = cv2.connectedComponentsWithStats(m)
        if n_ > 2:
            keep = 1 + np.argmax(st[1:, cv2.CC_STAT_AREA]); L[(cc != keep) & (m > 0)] = 0
    for _ in range(60):
        un = (L == 0) & (solid > 0)
        if not un.any(): break
        L = np.where(un, cv2.dilate(L, np.ones((3, 3), np.uint8)), L)
    areas = [int((L == i).sum()) for i in range(1, 8)]
    print("   dien tich 7 manh:", areas)
    # --- 7 mieng bang gac dung hinh
    data = []
    for i in range(1, 8):
        m = (L == i)
        yy_, xx_ = np.nonzero(m)
        mg = 6
        x0, x1, y0, y1 = xx_.min() - mg, xx_.max() + 1 + mg, yy_.min() - mg, yy_.max() + 1 + mg
        mm = m[y0:y1, x0:x1].astype(np.uint8)
        mm = cv2.erode(mm, np.ones((5, 5), np.uint8))                                   # chua khe nho giua cac mieng
        img = gauze_texture(mm, 700 + i)
        save("panel", "gaze_%d" % i, img)
        data.append((i, "gaze_%d" % i, x0, y0, x1 - x0, y1 - y0))
    # --- 2 mieng nhieu: hinh bat ky co kich co tuong duong
    decoys = []
    for k in range(2):
        rr = random.Random(900 + k)
        cw, ch = 330, 300
        poly = []
        ph1, ph2 = rr.uniform(0, 6.28), rr.uniform(0, 6.28)
        for t in np.linspace(0, 2 * math.pi, 90, endpoint=False):
            rad = (96 + 14 * k) * (1 + 0.24 * math.sin(3 * t + ph1) + 0.14 * math.sin(5 * t + ph2))
            poly.append((cw / 2 + math.cos(t) * rad * (1.35 if k == 0 else 0.9), ch / 2 + math.sin(t) * rad * (0.8 if k == 0 else 1.25)))
        mk = Image.new("L", (cw, ch), 0); ImageDraw.Draw(mk).polygon(poly, fill=1)
        mm = np.asarray(mk).astype(np.uint8)
        yy_, xx_ = np.nonzero(mm)
        mm = mm[yy_.min() - 4:yy_.max() + 5, xx_.min() - 4:xx_.max() + 5]
        mm = np.pad(mm, 0)
        img = gauze_texture(mm, 800 + k)
        save("panel", "gaze_x%d" % (k + 1), img)
        decoys.append(("gaze_x%d" % (k + 1), img.size[0], img.size[1]))
    # --- lop vien cac manh (de nguoi choi thay cho khit) + vien ngoai vet thuong
    k3 = np.ones((3, 3), np.uint8)
    bnd = np.zeros((H, W), np.uint8)
    for i in range(1, 8):
        mi = (L == i).astype(np.uint8)
        bnd |= (cv2.dilate(mi, k3, iterations=1) - cv2.erode(mi, k3, iterations=1)).astype(np.uint8)
    bnd = cv2.dilate(bnd, k3)
    yy_, xx_ = np.nonzero(solid); sx0, sx1, sy0, sy1 = xx_.min() - 8, xx_.max() + 9, yy_.min() - 8, yy_.max() + 9
    rgba = np.zeros((sy1 - sy0, sx1 - sx0, 4), np.uint8)
    sel = bnd[sy0:sy1, sx0:sx1] > 0
    rgba[sel] = (40, 0, 4, 190)
    save("panel", "gaze_khe", Image.fromarray(rgba, "RGBA"))
    cs = ['// SINH TU DONG boi tools/gen_man2_assets.py - dung sua tay. Cau do bang gac (px cua anh canh_tay_rach 2752x1536).',
          'public static class Man2GauzeData', '{',
          '    public struct Piece { public int id; public string sprite; public int x0, y0, w, h; }',
          '    public struct Decoy { public string sprite; public int w, h; }',
          '    public const string SlotsSprite = "gaze_khe";',
          '    public const int SlotsX0 = %d, SlotsY0 = %d, SlotsW = %d, SlotsH = %d;' % (sx0, sy0, sx1 - sx0, sy1 - sy0),
          '    public static readonly Piece[] Pieces =', '    {']
    for (i, name, x0, y0, w, h) in data:
        cs.append('        new Piece { id = %d, sprite = "%s", x0 = %d, y0 = %d, w = %d, h = %d },' % (i, name, x0, y0, w, h))
    cs += ['    };', '    public static readonly Decoy[] Decoys =', '    {']
    for (name, w, h) in decoys:
        cs.append('        new Decoy { sprite = "%s", w = %d, h = %d },' % (name, w, h))
    cs += ['    };', '}', '']
    open(os.path.join(ROOT, "Assets", "Scripts", "man_2", "Man2GauzeData.cs"), "w", encoding="utf8").write(chr(10).join(cs))
    print("   Man2GauzeData.cs: 7 manh + 2 nhieu")



def puddle_zoom():
    """Panel vung mau (phong to): vung mau lon tren san, bon chu so 1918 viet bang mau (mat khau tu ngan keo co rada + may do ap suat)."""
    import cv2
    existing = path("panel", "vung_mau_so")
    if os.path.exists(existing) and Image.open(existing).size == (2752, 1536):
        print("   vung_mau_so: da co anh Gemini 2752x1536, bo qua (khong ghi de anh tam)"); return
    W, H = 1500, 560
    S3 = 2
    rng = random.Random(33)
    im = Image.new("RGBA", (W * S3, H * S3), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    pts = []
    for k in range(80):
        a = k / 80 * math.tau
        rr = 1 + 0.10 * math.sin(a * 3 + 1) + 0.06 * math.sin(a * 5 + 2) + rng.uniform(-0.035, 0.035)
        pts.append(((W / 2 + math.cos(a) * 690 * rr) * S3, (H / 2 + math.sin(a) * 235 * rr) * S3))
    d.polygon(pts, fill=BLOOD_D)
    inner = [((W / 2 + (x / S3 - W / 2) * 0.86) * S3, (H / 2 + (y / S3 - H / 2) * 0.80) * S3) for x, y in pts]
    d.polygon(inner, fill=BLOOD)
    d.ellipse([(W / 2 - 520) * S3, (H / 2 - 150) * S3, (W / 2 - 300) * S3, (H / 2 - 112) * S3], fill=(198, 40, 46, 255))       # vet loa mau
    puddle = im.resize((W, H), Image.LANCZOS)
    # chu so 1918 viet bang mau (hoi meo mo nhu loang), sang hon vung mau
    try: font = ImageFont.truetype(F.FONT_B, 300)
    except Exception: font = ImageFont.load_default()
    mask = Image.new("L", (W, H), 0); md = ImageDraw.Draw(mask)
    bb = md.textbbox((0, 0), "1918", font=font)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    md.text(((W - tw) / 2 - bb[0], (H - th) / 2 - bb[1] - 6), "1918", font=font, fill=255, stroke_width=5, stroke_fill=255)
    m = np.asarray(mask).astype(np.float32)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    f1 = cv2.resize(np.random.default_rng(5).normal(0, 1, (H // 60 + 2, W // 60 + 2)).astype(np.float32), (W, H), interpolation=cv2.INTER_CUBIC)
    f2 = cv2.resize(np.random.default_rng(6).normal(0, 1, (H // 60 + 2, W // 60 + 2)).astype(np.float32), (W, H), interpolation=cv2.INTER_CUBIC)
    m = cv2.remap(m, xx + f1 * 3.5, yy + f2 * 3.5, cv2.INTER_LINEAR)
    m = cv2.GaussianBlur(m, (0, 0), 1.2)
    glyph = np.zeros((H, W, 4), np.uint8)
    glyph[..., 0], glyph[..., 1], glyph[..., 2] = 238, 104, 108
    glyph[..., 3] = np.clip(m, 0, 255).astype(np.uint8)
    gl = Image.fromarray(glyph, "RGBA")
    # vien toi quanh chu cho de doc tren vung mau do
    edge = Image.fromarray(np.clip(cv2.dilate(m, np.ones((9, 9), np.uint8)), 0, 255).astype(np.uint8), "L")
    outl = Image.new("RGBA", (W, H), (70, 4, 10, 0)); outl.putalpha(edge.point(lambda v: int(v * 0.85)))
    out = puddle.copy(); out.alpha_composite(outl); out.alpha_composite(gl)
    # nhung giot chay xuong tu chan chu so
    dd = ImageDraw.Draw(out)
    for x in (480, 640, 820, 1030):
        ln = rng.randint(22, 55); y0 = int(H / 2 + th / 2 - 10)
        dd.line([(x, y0), (x + rng.randint(-3, 3), y0 + ln)], fill=(226, 80, 86, 255), width=6)
        dd.ellipse([x - 5, y0 + ln - 4, x + 5, y0 + ln + 6], fill=(226, 80, 86, 255))
    save("panel", "vung_mau_so", out)


def p2():
    print("== Phan 2")
    papers(); chest(); drawer_cabinet(); radar(); gauge(); map_roll(); puddle_zoom(); gauze()


# ====================================================================== PHAN 3: ban do tach nuoc, bom C4, dau van tay
REGIONS = [   # key, ten tieng Viet, id thanh phan trong anh (xem phan tich), hang so toa do chip
    ("pt", "Bồ Đào Nha", 139), ("es", "Tây Ban Nha", 130), ("fr", "Pháp", 108), ("gb", "Anh", 58), ("de", "Đức", 87),
    ("it", "Ý", 124), ("at", "Áo-Hung", 110), ("ru", "Nga", 6), ("no", "Na Uy", 38), ("se", "Thụy Điển", 28), ("tr", "Ottoman", 138),
]


def map_regions():
    import cv2
    src = np.asarray(load("panel", "ban_do_chau_au", "RGB"))
    H, W, _ = src.shape
    dark = (src.astype(int).sum(axis=2) < 130).astype(np.uint8)
    dark = cv2.dilate(dark, np.ones((3, 3), np.uint8))
    free = (1 - dark).astype(np.uint8)
    n, lab, stats, cent = cv2.connectedComponentsWithStats(free, connectivity=4)
    # chi muc: moi thanh phan duoc chon -> id 1..N; vien den duoc lan sang thanh phan gan nhat (de tha ten tren duong bien van trung)
    idx = np.zeros((H, W), np.uint8)
    for k, (key, name, comp) in enumerate(REGIONS, start=1):
        idx[lab == comp] = k
    grow = idx.copy()
    for _ in range(7):                                                                  # lan sang vien (7 px)
        dil = cv2.dilate(grow, np.ones((3, 3), np.uint8))
        grow = np.where(grow == 0, dil, grow)
    # (dilate lay gia tri LON NHAT trong lang gieng: du cho vien hep, vi vien chi mong vai px)
    idx_img = Image.fromarray(np.dstack([grow, np.zeros_like(grow), np.zeros_like(grow), np.where(grow > 0, 255, 0).astype(np.uint8)]), "RGBA")
    save("panel", "ban_do_idx", idx_img)
    rows = []
    for k, (key, name, comp) in enumerate(REGIONS, start=1):
        m = (grow == k).astype(np.uint8)
        ys, xs = np.nonzero(m)
        x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
        dist = cv2.distanceTransform((lab == comp).astype(np.uint8), cv2.DIST_L2, 5)
        cy, cx = np.unravel_index(np.argmax(dist), dist.shape)                           # diem sau nhat trong nuoc: de dat ten
        sub = m[y0:y1, x0:x1] * 255
        rgba = np.zeros((y1 - y0, x1 - x0, 4), np.uint8)
        rgba[..., :3] = 255; rgba[..., 3] = sub
        save("panel", "nuoc_" + key, Image.fromarray(rgba, "RGBA"))
        rows.append((key, name, k, int(x0), int(y0), int(x1), int(y1), int(cx), int(cy)))
    cs = ['// SINH TU DONG boi tools/gen_man2_assets.py - dung sua tay. Cac nuoc tren ban do (px cua anh 2752x1536).',
          'public static class Man2MapData', '{',
          '    public struct Region { public string key, name; public int id, x0, y0, x1, y1, cx, cy; }',
          '    public static readonly Region[] All =', '    {']
    for (key, name, k, x0, y0, x1, y1, cx, cy) in rows:
        cs.append('        new Region { key = "%s", name = "%s", id = %d, x0 = %d, y0 = %d, x1 = %d, y1 = %d, cx = %d, cy = %d },' % (key, name, k, x0, y0, x1, y1, cx, cy))
    cs += ['    };', '}', '']
    open(os.path.join(ROOT, "Assets", "Scripts", "man_2", "Man2MapData.cs"), "w", encoding="utf8").write("\n".join(cs))
    print("   Man2MapData.cs:", len(rows), "nuoc")


def bomb_panel():
    W, H = 2752, 1536
    rng = np.random.default_rng(81)
    a = np.zeros((H, W, 3), np.float32)
    yy = np.linspace(0, 1, H)[:, None]
    a[:] = np.array([54, 44, 40], np.float32)
    a *= (0.8 + 0.4 * yy)[..., None]
    n = rng.normal(0, 1, (H // 10, W // 10)).astype(np.float32)
    n = np.asarray(Image.fromarray(((n - n.min()) / (n.max() - n.min()) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    a *= (0.82 + 0.3 * n)[..., None]
    im = Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(im)
    for x in range(120, W, 330):                                                      # suon ong
        d.rectangle([x, 0, x + 30, H], fill=(70, 56, 48, 255), outline=INK, width=4)
    for _ in range(40):                                                               # ri set
        x = int(rng.integers(0, W)); y = int(rng.integers(0, H)); ln = int(rng.integers(40, 220))
        d.line([(x, y), (x + int(rng.integers(-6, 6)), y + ln)], fill=(122, 66, 40, 120), width=int(rng.integers(5, 12)))
    # khoi C4 (3 khoi xep chong) o ben trai
    def block(x0, y0, x1, y1):
        d.rectangle([x0, y0, x1, y1], fill=(166, 160, 128, 255), outline=INK, width=8)
        d.rectangle([x0, y0, x1, y0 + 36], fill=(190, 184, 150, 255), outline=INK, width=5)
        d.rectangle([x0 + 40, y0 + 70, x0 + 300, y0 + 130], outline=(80, 74, 56, 255), width=5)
        d.line([(x0 + 60, y0 + 90), (x0 + 280, y0 + 90)], fill=(80, 74, 56, 255), width=4)
        d.line([(x1 - 130, y0), (x1 - 130, y1)], fill=(210, 190, 60, 255), width=26)   # bang dinh vang
    block(300, 640, 1100, 840); block(300, 860, 1100, 1060); block(420, 420, 1220, 620)
    # day dien tu cac khoi toi bo kich no
    DET = (1300, 700, 1620, 960)
    d.rectangle(DET, fill=(40, 40, 46, 255), outline=INK, width=8)
    d.ellipse([1360, 740, 1420, 800], fill=(200, 30, 30, 255), outline=INK, width=5)       # den LED
    d.rectangle([1450, 750, 1580, 800], fill=(20, 24, 22, 255), outline=INK, width=4)
    wires = [((1100, 720), (1200, 700), (1300, 760), (210, 40, 40)), ((1100, 780), (1190, 840), (1300, 800), (50, 90, 200)),
             ((1100, 940), (1210, 920), (1300, 900), (210, 190, 50)), ((1220, 560), (1280, 650), (1340, 700), (40, 160, 70))]
    for (p0, p1, p2_, col) in wires:
        pts = []
        for t in np.linspace(0, 1, 30):
            x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2_[0]
            y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2_[1]
            pts.append((x, y))
        d.line(pts, fill=INK, width=18, joint="curve"); d.line(pts, fill=col + (255,), width=10, joint="curve")
    # day noi sang cac qua bom khac (bien mat vao toi)
    for y in (380, 1090, 1180):
        d.line([(300, y), (60, y + 40)], fill=INK, width=18); d.line([(300, y), (60, y + 40)], fill=(80, 74, 70, 255), width=10)
    # man hinh nho + ban phim (khung kim loai); cac phim va chu so do code ve
    SC = (1780, 220, 2500, 480); KP = (1780, 540, 2500, 1300)
    for box in (SC, KP):
        d.rectangle([box[0] - 26, box[1] - 26, box[2] + 26, box[3] + 26], fill=(74, 76, 84, 255), outline=INK, width=8)
        d.rectangle(box, fill=(26, 28, 32, 255), outline=INK, width=6)
    for (x, y) in ((1700, 200), (2580, 200), (1700, 1320), (2580, 1320)):               # dinh tan
        d.ellipse([x - 12, y - 12, x + 12, y + 12], fill=(130, 126, 120, 255), outline=INK, width=3)
    LAYOUT["BombScreenX0"], LAYOUT["BombScreenY0"], LAYOUT["BombScreenX1"], LAYOUT["BombScreenY1"] = SC
    LAYOUT["BombKeysX0"], LAYOUT["BombKeysY0"], LAYOUT["BombKeysX1"], LAYOUT["BombKeysY1"] = KP
    im = im.filter(ImageFilter.GaussianBlur(0.7))
    save("panel", "bom_c4", grunge(im, ao=0.0, grain=0.07, mottle=0.05, seed=82))


def fingerprints():
    def one(w, h, seed, offset=None):
        rng = random.Random(seed)
        S3 = 3
        im = Image.new("RGBA", (w * S3, h * S3), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        for r in range(3, 36, 4):
            a0, a1 = rng.uniform(150, 200), rng.uniform(330, 380)
            d.arc([(w / 2 - r * 0.78) * S3, (h / 2 - r) * S3, (w / 2 + r * 0.78) * S3, (h / 2 + r) * S3], a0, a1, fill=(238, 238, 244, 200), width=2 * S3)
        return im.resize((w, h), Image.LANCZOS)
    a = one(96, 120, 5)
    save("panel", "van_tay_1", a)
    two = Image.new("RGBA", (130, 140), (0, 0, 0, 0))
    b = one(96, 120, 6).rotate(24, expand=False)
    two.alpha_composite(a, (4, 12)); two.alpha_composite(b, (30, 6))
    save("panel", "van_tay_2", two)
    ash = Image.new("RGBA", (160, 160), (0, 0, 0, 0)); d = ImageDraw.Draw(ash)
    rng = random.Random(9)
    for _ in range(420):
        x, y = rng.gauss(80, 36), rng.gauss(80, 36); r = rng.uniform(0.8, 2.6)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(176, 172, 168, rng.randint(60, 170)))
    save("panel", "tro_phu", ash.filter(ImageFilter.GaussianBlur(0.6)))


def p3():
    print("== Phan 3")
    map_regions(); bomb_panel(); fingerprints()


# ====================================================================== GHI HANG SO
def write_layout():
    NL = chr(10)
    head = ("#if UNITY_EDITOR" + NL + "// SINH TU DONG boi tools/gen_man2_assets.py - dung sua tay. Toa do px cua anh (goc tren-trai)." + NL
            + "public static class Man2Layout" + NL + "{" + NL)
    old = {}
    if os.path.exists(LAYOUT_CS):                      # giu cac hang so cua phan khac khi chi chay mot phan
        for line in open(LAYOUT_CS, encoding="utf8"):
            if "public const float" in line:
                k = line.split("float")[1].split("=")[0].strip(); v = float(line.split("=")[1].strip().rstrip("f;").rstrip("f"))
                old[k] = v
    old.update(LAYOUT)
    body = NL.join("    public const float %s = %.1ff;" % (k, v) for k, v in sorted(old.items()))
    open(LAYOUT_CS, "w", encoding="utf8").write(head + body + NL + "}" + NL + "#endif" + NL)
    print("   Man2Layout.cs:", len(old), "hang so")


PARTS = {"p1": p1, "p2": p2, "p3": p3}

if __name__ == "__main__":
    want = sys.argv[1:] or list(PARTS)
    for k in want:
        PARTS[k]()
    write_layout()
