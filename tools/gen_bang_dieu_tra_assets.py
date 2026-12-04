"""Hinh cho cau do Bang dieu tra (Man 1, phong chinh): ghim giua bao, 3 ky vat de treo len bang (co soi day treo), Loi Nang Luong + vang sang.
Chay: python tools/gen_bang_dieu_tra_assets.py   (ghi vao Assets/Sprites/man_1 + tao .meta)
Xem docs/Man1_BangDieuTra_ThietKe.md
"""
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(__file__))
import gen_2d_fever_props as F
from gen_2d_fever_props import S, INK, canvas, finish, circle, ink, fill, grunge, weather, pad, put
from install_2d import P, trim

D = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap\Assets\Sprites\man_1"
RED, RED_D, RED_L = (176, 38, 34, 255), (126, 24, 26, 255), (238, 118, 98, 255)


# ---------------------------------------------------------------- ghim do cam giua to bao
def pin():
    W, H = 52, 64
    im = canvas(W, H); d = ImageDraw.Draw(im)
    neck = [(22, 40), (32, 40), (30, 60), (26, 61)]                 # phan ghim kim loai ben duoi dau ghim
    fill(d, neck, (170, 170, 174, 255), 0.2)
    ink(d, neck, 3, amp=0.3)
    circle(d, 26, 26, 22, RED, INK, 4)                                # dau ghim
    d.pieslice([(26 - 18) * S, (26 - 18) * S, (26 + 18) * S, (26 + 18) * S], -40, 100, fill=RED_D)
    circle(d, 18, 17, 6, RED_L)                                       # diem sang
    return finish(im, W, H)


# ---------------------------------------------------------------- ky vat treo: day treo hinh tam giac o tren, dinh = diem ghim
def hung(src_name, width, crop=None):
    src = Image.open(P(src_name)).convert("RGBA")
    if crop: src = src.crop(crop)
    src = trim(src, 2)
    h = int(src.height * width / src.width)
    src = src.resize((width, h), Image.LANCZOS)
    LOOP = 22
    W, H = width + 8, h + LOOP + 6
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    apex = (W / 2, 3)
    l, r = (W / 2 - width * 0.28, LOOP + 3), (W / 2 + width * 0.28, LOOP + 3)
    for a, b in ((apex, l), (apex, r)):
        ink(d, [a, b], 3, closed=False, amp=0.3)
    big = src.resize((width * S, h * S), Image.LANCZOS)
    im.alpha_composite(big, (4 * S, (LOOP + 3) * S))
    return im.resize((W, H), Image.LANCZOS)


# ---------------------------------------------------------------- Loi Nang Luong (Thoi Khong Ke)
def core():
    W = 300
    im = canvas(W, W); d = ImageDraw.Draw(im)
    cx = cy = W // 2
    circle(d, cx, cy, 146, (66, 58, 62, 255), INK, 6)                 # vanh ngoai kim loai toi
    circle(d, cx, cy, 120, (158, 124, 64, 255), INK, 5)               # vanh dong
    for k in range(12):                                               # 12 vach chia gio
        a = k * math.pi / 6
        r1, r2 = 100, 116
        ink(d, [(cx + math.cos(a) * r1, cy + math.sin(a) * r1), (cx + math.cos(a) * r2, cy + math.sin(a) * r2)], 4, closed=False, amp=0.2)
    for k in range(4):                                                # 4 dinh tan
        a = math.pi / 4 + k * math.pi / 2
        circle(d, cx + math.cos(a) * 133, cy + math.sin(a) * 133, 7, (110, 84, 40, 255), INK, 2)
    circle(d, cx, cy, 94, (40, 10, 14, 255), INK, 5)                  # mat kinh
    for r, col in ((88, (86, 16, 22, 255)), (68, (132, 22, 28, 255)), (46, (190, 40, 34, 255)), (26, (236, 96, 56, 255)), (11, (255, 196, 128, 255))):
        circle(d, cx, cy, r, col)                                     # loi sang theo vong dong tam
    for (a, ln, w) in ((-0.9, 70, 6), (2.4, 52, 6)):                  # 2 kim dong ho
        tip = (cx + math.cos(a) * ln, cy + math.sin(a) * ln)
        base1 = (cx + math.cos(a + math.pi / 2) * w / 2, cy + math.sin(a + math.pi / 2) * w / 2)
        base2 = (cx + math.cos(a - math.pi / 2) * w / 2, cy + math.sin(a - math.pi / 2) * w / 2)
        pts = [base1, tip, base2]
        fill(d, pts, (232, 216, 178, 255), 0.2)
        ink(d, pts, 3, amp=0.2)
    circle(d, cx, cy, 8, (58, 50, 54, 255), INK, 3)                   # truc kim
    ink(d, [(60, 70), (78, 52)], 4, closed=False, amp=0.3)            # vet sang tren mat kinh
    return finish(im, W, W)


def glow(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    r = np.hypot(x - size / 2, y - size / 2) / (size / 2)
    a = np.clip(1 - r, 0, 1) ** 1.8 * 0.85
    arr = np.zeros((size, size, 4), np.uint8)
    arr[..., 0], arr[..., 1], arr[..., 2] = 255, 70, 44
    arr[..., 3] = (a * 255).astype(np.uint8)
    return Image.fromarray(arr, "RGBA")


def main():
    put("bdt_ghim_giua", pad(grunge(weather(pin(), 0, 0, seed=31), ao=0.1, grain=0.05, seed=31), 6))
    put("bdt_treo_manh_dan", pad(grunge(weather(hung("item_manh_dan_vo", 120), 3, 4, seed=32), ao=0.15, grain=0.06, seed=32), 10))
    put("bdt_treo_ruy_bang", pad(grunge(weather(hung("ruy_bang", 140, crop=(557, 436, 1498, 874)), 3, 4, seed=33), ao=0.15, grain=0.06, seed=33), 10))
    put("bdt_treo_cai_toc", pad(grunge(weather(hung("item_cai_toc", 110), 2, 2, seed=34), ao=0.12, grain=0.05, seed=34), 10))
    put("loi_nang_luong", pad(grunge(weather(core(), 3, 6, seed=35), ao=0.18, grain=0.05, seed=35), 12))
    put("bdt_loi_glow", glow())


if __name__ == "__main__":
    main()
