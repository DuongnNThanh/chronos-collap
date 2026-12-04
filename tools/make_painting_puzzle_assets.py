"""Tach buc tranh khoi man_phai_3.png de lam cau do "tranh roi -> hoc tuong -> lo sap".
Tao:
  man_phai_3_clean.png  : nen phong phai da go tranh + ve hoc nho (hoc nam sau tranh)
  man_phai_3_tranh.png  : sprite buc tranh (RGBA, cat tu nen, de cho no roi xuong)
Khong sua man_phai_3.png. Chay: python tools/make_painting_puzzle_assets.py
In ra toa do (pixel anh goc 2752x1536) de dung trong BuildChemistryRoom.cs.
"""
import os, sys, json
import numpy as np, cv2
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from install_2d import P, meta_for
from gen_2d_flask import ink, fill, S, INK
from PIL import ImageDraw

SRC = P("man_phai_3")
WALL = np.array([191, 185, 193])
NAIL = (1373, 269)            # dinh treo tranh (giu lai tren tuong)
NAIL_R = 11


def main():
    bg = Image.open(SRC).convert("RGB")
    a = np.asarray(bg).astype(np.int16)
    H, W = a.shape[:2]

    # ---- mat na buc tranh: khac mau tuong, trong vung quanh tranh
    x0, y0, x1, y1 = 960, 230, 1800, 850
    roi = a[y0:y1, x0:x1]
    diff = np.abs(roi - WALL).max(axis=2) > 14
    m = (diff * 255).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8))
    cnts, _ = cv2.findContours(m, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    cnt = max(cnts, key=cv2.contourArea)
    mask_roi = np.zeros_like(m)
    cv2.drawContours(mask_roi, [cnt], -1, 255, thickness=cv2.FILLED)
    mask = np.zeros((H, W), np.uint8)
    mask[y0:y1, x0:x1] = mask_roi
    full_mask = mask.copy()                                     # gom ca mang tuong giua day (de to lai nen)
    wall_like = (np.abs(a - WALL).max(axis=2) <= 14)
    wall_like[420:, :] = False                                  # chi loai mang tuong o khu vuc day treo (phia tren)
    mask[wall_like] = 0
    mask = cv2.morphologyEx(mask, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    cv2.circle(mask, NAIL, NAIL_R, 0, -1)                      # giu lai cai dinh tren tuong
    ys, xs = np.where(mask > 0)
    bx0, by0, bx1, by1 = xs.min(), ys.min(), xs.max(), ys.max()
    print("bbox tranh (px):", bx0, by0, bx1, by1, " tam:", (bx0 + bx1) // 2, (by0 + by1) // 2)

    # ---- sprite buc tranh (mep mem 1px)
    soft = cv2.GaussianBlur(mask, (0, 0), 1.0)
    soft = np.where(mask > 0, np.maximum(soft, 200), soft)      # khong lam mong vien trong
    pad = 4
    cx0, cy0, cx1, cy1 = bx0 - pad, by0 - pad, bx1 + pad + 1, by1 + pad + 1
    rgb = np.asarray(bg)[cy0:cy1, cx0:cx1]
    spr = np.dstack([rgb, soft[cy0:cy1, cx0:cx1]]).astype(np.uint8)
    Image.fromarray(spr, "RGBA").save(P("man_phai_3_tranh"))
    meta_for("man_phai_3_tranh")
    pcx, pcy = (cx0 + cx1) / 2, (cy0 + cy1) / 2
    print("sprite tranh: size", spr.shape[1], spr.shape[0], " tam (px):", pcx, pcy)

    # ---- go tranh khoi nen: to bang mau tuong + hat nhieu nhu nen
    bgm = np.asarray(bg).copy()
    fillmask = cv2.dilate(full_mask, np.ones((9, 9), np.uint8)) > 0
    fm = fillmask.astype(np.uint8); cv2.circle(fm, NAIL, NAIL_R, 0, -1); fillmask = fm > 0
    patch = np.asarray(bg)[200:230, 1000:1700].reshape(-1, 3).astype(float)
    sigma = patch.std(axis=0).mean()
    rng = np.random.default_rng(5)
    noise = rng.normal(0, sigma, (H, W, 1))
    bgm[fillmask] = np.clip(WALL + noise[fillmask], 0, 255).astype(np.uint8)
    out = Image.fromarray(bgm)

    # ---- cai dinh treo tranh: ve lai ro rang
    nl = Image.new("RGBA", (40 * S, 40 * S), (0, 0, 0, 0)); nd = ImageDraw.Draw(nl)
    nd.ellipse([8 * S, 8 * S, 32 * S, 32 * S], fill=INK)
    nd.ellipse([13 * S, 13 * S, 27 * S, 27 * S], fill=(191, 185, 193, 255))
    nl = nl.resize((40, 40), Image.LANCZOS)
    out.paste(nl, (NAIL[0] - 20, NAIL[1] - 20), nl)

    # ---- hoc tuong sau tranh (ve phang, net muc, khong bong)
    ncx, ncy = int(pcx), int(pcy) + 10
    NW, NH = 170, 200
    nx0, ny0 = ncx - NW // 2, ncy - NH // 2
    layer = Image.new("RGBA", (NW * S + 8 * S, NH * S + 8 * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    import gen_2d_flask as gf
    # ve trong he toa do cuc bo (4, 4) la goc
    def R(x0_, y0_, x1_, y1_):
        return [(x0_ + 4, y0_ + 4), (x1_ + 4, y0_ + 4), (x1_ + 4, y1_ + 4), (x0_ + 4, y1_ + 4)]
    outer = R(0, 0, NW, NH)
    fill(d, outer, (156, 150, 164, 255), 0.8)                    # thanh hoc (muc tuong bi khoet)
    ink(d, outer, 6, amp=1.2)
    inner = R(10, 10, NW - 10, NH - 10)
    fill(d, inner, (56, 50, 66, 255), 0.6)                       # long hoc toi
    ink(d, inner, 5, amp=0.9)
    ledge = R(10, NH - 10 - 16, NW - 10, NH - 10)
    fill(d, ledge, (132, 126, 142, 255), 0.4)                    # mat day hoc (be dung lo)
    ink(d, ledge, 4, amp=0.6)
    layer = layer.resize((NW + 8, NH + 8), Image.LANCZOS)
    out.paste(layer, (nx0 - 4, ny0 - 4), layer)
    out.save(P("man_phai_3_clean"))
    meta_for("man_phai_3_clean")

    ledge_top = ny0 + NH - 10 - 16
    info = {
        "painting_center_px": [pcx, pcy],
        "painting_size_px": [int(spr.shape[1]), int(spr.shape[0])],
        "niche_rect_px": [nx0, ny0, nx0 + NW, ny0 + NH],
        "jar_base_px": [ncx, ledge_top],
        "nail_px": list(NAIL),
        "table_px": {"x": [819, 1960], "top_back_y": 921, "top_front_y": 999},
    }
    print(json.dumps(info))
    # xem truoc
    prev = out.copy(); prev.paste(Image.open(P("man_phai_3_tranh")), (cx0, cy0), Image.open(P("man_phai_3_tranh")))
    return info


if __name__ == "__main__":
    main()
