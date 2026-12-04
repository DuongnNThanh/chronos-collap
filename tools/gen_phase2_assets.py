"""Hinh + du lieu cho Phase 2 (phong trai: ken buom, mau, dau den, cuoi cung la Sudoku).
Chay: python tools/gen_phase2_assets.py
  - tach nen xanh la cua ken_buom.png (4 trang thai) va canh_tay_nen_xanh.png
  - tach mach mau xanh khoi canh_tay_zoom.png (de bam / chay mau)
  - ve vat nho: dao mo, ong thuy tinh (rong/co mau), binh rong / binh dau den, dau den trong binh, giot, vung bam...
  - sinh bai Sudoku (nhieu o trong, nghiem duy nhat) -> Assets/Scripts/man_1/SudokuData.cs
Ket qua vao Assets/Sprites/man_1/phong_trai/. Xem docs/Man1_BangDieuTra_ThietKe.md (Phase 2).
"""
import os, sys, re, hashlib, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
import gen_2d_fever_props as F
from gen_2d_fever_props import S, INK, canvas, finish, circle, ink, fill, grunge, weather, pad

ROOT = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap"
D = os.path.join(ROOT, "Assets", "Sprites", "man_1", "phong_trai")
TEMPLATE_META = os.path.join(ROOT, "Assets", "Sprites", "man_1", "chem_flame.png.meta")


def save(name, im):
    path = os.path.join(D, name + ".png")
    im.save(path)
    mp = path + ".meta"
    if not os.path.exists(mp):
        g = hashlib.md5(("chronos-phase2-" + name).encode()).hexdigest()
        tpl = open(TEMPLATE_META, encoding="utf8").read()
        open(mp, "w", encoding="utf8").write(re.sub(r"guid: \w+", "guid: " + g, tpl, count=1))
    print("  ", name, im.size)


# ============================================================== tach nen xanh la
def key_green(img):
    a = np.asarray(img.convert("RGB")).astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    gd = g - np.maximum(r, b)
    alpha = np.clip(1.0 - (gd - 25.0) / 85.0, 0.0, 1.0)
    g2 = np.where(alpha < 1.0, np.minimum(g, np.maximum(r, b)), g)       # bo vien xanh o mep
    return np.dstack([r, g2, b, alpha * 255.0]).astype(np.uint8)


def crop_alpha(arr, pad_px=6, thr=24):
    ys, xs = np.where(arr[..., 3] > thr)
    x0, x1, y0, y1 = max(xs.min() - pad_px, 0), min(xs.max() + pad_px + 1, arr.shape[1]), max(ys.min() - pad_px, 0), min(ys.max() + pad_px + 1, arr.shape[0])
    return arr[y0:y1, x0:x1]


LAYOUT = {}   # hang so ghi ra Assets/Editor/Phase2Layout.cs


def cut_sheets():
    """Tach 4 trang thai ken (luoi 2x2), CAN CHINH chong khop (gia sat + than ken) bang phase correlation,
    roi cat chung mot khung de ca 4 anh cung kich thuoc va cung vi tri gia sat -> doi trang thai khong bi nhay."""
    import cv2
    sheet = key_green(Image.open(os.path.join(D, "ken_buom.png")))
    quads = [(0, 0), (896, 0), (0, 1200), (896, 1200)]
    subs = [sheet[qy:qy + 1200, qx:qx + 896] for qx, qy in quads]

    def region(sub):
        a = (sub[..., 3] > 128).astype(np.float32)
        m = np.zeros_like(a); m[620:1200] = a[620:1200]
        return cv2.GaussianBlur(m, (0, 0), 3)

    ref = region(subs[0]); win = cv2.createHanningWindow((896, 1200), cv2.CV_32F)
    shifts = [(0, 0)]
    for k in (1, 2, 3):
        (dx, dy), _ = cv2.phaseCorrelate(ref, region(subs[k]), win)
        shifts.append((int(round(dx)), int(round(dy))))
    PADC = 60
    aligned = []
    for k, sub in enumerate(subs):
        cv = np.zeros((1200 + 2 * PADC, 896 + 2 * PADC, 4), np.uint8)
        dx, dy = shifts[k]
        x0, y0 = PADC - dx, PADC - dy
        cv[y0:y0 + 1200, x0:x0 + 896] = sub
        aligned.append(cv)
    ys_all, xs_all = [], []
    for cv in aligned:
        ys, xs = np.where(cv[..., 3] > 24); ys_all += [ys.min(), ys.max()]; xs_all += [xs.min(), xs.max()]
    cx0, cx1, cy0, cy1 = max(min(xs_all) - 6, 0), max(xs_all) + 7, max(min(ys_all) - 6, 0), max(ys_all) + 7
    names = ["ken_1_kin", "ken_2_nut", "ken_3_buom", "ken_4_roi"]
    for k, cv in enumerate(aligned):
        save(names[k], Image.fromarray(cv[cy0:cy1, cx0:cx1], "RGBA"))
    W, H = cx1 - cx0, cy1 - cy0
    # giá sắt (anchor) lấy từ trạng thái 1: tâm ngang của chân giá + đáy chân giá
    sub = aligned[0].astype(int)
    r, g, b, a = sub[..., 0], sub[..., 1], sub[..., 2], sub[..., 3]
    iron = (a > 200) & (np.maximum(np.maximum(r, g), b) < 95) & ((b - r) > 3)
    ys, xs = np.where(iron); sel = ys > PADC + 700
    anchor_x = (xs[sel].min() + xs[sel].max()) / 2 - cx0
    anchor_y = ys[sel].max() - cy0
    ys2, xs2 = np.where(aligned[0][..., 3] > 60); top = ys2.min()
    tip_x = xs2[ys2 <= top + 4].mean() - cx0; tip_y = top - cy0
    LAYOUT.update(CocoonW=W, CocoonH=H, AnchorX=anchor_x, AnchorY=anchor_y, TipX=tip_x, TipY=tip_y)
    print("      ken: %dx%d  chan gia sat (%.0f,%.0f)  mui to (%.0f,%.0f)  dich can chinh %s" % (W, H, anchor_x, anchor_y, tip_x, tip_y, shifts))
    arm = key_green(Image.open(os.path.join(D, "canh_tay_nen_xanh.png")))
    c = crop_alpha(arm)
    save("canh_tay_gio", Image.fromarray(c, "RGBA"))
    LAYOUT.update(ArmW=c.shape[1], ArmH=c.shape[0])


def cut_vein():
    z = np.asarray(Image.open(os.path.join(D, "canh_tay_zoom.png")).convert("RGB")).astype(np.float32)
    zr, zg, zb = z[..., 0], z[..., 1], z[..., 2]
    vein = (((zg - zr) > 35) & ((zb - zr) > 35)).astype(np.uint8) * 255
    import cv2
    vein = cv2.morphologyEx(vein, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
    vein = cv2.dilate(vein, np.ones((5, 5), np.uint8))
    ys, xs = np.where(vein > 0)
    x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
    soft = cv2.GaussianBlur(vein, (0, 0), 1.5)[y0:y1, x0:x1]
    out = np.dstack([np.full(soft.shape, 255, np.uint8)] * 3 + [soft])
    save("canh_tay_mach", Image.fromarray(out, "RGBA"))
    LAYOUT.update(VeinX0=int(x0), VeinY0=int(y0), VeinX1=int(x1), VeinY1=int(y1))
    print("      canh_tay_mach: bbox trong anh 2752x1536 = (%d,%d)-(%d,%d)" % (x0, y0, x1, y1))


# ============================================================== vat nho (net 2D phang, mau xam tim / dong / do sam)
GLASS_T = (200, 214, 216, 120)
BLOOD, BLOOD_D = (176, 26, 30, 255), (128, 18, 24, 255)
OIL, OIL_L = (24, 22, 28, 255), (62, 58, 70, 255)
CORK = (160, 112, 70, 255)


def scalpel():
    W, H = 300, 90
    im = canvas(W, H); d = ImageDraw.Draw(im)
    handle = [(12, 40), (150, 32), (150, 62), (12, 66)]
    fill(d, handle, (58, 48, 44, 255), 0.6); ink(d, handle, 4, amp=0.6)
    for x in (34, 54, 74, 94):
        ink(d, [(x, 38), (x, 62)], 2, closed=False, amp=0.3)
    collar = [(150, 28), (172, 26), (172, 66), (150, 66)]
    fill(d, collar, (150, 152, 156, 255), 0.4); ink(d, collar, 4, amp=0.4)
    blade = [(172, 34), (246, 34), (296, 62), (250, 62), (172, 58)]
    fill(d, blade, (212, 216, 220, 255), 0.5); ink(d, blade, 4, amp=0.5)
    ink(d, [(184, 42), (240, 42)], 2, closed=False, amp=0.3)
    return finish(im, W, H)


def tube(blood_fraction=0.0):
    W, H = 340, 72
    im = canvas(W, H); d = ImageDraw.Draw(im)
    body = [(18, 16), (322, 16), (322, 54), (18, 54)]
    if blood_fraction > 0:
        x1 = 22 + (296 * blood_fraction)
        liq = [(22, 22), (x1, 22), (x1, 50), (22, 50)]
        fill(d, liq, BLOOD, 0.4)
        fill(d, [(22, 38), (x1, 38), (x1, 50), (22, 50)], BLOOD_D, 0.3)
    glass = Image.new("RGBA", im.size, (0, 0, 0, 0)); g = ImageDraw.Draw(glass)
    fill(g, body, GLASS_T, 0.3)
    im.alpha_composite(glass); d = ImageDraw.Draw(im)
    ink(d, body, 4, amp=0.5)
    ink(d, [(30, 24), (310, 24)], 3, closed=False, amp=0.3)
    d.line([(40 * S, 28 * S), (160 * S, 28 * S)], fill=(240, 246, 244, 200), width=3 * S)
    for x in range(60, 300, 40):
        ink(d, [(x, 46), (x, 52)], 2, closed=False, amp=0.2)
    return finish(im, W, H)


BLOOD_JAR, BLOOD_JAR_D, BLOOD_JAR_L = (196, 10, 18, 255), (120, 4, 10, 255), (236, 58, 58, 255)   # do dam, ro rang cho lo mau


def flask(oil=False, blood=False):
    W, H = 200, 250
    im = canvas(W, H); d = ImageDraw.Draw(im)
    neck = [(82, 44), (118, 44), (118, 100), (82, 100)]
    body = [(82, 98), (118, 98), (158, 140), (164, 190), (146, 226), (100, 238), (54, 226), (36, 190), (42, 140)]
    if oil:
        liq = [(40, 168), (160, 168), (164, 192), (146, 226), (100, 238), (54, 226), (36, 192)]
        fill(d, liq, OIL, 0.4)
        fill(d, [(40, 168), (160, 168), (162, 178), (38, 178)], OIL_L, 0.3)
    glass = Image.new("RGBA", im.size, (0, 0, 0, 0)); g = ImageDraw.Draw(glass)
    fill(g, neck, GLASS_T, 0.3); fill(g, body, GLASS_T, 0.4)
    im.alpha_composite(glass); d = ImageDraw.Draw(im)
    if blood:
        # mau ve SAU lop kinh de giu mau do dam (khong bi kinh lam nhat), day gan 3/4 lo
        liq = [(48, 134), (152, 134), (161, 168), (163, 192), (146, 226), (100, 238), (54, 226), (37, 192), (39, 168)]
        fill(d, liq, BLOOD_JAR, 0.4)
        fill(d, [(37, 196), (163, 196), (146, 226), (100, 238), (54, 226)], BLOOD_JAR_D, 0.4)
        fill(d, [(48, 134), (152, 134), (155, 146), (45, 146)], BLOOD_JAR_L, 0.3)
    ink(d, [(82, 100), (82, 44), (118, 44), (118, 100)], 4, closed=False, amp=0.4)
    ink(d, [(82, 98), (42, 140), (36, 190), (54, 226), (100, 238), (146, 226), (164, 190), (158, 140), (118, 98)], 4, closed=False, amp=0.6)
    cork = [(78, 22), (122, 22), (118, 48), (82, 48)]
    fill(d, cork, CORK, 0.3); ink(d, cork, 4, amp=0.4)
    d.line([(60 * S, 130 * S), (54 * S, 180 * S)], fill=(240, 246, 244, 190), width=4 * S)
    return finish(im, W, H)


def liquid(w, h, round_top=True):
    im = canvas(w, h); d = ImageDraw.Draw(im)
    body = [(2, 12), (w - 2, 12), (w - 2, h - 2), (2, h - 2)]
    fill(d, body, OIL, 0.3)
    fill(d, [(14, 20), (28, 20), (28, h - 8), (14, h - 8)], OIL_L, 0.3)
    top = [(2, 4), (w - 2, 4), (w - 2, 22), (2, 22)]
    d.ellipse([2 * S, 2 * S, (w - 2) * S, 24 * S], fill=(46, 42, 52, 255), outline=INK, width=3 * S)
    return finish(im, w, h)


def drop():
    W, H = 40, 56
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.polygon([(20 * S, 2 * S), (35 * S, 34 * S), (32 * S, 46 * S), (20 * S, 54 * S), (8 * S, 46 * S), (5 * S, 34 * S)], fill=(255, 255, 255, 255))
    return im.resize((W, H), Image.LANCZOS)


def pool():
    W, H = 280, 90
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([8 * S, 14 * S, (W - 8) * S, (H - 10) * S], fill=BLOOD)
    d.ellipse([40 * S, 22 * S, 120 * S, 44 * S], fill=(210, 60, 56, 255))
    return im.resize((W, H), Image.LANCZOS)


def red_button():
    W = 220
    im = canvas(W, W); d = ImageDraw.Draw(im)
    circle(d, 110, 110, 104, (170, 132, 66, 255), INK, 6)
    circle(d, 110, 110, 80, (122, 92, 44, 255), INK, 4)
    circle(d, 110, 110, 62, (200, 34, 30, 255), INK, 5)
    d.pieslice([(110 - 52) * S, (110 - 52) * S, (110 + 52) * S, (110 + 52) * S], -40, 100, fill=(150, 22, 22, 255))
    circle(d, 90, 88, 14, (246, 150, 130, 255))
    return finish(im, W, W)


def hotspots():
    r = Image.new("RGBA", (128, 128), (0, 0, 0, 0)); ImageDraw.Draw(r).rounded_rectangle([0, 0, 127, 127], radius=26, fill=(255, 255, 255, 255))
    c = Image.new("RGBA", (128 * 4, 128 * 4), (0, 0, 0, 0)); ImageDraw.Draw(c).ellipse([0, 0, 511, 511], fill=(255, 255, 255, 255))
    save("hotspot_rect", r); save("hotspot_circle", c.resize((128, 128), Image.LANCZOS))


def darkness():
    """Lop toi phu ca phong trai (2752x1536): gan nhu den (alpha ~0.94), chi co lo sang mem quanh o cam Loi Nang Luong."""
    W, H, cx, cy = 2752, 1536, 1760, 823
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    t = np.clip((np.hypot(x - cx, y - cy) - 190.0) / 190.0, 0.0, 1.0)
    t = t * t * (3.0 - 2.0 * t)
    arr = np.zeros((H, W, 4), np.uint8)
    arr[..., 0], arr[..., 1], arr[..., 2] = 6, 5, 12
    arr[..., 3] = (t * 0.94 * 255).astype(np.uint8)
    return Image.fromarray(arr, "RGBA")


def items():
    save("phong_trai_toi", darkness())
    save("dao_mo", pad(grunge(weather(scalpel(), 2, 2, seed=41), ao=0.15, grain=0.06, seed=41), 10))
    # (da bo ong thuy tinh / ong mau: mau va dau den deu hung bang cung mot lo)
    save("binh_rong", pad(grunge(weather(flask(False), 2, 2, seed=44), ao=0.12, grain=0.05, seed=44), 10))
    save("binh_mau", pad(grunge(weather(flask(blood=True), 2, 2, seed=47), ao=0.12, grain=0.05, seed=47), 10))
    save("binh_dau_den", pad(grunge(weather(flask(True), 2, 2, seed=45), ao=0.12, grain=0.05, seed=45), 10))
    save("dau_den_day", liquid(178, 465))
    save("dau_den_ong", liquid(70, 360))
    save("fx_giot", drop())
    save("mau_vung", pool())
    save("btn_kich_hoat", pad(grunge(weather(red_button(), 0, 0, seed=46), ao=0.1, grain=0.04, seed=46), 8))
    hotspots()


# ============================================================== Sudoku (nghiem duy nhat, nhieu o trong)
def _cands(g, r, c):
    used = set(g[r][i] for i in range(9)) | set(g[i][c] for i in range(9))
    br, bc = r // 3 * 3, c // 3 * 3
    used |= set(g[br + i][bc + j] for i in range(3) for j in range(3))
    return [v for v in range(1, 10) if v not in used]


def _solve(g, rng=None, limit=1):
    """Dem nghiem (toi da limit). Neu rng co thi thu cac gia tri theo thu tu ngau nhien (de sinh nghiem day)."""
    best, bc = None, None
    for r in range(9):
        for c in range(9):
            if g[r][c] == 0:
                cs = _cands(g, r, c)
                if best is None or len(cs) < len(bc):
                    best, bc = (r, c), cs
                    if len(cs) == 0: return 0
    if best is None: return 1
    r, c = best
    if rng: rng.shuffle(bc)
    n = 0
    for v in bc:
        g[r][c] = v
        n += _solve(g, rng, limit - n)
        g[r][c] = 0
        if n >= limit: break
    return n


# Vi du cho nguoi chua choi Sudoku (ND yeu cau 2026-12-01): mot HANG, mot COT va mot O 3x3 hien du 9 so, khong bao gio de trong
FULL_ROW, FULL_COL, FULL_BOX = 0, 0, (3, 3)           # hang tren cung, cot trai cung, o 3x3 chinh giua (tach rieng hang/cot)
CODE_NEED = {1: 3, 4: 2, 2: 1, 8: 1, 6: 1, 9: 1}      # chuoi 10:40 28/06/1914 can bao nhieu o trong chua moi chu so


def keep_cells():
    k = set((FULL_ROW, c) for c in range(9)) | set((r, FULL_COL) for r in range(9))
    k |= set((FULL_BOX[0] + i, FULL_BOX[1] + j) for i in range(3) for j in range(3))
    return k


def make_sudoku(seed=1914, target_blanks=44, keep=frozenset()):
    rng = random.Random(seed)
    sol = [[0] * 9 for _ in range(9)]
    # sinh luoi day: dien ngau nhien roi giai
    first = list(range(1, 10)); rng.shuffle(first); sol[0] = first
    g = [row[:] for row in sol]
    def fill_full(g):
        for r in range(9):
            for c in range(9):
                if g[r][c] == 0:
                    cs = _cands(g, r, c); rng.shuffle(cs)
                    for v in cs:
                        g[r][c] = v
                        if fill_full(g): return True
                        g[r][c] = 0
                    return False
        return True
    assert fill_full(g)
    sol = [row[:] for row in g]
    cells = [(r, c) for r in range(9) for c in range(9) if (r, c) not in keep]; rng.shuffle(cells)
    puz = [row[:] for row in sol]; blanks = 0
    for (r, c) in cells:
        if blanks >= target_blanks: break
        keep = puz[r][c]; puz[r][c] = 0
        test = [row[:] for row in puz]
        if _solve(test, None, 2) != 1: puz[r][c] = keep
        else: blanks += 1
    return puz, sol, blanks


def code_ok(puz, sol):
    have = {}
    for r in range(9):
        for c in range(9):
            if puz[r][c] == 0: have[sol[r][c]] = have.get(sol[r][c], 0) + 1
    return all(have.get(d, 0) >= n for d, n in CODE_NEED.items())


def write_sudoku():
    keep = frozenset(keep_cells())
    best = None
    for seed in range(1914, 1914 + 400):           # thu nhieu luoi, lay bai nhieu o trong nhat ma van du chu so cho chuoi ma
        puz, sol, blanks = make_sudoku(seed, 44, keep)
        if code_ok(puz, sol) and (best is None or blanks > best[2]): best = (puz, sol, blanks)
        if best and best[2] >= 44: break
    puz, sol, blanks = best
    assert all(puz[r][c] != 0 for (r, c) in keep)
    t = [row[:] for row in puz]; assert _solve(t, None, 2) == 1
    flat = lambda m: ", ".join(str(v) for row in m for v in row)
    cs = '''// SINH TU DONG boi tools/gen_phase2_assets.py - dung sua tay. Sudoku 9x9 (0 = o trong), nghiem duy nhat, %d o trong.
public static class SudokuData
{
    public static readonly int[] Puzzle = { %s };
    public static readonly int[] Solution = { %s };
}
''' % (blanks, flat(puz), flat(sol))
    open(os.path.join(ROOT, "Assets", "Scripts", "man_1", "SudokuData.cs"), "w", encoding="utf8").write(cs)
    print("   Sudoku: %d o trong / 81" % blanks)


if __name__ == "__main__":
    os.makedirs(D, exist_ok=True)
    cut_sheets()
    cut_vein()
    items()
    write_sudoku()
    NL = chr(10)
    body = NL.join("    public const float %s = %.1ff;" % (k, v) for k, v in LAYOUT.items())
    head = "#if UNITY_EDITOR" + NL + "// SINH TU DONG boi tools/gen_phase2_assets.py - dung sua tay." + NL + "public static class Phase2Layout" + NL + "{" + NL
    open(os.path.join(ROOT, "Assets", "Editor", "Phase2Layout.cs"), "w", encoding="utf8").write(head + body + NL + "}" + NL + "#endif" + NL)
    print("   Phase2Layout.cs:", LAYOUT)
