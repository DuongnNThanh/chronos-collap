"""Tao lop chu (nen trong suot) cho giay/so tay; Blender se dan len tam giay 3D."""
import os
from PIL import Image, ImageDraw, ImageFont
OUT = r"d:\tools\blender_out\tex"
os.makedirs(OUT, exist_ok=True)
FONT = r"C:\Windows\Fonts\palai.ttf"
INK = (34, 30, 48, 255)
RED = (96, 24, 24, 255)

def wrap(d, text, f, maxw):
    lines = []
    for para in text.split("\n"):
        cur = ""
        for w in para.split(" "):
            t = (cur + " " + w).strip()
            if d.textlength(t, font=f) <= maxw: cur = t
            else: lines.append(cur); cur = w
        lines.append(cur)
    return lines

def layer(name, size, title, body, fs, pad=0.09, title_scale=1.25, lead=1.5, center_title=True, valign="top"):
    w, h = size
    im = Image.new("RGBA", size, (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    x0 = int(w * pad); y = int(h * pad)
    if title:
        tf = ImageFont.truetype(FONT, int(fs * title_scale))
        d.text((w // 2, y + fs * 0.6), title, font=tf, fill=RED, anchor="mm"); y += int(fs * 2.1)
    f = ImageFont.truetype(FONT, fs)
    lines = wrap(d, body, f, w - 2 * x0)
    if valign == "middle":
        y = (h - len(lines) * int(fs * lead)) // 2
    for ln in lines:
        d.text((x0, y), ln, font=f, fill=INK); y += int(fs * lead)
    im.save(os.path.join(OUT, name)); print(name)

# giay cong thuc (khong co chu thich nao khac ngoai cong thuc)
layer("tex_recipe.png", (1650, 1200), "CÔNG THỨC", "1 + đốt\n2 + đốt\n2 dẫn khí qua 1\n(1+2) + 3 = HNO3", 100, lead=1.6)
layer("tex_icon.png", (450, 540), "", "1 + đốt\n2 + đốt\n2 dẫn khí qua 1\n(1+2) + 3", 46, pad=0.12, lead=1.5)
layer("tex_giay.png", (840, 1140), "", "Người công nhân thiệt mạng thảm khốc tại nhà máy đạn pháo.", 74, pad=0.12, lead=1.5, valign="middle")
layer("tex_book_l.png", (1000, 1300), "", "Ngày 12 tháng 3.\nEm lại xuống xưởng đạn pháo từ sáng sớm. Anh dặn đừng vào kho cuối dãy mà em không nghe.\nTrong vỏ đạn lớn có thứ gì đó bị khắc bên trong, chỉ axit mới làm nó lộ ra.", 56, pad=0.1, lead=1.55)
layer("tex_book_r.png", (1000, 1300), "", "Muốn có axit nitric: lấy nước tiểu, thuốc tím và nước ở phòng thí nghiệm.\nĐọc công thức dán trên bàn.\nĐừng hít khí nâu.", 56, pad=0.1, lead=1.55)
