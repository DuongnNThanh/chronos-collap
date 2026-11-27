"""Phase 3 (Sarajevo 1914): cat nhan vat/xe/dong ho tu cac anh Gemini nen xanh + ve bang Python: bánh răng, vết dầu mỡ, kim đồng hồ.
Doc : Assets/Sprites/man_1/man_1914/{man_5_nguoi,sat_thu,xe_thai_tu,dong_ho}.png   (anh Gemini 2752x1536, nen xanh #00FF00)
Ghi : cung thu muc (ten moi) + Assets/Editor/Man1914Layout.cs (hang so bo cuc cho BuildMan1914.cs)
Chay : python tools/gen_man1914_assets.py
"""
import os, math, sys
import numpy as np
import cv2
from PIL import Image, ImageDraw, ImageFilter

ROOT = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap"
D = os.path.join(ROOT, "Assets", "Sprites", "man_1", "man_1914")
LAYOUT = os.path.join(ROOT, "Assets", "Editor", "Man1914Layout.cs")
INK = (27, 29, 43, 255)
BRASS = (181, 138, 58, 255)
BRASS_DARK = (128, 92, 36, 255)
PLATE = (161, 126, 60)

consts = []          # (kieu, ten, gia tri) -> Man1914Layout.cs


def const(name, value):
    consts.append((name, value))


def despill(im):
    a = np.asarray(im.convert("RGBA")).copy().astype(np.int32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    lim = np.maximum(r, b) + 8
    a[..., 1] = np.where(a[..., 3] > 0, np.minimum(g, lim), g)
    # mep xanh con sot: pixel gan xanh thuan o mep -> trong suot
    pure = (g - np.maximum(r, b) > 110)
    a[..., 3] = np.where(pure, 0, a[..., 3])
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def save(im, name):
    if name in ("dong_ho_dong", "dong_ho_lung"):
        im = despill(im)
    im.save(os.path.join(D, name + ".png"))
    print("  ", name, im.size)


# ------------------------------------------------------------------ tach nen xanh
def keyed(path):
    rgb = np.asarray(Image.open(path).convert("RGB")).astype(np.float32)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    dom = g - np.maximum(r, b)                                   # nen xanh: dom ~ 200+; nhan vat: < 80
    alpha = np.clip((150.0 - dom) / 60.0, 0.0, 1.0)              # dom<=90 dac, dom>=150 trong
    spill = np.maximum(g - np.maximum(r, b) - 4, 0)
    g2 = np.where(alpha > 0, g - spill * 0.85, g)                # khu vien xanh
    out = np.dstack([r, g2, b, alpha * 255]).astype(np.uint8)
    out[1340:, 2560:, 3] = 0                                     # ngoi sao watermark cua Gemini
    return out


def components(alpha, min_area=3000):
    m = (alpha > 128).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
    n, lab, st, _ = cv2.connectedComponentsWithStats(m, connectivity=8)
    comps = [(st[i], i) for i in range(1, n) if st[i, 4] >= min_area]
    comps.sort(key=lambda t: t[0][0])
    return lab, comps


def crop_component(arr, lab, st, idx, pad=3):
    x, y, w, h = st[0], st[1], st[2], st[3]
    x0, y0, x1, y1 = max(0, x - pad), max(0, y - pad), min(arr.shape[1], x + w + pad), min(arr.shape[0], y + h + pad)
    sub = arr[y0:y1, x0:x1].copy()
    comp = (lab[y0:y1, x0:x1] == idx).astype(np.uint8)
    comp = cv2.dilate(comp, np.ones((9, 9), np.uint8))           # giu vien mem, bo nhan vat ben canh
    sub[..., 3] = (sub[..., 3] * comp).astype(np.uint8)
    return Image.fromarray(sub, "RGBA"), (x0, y0)


def feet_pivot(im):
    """tam chan (toa do x chuan hoa) = giua cac pixel dac o 4% day cua hinh."""
    a = np.asarray(im.getchannel("A"))
    h = a.shape[0]
    rows = a[int(h * 0.96):]
    xs = np.where(rows.max(axis=0) > 128)[0]
    return float((xs.min() + xs.max()) / 2.0 / a.shape[1])


def emit_sprite(name, im, target_h_px, scale_key, pivot=True, head_to_feet=None):
    """luu sprite + hang so: Scale_<ten> (ti le de cao ~ target_h_px px cua nen 2752x1536) va Pivot_<ten>."""
    save(im, name)
    h = head_to_feet if head_to_feet else im.height
    const("Scale_" + scale_key, round(target_h_px / h, 4))
    const("W_" + scale_key, im.width)
    const("H_" + scale_key, im.height)
    if pivot:
        const("Pivot_" + scale_key, round(feet_pivot(im), 4))


# ------------------------------------------------------------------ nhan vat, sat thu, xe
def make_people():
    arr = keyed(os.path.join(D, "man_5_nguoi.png"))
    lab, comps = components(arr[..., 3])
    assert len(comps) == 5, "can 5 nguoi, tim thay %d" % len(comps)
    names = [("nguoi_cao", 450, "cao", None), ("phu_nu_hoa", 385, "hoa", None), ("be_trai", 270, "be", None),
             ("canh_sat", 410, "cs", None), ("co_gai_o", 375, "o", None)]
    for (st, idx), (n, th, key, h2f) in zip(comps, names):
        im, _ = crop_component(arr, lab, st, idx)
        if key == "o":
            h2f = im.height - 189                                # bo phan cai o phia tren dau: chieu cao tinh tu dau toi chan
        emit_sprite(n, im, th, key, head_to_feet=h2f)


def make_assassin():
    arr = keyed(os.path.join(D, "sat_thu.png"))
    lab, comps = components(arr[..., 3])
    assert len(comps) == 2, "can 2 tu the sat thu"
    ims = []
    for (st, idx), n in zip(comps, ["sat_thu_xem", "sat_thu_ngang"]):
        im, off = crop_component(arr, lab, st, idx)
        ims.append((n, im))
    # 2 tu the dung cung ti le va cung duong chan: ti le theo tu the 2 (cao 1325 px -> ~345 px tren nen)
    scale = 345.0 / ims[1][1].height
    for n, im in ims:
        save(im, n)
        key = "xem" if n.endswith("xem") else "ngang"
        const("Scale_" + key, round(scale, 4))
        const("W_" + key, im.width); const("H_" + key, im.height)
        const("Pivot_" + key, round(feet_pivot(im), 4))
    # vi tri ban tay cam dong ho trong tu the 1 (mau dong thau): lay trong tam mau vang
    im = ims[0][1]
    a = np.asarray(im).astype(int)
    brass = (abs(a[..., 0] - 170) < 45) & (abs(a[..., 1] - 125) < 40) & (abs(a[..., 2] - 45) < 40) & (a[..., 3] > 200)
    ys, xs = np.where(brass)
    const("HandX", int(np.median(xs))); const("HandY", int(np.median(ys)))
    print("   ban tay cam dong ho:", int(np.median(xs)), int(np.median(ys)))


def make_car():
    arr = keyed(os.path.join(D, "xe_thai_tu_2.png"))      # xe nhin 3/4: dau xe huong 5 gio (duoi ben phai), duoi xe huong 11 gio
    lab, comps = components(arr[..., 3], min_area=20000)
    st, idx = max(comps, key=lambda t: t[0][4])
    im, _ = crop_component(arr, lab, st, idx)
    save(im, "xe_cat")
    const("Scale_xe", 0.42)                                       # xe dai ~640 px tren nen khi o giua duong (y=1010)
    const("W_xe", im.width); const("H_xe", im.height); const("Pivot_xe", round(feet_pivot(im), 4))


# ------------------------------------------------------------------ dong ho
R_WATCH = 432
FRONT_C = (652, 922)
BACK_C = (1843, 922)
PLATE_R = 325


def sector_repair(arr, cx, cy, y_from=330, r_in=330, r_out=440):
    """day vanh bi bong chan ban mo de len: thay bang vanh ben trai xoay 90 do, tron mem 20 px o mep tren."""
    h, w = arr.shape[:2]
    out = arr.astype(np.float32).copy()
    ys, xs = np.mgrid[0:h, 0:w]
    dx, dy = xs - cx, ys - cy
    rr = np.sqrt(dx * dx + dy * dy)
    w_ = np.clip((dy - (y_from - 12)) / 20.0, 0, 1) * ((rr > r_in) & (rr < r_out))
    sx = np.clip(cx - dy, 0, w - 1).astype(int)
    sy = np.clip(cy + dx, 0, h - 1).astype(int)
    src = arr[sy, sx].astype(np.float32)
    out = out * (1 - w_[..., None]) + src * w_[..., None]
    return out.astype(np.uint8)


def radial_profile_rim(arr, cx, cy, r_in, r_out):
    """vanh mat sau khong co hoa van: ve lai dong tam hoan toan tu mot lat cat ben trai (khong con bong chan, khong con ban le)."""
    h, w = arr.shape[:2]
    out = arr.copy()
    prof = {}
    for r in range(r_in, r_out + 1):
        vals = [arr[cy + k, cx - r] for k in range(-4, 5)]
        prof[r] = np.mean(np.stack(vals).astype(np.float32), axis=0)
    ys, xs = np.mgrid[0:h, 0:w]
    rr = np.hypot(xs - cx, ys - cy).astype(int)
    for r in range(r_in, r_out + 1):
        out[rr == r] = prof[r].astype(np.uint8)
    return out


def make_watch():
    raw = np.asarray(Image.open(os.path.join(D, "dong_ho.png")).convert("RGBA")).copy()
    kalpha = keyed(os.path.join(D, "dong_ho.png"))[..., 3]
    # ======== mat truoc
    fc = FRONT_C
    raw_f = sector_repair(raw[..., :3], fc[0], fc[1])
    box = (fc[0] - 440, 79, fc[0] + 440, fc[1] + 440)
    cw, ch = box[2] - box[0], box[3] - box[1]
    ccx, ccy = fc[0] - box[0], fc[1] - box[1]
    crop_rgb = Image.fromarray(raw_f).crop(box)
    ka = kalpha[box[1]:box[3], box[0]:box[2]]
    # vo tron + nut vat (khong lay quai deo/xich cu: ve lai quai)
    mask = Image.new("L", (cw, ch), 0)
    md = ImageDraw.Draw(mask)
    md.ellipse([ccx - 429, ccy - 429, ccx + 429, ccy + 429], fill=255)
    md.rectangle([ccx - 112, 228, ccx + 112, ccy - 380], fill=255)
    alpha = np.minimum(np.asarray(mask), ka)
    face = Image.fromarray(np.dstack([np.asarray(crop_rgb), alpha]).astype(np.uint8), "RGBA")
    S = 4
    layer = Image.new("RGBA", (cw * S, ch * S), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    ox, oy, rx, ry = ccx * S, 252 * S, 150 * S, 92 * S
    ld.ellipse([ox - rx, oy - ry, ox + rx, oy + ry], fill=INK)
    ld.ellipse([ox - rx + 7 * S, oy - ry + 7 * S, ox + rx - 7 * S, oy + ry - 7 * S], fill=BRASS)
    ld.ellipse([ox - 112 * S, oy - 66 * S, ox + 112 * S, oy + 60 * S], fill=INK)
    ld.ellipse([ox - 104 * S, oy - 58 * S, ox + 104 * S, oy + 54 * S], fill=(0, 0, 0, 0))
    layer = layer.resize((cw, ch), Image.LANCZOS)
    front = layer.copy()
    front.alpha_composite(face)
    # ve lai mat so: dia kem + vach gio/phut (xoa kim cu)
    big = front.resize((cw * 2, ch * 2), Image.LANCZOS)
    d = ImageDraw.Draw(big)
    cx2, cy2 = ccx * 2, ccy * 2
    d.ellipse([cx2 - 326 * 2, cy2 - 326 * 2, cx2 + 326 * 2, cy2 + 326 * 2], fill=(234, 224, 196, 255))
    for i in range(60):
        ang = math.radians(i * 6)
        big_tick = (i % 5 == 0)
        r0, r1 = (242, 312) if big_tick else (288, 312)
        wd = 9 if big_tick else 4
        d.line([cx2 + math.sin(ang) * r0 * 2, cy2 - math.cos(ang) * r0 * 2, cx2 + math.sin(ang) * r1 * 2, cy2 - math.cos(ang) * r1 * 2],
               fill=INK, width=wd * 2)
    front = big.resize((cw, ch), Image.LANCZOS)
    save(front, "dong_ho_dong")
    const("FrontW", cw); const("FrontH", ch)
    const("FrontCX", ccx); const("FrontCY", ccy)                    # tam mat so, tinh tu goc TREN-TRAI cua anh
    const("FrontCrownX", ccx); const("FrontCrownY", 262)            # nut vat tren cung (vung bam)

    # ======== mat sau (mo nap): vanh dong tam + dia dong thau phang trong tron
    bc = BACK_C
    bbox = (bc[0] - 440, bc[1] - 440, bc[0] + 440, bc[1] + 440)
    rim = radial_profile_rim(raw[..., :3], bc[0], bc[1], PLATE_R - 4, 432)
    crop = Image.fromarray(rim).crop(bbox).convert("RGBA")
    bw, bh = crop.size
    mask = Image.new("L", (bw, bh), 0)
    ImageDraw.Draw(mask).ellipse([440 - 430, 440 - 430, 440 + 430, 440 + 430], fill=255)
    crop.putalpha(mask)
    big = crop.resize((bw * 2, bh * 2), Image.LANCZOS)
    d = ImageDraw.Draw(big)
    cc = 440 * 2
    d.ellipse([cc - (PLATE_R - 2) * 2, cc - (PLATE_R - 2) * 2, cc + (PLATE_R - 2) * 2, cc + (PLATE_R - 2) * 2], fill=PLATE + (255,))
    for rad, col in ((300, (146, 113, 52)), (190, (150, 117, 54))):
        d.ellipse([cc - rad * 2, cc - rad * 2, cc + rad * 2, cc + rad * 2], outline=col + (255,), width=3)
    for k in range(6):                                          # 6 vit nho quanh vanh dia
        ang = math.radians(k * 60 + 30)
        px, py = cc + math.cos(ang) * 306 * 2, cc + math.sin(ang) * 306 * 2
        d.ellipse([px - 11, py - 11, px + 11, py + 11], fill=(120, 90, 38, 255), outline=INK, width=3)
        d.line([px - 7, py + 7, px + 7, py - 7], fill=INK, width=3)
    arr_b = np.asarray(big).astype(np.float32)
    rng = np.random.default_rng(7)
    n = cv2.GaussianBlur(rng.normal(0, 3.2, arr_b.shape[:2]).astype(np.float32), (0, 0), 2.2)
    ys, xs = np.mgrid[0:arr_b.shape[0], 0:arr_b.shape[1]]
    inside = (np.hypot(xs - cc, ys - cc) < (PLATE_R - 6) * 2)
    for c in range(3):
        arr_b[..., c] = np.where(inside, arr_b[..., c] + n, arr_b[..., c])
    back = Image.fromarray(np.clip(arr_b, 0, 255).astype(np.uint8), "RGBA").resize((bw, bh), Image.LANCZOS)
    save(back, "dong_ho_lung")
    const("BackW", bw); const("BackH", bh)
    const("BackCX", 440); const("BackCY", 440); const("PlateR", PLATE_R)


# ------------------------------------------------------------------ banh rang + vet dau mo + kim
def gear_polygon(cx, cy, r, teeth, rot=0.0):
    pts = []
    root = r * 0.84
    for i in range(teeth):
        a0 = rot + 2 * math.pi * i / teeth
        step = 2 * math.pi / teeth
        for frac, rad in ((0.00, root), (0.14, root), (0.26, r), (0.52, r), (0.64, root), (0.82, root)):
            a = a0 + frac * step
            pts.append((cx + math.cos(a) * rad, cy + math.sin(a) * rad))
    return pts


def draw_gear(r, teeth, holes, hub_ratio=0.2, fill=BRASS, rot=0.0, key_notch=False, sup=4):
    size = int(2 * r + 14)
    S = sup
    img = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    c = size * S / 2
    pts = gear_polygon(c, c, r * S, teeth, rot)
    d.polygon(pts, fill=fill, outline=INK)
    d.line(pts + [pts[0]], fill=INK, width=int(2.6 * S), joint="curve")
    # vanh trong + lo
    d.ellipse([c - r * 0.70 * S, c - r * 0.70 * S, c + r * 0.70 * S, c + r * 0.70 * S], outline=BRASS_DARK, width=int(1.6 * S))
    holes_img = Image.new("L", img.size, 255)
    hd = ImageDraw.Draw(holes_img)
    hub = r * hub_ratio
    for k in range(holes):
        ang = rot + 2 * math.pi * k / holes + math.pi / holes
        hx, hy = c + math.cos(ang) * r * 0.46 * S, c + math.sin(ang) * r * 0.46 * S
        hr = r * (0.16 if holes <= 4 else 0.12) * S
        d.ellipse([hx - hr - 2 * S, hy - hr - 2 * S, hx + hr + 2 * S, hy + hr + 2 * S], fill=INK)
        d.ellipse([hx - hr, hy - hr, hx + hr, hy + hr], fill=(0, 0, 0, 0))
        hd.ellipse([hx - hr, hy - hr, hx + hr, hy + hr], fill=0)
    d.ellipse([c - hub * S - 2 * S, c - hub * S - 2 * S, c + hub * S + 2 * S, c + hub * S + 2 * S], fill=INK)
    d.ellipse([c - hub * S, c - hub * S, c + hub * S, c + hub * S], fill=BRASS_DARK)
    d.ellipse([c - hub * 0.45 * S, c - hub * 0.45 * S, c + hub * 0.45 * S, c + hub * 0.45 * S], fill=(0, 0, 0, 0))
    if key_notch:                                                # banh roi: co ranh then chot de nhan ra
        d.rectangle([c - 3 * S, c - hub * S - 9 * S, c + 3 * S, c - hub * S], fill=INK)
    alpha = np.minimum(np.asarray(img.getchannel("A")), np.asarray(holes_img))
    a2 = np.asarray(img).copy()
    a2[..., 3] = alpha
    return Image.fromarray(a2, "RGBA").resize((size, size), Image.LANCZOS)


def draw_imprint(r, teeth):
    size = int(2 * r + 22)
    S = 4
    img = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    c = size * S / 2
    pts = gear_polygon(c, c, r * S, teeth, 0.0)
    d.polygon(pts, fill=(62, 40, 14, 150))
    d.line(pts + [pts[0]], fill=(40, 26, 10, 200), width=int(2.2 * S), joint="curve")
    inner = gear_polygon(c, c, r * 0.9 * S, teeth, 0.0)
    d.line(inner + [inner[0]], fill=(90, 62, 25, 120), width=int(1.4 * S), joint="curve")
    img = img.filter(ImageFilter.GaussianBlur(1.4 * S))
    return img.resize((size, size), Image.LANCZOS)


GEAR_RING_FRAC = 0.72
GEAR_R_FRAC = [0.115 + 0.0155 * k for k in range(9)]
GEAR_TEETH = [9, 10, 12, 13, 15, 16, 18, 19, 21]
GEAR_HOLES = [0, 3, 3, 4, 4, 5, 5, 6, 6]
HUB_R_FRAC = 0.40


def make_gears():
    rp = PLATE_R
    for k in range(9):
        r = GEAR_R_FRAC[k] * rp
        save(draw_gear(r, GEAR_TEETH[k], GEAR_HOLES[k], rot=k * 0.31), "banh_rang_%d" % (k + 1))
        save(draw_imprint(r, GEAR_TEETH[k]), "vet_dau_%d" % (k + 1))
        const("GearR%d" % (k + 1), round(r, 2))
    r10 = HUB_R_FRAC * rp
    save(draw_gear(r10, 30, 5, hub_ratio=0.17, key_notch=True), "banh_rang_10")
    save(draw_imprint(r10, 30), "vet_dau_10")
    const("GearR10", round(r10, 2))
    const("RingR", round(GEAR_RING_FRAC * rp, 2))
    cap = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(cap)
    d.ellipse([6, 6, 58, 58], fill=INK)
    d.ellipse([12, 12, 52, 52], fill=(120, 90, 38, 255))
    d.ellipse([22, 22, 42, 42], fill=(70, 50, 22, 255))
    save(cap, "truc_banh")


def make_hands():
    S = 4
    # kim gio: dai 190, kim phut: dai 285, kim giay: do, dai 300. Anh tro LEN, goc quay = day anh + duoi
    def hand(length, tail, width, name, color, spade):
        h = length + tail + 20
        w = int(width + 24)
        img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        cxp = w * S / 2
        base = (h - tail - 10) * S                              # tam quay (day anh = ngoai cung duoi)
        tip = base - length * S
        if spade:
            pts = [(cxp, tip), (cxp + width * S * 0.55, base - length * S * 0.62), (cxp + width * S * 0.18, base - length * S * 0.55),
                   (cxp + width * S * 0.16, base + tail * S), (cxp - width * S * 0.16, base + tail * S),
                   (cxp - width * S * 0.18, base - length * S * 0.55), (cxp - width * S * 0.55, base - length * S * 0.62)]
        else:
            pts = [(cxp, tip), (cxp + width * S * 0.5, base), (cxp + width * S * 0.4, base + tail * S),
                   (cxp - width * S * 0.4, base + tail * S), (cxp - width * S * 0.5, base)]
        d.polygon(pts, fill=color, outline=INK)
        d.line(pts + [pts[0]], fill=INK, width=int(2.4 * S), joint="curve")
        img = img.resize((w, h), Image.LANCZOS)
        save(img, name)
        const("Hand_%s_W" % name, w); const("Hand_%s_H" % name, h)
        const("Hand_%s_Pivot" % name, round((tail + 10) / h, 4))        # pivot Y chuan hoa (tu day anh len) = tam quay
    hand(190, 34, 30, "kim_gio", (38, 36, 44, 255), True)
    hand(285, 40, 20, "kim_phut", (38, 36, 44, 255), True)
    hand(300, 52, 7, "kim_giay", (178, 40, 36, 255), False)
    cap = Image.new("RGBA", (96, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(cap)
    d.ellipse([6, 6, 90, 90], fill=INK)
    d.ellipse([14, 14, 82, 82], fill=BRASS)
    d.ellipse([34, 34, 62, 62], fill=(70, 50, 22, 255))
    save(cap, "kim_tam")


def make_watch_icon():
    f = Image.open(os.path.join(D, "dong_ho_dong.png")).convert("RGBA")
    cx, cy = const_value("FrontCX"), const_value("FrontCY")
    def place(name, angle_cw, tail_ratio):
        h = Image.open(os.path.join(D, name + ".png")).convert("RGBA")
        piv = const_value("Hand_%s_Pivot" % name)               # tam quay tinh tu day anh
        canvas = Image.new("RGBA", f.size, (0, 0, 0, 0))
        px = (cx - h.width / 2.0, cy - h.height * (1.0 - piv))
        canvas.alpha_composite(h, (int(round(px[0])), int(round(px[1]))))
        canvas = canvas.rotate(-angle_cw, resample=Image.BICUBIC, center=(cx, cy))
        return canvas
    icon = f.copy()
    icon.alpha_composite(place("kim_gio", 10 * 30 + 45 * 0.5, 0))
    icon.alpha_composite(place("kim_phut", 45 * 6, 0))
    cap = Image.open(os.path.join(D, "kim_tam.png")).convert("RGBA")
    icon.alpha_composite(cap, (cx - cap.width // 2, cy - cap.height // 2))
    save(icon, "dong_ho_icon")


def const_value(name):
    for n, v in consts:
        if n == name:
            return v
    raise KeyError(name)


def make_fx():
    S = 4
    n = 14
    size = 300
    img = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    c = size * S / 2
    pts = []
    for i in range(n * 2):
        a = math.pi * i / n
        rad = (size * 0.48 if i % 2 == 0 else size * 0.19) * (1.0 if i % 4 else 0.8) * S
        pts.append((c + math.cos(a) * rad, c + math.sin(a) * rad))
    d.polygon(pts, fill=(255, 222, 120, 255))
    d.line(pts + [pts[0]], fill=INK, width=int(3 * S), joint="curve")
    d.ellipse([c - size * 0.13 * S, c - size * 0.13 * S, c + size * 0.13 * S, c + size * 0.13 * S], fill=(255, 250, 230, 255))
    save(img.resize((size, size), Image.LANCZOS), "fx_no_sung")


# ------------------------------------------------------------------ xuat hang so
def write_layout():
    lines = ["#if UNITY_EDITOR",
             "// TU DONG SINH boi tools/gen_man1914_assets.py - dung sua tay.",
             "public static class Man1914Layout",
             "{"]
    for name, v in consts:
        if isinstance(v, float):
            lines.append("    public const float %s = %sf;" % (name, repr(v)))
        else:
            lines.append("    public const int %s = %d;" % (name, v))
    lines += ["}", "#endif", ""]
    with open(LAYOUT, "w", encoding="utf8", newline="\n") as f:
        f.write("\n".join(lines))
    print("ghi", LAYOUT, len(consts), "hang so")


# ------------------------------------------------------------------ ten sat thu rut sung + bong thoai
def draw_pistol(angle_deg):
    """sung luc ngan 1914 (kieu Browning) huong sang PHAI, quay `angle_deg` (am = ngoc len). Tra ve (anh, toa do ban tay cam trong anh)."""
    S = 4
    w, h = 230, 120
    img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    steel, dark = (66, 68, 78, 255), (42, 43, 52, 255)
    # bao ve cò + bao tay cam (ben duoi, bi ban tay che bot)
    d.polygon([(52 * S, 52 * S), (92 * S, 52 * S), (84 * S, 112 * S), (56 * S, 112 * S)], fill=(96, 62, 38, 255), outline=INK)
    d.line([(52 * S, 52 * S), (92 * S, 52 * S), (84 * S, 112 * S), (56 * S, 112 * S), (52 * S, 52 * S)], fill=INK, width=3 * S)
    d.arc([88 * S, 50 * S, 126 * S, 86 * S], 0, 180, fill=INK, width=3 * S)
    # than sung + nong
    d.rectangle([40 * S, 30 * S, 214 * S, 58 * S], fill=steel, outline=INK, width=3 * S)
    d.rectangle([196 * S, 36 * S, 224 * S, 52 * S], fill=dark, outline=INK, width=3 * S)      # nong sung
    d.line([(60 * S, 38 * S), (190 * S, 38 * S)], fill=(110, 112, 124, 255), width=2 * S)      # vet sang
    d.rectangle([40 * S, 26 * S, 62 * S, 34 * S], fill=dark, outline=INK, width=2 * S)         # bo nhắm
    img = img.resize((w, h), Image.LANCZOS)
    hand_local = (70.0, 70.0)                                                                    # tam ban tay cam (o bao tay)
    rot = img.rotate(-angle_deg, resample=Image.BICUBIC, expand=True, center=hand_local)
    return img, hand_local


def sleeve(draw, p0, p1, w0, w1, color, edge_from_x=0.0):
    """tay ao: hinh thang tu p0 (vai/khuyu, rong w0) toi p1 (co tay, rong w1). Chi ve vien muc o hai canh DAI va chi tu x >= edge_from_x
    (phan nam trong than ao thi khong ve vien, de hoa vao ao)."""
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    L = math.hypot(dx, dy)
    nx, ny = -dy / L, dx / L
    pts = [(p0[0] + nx * w0 / 2, p0[1] + ny * w0 / 2), (p1[0] + nx * w1 / 2, p1[1] + ny * w1 / 2),
           (p1[0] - nx * w1 / 2, p1[1] - ny * w1 / 2), (p0[0] - nx * w0 / 2, p0[1] - ny * w0 / 2)]
    draw.polygon(pts, fill=color)
    t0 = 0.0
    if dx > 1e-6:
        t0 = min(1.0, max(0.0, (edge_from_x - p0[0]) / dx))
    elif edge_from_x < 1e8:
        t0 = 1.0 if edge_from_x > p0[0] else 0.0
    if edge_from_x >= 1e8:
        return
    def lerp(a, b, t): return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
    for (e0, e1) in ((pts[0], pts[1]), (pts[3], pts[2])):
        draw.line([lerp(e0, e1, t0), e1], fill=INK, width=int(4 * 4))


def make_gun_poses():
    base = Image.open(os.path.join(D, "sat_thu_ngang.png")).convert("RGBA")
    W0, H0 = base.size
    PADR = 400
    W, H = W0 + PADR, H0
    a = np.asarray(base).astype(np.float32)
    mask_in = a[..., 3] > 200
    coat = np.median(a[700:800, 130:200][mask_in[700:800, 130:200]], axis=0)[:3]
    coat_t = tuple(int(c) for c in coat) + (255,)
    # 1) xoa tay phai cu (dut tui) bang mau ao -> than ao tron
    arm_poly = np.array([(352, 296), (262, 318), (206, 440), (200, 540), (226, 600), (300, 676), (356, 706), (392, 660), (378, 560), (360, 420)], np.int32)
    m = np.zeros((H0, W0), np.uint8)
    cv2.fillPoly(m, [arm_poly], 255)
    m = np.where(mask_in, m, 0).astype(np.float32)
    m = cv2.GaussianBlur(m, (0, 0), 2.0) / 255.0
    rng = np.random.default_rng(3)
    noise = cv2.GaussianBlur(rng.normal(0, 3.0, (H0, W0)).astype(np.float32), (0, 0), 1.6)
    for c in range(3):
        a[..., c] = a[..., c] * (1 - m) + (coat[c] + noise) * m
    cleaned = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")
    canvas0 = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    canvas0.alpha_composite(cleaned, (0, 0))

    S = 4
    shoulder = (332.0, 340.0)
    SKIN = (214, 170, 140, 255)

    def pose(name, elbow, hand, gun_angle, upper_edge_x, fore_edge_x, fore_w1=78):
        big = canvas0.resize((W * S, H * S), Image.LANCZOS)
        d = ImageDraw.Draw(big)
        # sung (ve truoc, ban tay de len)
        gun, hl = draw_pistol(gun_angle)
        gw = gun.resize((gun.width * S, gun.height * S), Image.LANCZOS)
        # tay ao: vai -> khuyu -> co tay
        sleeve(d, (shoulder[0] * S, shoulder[1] * S), (elbow[0] * S, elbow[1] * S), 96 * S, 84 * S, coat_t, upper_edge_x * S)
        sleeve(d, (elbow[0] * S, elbow[1] * S), (hand[0] * S, hand[1] * S), 84 * S, fore_w1 * S, coat_t, fore_edge_x * S)
        # tren cung: sung + ban tay
        gx = int((hand[0] - hl[0]) * S + (0 if gun_angle == 0 else 0))
        gy = int((hand[1] - hl[1]) * S)
        big.alpha_composite(gw, (max(0, gx), max(0, gy)))
        d = ImageDraw.Draw(big)
        d.line([((hand[0] - 14) * S, (hand[1] - 26) * S), ((hand[0] + 14) * S, (hand[1] + 26) * S)], fill=(225, 220, 205, 255), width=10 * S)   # cổ tay áo sơ mi
        hr = 30
        d.ellipse([(hand[0] - hr) * S, (hand[1] - hr + 2) * S, (hand[0] + hr) * S, (hand[1] + hr + 2) * S], fill=SKIN, outline=INK, width=3 * S)
        d.ellipse([(hand[0] - 8) * S, (hand[1] - 34) * S, (hand[0] + 30) * S, (hand[1] - 8) * S], fill=SKIN, outline=INK, width=3 * S)   # ngon cai
        out = big.resize((W, H), Image.LANCZOS)
        save(out, name)
        return out

    # tu the "ngam": tay duoi thang ra truoc, hoi chech len
    ang = math.radians(-6)
    elbow = (shoulder[0] + 150 * math.cos(ang), shoulder[1] + 150 * math.sin(ang))
    hand = (shoulder[0] + 300 * math.cos(ang), shoulder[1] + 300 * math.sin(ang))
    pose("sat_thu_ngam", elbow, hand, -6, 360.0, 360.0)
    muzzle = (hand[0] + 150, hand[1] - 12)                                                      # dau nong sung trong anh (gan dung)
    const("W_ngam", W); const("H_ngam", H)
    const("Pivot_ngam", round(feet_pivot(base) * W0 / W, 4))
    const("MuzzleX", int(muzzle[0])); const("MuzzleY", int(muzzle[1]))
    # tu the "rut": khuyu tay gap, ban tay o truoc nguc keo sung ra khoi ao
    elbow2 = (shoulder[0] + 18, shoulder[1] + 150)
    hand2 = (elbow2[0] + 112, elbow2[1] - 84)
    pose("sat_thu_rut", elbow2, hand2, -38, 1e9, 394.0)
    const("W_rut", W); const("H_rut", H); const("Pivot_rut", round(feet_pivot(base) * W0 / W, 4))


def make_bubble():
    """khung bong thoai 9-slice (bo goc 30, vien muc) + duoi chi xuong dau nguoi noi."""
    S = 4
    n = 96
    img = Image.new("RGBA", (n * S, n * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([3 * S, 3 * S, (n - 3) * S, (n - 3) * S], radius=30 * S, fill=INK)
    d.rounded_rectangle([7 * S, 7 * S, (n - 7) * S, (n - 7) * S], radius=27 * S, fill=(246, 240, 224, 255))
    save(img.resize((n, n), Image.LANCZOS), "bong_noi")
    t = Image.new("RGBA", (48 * S, 34 * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(t)
    d.polygon([(2 * S, 0), (46 * S, 0), (24 * S, 32 * S)], fill=INK)
    d.polygon([(9 * S, 0), (39 * S, 0), (24 * S, 24 * S)], fill=(246, 240, 224, 255))
    save(t.resize((48, 34), Image.LANCZOS), "bong_noi_duoi")


def clean_background():
    """nen_1914.png con ngoi sao watermark cua Gemini o goc duoi phai -> luu ban sach nen_1914_sach.png (giu nguyen anh goc)."""
    im = cv2.imread(os.path.join(D, "nen_1914 (2).png"), cv2.IMREAD_COLOR)   # nen da lat trai-phai (ND)
    reg = im[1330:1500, 2540:2740]
    lum = reg.astype(np.int32).sum(axis=2) / 3.0
    mask = np.zeros(im.shape[:2], np.uint8)
    sel = (lum > np.median(lum) + 20)
    mask[1330:1500, 2540:2740] = sel.astype(np.uint8) * 255
    mask = cv2.dilate(mask, np.ones((5, 5), np.uint8))
    out = cv2.inpaint(im, mask, 4, cv2.INPAINT_TELEA)
    cv2.imwrite(os.path.join(D, "nen_1914_sach.png"), out)
    print("   nen_1914_sach", out.shape[1], out.shape[0])


def main():
    print("nen"); clean_background()
    print("nhan vat"); make_people()
    print("sat thu"); make_assassin()
    print("xe"); make_car()
    print("dong ho"); make_watch()
    print("banh rang"); make_gears()
    print("kim"); make_hands(); make_watch_icon()
    print("fx"); make_fx()
    print("sat thu rut sung"); make_gun_poses()
    print("bong thoai"); make_bubble()
    write_layout()


if __name__ == "__main__":
    main()
