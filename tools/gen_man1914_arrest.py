"""Phase 3 (Sarajevo 1914) - canh BAT GIU sau phat sung: ve them bang Python tu cac sprite da cat san.
Doc : Assets/Sprites/man_1/man_1914/{sat_thu_ngang,canh_sat}.png  (do tools/gen_man1914_assets.py tao)
Ghi : sat_thu_bi_bat.png (sat thu bi be quat 2 tay ra sau lung), canh_sat_bat.png (canh sat vuon tay tum),
      sung_roi.png (khau sung roi xuong dat) + Assets/Editor/Man1914ArrestLayout.cs (pivot, kich thuoc)
Chay : python tools/gen_man1914_arrest.py
"""
import os, sys, math
import numpy as np
import cv2
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_man1914_assets as g          # dung lai: D, INK, save, sleeve, draw_pistol, feet_pivot (chi import, khong chay main)

D = g.D
INK = g.INK
SKIN = (214, 170, 140, 255)
CUFF = (225, 220, 205, 255)
LAYOUT = os.path.join(g.ROOT, "Assets", "Editor", "Man1914ArrestLayout.cs")
consts = []


def fill_region(a, poly, color, mask_in):
    """to lai vung `poly` (chi phan nam trong hinh) bang mau `color` co chut nhieu, vien mem."""
    H0, W0 = a.shape[:2]
    m = np.zeros((H0, W0), np.uint8)
    cv2.fillPoly(m, [np.array(poly, np.int32)], 255)
    m = np.where(mask_in, m, 0).astype(np.float32)
    m = cv2.GaussianBlur(m, (0, 0), 2.0) / 255.0
    rng = np.random.default_rng(7)
    noise = cv2.GaussianBlur(rng.normal(0, 3.0, (H0, W0)).astype(np.float32), (0, 0), 1.6)
    for c in range(3):
        a[..., c] = a[..., c] * (1 - m) + (color[c] + noise) * m


def hand(d, p, r, S):
    d.ellipse([(p[0] - r) * S, (p[1] - r) * S, (p[0] + r) * S, (p[1] + r) * S], fill=SKIN, outline=INK, width=3 * S)


def cuff_line(d, p, ang, S, half=24):
    dx, dy = math.cos(ang) * half, math.sin(ang) * half
    d.line([((p[0] - dx) * S, (p[1] - dy) * S), ((p[0] + dx) * S, (p[1] + dy) * S)], fill=CUFF, width=10 * S)


# ------------------------------------------------------------------ sat thu: 2 tay bi be quat ra sau lung
def cut_right_of(a, edge):
    """lam trong suot moi pixel ben PHAI duong `edge` [(y, x), ...] (noi suy theo y)."""
    H0, W0 = a.shape[:2]
    for (y0, x0), (y1, x1) in zip(edge, edge[1:]):
        for y in range(y0, min(y1, H0 - 1) + 1):
            x = int(x0 + (x1 - x0) * (y - y0) / max(1, (y1 - y0)))
            a[y, x:, 3] = 0


def make_assassin_arrested():
    base = Image.open(os.path.join(D, "sat_thu_ngang.png")).convert("RGBA")
    W0, H0 = base.size
    a = np.asarray(base).astype(np.float32)
    mask_in = a[..., 3] > 200
    coat = np.median(a[700:800, 130:200][mask_in[700:800, 130:200]], axis=0)[:3]
    coat_t = tuple(int(c) for c in coat) + (255,)
    # xoa tay gan (dut tui ben phai anh) - cung vung voi make_gun_poses, roi cat bo phan canh tay nho ra ngoai than ao
    fill_region(a, [(352, 296), (262, 318), (206, 440), (200, 540), (226, 600), (300, 676), (356, 706), (392, 660), (378, 560), (360, 420)],
                coat, mask_in)
    edge = [(310, 352), (400, 360), (500, 366), (600, 378), (680, 400), (720, 414)]
    cut_right_of(a, edge)
    S = 4
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").resize((W0 * S, H0 * S), Image.LANCZOS)
    d = ImageDraw.Draw(img)
    d.line([(x * S, y * S) for (y, x) in edge], fill=INK, width=5 * S, joint="curve")          # vien moi cua mep than ao
    # tay xa (ben trai anh): khuyu dang o (40,515) -> cang tay keo vao giua lung
    far_elbow, far_wrist = (44.0, 516.0), (172.0, 598.0)
    g.sleeve(d, (far_elbow[0] * S, far_elbow[1] * S), (far_wrist[0] * S, far_wrist[1] * S), 80 * S, 66 * S, coat_t, (far_elbow[0] + 26) * S)
    cuff_line(d, far_wrist, math.radians(-57), S, 22)
    hand(d, (far_wrist[0] + 16, far_wrist[1] + 10), 23, S)
    # tay gan: vai -> khuyu (sat suon, hoi lui ra sau) -> co tay ve giua lung, de len tay xa
    shoulder, elbow, wrist = (316.0, 326.0), (350.0, 540.0), (222.0, 612.0)
    g.sleeve(d, (shoulder[0] * S, shoulder[1] * S), (elbow[0] * S, elbow[1] * S), 92 * S, 84 * S, coat_t, -1e9)
    d.ellipse([(elbow[0] - 42) * S, (elbow[1] - 42) * S, (elbow[0] + 42) * S, (elbow[1] + 42) * S], fill=coat_t)
    d.arc([(elbow[0] - 42) * S, (elbow[1] - 42) * S, (elbow[0] + 42) * S, (elbow[1] + 42) * S], -80, 100, fill=INK, width=4 * S)
    g.sleeve(d, (elbow[0] * S, elbow[1] * S), (wrist[0] * S, wrist[1] * S), 84 * S, 70 * S, coat_t, -1e9)
    d.ellipse([(shoulder[0] - 44) * S, (shoulder[1] - 30) * S, (shoulder[0] + 44) * S, (shoulder[1] + 40) * S], fill=coat_t)   # vai tron, phu goc nhon
    d.arc([(shoulder[0] - 44) * S, (shoulder[1] - 30) * S, (shoulder[0] + 44) * S, (shoulder[1] + 40) * S], -70, 20, fill=INK, width=4 * S)
    cuff_line(d, wrist, math.radians(62), S, 22)
    hand(d, (wrist[0] - 14, wrist[1] + 12), 24, S)
    out = img.resize((W0, H0), Image.LANCZOS)
    g.save(out, "sat_thu_bi_bat")
    consts.append(("W_bibat", W0)); consts.append(("H_bibat", H0))
    consts.append(("Pivot_bibat", round(g.feet_pivot(base), 4)))
    consts.append(("WristsX", int((wrist[0] + far_wrist[0]) / 2))); consts.append(("WristsY", int((wrist[1] + far_wrist[1]) / 2 + 14)))


# ------------------------------------------------------------------ canh sat: tay gan vuon thang ra truoc (sang phai) de tum
def make_police_grab():
    base = Image.open(os.path.join(D, "canh_sat.png")).convert("RGBA")
    W0, H0 = base.size
    PADR = 260
    W = W0 + PADR
    a = np.asarray(base).astype(np.float32)
    mask_in = a[..., 3] > 200
    uni = np.median(a[300:400, 90:160][mask_in[300:400, 90:160]], axis=0)[:3]
    uni_t = tuple(int(c) for c in uni) + (255,)

    # mep phai cua than ao (giua than va canh tay gan) theo y; ben phai duong nay la canh tay -> xoa trong suot
    edge = [(262, 262), (300, 262), (420, 262), (560, 266), (610, 270), (700, 270), (720, 269)]

    def edge_x(y):
        for (y0, x0), (y1, x1) in zip(edge, edge[1:]):
            if y0 <= y <= y1:
                return x0 + (x1 - x0) * (y - y0) / (y1 - y0)
        return None
    cut = np.zeros((H0, W0), bool)
    for y in range(edge[0][0], edge[-1][0] + 1):
        x = int(edge_x(y))
        cut[y, x:] = True
    a[..., 3] = np.where(cut, 0, a[..., 3])
    S = 4
    big = Image.new("RGBA", (W * S, H0 * S), (0, 0, 0, 0))
    body = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").resize((W0 * S, H0 * S), Image.LANCZOS)
    big.alpha_composite(body, (0, 0))
    d = ImageDraw.Draw(big)
    # vien moi cho mep than ao vua bi cat
    d.line([(x * S, y * S) for (y, x) in edge if y <= 700], fill=INK, width=5 * S, joint="curve")
    # canh tay vuon ra phia truoc, hoi chuc xuong (tum lay vai/tay ke kia)
    shoulder, elbow, wrist = (248.0, 262.0), (372.0, 322.0), (500.0, 362.0)
    g.sleeve(d, (shoulder[0] * S, shoulder[1] * S), (elbow[0] * S, elbow[1] * S), 74 * S, 66 * S, uni_t, -1e9)
    d.ellipse([(elbow[0] - 33) * S, (elbow[1] - 33) * S, (elbow[0] + 33) * S, (elbow[1] + 33) * S], fill=uni_t)
    g.sleeve(d, (elbow[0] * S, elbow[1] * S), (wrist[0] * S, wrist[1] * S), 66 * S, 58 * S, uni_t, elbow[0] * S - 40 * S)
    # mang ao (co tay ao dong phuc sam mau) + ban tay nam
    ang = math.atan2(wrist[1] - elbow[1], wrist[0] - elbow[0]) + math.pi / 2
    dx, dy = math.cos(ang) * 31, math.sin(ang) * 31
    d.line([((wrist[0] - 8 + dx) * S, (wrist[1] - 3 + dy) * S), ((wrist[0] - 8 - dx) * S, (wrist[1] - 3 - dy) * S)], fill=(40, 46, 58, 255), width=14 * S)
    d.ellipse([(wrist[0] + 4) * S, (wrist[1] - 24) * S, (wrist[0] + 56) * S, (wrist[1] + 26) * S], fill=SKIN, outline=INK, width=3 * S)
    d.arc([(wrist[0] + 14) * S, (wrist[1] - 10) * S, (wrist[0] + 50) * S, (wrist[1] + 20) * S], 200, 340, fill=INK, width=2 * S)   # ngon tay quap lai
    out = big.resize((W, H0), Image.LANCZOS)
    g.save(out, "canh_sat_bat")
    consts.append(("W_csbat", W)); consts.append(("H_csbat", H0))
    consts.append(("Pivot_csbat", round(g.feet_pivot(base) * W0 / W, 4)))
    consts.append(("GripX", int(wrist[0] + 30))); consts.append(("GripY", int(wrist[1])))


def make_dropped_gun():
    gun, _ = g.draw_pistol(0)
    a = np.asarray(gun)
    ys, xs = np.where(a[..., 3] > 10)
    gun = gun.crop((xs.min() - 2, ys.min() - 2, xs.max() + 3, ys.max() + 3))
    g.save(gun, "sung_roi")


def write_layout():
    lines = ["#if UNITY_EDITOR", "// TU DONG SINH boi tools/gen_man1914_arrest.py - dung sua tay.", "public static class Man1914ArrestLayout", "{"]
    for name, v in consts:
        lines.append(("    public const float %s = %sf;" % (name, repr(v))) if isinstance(v, float) else ("    public const int %s = %d;" % (name, v)))
    lines += ["}", "#endif", ""]
    with open(LAYOUT, "w", encoding="utf8", newline="\n") as f:
        f.write("\n".join(lines))
    print("ghi", LAYOUT, len(consts), "hang so")


if __name__ == "__main__":
    make_assassin_arrested()
    make_police_grab()
    make_dropped_gun()
    write_layout()
