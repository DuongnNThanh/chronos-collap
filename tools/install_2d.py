"""Dua bo asset 2D ve tay vao Assets/Sprites/man_1 + ghep do tren ban phong phai + tao meta cho file moi.
Can chay truoc: gen_2d_flask.py, gen_2d_props.py, gen_2d_scene.py, gen_toon_fx.py (ra d:/tools/blender_out/flat2d va /fx)"""
import os, re, hashlib, shutil
from PIL import Image, ImageDraw, ImageFilter
F = r"d:\tools\blender_out\flat2d"; FX = r"d:\tools\blender_out\fx"
D = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap\Assets\Sprites\man_1"
P = lambda n: os.path.join(D, n + ".png")

def trim(im, pad=6):
    bb = im.getchannel("A").getbbox()
    return im.crop((max(0, bb[0] - pad), max(0, bb[1] - pad), min(im.width, bb[2] + pad), min(im.height, bb[3] + pad)))

def meta_for(name):
    mp = P(name) + ".meta"
    if os.path.exists(mp): return
    tpl = open(P("chem_flame") + ".meta", encoding="utf8").read()
    g = hashlib.md5(("chronos-" + name).encode()).hexdigest()
    open(mp, "w", encoding="utf8").write(re.sub(r"guid: \w+", "guid: " + g, tpl, count=1)); print("  meta", name)

def put(name, im):
    im.save(P(name)); meta_for(name); print(name, im.size)

def main():
    flasks = ["flask_1_yellow", "flask_1_clear", "flask_1_brown", "flask_2_purple", "flask_2_white", "flask_3_water", "flask_3_hno3"]
    for n in flasks + ["chem_burner", "chem_tray", "chem_recipe_note", "chem_recipe_icon", "item_to_giay", "chem_book_note"]:
        put(n, Image.open(os.path.join(F, n + ".png")).convert("RGBA"))
    for n in ["chem_zoom_bg", "chem_reward_bg", "phong_phai_bg"]:
        put(n, Image.open(os.path.join(F, n + ".png")).convert("RGB"))
    # lua 3 khung + hieu ung hoat hinh
    for n in ["chem_flame_0", "chem_flame_1", "chem_flame_2", "chem_fx_puff", "chem_fx_drop", "chem_fx_bubble"]:
        put(n, Image.open(os.path.join(FX, n + ".png")).convert("RGBA"))
    put("chem_flame", Image.open(os.path.join(FX, "chem_flame_0.png")).convert("RGBA"))
    put("chem_gas_puff", Image.open(os.path.join(FX, "chem_fx_puff.png")).convert("RGBA"))
    # manh dan vo = nua truoc vo dan (net ve cua anh dan_phao goc), xoay nhe
    half = trim(Image.open(P("chem_dan_phao_right")).convert("RGBA"))
    put("item_manh_dan_vo", trim(half.rotate(-12, expand=True, resample=Image.BICUBIC)))
    # do vat tren ban phong phai (ban: sau y=905, truoc y=1015, x 705..2045)
    c = Image.new("RGBA", (2752, 1536), (0, 0, 0, 0))
    def place(name, cx, base, h):
        im = trim(Image.open(P(name)).convert("RGBA")); w = int(im.width * h / im.height)
        im = im.resize((w, h), Image.LANCZOS)
        sh = Image.new("RGBA", c.size, (0, 0, 0, 0)); ImageDraw.Draw(sh).ellipse([cx - w * 0.45, base - 10, cx + w * 0.45, base + 10], fill=(0, 0, 0, 90))
        c.alpha_composite(sh.filter(ImageFilter.GaussianBlur(4))); c.alpha_composite(im, (cx - w // 2, base - h))
    place("chem_tray", 1010, 990, 100)
    place("chem_burner", 1270, 992, 215)
    place("flask_2_purple", 1520, 975, 150)
    place("flask_1_yellow", 1625, 980, 150)
    place("flask_3_water", 1730, 975, 150)
    put("chem_ban_props", c)

if __name__ == "__main__":
    main()
