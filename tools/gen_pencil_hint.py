"""Man 1 - phong chinh: TO GIAY VE BUT CHI tren ban (ben trai cuon sach), goi y cau do bang dieu tra (khong co chu).
Noi dung: 3 ky vat (manh dan phao, ruy bang y ta, kep toc) treo tren 3 ghim do o cot trai, to bao ben phai,
3 net chi DO noi tu 3 ghim sang chiec ghim giua to bao.
Doc : Assets/Sprites/man_1/{item_manh_dan_vo,ruy_bang,item_cai_toc,to_bao}.png
Ghi : Assets/Sprites/man_1/giay_phac_hoa.png      (ban to, hien trong panel phong to)
      Assets/Sprites/man_1/giay_phac_hoa_ban.png  (to giay nam tren mat ban, phoi canh, hinh nho)
Chay : python tools/gen_pencil_hint.py
"""
import os, math
import numpy as np
import cv2
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
D = os.path.join(ROOT, "Assets", "Sprites", "man_1")
W, H = 1500, 1000
PAPER = np.array([236, 226, 200], np.float32)
GRAPHITE = np.array([62, 62, 72], np.float32)
RED = (176, 34, 34)
INK = (27, 29, 43, 255)
rng = np.random.default_rng(1914)


def load_cropped(name):
    im = Image.open(os.path.join(D, name + ".png")).convert("RGBA")
    bb = im.getchannel("A").point(lambda a: 255 if a > 40 else 0).getbbox()
    return im.crop(bb)


def pencil(im, target_w, angle=0.0):
    """anh mau -> net but chi (do dam 0..1) + mat na hinh dang, co the xoay."""
    if angle:
        im = im.rotate(angle, resample=Image.BICUBIC, expand=True)
    k = target_w / im.width
    im = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32)
    alpha = a[..., 3] / 255.0
    rgb = a[..., :3] * alpha[..., None] + 255.0 * (1 - alpha[..., None])        # nen trang
    gray = cv2.cvtColor(rgb.astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32)
    inv = 255 - gray
    blur = cv2.GaussianBlur(inv, (0, 0), 6)
    dodge = np.clip(gray * 255.0 / np.maximum(1.0, 255.0 - blur), 0, 255)         # phac hoa kieu "color dodge"
    dark = (255.0 - dodge) / 255.0
    # vien ngoai dam hon (net chi khoanh hinh)
    m = (alpha > 0.5).astype(np.uint8) * 255
    edge = cv2.morphologyEx(m, cv2.MORPH_GRADIENT, np.ones((3, 3), np.uint8)).astype(np.float32) / 255.0
    edge = cv2.GaussianBlur(edge, (0, 0), 0.8)
    # to bong nhe: gach cheo trong vung toi
    yy, xx = np.mgrid[0:dark.shape[0], 0:dark.shape[1]]
    hatch = ((xx + yy) % 9 < 1.6).astype(np.float32)
    shade = np.clip((140 - gray) / 140.0, 0, 1) * alpha
    d = np.clip(dark * 1.25 + edge * 0.85 + hatch * shade * 0.35, 0, 1)
    return d, alpha


def stamp(canvas_dark, d, cx, cy):
    h, w = d.shape
    x0, y0 = int(cx - w / 2), int(cy - h / 2)
    sub = canvas_dark[y0:y0 + h, x0:x0 + w]
    np.maximum(sub, d[:sub.shape[0], :sub.shape[1]], out=sub)
    return (x0, y0, w, h)


def wobbly(p0, p1, amp, n=40, seed=0):
    r = np.random.default_rng(seed)
    pts = []
    nx, ny = -(p1[1] - p0[1]), p1[0] - p0[0]
    L = math.hypot(nx, ny) or 1
    nx, ny = nx / L, ny / L
    ph = r.uniform(0, 6.28)
    for i in range(n + 1):
        t = i / n
        off = math.sin(t * math.pi * 2.2 + ph) * amp * math.sin(t * math.pi) + r.normal(0, amp * 0.15)
        pts.append((p0[0] + (p1[0] - p0[0]) * t + nx * off, p0[1] + (p1[1] - p0[1]) * t + ny * off))
    return pts


def pencil_line(layer_draw, pts, width, color, passes=2, seed=0):
    r = np.random.default_rng(seed)
    for k in range(passes):
        jit = [(x + r.normal(0, 0.8), y + r.normal(0, 0.8)) for x, y in pts]
        layer_draw.line(jit, fill=color + (int(170 + 40 * r.random()),), width=width, joint="curve")


def make_sketch():
    # ---- giay cu
    paper = np.ones((H, W, 3), np.float32) * PAPER
    noise = cv2.GaussianBlur(rng.normal(0, 1, (H, W)).astype(np.float32), (0, 0), 3) * 9
    paper += noise[..., None]
    yy, xx = np.mgrid[0:H, 0:W]
    vign = ((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2
    paper -= (np.clip(vign, 0, 2) * 14)[..., None] * np.array([1, 1.1, 1.5])
    dark = np.zeros((H, W), np.float32)

    # ---- khung bang ghim (net chi manh)
    board = Image.new("L", (W, H), 0)
    bd = ImageDraw.Draw(board)
    for k, (a, b) in enumerate([((90, 70), (1410, 70)), ((1410, 70), (1410, 930)), ((1410, 930), (90, 930)), ((90, 930), (90, 70))]):
        bd.line(wobbly(a, b, 2.5, seed=k), fill=120, width=3)
    dark = np.maximum(dark, np.asarray(board).astype(np.float32) / 255.0)

    # ---- to bao ben phai (co ghim giua)
    bao, _ = pencil(load_cropped("to_bao"), 470, angle=-2)
    bx, by = 1060, 470
    stamp(dark, bao, bx, by)
    news_pin = (bx, by - 10)

    # ---- 3 ky vat treo tren 3 ghim o cot trai
    items = [("item_manh_dan_vo", 300, -18), ("ruy_bang", 270, 4), ("item_cai_toc", 230, -6)]
    pins = [(330, 165), (330, 440), (330, 715)]
    strings = Image.new("L", (W, H), 0)
    sd = ImageDraw.Draw(strings)
    for i, ((name, tw, ang), (px, py)) in enumerate(zip(items, pins)):
        d, al = pencil(load_cropped(name), tw, angle=ang)
        cy = py + 30 + d.shape[0] / 2
        stamp(dark, d, px, cy)
        top = py + 30 + 6
        sd.line(wobbly((px, py), (px - 40, top), 1.2, seed=10 + i), fill=200, width=3)    # day treo hinh chu V
        sd.line(wobbly((px, py), (px + 40, top), 1.2, seed=20 + i), fill=200, width=3)
    dark = np.maximum(dark, np.asarray(strings).astype(np.float32) / 255.0 * 0.9)

    # ---- tron net chi vao giay
    d3 = np.clip(dark, 0, 1)[..., None]
    grain = (rng.random((H, W)) * 0.25 + 0.75)[..., None]                               # hat chi
    out = paper * (1 - d3 * grain) + GRAPHITE * (d3 * grain)
    img = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGB").convert("RGBA")

    # ---- net chi DO + ghim do
    red = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rd = ImageDraw.Draw(red)
    for i, (px, py) in enumerate(pins):
        pencil_line(rd, wobbly((px, py), news_pin, 6, seed=40 + i), 7, RED, passes=2, seed=50 + i)
    for (px, py) in pins + [news_pin]:
        rd.ellipse([px - 15, py - 15, px + 15, py + 15], fill=RED + (235,))
        rd.ellipse([px - 6, py - 9, px + 2, py - 2], fill=(236, 140, 130, 220))            # dom sang tren dau ghim
        rd.arc([px - 16, py - 16, px + 16, py + 16], 0, 360, fill=(70, 20, 20, 220), width=3)
    red = red.filter(ImageFilter.GaussianBlur(0.6))
    ra = np.asarray(red).astype(np.float32)
    ra[..., 3] *= (rng.random((H, W)) * 0.35 + 0.65)                                       # chi mau an khong deu vao giay
    img.alpha_composite(Image.fromarray(ra.astype(np.uint8), "RGBA"))

    # ---- mep giay hoi rach / bo goc
    mask = Image.new("L", (W, H), 0)
    md = ImageDraw.Draw(mask)
    edge_pts = []
    for (a, b) in [((8, 8), (W - 8, 8)), ((W - 8, 8), (W - 8, H - 8)), ((W - 8, H - 8), (8, H - 8)), ((8, H - 8), (8, 8))]:
        n = 60
        for i in range(n):
            t = i / n
            edge_pts.append((a[0] + (b[0] - a[0]) * t + rng.normal(0, 1.6), a[1] + (b[1] - a[1]) * t + rng.normal(0, 1.6)))
    md.polygon(edge_pts, fill=255)
    img.putalpha(mask.filter(ImageFilter.GaussianBlur(0.8)))
    img.save(os.path.join(D, "giay_phac_hoa.png"))
    print("   giay_phac_hoa", img.size)
    return img


def make_desk_sheet(sketch):
    """to giay nam phang tren mat ban: thu hep theo chieu sau (phoi canh), xoay nhe, vien muc theo phong cach tranh nen."""
    S = 2
    w, h = 300, 120                                   # kich thuoc tren nen (px nen 2752x1536, 100 px = 1 don vi)
    src = np.asarray(sketch.resize((W // 2, H // 2), Image.LANCZOS))
    sh, sw = src.shape[:2]
    pad = 14
    ow, oh = (w + 2 * pad) * S, (h + 2 * pad) * S
    # 4 goc dich: canh xa (tren) hep hon canh gan (duoi), lech nhe nhu dat cheo
    dst = np.float32([[pad + 22, pad + 4], [pad + w - 8, pad], [pad + w, pad + h], [pad - 4, pad + h - 6]]) * S
    M = cv2.getPerspectiveTransform(np.float32([[0, 0], [sw, 0], [sw, sh], [0, sh]]), dst)
    warped = cv2.warpPerspective(src, M, (ow, oh), flags=cv2.INTER_AREA, borderMode=cv2.BORDER_CONSTANT, borderValue=(0, 0, 0, 0))
    out = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))
    # bong do nhe xuong mat ban
    shadow = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).polygon([(x + 3 * S, y + 4 * S) for x, y in dst], fill=(20, 14, 10, 90))
    out.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(2.5 * S)))
    w_img = Image.fromarray(warped, "RGBA")
    out.alpha_composite(w_img)
    ImageDraw.Draw(out).line([tuple(p) for p in dst] + [tuple(dst[0])], fill=INK, width=int(2.2 * S), joint="curve")
    out = out.resize((ow // S, oh // S), Image.LANCZOS)
    out.save(os.path.join(D, "giay_phac_hoa_ban.png"))
    print("   giay_phac_hoa_ban", out.size)


if __name__ == "__main__":
    s = make_sketch()
    make_desk_sheet(s)
