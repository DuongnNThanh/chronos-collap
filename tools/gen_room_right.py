"""Sinh nen phong ben phai (phong thi nghiem) + lop do vat tren ban, cung phong cach can_phong_chinh.png."""
import random, os
from PIL import Image, ImageDraw, ImageFilter
random.seed(7)
D = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap\Assets\Sprites\man_1"
W, H = 2752, 1536
OL = (20, 18, 26, 255)

def wob(pts, amp=2.5, step=40, closed=True):
    out = []
    n = len(pts)
    for i in range(n if closed else n - 1):
        (x1, y1), (x2, y2) = pts[i], pts[(i + 1) % n]
        L = max(1, int(((x2-x1)**2 + (y2-y1)**2) ** .5 / step))
        for k in range(L):
            t = k / L
            out.append((x1+(x2-x1)*t+random.uniform(-amp, amp), y1+(y2-y1)*t+random.uniform(-amp, amp)))
    if not closed: out.append(pts[-1])
    return out

def shape(d, pts, fill, w=6, amp=2.5):
    p = wob(pts, amp)
    if fill: d.polygon(p, fill=fill)
    d.line(p + [p[0]], fill=OL, width=w, joint="curve")

def line(d, pts, w=5, col=OL, amp=1.5):
    d.line(wob(pts, amp, closed=False), fill=col, width=w, joint="curve")

def rect(d, x1, y1, x2, y2, fill, w=6):
    shape(d, [(x1,y1),(x2,y1),(x2,y2),(x1,y2)], fill, w)

def grain(img, strength=6):
    px = img.load()
    for _ in range(W*H//40):
        x, y = random.randrange(W), random.randrange(H)
        r, g, b, a = px[x, y]
        if a:
            v = random.randint(-strength, strength)
            px[x, y] = (max(0,min(255,r+v)), max(0,min(255,g+v)), max(0,min(255,b+v)), a)

# ------------------------------------------------------------------ 1. nen phong
def room():
    """Nen phong phai: giu nguyen anh phong goc (moc ao, ban, bang ghim, tuong, san),
    chi xoa do tren ban va noi dung tren bang ghim, ghim them 1 to giay ve binh thi nghiem."""
    im = Image.open(os.path.join(D, "can_phong_chinh.png")).convert("RGBA")
    d = ImageDraw.Draw(im)
    WALL = im.getpixel((770, 640))
    FRAME = (92, 72, 60, 255)
    CORK = (98, 72, 54, 255)
    # 1. den ban (phan nam tren tuong, ben trai bang ghim)
    d.rectangle([790, 495, 980, 858], fill=WALL)
    d.rectangle([980, 818, 1000, 858], fill=WALL)
    # 2. ve lai doan khung trai cua bang ghim bi chup den che
    d.rectangle([981, 505, 1014, 630], fill=FRAME)
    line(d, [(982, 500), (982, 635)], 5, OL, 1); line(d, [(1014, 500), (1014, 635)], 4, OL, 1)
    # 3. xoa ban do + giay ghim: to lai mat ban bang ghim, ve vet xuoc go nhu anh goc
    d.rectangle([1017, 324, 1961, 790], fill=CORK)
    for _ in range(14):
        x = random.randint(1060, 1880); y = random.randint(350, 770); l = random.randint(40, 110)
        line(d, [(x, y), (x + l, y + random.randint(-3, 3))], 3, (70, 50, 38, 255), 1)
    d.rectangle([1700, 791, 1962, 814], fill=FRAME); line(d, [(1700, 815), (1962, 815)], 5, OL, 1)
    # 4. lo muc tren ban (phan tren tuong)
    im.paste(im.crop((1290, 818, 1430, 858)), (1440, 818))  # chep dai tuong + bong do ben canh
    # 5. xoa giay, but, chan den tren mat ban
    TOP = (60, 50, 46, 255)
    d.polygon([(786, 860), (1716, 860), (1842, 988), (672, 988)], fill=TOP)
    line(d, [(782, 858), (1722, 858)], 6, OL, 1)
    for _ in range(10):
        x = random.randint(760, 1700); y = random.randint(875, 975); l = random.randint(40, 120)
        line(d, [(x, y), (x + l, y + random.randint(-2, 2))], 2, (44, 36, 33, 255), 1)
    # 6. to giay ghim tren bang: ky hoa binh thi nghiem (khong co chu)
    shape(d, [(1430, 400), (1660, 392), (1668, 650), (1424, 660)], (214, 196, 160, 255), 5, 2)
    line(d, [(1520, 440), (1520, 500), (1470, 600), (1600, 600), (1550, 500), (1550, 440)], 4, (60, 50, 60, 255), 1.2)
    line(d, [(1510, 440), (1560, 440)], 4, (60, 50, 60, 255), 1)
    line(d, [(1478, 585), (1592, 585)], 3, (150, 110, 60, 255), 1)
    d.ellipse([1534, 384, 1562, 412], fill=(150, 25, 25, 255), outline=OL, width=3)
    grain(im, 3)
    im.save(os.path.join(D, "phong_phai_bg.png")); print("phong_phai_bg")

# ------------------------------------------------------------------ 2. lop do tren ban (full-frame, click vao de zoom)
def table_props():
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    ty = 905  # mat ban
    # khay kim loai
    shape(d, [(820, ty+25), (1090, ty+25), (1110, ty+75), (800, ty+75)], (112, 116, 118, 255), 6)
    # gia dun 3 chan + den con
    shape(d, [(1250, ty-100), (1470, ty-100), (1470, ty-82), (1250, ty-82)], (60, 62, 66, 255), 6)
    line(d, [(1268, ty-82), (1250, ty+40)], 7); line(d, [(1452, ty-82), (1470, ty+40)], 7)
    shape(d, [(1310, ty-10), (1410, ty-10), (1425, ty+40), (1295, ty+40)], (176, 198, 205, 255), 6)
    rect(d, 1352, ty-34, 1368, ty-10, (60, 50, 40, 255), 4)
    # 3 lo hoa chat
    for x, col in [(1560, (226, 190, 70, 255)), (1650, (122, 48, 138, 255)), (1740, (186, 218, 236, 255))]:
        shape(d, [(x, ty-60), (x+62, ty-60), (x+66, ty+40), (x-4, ty+40)], col, 6)
        rect(d, x+14, ty-92, x+48, ty-60, (210, 215, 215, 255), 5)
    # cuon ghi chu cong thuc
    shape(d, [(910, ty-40), (1010, ty-52), (1018, ty+10), (918, ty+20)], (214, 190, 150, 255), 5)
    im.save(os.path.join(D, "chem_ban_props.png")); print("chem_ban_props")

if __name__ == "__main__":
    room()
