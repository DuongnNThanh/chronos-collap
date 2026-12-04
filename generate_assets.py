import math
import os
from PIL import Image, ImageDraw, ImageFilter

SPRITES_DIR = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap\Assets\Sprites\man_1"
os.makedirs(SPRITES_DIR, exist_ok=True)

# 1. room_left_bg.png (1920x1080) - Phòng bên trái: Bàn điều chế hóa học thời 1910s
def gen_room_left_bg():
    w, h = 1920, 1080
    img = Image.new("RGBA", (w, h), (26, 21, 18, 255))
    draw = ImageDraw.Draw(img)
    
    # Tường gỗ cổ điển
    for x in range(0, w, 80):
        shade = 22 + (x % 3) * 3
        draw.rectangle([x, 0, x + 76, 750], fill=(shade, shade - 5, shade - 8, 255))
        draw.line([x + 76, 0, x + 76, 750], fill=(12, 10, 8, 255), width=4)
        
    # Kệ sách/đồ trên cao
    draw.rectangle([150, 180, 1770, 210], fill=(45, 30, 20, 255))
    draw.rectangle([170, 100, 220, 180], fill=(80, 45, 30, 255)) # Sách 1
    draw.rectangle([230, 110, 275, 180], fill=(30, 60, 50, 255)) # Sách 2
    draw.rectangle([285, 95, 340, 180], fill=(70, 25, 25, 255))  # Sách 3
    
    # Nến trên kệ
    draw.rectangle([450, 140, 475, 180], fill=(210, 195, 160, 255))
    draw.ellipse([455, 120, 470, 140], fill=(255, 180, 40, 255))
    
    # Sàn nhà
    draw.rectangle([0, 750, w, h], fill=(18, 14, 12, 255))
    for y in range(750, h, 60):
        draw.line([0, y, w, y], fill=(10, 8, 6, 255), width=3)
        
    # Bàn điều chế gỗ lớn
    draw.rectangle([250, 620, 1670, 950], fill=(55, 38, 26, 255))
    draw.rectangle([230, 600, 1690, 640], fill=(70, 48, 32, 255)) # Mặt bàn
    draw.rectangle([280, 640, 360, 980], fill=(42, 28, 18, 255))  # Chân bàn trái
    draw.rectangle([1560, 640, 1640, 980], fill=(42, 28, 18, 255)) # Chân bàn phải
    
    # Chiếc nến và giá thí nghiệm
    draw.rectangle([850, 480, 880, 600], fill=(50, 48, 45, 255))
    draw.rectangle([820, 470, 1100, 485], fill=(65, 60, 55, 255))
    
    img.save(os.path.join(SPRITES_DIR, "room_left_bg.png"))
    print("Generated room_left_bg.png")

# 2. room_right_bg.png (1920x1080) - Phòng bên phải: Bàn làm việc & đèn cồn y tế
def gen_room_right_bg():
    w, h = 1920, 1080
    img = Image.new("RGBA", (w, h), (24, 20, 22, 255))
    draw = ImageDraw.Draw(img)
    
    # Tường họa tiết hoa văn sẫm màu
    for x in range(0, w, 100):
        draw.rectangle([x, 0, x + 96, 750], fill=(28, 22, 24, 255))
        draw.line([x + 96, 0, x + 96, 750], fill=(14, 11, 12, 255), width=4)
        
    # Sàn gạch caro tối
    draw.rectangle([0, 750, w, h], fill=(20, 16, 17, 255))
    for y in range(750, h, 70):
        draw.line([0, y, w, y], fill=(12, 10, 11, 255), width=3)
        
    # Bàn làm việc y tế thời chiến
    draw.rectangle([350, 580, 1570, 960], fill=(48, 35, 28, 255))
    draw.rectangle([320, 560, 1600, 600], fill=(62, 45, 36, 255))
    draw.rectangle([380, 600, 450, 990], fill=(36, 25, 20, 255))
    draw.rectangle([1470, 600, 1540, 990], fill=(36, 25, 20, 255))
    
    # Tủ sách/thuốc phía sau góc
    draw.rectangle([1400, 150, 1850, 750], fill=(38, 28, 22, 255))
    draw.rectangle([1420, 200, 1830, 220], fill=(55, 40, 30, 255))
    draw.rectangle([1420, 380, 1830, 400], fill=(55, 40, 30, 255))
    draw.rectangle([1420, 560, 1830, 580], fill=(55, 40, 30, 255))
    
    img.save(os.path.join(SPRITES_DIR, "room_right_bg.png"))
    print("Generated room_right_bg.png")

# 3. flask_set.png (800x400) - Bộ 3 bình hóa chất đánh số 1, 2, 3
def gen_flask_set():
    w, h = 800, 400
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    # Hàm vẽ bình thí nghiệm
    def draw_flask(cx, cy, liquid_color, num_str):
        # Đáy bình nón Erlenmeyer
        pts = [(cx - 20, cy - 80), (cx + 20, cy - 80), (cx + 80, cy + 90), (cx - 80, cy + 90)]
        draw.polygon(pts, fill=(220, 230, 235, 40), outline=(200, 220, 230, 200))
        # Dung dịch
        liquid_pts = [(cx - 55, cy + 10), (cx + 55, cy + 10), (cx + 76, cy + 86), (cx - 76, cy + 86)]
        draw.polygon(liquid_pts, fill=liquid_color)
        # Cổ bình
        draw.rectangle([cx - 22, cy - 130, cx + 22, cy - 80], fill=(220, 230, 235, 50), outline=(200, 220, 230, 200))
        # Nút bần
        draw.rectangle([cx - 20, cy - 145, cx + 20, cy - 128], fill=(160, 110, 60, 255))
        # Nhãn giấy số
        draw.rectangle([cx - 25, cy + 20, cx + 25, cy + 60], fill=(230, 220, 190, 240), outline=(80, 60, 40, 200))
        
    # Bình 1: Nước tiểu vàng
    draw_flask(160, 220, (220, 180, 50, 200), "1")
    # Bình 2: Thuốc tím
    draw_flask(400, 220, (120, 20, 140, 220), "2")
    # Bình 3: Nước trong
    draw_flask(640, 220, (170, 210, 240, 160), "3")
    
    img.save(os.path.join(SPRITES_DIR, "flask_set.png"))
    print("Generated flask_set.png")

# 4. vo_dan_phao.png (300x600) - Vỏ đạn pháo lớn
def gen_vo_dan_phao():
    w, h = 300, 600
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    # Thân vỏ đạn đồng brass
    body_pts = [(70, 540), (230, 540), (220, 140), (80, 140)]
    draw.polygon(body_pts, fill=(185, 140, 60, 255), outline=(90, 65, 25, 255))
    
    # Đầu đạn bo tròn
    draw.chord([80, 60, 220, 220], 180, 360, fill=(165, 120, 50, 255), outline=(90, 65, 25, 255))
    
    # Rãnh đáy đạn
    draw.rectangle([55, 540, 245, 570], fill=(145, 105, 40, 255), outline=(70, 50, 20, 255))
    # Vết xước kim loại
    draw.line([100, 180, 105, 480], fill=(225, 185, 90, 160), width=4)
    draw.line([190, 200, 192, 500], fill=(110, 80, 30, 180), width=5)
    
    img.save(os.path.join(SPRITES_DIR, "vo_dan_phao.png"))
    print("Generated vo_dan_phao.png")

# 5. den_con.png (300x400) - Đèn cồn y tế & van điều chỉnh
def gen_den_con():
    w, h = 300, 400
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    # Thân đèn thủy tinh bầu tròn
    draw.ellipse([60, 190, 240, 360], fill=(200, 220, 230, 140), outline=(140, 160, 170, 230), width=3)
    # Dung dịch cồn bên trong
    draw.chord([65, 195, 235, 355], 0, 180, fill=(140, 190, 220, 160))
    # Cổ kim loại
    draw.rectangle([125, 140, 175, 190], fill=(160, 130, 60, 255), outline=(90, 70, 30, 255))
    # Van xoay điều chỉnh
    draw.rectangle([175, 155, 215, 175], fill=(190, 50, 40, 255), outline=(80, 20, 20, 255))
    # Bấc đèn
    draw.rectangle([142, 115, 158, 140], fill=(220, 210, 190, 255))
    # Ngọn lửa
    flame_pts = [(150, 40), (125, 95), (135, 120), (165, 120), (175, 95)]
    draw.polygon(flame_pts, fill=(255, 140, 20, 230))
    flame_inner = [(150, 65), (138, 100), (142, 118), (158, 118), (162, 100)]
    draw.polygon(flame_inner, fill=(255, 230, 80, 255))
    
    img.save(os.path.join(SPRITES_DIR, "den_con.png"))
    print("Generated den_con.png")

# 6. lo_thuy_tinh.png (160x360) - Lọ thủy tinh nắp niêm phong sáp đỏ
def gen_lo_thuy_tinh():
    w, h = 160, 360
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    # Ống thủy tinh dài
    draw.rectangle([35, 80, 125, 310], fill=(210, 230, 240, 120), outline=(160, 180, 190, 220), width=3)
    draw.chord([35, 270, 125, 335], 0, 180, fill=(210, 230, 240, 120), outline=(160, 180, 190, 220), width=3)
    
    # Cuộn giấy nhỏ bên trong
    draw.rectangle([55, 150, 105, 280], fill=(235, 220, 185, 240), outline=(120, 100, 70, 200))
    draw.line([60, 180, 100, 180], fill=(80, 60, 40, 180), width=2)
    draw.line([60, 210, 100, 210], fill=(80, 60, 40, 180), width=2)
    
    # Sáp đỏ niêm phong dày phủ nắp
    draw.ellipse([30, 45, 130, 95], fill=(160, 25, 20, 255), outline=(90, 15, 10, 255))
    # Vết sáp chảy xuống cổ lọ
    draw.polygon([(45, 80), (55, 130), (65, 80)], fill=(160, 25, 20, 255))
    draw.polygon([(90, 80), (100, 115), (110, 80)], fill=(160, 25, 20, 255))
    
    img.save(os.path.join(SPRITES_DIR, "lo_thuy_tinh.png"))
    print("Generated lo_thuy_tinh.png")

# 7. cai_toc.png (240x120) - Chiếc cài tóc của con gái
def gen_cai_toc():
    w, h = 240, 120
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    # Thanh kẹp bạc cổ
    draw.line([30, 60, 210, 60], fill=(190, 185, 180, 255), width=8)
    draw.line([30, 72, 190, 72], fill=(140, 135, 130, 255), width=4)
    
    # Họa tiết hoa văn kim loại chạm trổ
    for x in range(50, 190, 30):
        draw.ellipse([x - 12, 45, x + 12, 75], fill=(215, 195, 160, 255), outline=(110, 95, 70, 255), width=2)
        draw.ellipse([x - 4, 53, x + 4, 67], fill=(160, 40, 40, 255)) # Viên đá đỏ nhỏ
        
    img.save(os.path.join(SPRITES_DIR, "cai_toc.png"))
    print("Generated cai_toc.png")

# 8. corkboard.png (1200x800) - Bảng điều tra Corkboard
def gen_corkboard():
    w, h = 1200, 800
    img = Image.new("RGBA", (w, h), (40, 28, 20, 255))
    draw = ImageDraw.Draw(img)
    
    # Khung gỗ viền ngoài
    draw.rectangle([0, 0, w, h], outline=(65, 45, 28, 255), width=35)
    # Nền bảng bần bọt gỗ nâu ấm
    draw.rectangle([35, 35, w - 35, h - 35], fill=(175, 135, 90, 255))
    
    # Tờ báo ám sát 1914 ở giữa
    bx, by, bw, bh = 460, 260, 280, 300
    draw.rectangle([bx, by, bx + bw, by + bh], fill=(235, 225, 205, 255), outline=(100, 85, 70, 255), width=2)
    # Tiêu đề báo
    draw.rectangle([bx + 20, by + 25, bx + bw - 20, by + 50], fill=(45, 40, 35, 255))
    # Dòng chữ báo
    for y in range(by + 70, by + bh - 20, 18):
        draw.line([bx + 20, y, bx + bw - 20, y], fill=(85, 75, 65, 200), width=3)
        
    # Ghim đỏ tờ báo
    draw.ellipse([bx + bw // 2 - 8, by + 8, bx + bw // 2 + 8, by + 24], fill=(190, 30, 25, 255))
    
    # 3 Khung ảnh xung quanh
    frames = [
        (140, 120, "Khung Vợ"),
        (880, 120, "Khung Em trai"),
        (510, 580, "Khung Con gái")
    ]
    for fx, fy, _ in frames:
        draw.rectangle([fx, fy, fx + 180, fy + 160], fill=(60, 45, 35, 255), outline=(110, 85, 55, 255), width=6)
        draw.rectangle([fx + 15, fy + 15, fx + 165, fy + 145], fill=(210, 200, 185, 150))
        # Ghim ảnh
        draw.ellipse([fx + 83, fy + 5, fx + 97, fy + 19], fill=(180, 30, 20, 255))
        
    img.save(os.path.join(SPRITES_DIR, "corkboard.png"))
    print("Generated corkboard.png")

if __name__ == "__main__":
    gen_room_left_bg()
    gen_room_right_bg()
    gen_flask_set()
    gen_vo_dan_phao()
    gen_den_con()
    gen_lo_thuy_tinh()
    gen_cai_toc()
    gen_corkboard()
    print("All 8 sprite assets successfully created!")
