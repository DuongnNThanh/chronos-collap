"""Dua render Blender vao Assets/Sprites/man_1, tao dan_phao cat, ngon lua, lop do tren ban phong phai."""
import os, hashlib, shutil
from PIL import Image, ImageDraw, ImageFilter
R = r"d:\tools\blender_out"
D = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap\Assets\Sprites\man_1"
P = lambda n: os.path.join(D, n + ".png")

def trim(im, pad=4):
    bb = im.getchannel("A").getbbox()
    if not bb: return im
    return im.crop((max(0, bb[0]-pad), max(0, bb[1]-pad), min(im.width, bb[2]+pad), min(im.height, bb[3]+pad)))

def install():
    for n in ["chem_recipe_note", "chem_recipe_icon", "item_to_giay", "chem_book_note", "chem_tray"]:
        im = Image.open(os.path.join(R, n + ".png")).convert("RGBA")
        if n in ("chem_tray", "chem_recipe_icon"): im = trim(im)
        im.save(P(n)); print(n, im.size)
    for n in ["chem_zoom_bg", "chem_reward_bg"]:
        Image.open(os.path.join(R, n + ".png")).convert("RGB").resize((2752, 1536), Image.LANCZOS).save(P(n)); print(n)
    # dan_phao: cat sat vat the (khong sua file goc)
    dp = Image.open(P("dan_phao")).convert("RGBA"); t = trim(dp, 6); t.save(P("chem_dan_phao")); print("chem_dan_phao", t.size)

def flame():
    S = 4; w, h = 140 * S, 220 * S
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    def drop(scale, col, off=0):
        l = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(l)
        cx = w // 2; top = int(h * (0.04 + off)); bot = int(h * 0.97)
        pts = [(cx, top), (cx + 0.34 * w * scale, h * 0.5), (cx + 0.28 * w * scale, h * 0.82), (cx, bot), (cx - 0.28 * w * scale, h * 0.82), (cx - 0.34 * w * scale, h * 0.5)]
        d.polygon(pts, fill=col); return l.filter(ImageFilter.GaussianBlur(10))
    im.alpha_composite(drop(1.0, (255, 120, 20, 235)))
    im.alpha_composite(drop(0.7, (255, 190, 60, 255), 0.18))
    im.alpha_composite(drop(0.38, (255, 245, 190, 255), 0.4))
    im = im.resize((140, 220), Image.LANCZOS); im.save(P("chem_flame")); print("chem_flame")

def shadow(c, x, y, w):
    l = Image.new("RGBA", c.size, (0, 0, 0, 0)); d = ImageDraw.Draw(l)
    d.ellipse([x - w // 2, y - w // 9, x + w // 2, y + w // 9], fill=(0, 0, 0, 120))
    c.alpha_composite(l.filter(ImageFilter.GaussianBlur(5)))

def table_props():
    c = Image.new("RGBA", (2752, 1536), (0, 0, 0, 0))
    def put(name, cx, base, height):
        im = trim(Image.open(P(name)).convert("RGBA")); w = int(im.width * height / im.height)
        im = im.resize((w, height), Image.LANCZOS)
        shadow(c, cx, base, int(w * 0.9)); c.alpha_composite(im, (cx - w // 2, base - height))
    # toa do mat ban lay tu tools/blender_room_right.py (PROJ top_*): sau y~1004, truoc y~1050, x 962..2015
    put("chem_tray", 1110, 1040, 95)
    put("chem_burner", 1360, 1045, 195)
    put("flask_2_purple", 1600, 1030, 140)
    put("flask_1_yellow", 1700, 1034, 140)
    put("flask_3_water", 1800, 1030, 140)
    c.save(P("chem_ban_props")); print("chem_ban_props")

def metas():
    tpl = open(os.path.join(D, "chem_flame.png.meta"), encoding="utf8").read()
    import re
    for n in ["chem_tray", "chem_dan_phao"]:
        mp = P(n) + ".meta"
        if os.path.exists(mp): continue
        g = hashlib.md5(("chronos-" + n).encode()).hexdigest()
        open(mp, "w", encoding="utf8").write(re.sub(r"guid: \w+", "guid: " + g, tpl, count=1)); print("meta", n)




def split_shell():
    """Cat vo dan thanh 2 nua theo duong rang cua; ve vien mep cat sam mau (bi axit an mon)."""
    import random
    random.seed(3)
    im = Image.open(P("chem_dan_phao")).convert("RGBA"); w, h = im.size
    cut = [(int(w * 0.52 + random.randint(-40, 40)), int(i * h / 9)) for i in range(10)]
    left_poly = [(0, 0), (cut[0][0], 0)] + cut + [(cut[-1][0], h), (0, h)]
    left_mask = Image.new("L", (w, h), 0); ImageDraw.Draw(left_mask).polygon(left_poly, fill=255)
    obj = im.getchannel("A")
    edge = Image.new("RGBA", (w, h), (0, 0, 0, 0)); ed = ImageDraw.Draw(edge)
    ed.line(cut, fill=(38, 30, 20, 255), width=10); ed.line(cut, fill=(130, 112, 45, 255), width=3)
    for side in ("left", "right"):
        mask = left_mask if side == "left" else Image.eval(left_mask, lambda v: 255 - v)
        half = Image.new("RGBA", (w, h), (0, 0, 0, 0)); half.paste(im, (0, 0), mask)
        m2 = Image.new("L", (w, h), 0); m2.paste(obj, (0, 0), mask)   # chi ve vien tren phan vat the cua nua nay
        e = Image.new("RGBA", (w, h), (0, 0, 0, 0)); e.paste(edge, (0, 0), Image.composite(m2, Image.new("L", (w, h), 0), edge.getchannel("A")))
        half.alpha_composite(e)
        half.save(P("chem_dan_phao_" + side)); print("chem_dan_phao_" + side)

def install_reward():
    Image.open(os.path.join(R, "chem_reward_bg.png")).convert("RGB").resize((2752, 1536), Image.LANCZOS).save(P("chem_reward_bg")); print("chem_reward_bg")

def metas_new(names):
    import re
    tpl = open(os.path.join(D, "chem_flame.png.meta"), encoding="utf8").read()
    for n in names:
        mp = P(n) + ".meta"
        if os.path.exists(mp): continue
        g = hashlib.md5(("chronos-" + n).encode()).hexdigest()
        open(mp, "w", encoding="utf8").write(re.sub(r"guid: \w+", "guid: " + g, tpl, count=1)); print("meta", n)

if __name__ == "__main__":
    import sys
    if "split" in sys.argv:
        split_shell(); install_reward(); metas_new(["chem_dan_phao_left", "chem_dan_phao_right"])
    else:
        install(); flame(); table_props(); metas()
