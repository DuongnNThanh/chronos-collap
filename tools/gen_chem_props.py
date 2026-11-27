"""Sinh sprite cau do pha che HNO3 (binh, den con, nen zoom, giay ghi chu, vat pham thuong)."""
import os, random, math, sys
sys.path.insert(0, os.path.dirname(__file__))
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import gen_room_right as g
from gen_room_right import shape, line, rect, wob, OL, D
random.seed(11)
FONT = r"C:\Windows\Fonts\palai.ttf"
def font(sz): return ImageFont.truetype(FONT, sz)
def save(im, name): im.save(os.path.join(D, name)); print(name, im.size)
GLASS = (205, 222, 228, 120)

def flask(name, label, liquid=None, level=0.5, gas=None, sediment=None, tint=None, empty_wisps=False):
    w, h = 320, 440
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    body = [(110, 150), (210, 150), (290, 400), (30, 400)]
    neck = [(120, 40), (200, 40), (206, 160), (114, 160)]
    # than binh (kinh)
    shape(d, body, GLASS, 7, 2); shape(d, neck, GLASS, 7, 2)
    if liquid:
        top = 400 - int(250 * level * 0.62) - 8
        lw = (290-30) - (290-30-(210-110)) * (400 - top) / 250 * 0
        # polygon chat long cat theo thanh binh
        def xl(y): return 110 - (80) * (y-150)/250
        def xr(y): return 210 + (80) * (y-150)/250
        d.polygon([(xl(top)+5, top), (xr(top)-5, top), (xr(396)-6, 396), (xl(396)+6, 396)], fill=liquid)
        line(d, [(xl(top)+8, top), (xr(top)-8, top+3)], 4, (255, 255, 255, 120), 1)
    if sediment:
        d.polygon([(48, 372), (272, 372), (276, 392), (44, 392)], fill=sediment)
    if tint:  # khi mau phu day binh
        ov = Image.new("RGBA", (w, h), (0, 0, 0, 0)); od = ImageDraw.Draw(ov)
        od.polygon([(116, 100), (204, 100), (210, 156), (286, 396), (34, 396), (114, 156)], fill=tint)
        mask = Image.new("L", (w, h), 0); ImageDraw.Draw(mask).polygon(wob(body, 1) , fill=255)
        ImageDraw.Draw(mask).polygon(wob(neck, 1), fill=255)
        im = Image.alpha_composite(im, Image.composite(ov, Image.new("RGBA", (w, h), (0,0,0,0)), mask)); d = ImageDraw.Draw(im)
    shape(d, body, None, 7, 2); shape(d, neck, None, 7, 2)
    # mieng binh + nut
    rect(d, 106, 30, 214, 52, (200, 208, 210, 255), 6)
    shape(d, [(124, 4), (196, 4), (190, 34), (130, 34)], (150, 106, 70, 255), 6)
    # vet sang tren kinh
    line(d, [(128, 66), (130, 140)], 7, (255, 255, 255, 150), 1); line(d, [(92, 240), (62, 350)], 6, (255, 255, 255, 120), 1)
    # nhan so
    shape(d, [(112, 280), (208, 280), (208, 344), (112, 344)], (226, 212, 180, 255), 5, 1.5)
    f = font(54); d.text((160, 312), label, font=f, fill=OL, anchor="mm")
    if empty_wisps:
        for (x, y, r) in [(150, 120, 20), (176, 80, 14), (140, 200, 26)]:
            d.ellipse([x-r, y-r, x+r, y+r], fill=(255, 255, 255, 28))
    save(im, name)

def flasks():
    flask("flask_1_yellow.png", "1", liquid=(226, 192, 70, 235), level=0.55)
    flask("flask_1_clear.png", "1", empty_wisps=True)
    flask("flask_1_brown.png", "1", tint=(160, 78, 24, 190), empty_wisps=True)
    flask("flask_2_purple.png", "2", liquid=(118, 40, 140, 240), level=0.5)
    flask("flask_2_white.png", "2", liquid=(235, 235, 228, 220), level=0.4, sediment=(60, 140, 86, 255), empty_wisps=True)
    flask("flask_3_water.png", "3", liquid=(176, 214, 236, 200), level=0.5)
    flask("flask_3_hno3.png", "3", liquid=(236, 220, 128, 220), level=0.55)

def burner():
    w, h = 380, 500
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    # chan kieng 3 chan + vong
    line(d, [(70, 470), (120, 150)], 12); line(d, [(310, 470), (260, 150)], 12); line(d, [(190, 470), (190, 150)], 10)
    shape(d, [(40, 120), (340, 120), (340, 146), (40, 146)], (66, 68, 72, 255), 7)
    # den con
    shape(d, [(110, 330), (270, 330), (300, 440), (80, 440)], (186, 208, 214, 235), 7)
    d.polygon([(100, 390), (280, 390), (292, 436), (88, 436)], fill=(160, 190, 200, 170))
    shape(d, [(160, 296), (220, 296), (226, 332), (154, 332)], (176, 180, 182, 255), 6)
    rect(d, 182, 252, 198, 296, (222, 214, 190, 255), 4)
    line(d, [(128, 350), (120, 420)], 6, (255, 255, 255, 140), 1)
    save(im, "chem_burner.png")
    # ngon lua
    fl = Image.new("RGBA", (140, 220), (0, 0, 0, 0)); d = ImageDraw.Draw(fl)
    d.polygon([(70, 6), (118, 110), (100, 190), (70, 214), (40, 190), (22, 110)], fill=(255, 150, 30, 255), outline=OL)
    d.polygon([(70, 70), (96, 130), (86, 186), (70, 200), (54, 186), (44, 130)], fill=(255, 224, 110, 255))
    save(fl, "chem_flame.png")
    # khoi khi
    puf = Image.new("RGBA", (128, 128), (0, 0, 0, 0)); pd = ImageDraw.Draw(puf)
    for r, a in [(60, 40), (46, 70), (30, 110)]:
        pd.ellipse([64-r, 64-r, 64+r, 64+r], fill=(255, 255, 255, a))
    save(puf.filter(ImageFilter.GaussianBlur(3)), "chem_gas_puff.png")

def zoom_bg():
    W, H = g.W, g.H
    im = Image.new("RGBA", (W, H), (176, 171, 172, 255)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 760], fill=(176, 171, 172, 255))
    # ke tuong phia sau
    rect(d, 380, 140, 2370, 190, (84, 66, 56, 255), 7)
    for i in range(16):
        x = 440 + i*120
        c = random.choice([(196, 168, 82, 255), (118, 62, 134, 255), (70, 110, 96, 255), (150, 70, 60, 255), (190, 215, 225, 255)])
        h = random.randint(70, 120)
        rect(d, x, 140-h, x+60, 138, c, 5); rect(d, x+16, 140-h-26, x+44, 140-h, (205,215,218,255), 4)
    # mat ban
    d.rectangle([0, 760, W, H], fill=(64, 52, 47, 255))
    line(d, [(0, 760), (W, 760)], 10)
    for y in [880, 1010, 1150, 1300, 1430]:
        line(d, [(0, y), (W, y+random.randint(-6, 6))], 4, (38, 30, 28, 255), 3)
    for _ in range(90):
        x, y = random.randrange(W), random.randrange(780, H); l = random.randint(40, 160)
        line(d, [(x, y), (x+l, y+random.randint(-3, 3))], 2, (48, 38, 35, 255), 1)
    g.grain(im, 5)
    save(im, "chem_zoom_bg.png")

def wrap(d, text, f, maxw):
    lines = []
    for para in text.split("\n"):
        cur = ""
        for word in para.split(" "):
            t = (cur + " " + word).strip()
            if d.textlength(t, font=f) <= maxw: cur = t
            else: lines.append(cur); cur = word
        lines.append(cur)
    return lines

def paper(name, size, title, body, rot=0, fs=46, color=(226, 208, 168, 255)):
    w, h = size
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    shape(d, [(20, 20), (w-20, 28), (w-26, h-20), (24, h-26)], color, 8, 3)
    for _ in range(40):
        x, y = random.randint(40, w-60), random.randint(40, h-60)
        d.ellipse([x, y, x+random.randint(8, 30), y+random.randint(8, 20)], fill=(190, 168, 124, 70))
    y = 70
    if title:
        d.text((w//2, y+20), title, font=font(int(fs*1.2)), fill=(70, 20, 20, 255), anchor="mm"); y += 110
    f = font(fs)
    for ln in wrap(d, body, f, w-120):
        d.text((60, y), ln, font=f, fill=(36, 32, 44, 255)); y += int(fs*1.45)
    if rot: im = im.rotate(rot, expand=True, resample=Image.BICUBIC)
    save(im, name)

def notes():
    paper("chem_recipe_note.png", (1100, 800), "CÔNG THỨC",
          "1 + đốt\n2 + đốt\n2 dẫn khí qua 1\n(1+2) + 3 = HNO3\n\n(1: nước tiểu   2: thuốc tím   3: nước)", fs=58)
    paper("chem_recipe_icon.png", (300, 360), "", "1 + đốt\n2 + đốt\n2 → 1\n(1+2) + 3", rot=-6, fs=36)
    # trang so tay (cuon sach giua phong): man hinh zoom 1700x1100
    w, h = 1700, 1100
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    shape(d, [(30, 60), (w-30, 60), (w-30, h-40), (30, h-40)], (46, 38, 44, 255), 9, 3)
    shape(d, [(70, 90), (w//2-6, 100), (w//2-6, h-80), (70, h-76)], (226, 214, 184, 255), 6, 3)
    shape(d, [(w//2+6, 100), (w-70, 90), (w-70, h-76), (w//2+6, h-80)], (232, 220, 190, 255), 6, 3)
    line(d, [(w//2, 100), (w//2, h-80)], 8)
    f = font(46)
    left = "Ngày 12 tháng 3.\nEm lại xuống xưởng đạn pháo từ sáng sớm. Anh dặn đừng vào kho cuối dãy mà em không nghe.\nTrong vỏ đạn lớn có thứ gì đó bị khắc bên trong, chỉ axit mới làm nó lộ ra."
    right = "Muốn có axit nitric: lấy nước tiểu, thuốc tím và nước ở phòng thí nghiệm.\nĐọc công thức dán trên bàn.\nĐừng hít khí nâu."
    y = 150
    for ln in wrap(d, left, f, w//2-170): d.text((110, y), ln, font=f, fill=(36, 32, 60, 255)); y += 68
    y = 150
    for ln in wrap(d, right, f, w//2-170): d.text((w//2+50, y), ln, font=f, fill=(36, 32, 60, 255)); y += 68
    save(im, "chem_book_note.png")
    # to giay thuong
    paper("item_to_giay.png", (560, 760), "", "Người công nhân thiệt mạng thảm khốc tại nhà máy đạn pháo.", fs=50)

def rewards():
    W, H = g.W, g.H
    bg = Image.new("RGBA", (W, H), (30, 26, 30, 255)); d = ImageDraw.Draw(bg)
    for y in range(0, H, 90):
        line(d, [(0, y), (W, y+random.randint(-4, 4))], 3, (44, 38, 42, 255), 3)
    g.grain(bg, 6)
    save(bg, "chem_reward_bg.png")
    # lo thuy tinh niem phong
    im = Image.new("RGBA", (420, 560), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    shape(d, [(130, 120), (290, 120), (350, 470), (70, 470)], (200, 218, 222, 150), 8, 2)
    shape(d, [(150, 60), (270, 60), (270, 124), (150, 124)], (200, 218, 222, 150), 8, 2)
    shape(d, [(138, 20), (282, 20), (282, 70), (138, 70)], (150, 106, 70, 255), 8, 2)
    d.polygon([(90, 340), (330, 340), (344, 462), (76, 462)], fill=(228, 212, 120, 200))
    shape(d, [(130, 258), (292, 258), (292, 318), (130, 318)], (226, 212, 180, 255), 5, 1.5)
    d.text((211, 288), "HNO3", font=font(40), fill=OL, anchor="mm")
    line(d, [(110, 160), (96, 300)], 7, (255, 255, 255, 150), 1)
    # nien phong sap do
    d.ellipse([160, 14, 260, 72], fill=(150, 30, 30, 255), outline=OL, width=6)
    save(im, "item_lo_thuy_tinh.png")
    # manh dan vo (da bi axit an mon)
    im = Image.new("RGBA", (680, 460), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    pts = [(40, 330), (120, 110), (290, 40), (470, 90), (640, 200), (600, 380), (360, 420), (160, 430)]
    shape(d, pts, (96, 90, 84, 255), 9, 4)
    for _ in range(8):
        x, y = random.randint(150, 560), random.randint(120, 360)
        d.ellipse([x, y, x+random.randint(20, 50), y+random.randint(14, 34)], fill=(60, 58, 52, 255), outline=OL, width=3)
    line(d, [(160, 150), (380, 90), (540, 180)], 6, (140, 134, 126, 255), 2)
    save(im, "item_manh_dan_vo.png")

if __name__ == "__main__":
    flasks(); burner(); zoom_bg(); notes(); rewards()
