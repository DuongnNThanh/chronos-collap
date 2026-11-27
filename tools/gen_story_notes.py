"""Noi dung cot truyen tren cuon sach va 3 to giay (xem docs/Man1_BangDieuTra_ThietKe.md, muc 4).
Cuon sach (chem_book_note) chi co NUA DAU moi cau (ket thuc bang "..."); nua sau nam tren 3 to giay tim duoc o 3 cho khac nhau:
  - to trong hom khoa 1916   (giay_hom_khoa)  : "...chet trong dong do nat cua benh vien bi phao kich, tay van che cho mot thuong binh."
  - manh giay trong dan phao (item_to_giay)   : "Quan doi bat nha may chuyen sang duc vo dan. Kiet suc, bi boc lot, no bi cuon vao co may."
  - to giay trong lo niem phong (item_don_thuoc, ve trong gen_2d_fever_props.py): "thuoc con lai chi danh cho quan doi. Con be khong qua khoi."
Chay: python tools/gen_story_notes.py
"""
import os, sys, random
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(__file__))
import gen_2d_fever_props as F
from gen_2d_fever_props import S, INK, ink, fill, grunge, weather, pad, put
from install_2d import P

FONT_I = r"C:\Windows\Fonts\palai.ttf"
FONT_B = r"C:\Windows\Fonts\palab.ttf"
TEXT = (30, 28, 52, 255)

BOOK_LEFT = [
    "Vợ tôi, từng là y tá chiến trường…",
    "Em trai tôi từng làm việc tại lò luyện kim…",
]
BOOK_RIGHT = [
    "Con gái tôi yếu từ nhỏ. Dịch cúm tràn tới, thuốc cạn dần. Giờ kỷ vật duy nhất của nó là chiếc kẹp tóc…",
]
SHELL_NOTE = "Quân đội bắt nhà máy chuyển sang đúc vỏ đạn. Kiệt sức, bị bóc lột, nó bị cuốn vào cỗ máy."
CHEST_TITLE = "Tử nạn tại trạm xá tiền tuyến"
CHEST_NOTE = "…chết trong đống đổ nát của bệnh viện bị pháo kích, tay vẫn che cho một thương binh."


def wrap(d, text, font, maxw):
    lines, cur = [], ""
    for w in text.split(" "):
        t = (cur + " " + w).strip()
        if d.textlength(t, font=font) <= maxw: cur = t
        else: lines.append(cur); cur = w
    lines.append(cur)
    return lines


def write(d, text, x, y, size, maxw, color=TEXT, bold=False, lh=1.45, center=False):
    """Viet doan van; tra ve (y cuoi, x cuoi dong cuoi, y dong cuoi) theo toa do 1x."""
    f = ImageFont.truetype(FONT_B if bold else FONT_I, size * S)
    lines = wrap(d, text, f, maxw * S)
    ly = y
    for ln in lines:
        if center: d.text(((x + maxw / 2) * S, ly * S), ln, font=f, fill=color, anchor="mt")
        else: d.text((x * S, ly * S), ln, font=f, fill=color, anchor="lt")
        last_x = (x + (maxw / 2 if center else 0)) + d.textlength(ln, font=f) / S / (2 if center else 1)
        last_y = ly
        ly += size * lh
    return ly, last_x, last_y


def stains(im, box, n, rng, col=(190, 168, 124), amax=70):
    """Vet bam / am mau: ve tren lop rieng roi tron len giay (khong duoc ve thang vi se thanh lo thung)."""
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    x0, y0, x1, y1 = box
    for _ in range(n):
        x, y, r = rng.randint(x0, x1), rng.randint(y0, y1), rng.randint(10, 46)
        d.ellipse([x * S, y * S, (x + r) * S, (y + r * 0.7) * S], fill=col + (rng.randint(28, amax),))
    im.alpha_composite(layer)


# ============================================================== cuon sach (2 trang)
def book():
    W, H = 1500, 970
    rng = random.Random(5)
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    cover = [(20, 30), (W - 20, 24), (W - 14, H - 26), (24, H - 20)]
    fill(d, cover, (46, 38, 44, 255), 1.5); ink(d, cover, 8, amp=2.0)
    left = [(66, 66), (W // 2 - 8, 72), (W // 2 - 8, H - 70), (70, H - 64)]
    right = [(W // 2 + 8, 72), (W - 66, 66), (W - 70, H - 64), (W // 2 + 8, H - 70)]
    fill(d, left, (226, 214, 184, 255), 1.0); fill(d, right, (232, 220, 190, 255), 1.0)
    ink(d, left, 5, amp=1.5); ink(d, right, 5, amp=1.5)
    ink(d, [(W // 2, 72), (W // 2, H - 68)], 8, closed=False, amp=1.2)
    stains(im, (90, 90, W // 2 - 30, H - 120), 16, rng, amax=55); stains(im, (W // 2 + 30, 90, W - 90, H - 120), 16, rng, amax=55)
    d = ImageDraw.Draw(im)
    # nua dau cau chuyen: dong chu cuoi mo dan thanh vet muc (cau con dang do, nua sau o to giay khac)
    def para(lines, x, y0, gap):
        y = y0
        for ln in lines:
            y, lx, ly = write(d, ln, x, y, 45, 570, lh=1.38)
            for k in range(5):                                           # vet muc nhoe sau dau "…"
                bx = lx + 14 + k * 12
                d.ellipse([bx * S, (ly + 36) * S, (bx + 26 - k * 3) * S, (ly + 46) * S], fill=(60, 52, 74, 90 - k * 16))
            y += gap
    para(BOOK_LEFT + BOOK_RIGHT, 118, 140, 46)      # toan bo chu tren MOT trang (trang trai); trang phai de trong
    return im.resize((W, H), Image.LANCZOS)


# ============================================================== manh giay rach (dung chung)
def scrap(W, H, base, shade, seed, title=None, body="", fs=52):
    rng = random.Random(seed)
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    top = [(rng.randint(22, 30) + k * 52, rng.randint(14, 34) + (14 if k % 2 else 0)) for k in range(int((W - 40) / 52) + 1)]
    bot = [(W - 24 - k * 52, H - rng.randint(18, 40) - (12 if k % 2 else 0)) for k in range(int((W - 40) / 52) + 1)]
    poly = top + [(W - 22, H // 3), (W - 30, H * 2 // 3)] + bot + [(26, H * 2 // 3), (20, H // 3)]
    fill(d, poly, base, 1.0)
    fill(d, [(W - 150, 30), (W - 24, 34), (W - 30, H - 30), (W - 150, H - 36)], shade, 0.8)
    ink(d, poly, 6, amp=1.6)
    stains(im, (50, 50, W - 80, H - 80), 18, rng, col=(176, 150, 104), amax=60)
    d = ImageDraw.Draw(im)
    first_rule = 250
    if title:
        y, _, _ = write(d, title, 70, 100, 60, W - 140, bold=True, center=True, lh=1.25)
        ink(d, [(100, y + 6), (W - 100, y + 8)], 4, closed=False, amp=1.0)
        first_rule = int(y + 100)
    rules = list(range(first_rule, H - 110, 62))
    for y in rules:                                                      # dong ke mo; chu viet tay nam tren dong ke
        ink(d, [(70, y), (W - 70, y + rng.uniform(-2, 2))], 2, closed=False, amp=0.9)
    f = ImageFont.truetype(FONT_I, fs * S)
    for i, ln in enumerate(wrap(d, body, f, (W - 170) * S)):
        if i < len(rules): d.text((82 * S, (rules[i] - 9) * S), ln, font=f, fill=TEXT, anchor="ls")
    return im.resize((W, H), Image.LANCZOS)


def main():
    put("chem_book_note", book())
    put("item_to_giay", scrap(788, 1050, (226, 208, 168, 255), (200, 182, 142, 255), 11, body=SHELL_NOTE, fs=54))
    put("giay_hom_khoa", scrap(788, 1050, (238, 216, 152, 255), (214, 188, 120, 255), 12, title=CHEST_TITLE, body=CHEST_NOTE, fs=52))
    put("item_don_thuoc", pad(grunge(weather(F.prescription(F.PRESCRIPTION_TEXT), 0, 0, color=(150, 120, 80), seed=7), ao=0.20, seed=7)))


if __name__ == "__main__":
    main()
