import math
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

SPRITES_DIR = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap\Assets\Sprites\man_1"
os.makedirs(SPRITES_DIR, exist_ok=True)

# Bảng màu chuẩn từ bức ảnh người dùng cung cấp
COLOR_WALL = (190, 181, 182, 255)         # Màu tường kem xám
COLOR_WALL_SHADOW = (165, 156, 157, 255)  # Bóng góc tường
COLOR_SKIRTING = (35, 32, 33, 255)        # Chân tường gỗ đen
COLOR_FLOOR = (50, 50, 50, 255)           # Sàn gỗ sẫm
COLOR_FLOOR_LINE = (22, 20, 21, 255)      # Rãnh sàn gỗ
COLOR_DESK_TOP = (73, 62, 58, 255)        # Mặt bàn gỗ nâu trầm
COLOR_DESK_BODY = (60, 50, 46, 255)       # Thân bàn gỗ
COLOR_DESK_LEG = (48, 40, 36, 255)        # Chân bàn
COLOR_OUTLINE = (18, 16, 17, 255)         # Nét mực viền đen vẽ tay
COLOR_HIGHLIGHT = (95, 82, 77, 255)       # Ánh sáng viền gỗ

def draw_hand_line(draw, points, fill=COLOR_OUTLINE, width=4):
    """Vẽ đường viền đen mực vẽ tay nét đanh kiểu Rusty Lake"""
    draw.line(points, fill=fill, width=width, joint="curve")

def draw_beveled_rect(draw, bbox, fill, outline=COLOR_OUTLINE, width=4):
    """Vẽ hình chữ nhật viền mực nét tay"""
    draw.rectangle(bbox, fill=fill, outline=outline, width=width)

# ==============================================================================
# 1. room_right_bg.png (1920x1080) - Căn phòng bên phải phong cách chuẩn Rusty Lake
# ==============================================================================
def gen_room_right_bg():
    w, h = 1920, 1080
    img = Image.new("RGBA", (w, h), COLOR_WALL)
    draw = ImageDraw.Draw(img)

    # 1. Tường & góc tường trái/phải
    draw.rectangle([0, 0, 40, 800], fill=COLOR_WALL_SHADOW)
    draw.rectangle([w - 40, 0, w, 800], fill=COLOR_WALL_SHADOW)
    draw_hand_line(draw, [(40, 0), (40, 800)], width=3)
    draw_hand_line(draw, [(w - 40, 0), (w - 40, 800)], width=3)

    # 2. Chân tường (Skirting board / baseboard)
    draw.rectangle([0, 785, w, 815], fill=COLOR_SKIRTING, outline=COLOR_OUTLINE, width=3)
    draw.line([0, 792, w, 792], fill=(55, 50, 52, 255), width=2)

    # 3. Sàn gỗ sẫm màu với các ván sàn chạy dọc
    draw.rectangle([0, 815, w, h], fill=COLOR_FLOOR)
    for x in range(0, w, 65):
        # Đường kẻ rãnh sàn hơi uốn cong/nghiêng nhẹ tự nhiên
        draw.line([x, 815, x, h], fill=COLOR_FLOOR_LINE, width=3)
        # Vân gỗ ngẫu nhiên
        if (x // 65) % 2 == 0:
            draw.line([x + 25, 830, x + 25, 870], fill=(38, 38, 38, 255), width=2)
            draw.line([x + 35, 930, x + 35, 990], fill=(38, 38, 38, 255), width=2)

    # 4. Kệ gỗ nhỏ treo tường phía trên bên phải (để đồ đạc, sách hóa học)
    draw_beveled_rect(draw, [1250, 200, 1750, 230], fill=(65, 52, 45, 255))
    # Chân đỡ kệ hình tam giác
    draw.polygon([(1290, 230), (1290, 290), (1310, 230)], fill=(40, 32, 28, 255), outline=COLOR_OUTLINE)
    draw.polygon([(1710, 230), (1710, 290), (1690, 230)], fill=(40, 32, 28, 255), outline=COLOR_OUTLINE)
    # Sách / lọ trang trí trên kệ
    draw_beveled_rect(draw, [1330, 110, 1375, 200], fill=(95, 45, 40, 255))
    draw_beveled_rect(draw, [1380, 125, 1420, 200], fill=(45, 75, 65, 255))
    draw_beveled_rect(draw, [1425, 105, 1475, 200], fill=(110, 85, 45, 255))
    draw_beveled_rect(draw, [1480, 140, 1540, 200], fill=(50, 50, 75, 255))
    # Bình hóa chất trang trí trên kệ
    draw.polygon([(1620, 150), (1640, 150), (1660, 200), (1600, 200)], fill=(120, 140, 150, 180), outline=COLOR_OUTLINE, width=2)
    draw.rectangle([1625, 135, 1635, 150], fill=(140, 155, 165, 200), outline=COLOR_OUTLINE, width=2)

    # 5. Chiếc bàn gỗ thí nghiệm lớn (Kiểu dáng y hệt bàn trong ảnh mẫu)
    # Tọa độ bàn: cx ~ 960, top ~ 590, width ~ 1100
    bx1, by1, bx2, by2 = 410, 590, 1510, 990
    
    # 4 Chân bàn
    # Chân trước trái
    draw_beveled_rect(draw, [bx1 + 30, by1 + 70, bx1 + 85, by2], fill=COLOR_DESK_LEG)
    # Chân sau trái
    draw_beveled_rect(draw, [bx1 + 105, by1 + 60, bx1 + 145, by2 - 40], fill=(30, 25, 22, 255))
    # Chân trước phải
    draw_beveled_rect(draw, [bx2 - 85, by1 + 70, bx2 - 30, by2], fill=COLOR_DESK_LEG)
    # Chân sau phải
    draw_beveled_rect(draw, [bx2 - 145, by1 + 60, bx2 - 105, by2 - 40], fill=(30, 25, 22, 255))

    # Tấm quây ngang chân bàn
    draw_beveled_rect(draw, [bx1 + 45, by1 + 45, bx2 - 45, by1 + 115], fill=COLOR_DESK_BODY)
    # Ngăn kéo bàn
    draw_beveled_rect(draw, [bx1 + 180, by1 + 55, bx2 - 180, by1 + 105], fill=(55, 45, 41, 255))
    # Tay nắm kim loại ngăn kéo
    draw.rectangle([940, by1 + 75, 980, by1 + 85], fill=(160, 145, 120, 255), outline=COLOR_OUTLINE, width=2)

    # Mặt bàn dày viền đen
    draw_beveled_rect(draw, [bx1, by1, bx2, by1 + 45], fill=COLOR_DESK_TOP, width=5)
    # Đường bóng sáng mép trên mặt bàn
    draw.line([bx1 + 4, by1 + 4, bx2 - 4, by1 + 4], fill=COLOR_HIGHLIGHT, width=2)

    # 6. Các vật thể trên mặt bàn (Mô phỏng thu nhỏ nhìn từ xa)
    # Khay kim loại đựng đạn (ở bên trái mặt bàn)
    draw_beveled_rect(draw, [bx1 + 80, by1 - 25, bx1 + 320, by1 + 5], fill=(120, 125, 130, 255), width=3)
    # Giá đun & đèn cồn (ở giữa)
    draw.rectangle([bx1 + 420, by1 - 45, bx1 + 540, by1 - 38], fill=(45, 45, 48, 255), outline=COLOR_OUTLINE, width=2)
    draw.line([bx1 + 430, by1 - 38, bx1 + 430, by1], fill=COLOR_OUTLINE, width=3)
    draw.line([bx1 + 530, by1 - 38, bx1 + 530, by1], fill=COLOR_OUTLINE, width=3)
    # Đèn cồn nhỏ dưới giá
    draw.ellipse([bx1 + 455, by1 - 30, bx1 + 505, by1], fill=(160, 185, 195, 200), outline=COLOR_OUTLINE, width=2)
    # Ngọn lửa nhỏ
    draw.polygon([(bx1 + 480, by1 - 45), (bx1 + 472, by1 - 32), (bx1 + 488, by1 - 32)], fill=(255, 140, 20, 255), outline=COLOR_OUTLINE)

    # Kệ đựng 3 lọ hóa chất (ở bên phải mặt bàn)
    draw_beveled_rect(draw, [bx1 + 620, by1 - 10, bx1 + 960, by1 + 5], fill=(100, 80, 65, 255), width=3)
    # 3 Lọ hóa chất nhỏ
    # Lọ 1 (vàng)
    draw.rectangle([bx1 + 660, by1 - 65, bx1 + 710, by1 - 10], fill=(235, 195, 55, 220), outline=COLOR_OUTLINE, width=2)
    draw.rectangle([bx1 + 675, by1 - 80, bx1 + 695, by1 - 65], fill=(200, 215, 225, 180), outline=COLOR_OUTLINE, width=2)
    # Lọ 2 (tím)
    draw.rectangle([bx1 + 760, by1 - 65, bx1 + 810, by1 - 10], fill=(130, 25, 150, 220), outline=COLOR_OUTLINE, width=2)
    draw.rectangle([bx1 + 775, by1 - 80, bx1 + 795, by1 - 65], fill=(200, 215, 225, 180), outline=COLOR_OUTLINE, width=2)
    # Lọ 3 (nước trong)
    draw.rectangle([bx1 + 860, by1 - 65, bx1 + 910, by1 - 10], fill=(185, 220, 240, 180), outline=COLOR_OUTLINE, width=2)
    draw.rectangle([bx1 + 875, by1 - 80, bx1 + 895, by1 - 65], fill=(200, 215, 225, 180), outline=COLOR_OUTLINE, width=2)

    # Tờ giấy ghi công thức đặt bên cạnh khay
    paper_pts = [(bx1 + 340, by1 - 15), (bx1 + 400, by1 - 12), (bx1 + 395, by1 + 15), (bx1 + 335, by1 + 12)]
    draw.polygon(paper_pts, fill=(230, 220, 195, 255), outline=COLOR_OUTLINE, width=2)

    img.save(os.path.join(SPRITES_DIR, "room_right_bg.png"))
    print("Generated room_right_bg.png successfully!")

# ==============================================================================
# 2. desk_right_zoom_bg.png (1920x1080) - Cận cảnh mặt bàn thao tác hóa chất
# ==============================================================================
def gen_desk_right_zoom_bg():
    w, h = 1920, 1080
    img = Image.new("RGBA", (w, h), COLOR_WALL)
    draw = ImageDraw.Draw(img)

    # Tường nền phía sau mặt bàn
    draw.rectangle([0, 0, w, 280], fill=COLOR_WALL)
    # Mép chân tường & mép bàn tiếp xúc tường
    draw.line([(0, 280), (w, 280)], fill=COLOR_OUTLINE, width=5)

    # Toàn bộ mặt bàn gỗ rộng lớn cho khu vực zoom thao tác
    draw.rectangle([0, 280, w, h], fill=COLOR_DESK_TOP)
    # Các vệt vân gỗ lớn trên mặt bàn
    for y in [380, 520, 680, 840, 990]:
        draw.line([0, y, w, y], fill=(62, 52, 48, 255), width=3)
        draw.line([100, y + 40, 350, y + 40], fill=(56, 46, 42, 255), width=2)
        draw.line([850, y + 60, 1200, y + 60], fill=(56, 46, 42, 255), width=2)
        draw.line([1500, y + 30, 1820, y + 30], fill=(56, 46, 42, 255), width=2)

    # Kệ gỗ đỡ 3 lọ hóa chất ở nửa trên bên phải
    draw_beveled_rect(draw, [1050, 340, 1850, 400], fill=(58, 48, 43, 255), width=4)
    draw.line([1050, 345, 1850, 345], fill=(85, 72, 66, 255), width=3)

    img.save(os.path.join(SPRITES_DIR, "desk_right_zoom_bg.png"))
    print("Generated desk_right_zoom_bg.png successfully!")

# ==============================================================================
# 3. Bộ sprite các Lọ Hóa Chất (Đế phẳng, nắp bần, nhãn giấy có số 1, 2, 3)
# ==============================================================================
def draw_detailed_flask(filename, liquid_color, label_text, is_gas=False, bottom_color=None):
    w, h = 260, 420
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    # Tọa độ bình: thân chai hình trụ bầu dục đáy phẳng
    cx = 130
    # Cổ bình
    draw.rectangle([cx - 30, 60, cx + 30, 140], fill=(210, 225, 235, 110), outline=COLOR_OUTLINE, width=4)
    # Miệng bình gờ thủy tinh
    draw.ellipse([cx - 38, 45, cx + 38, 70], fill=(225, 238, 245, 160), outline=COLOR_OUTLINE, width=4)
    # Nút bần gỗ nâu
    draw_beveled_rect(draw, [cx - 26, 25, cx + 26, 52], fill=(168, 118, 72, 255), width=3)

    # Thân bình lớn
    body_poly = [
        (cx - 30, 140), (cx + 30, 140),
        (cx + 95, 210), (cx + 95, 375),
        (cx - 95, 375), (cx - 95, 210)
    ]
    draw.polygon(body_poly, fill=(215, 230, 240, 70), outline=COLOR_OUTLINE)
    draw.line(body_poly + [(cx - 30, 140)], fill=COLOR_OUTLINE, width=4)

    # Chất lỏng / khí bên trong
    if is_gas:
        # Khí lấp đầy bình nhưng có độ trong mờ
        gas_poly = [
            (cx - 26, 145), (cx + 26, 145),
            (cx + 90, 212), (cx + 90, 370),
            (cx - 90, 370), (cx - 90, 212)
        ]
        draw.polygon(gas_poly, fill=liquid_color)
    else:
        # Mực chất lỏng dâng 2/3 bình
        liquid_poly = [
            (cx - 88, 235), (cx + 88, 235),
            (cx + 88, 370), (cx - 88, 370)
        ]
        draw.polygon(liquid_poly, fill=liquid_color)
        # Mặt thoáng chất lỏng
        draw.ellipse([cx - 88, 225, cx + 88, 245], fill=liquid_color, outline=COLOR_OUTLINE, width=3)

    # Nếu có cặn màu xanh ở đáy (cho lọ 2 sau khi đun: oxit)
    if bottom_color:
        draw.rectangle([cx - 88, 345, cx + 88, 370], fill=bottom_color)
        draw.ellipse([cx - 88, 335, cx + 88, 355], fill=bottom_color, outline=COLOR_OUTLINE, width=2)

    # Nhãn giấy vintage giữa thân bình
    lbl_w, lbl_h = 100, 75
    lx1, ly1 = cx - lbl_w // 2, 255
    lx2, ly2 = cx + lbl_w // 2, ly1 + lbl_h
    draw_beveled_rect(draw, [lx1, ly1, lx2, ly2], fill=(232, 222, 196, 255), width=3)
    # Đường viền trang trí nhãn
    draw.rectangle([lx1 + 6, ly1 + 6, lx2 - 6, ly2 - 6], outline=(140, 125, 100, 200), width=2)

    # Số trên nhãn (Vẽ nét tay đậm)
    if label_text == "1":
        draw.line([cx - 10, ly1 + 25, cx, ly1 + 15], fill=COLOR_OUTLINE, width=6)
        draw.line([cx, ly1 + 15, cx, ly1 + 55], fill=COLOR_OUTLINE, width=6)
        draw.line([cx - 18, ly1 + 55, cx + 18, ly1 + 55], fill=COLOR_OUTLINE, width=6)
    elif label_text == "2":
        draw.arc([cx - 16, ly1 + 14, cx + 16, ly1 + 36], 180, 360, fill=COLOR_OUTLINE, width=6)
        draw.line([cx + 14, ly1 + 25, cx - 14, ly1 + 55], fill=COLOR_OUTLINE, width=6)
        draw.line([cx - 18, ly1 + 55, cx + 18, ly1 + 55], fill=COLOR_OUTLINE, width=6)
    elif label_text == "3":
        draw.arc([cx - 16, ly1 + 12, cx + 16, ly1 + 34], 270, 90, fill=COLOR_OUTLINE, width=6)
        draw.arc([cx - 16, ly1 + 32, cx + 16, ly1 + 54], 270, 90, fill=COLOR_OUTLINE, width=6)
        draw.line([cx - 14, ly1 + 15, cx + 10, ly1 + 15], fill=COLOR_OUTLINE, width=6)
        draw.line([cx - 14, ly1 + 54, cx + 10, ly1 + 54], fill=COLOR_OUTLINE, width=6)
    elif label_text == "HNO3":
        # Nhãn chữ HNO3
        draw.line([cx - 30, ly1 + 20, cx - 30, ly1 + 50], fill=COLOR_OUTLINE, width=4) # H
        draw.line([cx - 15, ly1 + 20, cx - 15, ly1 + 50], fill=COLOR_OUTLINE, width=4)
        draw.line([cx - 30, ly1 + 35, cx - 15, ly1 + 35], fill=COLOR_OUTLINE, width=4)
        draw.line([cx - 5, ly1 + 50, cx - 5, ly1 + 20], fill=COLOR_OUTLINE, width=4)   # N
        draw.line([cx - 5, ly1 + 20, cx + 10, ly1 + 50], fill=COLOR_OUTLINE, width=4)
        draw.line([cx + 10, ly1 + 50, cx + 10, ly1 + 20], fill=COLOR_OUTLINE, width=4)
        draw.ellipse([cx + 18, ly1 + 22, cx + 38, ly1 + 48], outline=COLOR_OUTLINE, width=4) # O

    # Vệt phản chiếu ánh sáng thủy tinh dọc bên trái
    draw.line([cx - 80, 205, cx - 80, 360], fill=(255, 255, 255, 120), width=6)
    draw.line([cx - 24, 70, cx - 24, 130], fill=(255, 255, 255, 120), width=4)

    img.save(os.path.join(SPRITES_DIR, filename))
    print(f"Generated {filename}")

def gen_all_flasks():
    # Lọ 1: Ban đầu nước tiểu màu vàng đậm
    draw_detailed_flask("flask_1_yellow.png", (230, 185, 35, 220), "1")
    # Lọ 1 sau khi đun: Khí không màu NO (trong suốt mờ)
    draw_detailed_flask("flask_1_clear.png", (245, 245, 250, 45), "1", is_gas=True)
    # Lọ 1 sau khi nhận khí O2: Khí NO2 màu nâu đỏ đậm
    draw_detailed_flask("flask_1_brown.png", (165, 50, 20, 210), "1", is_gas=True)

    # Lọ 2: Ban đầu thuốc tím KMnO4 màu tím sẫm
    draw_detailed_flask("flask_2_purple.png", (115, 20, 135, 235), "2")
    # Lọ 2 sau khi đun: Lọ chuyển trắng, đáy cặn màu xanh đậm
    draw_detailed_flask("flask_2_white.png", (240, 242, 245, 190), "2", is_gas=False, bottom_color=(25, 90, 65, 240))

    # Lọ 3: Ban đầu nước lọc trong suốt
    draw_detailed_flask("flask_3_water.png", (170, 210, 235, 160), "3")
    # Lọ 3 sau khi dẫn NO2 vào: Chuyển axit HNO3 màu vàng nhạt
    draw_detailed_flask("flask_3_hno3.png", (225, 205, 75, 210), "3")
    # Lọ axit HNO3 thu nhỏ làm item trong túi đồ
    draw_detailed_flask("flask_hno3_item.png", (225, 205, 75, 220), "HNO3")

# ==============================================================================
# 4. Giá đun kim loại & Ngọn đèn cồn / ngọn lửa
# ==============================================================================
def gen_burner_stand():
    w, h = 320, 360
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    # 1. Giá kiềng 3 chân sắt đen
    # Vòng tròn đỡ bình trên cao
    draw.ellipse([60, 90, 260, 140], fill=(45, 42, 43, 255), outline=COLOR_OUTLINE, width=5)
    draw.ellipse([80, 100, 240, 130], fill=(0, 0, 0, 0), outline=COLOR_OUTLINE, width=4)
    # Lưới thép tản nhiệt phía trên
    for i in range(95, 225, 25):
        draw.line([i, 105, i, 125], fill=(70, 65, 68, 255), width=2)

    # Chân sắt kiềng nối xuống bàn
    draw.line([75, 125, 30, 340], fill=(45, 42, 43, 255), width=7)
    draw.line([245, 125, 290, 340], fill=(45, 42, 43, 255), width=7)
    draw.line([160, 135, 160, 320], fill=(35, 32, 33, 255), width=7)
    # Chân đế bọc tròn
    draw.ellipse([20, 332, 40, 348], fill=COLOR_OUTLINE)
    draw.ellipse([280, 332, 300, 348], fill=COLOR_OUTLINE)

    # 2. Đèn cồn thủy tinh đặt bên dưới giá
    draw.ellipse([100, 230, 220, 330], fill=(195, 215, 225, 180), outline=COLOR_OUTLINE, width=4)
    draw.chord([105, 235, 215, 325], 0, 180, fill=(140, 190, 215, 210)) # Cồn trong suốt
    draw.rectangle([142, 195, 178, 235], fill=(160, 135, 75, 255), outline=COLOR_OUTLINE, width=3) # Cổ kim loại
    draw.rectangle([152, 175, 168, 198], fill=(225, 220, 205, 255)) # Bấc đèn

    # 3. Ngọn lửa cháy ấm áp viền đen
    flame_pts = [(160, 95), (135, 145), (145, 175), (175, 175), (185, 145)]
    draw.polygon(flame_pts, fill=(255, 135, 25, 240), outline=COLOR_OUTLINE, width=3)
    flame_inner = [(160, 120), (148, 152), (152, 172), (168, 172), (172, 152)]
    draw.polygon(flame_inner, fill=(255, 235, 90, 255))

    img.save(os.path.join(SPRITES_DIR, "burner_stand.png"))
    print("Generated burner_stand.png")

# ==============================================================================
# 5. Các ống dẫn khí thủy tinh (Nối lọ 2 sang 1, lọ 1 sang 3)
# ==============================================================================
def gen_gas_tubes():
    # Ống chữ U ngược kết nối
    w, h = 420, 220
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    # Vẽ ống thủy tinh cong chữ U ngược
    tube_path = [
        (60, 200), (60, 70), (90, 40),
        (330, 40), (360, 70), (360, 200)
    ]
    # Nét viền ngoài
    draw.line(tube_path, fill=COLOR_OUTLINE, width=18, joint="curve")
    # Lòng thủy tinh trong suốt
    draw.line(tube_path, fill=(220, 235, 245, 220), width=10, joint="curve")
    # Vệt bóng sáng
    draw.line([(70, 75), (95, 50), (325, 50), (350, 75)], fill=(255, 255, 255, 200), width=3)

    img.save(os.path.join(SPRITES_DIR, "gas_tube.png"))
    print("Generated gas_tube.png")

# ==============================================================================
# 6. Khay kim loại & Các trạng thái ăn mòn viên đạn pháo
# ==============================================================================
def gen_trays():
    w, h = 600, 320

    # 1. Khay trống
    img_empty = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw_e = ImageDraw.Draw(img_empty)
    # Khay kim loại tráng men hình oval/chữ nhật bo tròn
    draw_e.ellipse([40, 50, 560, 270], fill=(130, 135, 140, 255), outline=COLOR_OUTLINE, width=6)
    draw_e.ellipse([65, 70, 535, 250], fill=(155, 160, 165, 255), outline=COLOR_OUTLINE, width=4)
    # Vết xước kim loại trong lòng khay
    draw_e.line([120, 140, 260, 150], fill=(110, 115, 120, 255), width=2)
    draw_e.line([320, 180, 440, 175], fill=(110, 115, 120, 255), width=2)
    img_empty.save(os.path.join(SPRITES_DIR, "tray_empty.png"))
    print("Generated tray_empty.png")

    # 2. Khay đang sủi bọt axit ăn mòn
    img_corroding = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw_c = ImageDraw.Draw(img_corroding)
    draw_c.ellipse([40, 50, 560, 270], fill=(130, 135, 140, 255), outline=COLOR_OUTLINE, width=6)
    draw_c.ellipse([65, 70, 535, 250], fill=(155, 160, 165, 255), outline=COLOR_OUTLINE, width=4)
    # Axit vàng sủi bọt ngập đáy
    draw_c.ellipse([140, 100, 460, 220], fill=(215, 195, 65, 210), outline=COLOR_OUTLINE, width=3)
    # Các bong bóng khí axit bốc lên
    bubbles = [(220, 130, 16), (280, 110, 22), (340, 140, 18), (250, 160, 14), (320, 170, 20), (380, 120, 15)]
    for bx, by, br in bubbles:
        draw_c.ellipse([bx - br, by - br, bx + br, by + br], fill=(245, 235, 140, 230), outline=COLOR_OUTLINE, width=2)
        draw_c.ellipse([bx - br//2, by - br//2, bx - br//4, by - br//4], fill=(255, 255, 255, 255))
    # Khói axit bốc lên mờ mờ
    img_corroding.save(os.path.join(SPRITES_DIR, "tray_corroding.png"))
    print("Generated tray_corroding.png")

    # 3. Khay mở ra lộ các vật phẩm bên trong
    img_opened = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw_o = ImageDraw.Draw(img_opened)
    draw_o.ellipse([40, 50, 560, 270], fill=(130, 135, 140, 255), outline=COLOR_OUTLINE, width=6)
    draw_o.ellipse([65, 70, 535, 250], fill=(155, 160, 165, 255), outline=COLOR_OUTLINE, width=4)
    # Vết axit đã nguội đọng lại
    draw_o.ellipse([160, 115, 440, 210], fill=(185, 175, 95, 150))
    # Vỏ đạn vỡ làm đôi nằm 2 bên
    draw_o.polygon([(110, 130), (170, 110), (190, 180), (130, 200)], fill=(145, 105, 45, 255), outline=COLOR_OUTLINE, width=3)
    draw_o.polygon([(410, 120), (470, 140), (450, 210), (390, 190)], fill=(145, 105, 45, 255), outline=COLOR_OUTLINE, width=3)

    img_opened.save(os.path.join(SPRITES_DIR, "tray_opened_items.png"))
    print("Generated tray_opened_items.png")

# ==============================================================================
# 7. Tờ giấy công thức & Tờ giấy báo tử người em & Kỷ vật
# ==============================================================================
def gen_notes_and_mementos():
    # 1. Tờ giấy ghi công thức
    w, h = 480, 340
    img_formula = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw_f = ImageDraw.Draw(img_formula)
    # Giấy ngả vàng viền hơi rách mép phong cách Rusty Lake
    pts = [(20, 25), (450, 15), (460, 315), (35, 325)]
    draw_f.polygon(pts, fill=(235, 222, 195, 255), outline=COLOR_OUTLINE)
    draw_f.line(pts + [(20, 25)], fill=COLOR_OUTLINE, width=4)

    # Nét chữ viết tay công thức
    # Dòng 1: "1 + đun"
    draw_f.line([60, 75, 180, 75], fill=(50, 42, 38, 255), width=5)
    draw_f.line([195, 65, 195, 85], fill=(50, 42, 38, 255), width=4) # dấu +
    draw_f.line([185, 75, 205, 75], fill=(50, 42, 38, 255), width=4)
    draw_f.line([220, 75, 380, 75], fill=(50, 42, 38, 255), width=5)

    # Dòng 2: "2 + đun"
    draw_f.line([60, 135, 180, 135], fill=(50, 42, 38, 255), width=5)
    draw_f.line([195, 125, 195, 145], fill=(50, 42, 38, 255), width=4)
    draw_f.line([185, 135, 205, 135], fill=(50, 42, 38, 255), width=4)
    draw_f.line([220, 135, 380, 135], fill=(50, 42, 38, 255), width=5)

    # Dòng 3: "2 dẫn khí qua 1"
    draw_f.line([60, 195, 410, 195], fill=(50, 42, 38, 255), width=5)

    # Dòng 4: "(1 + 2) + 3 = HNO3"
    draw_f.line([60, 255, 260, 255], fill=(50, 42, 38, 255), width=5)
    draw_f.line([275, 250, 305, 250], fill=(50, 42, 38, 255), width=4) # dấu =
    draw_f.line([275, 260, 305, 260], fill=(50, 42, 38, 255), width=4)
    draw_f.line([320, 255, 420, 255], fill=(160, 35, 25, 255), width=6) # Chữ HNO3 màu mực đỏ sậm

    img_formula.save(os.path.join(SPRITES_DIR, "formula_note.png"))
    print("Generated formula_note.png")

    # 2. Tờ giấy báo tử người em: "người công nhân thiệt mạng thảm khốc tại nhà máy đạn pháo"
    img_note = Image.new("RGBA", (500, 360), (0, 0, 0, 0))
    draw_n = ImageDraw.Draw(img_note)
    draw_n.polygon([(30, 20), (470, 25), (465, 340), (25, 335)], fill=(238, 226, 202, 255), outline=COLOR_OUTLINE, width=4)
    # Con dấu đỏ tròn thời chiến
    draw_n.ellipse([340, 210, 430, 300], outline=(175, 40, 35, 220), width=4)
    draw_n.ellipse([355, 225, 415, 285], outline=(175, 40, 35, 180), width=2)
    # Các dòng chữ báo tử
    for y in range(70, 250, 30):
        draw_n.line([60, y, 420, y], fill=(45, 38, 35, 255), width=4)
    draw_n.line([60, 280, 260, 280], fill=(160, 35, 30, 255), width=5)

    img_note.save(os.path.join(SPRITES_DIR, "to_giay_em_trai.png"))
    print("Generated to_giay_em_trai.png")

    # 3. Mảnh đạn pháo vỡ
    img_shrapnel = Image.new("RGBA", (220, 180), (0, 0, 0, 0))
    draw_s = ImageDraw.Draw(img_shrapnel)
    shrap_pts = [(40, 80), (95, 35), (175, 60), (190, 130), (125, 155), (60, 140)]
    draw_s.polygon(shrap_pts, fill=(115, 118, 122, 255), outline=COLOR_OUTLINE, width=4)
    draw_s.line([(40, 80), (130, 110), (175, 60)], fill=(75, 78, 82, 255), width=3)
    img_shrapnel.save(os.path.join(SPRITES_DIR, "manh_dan_phao_vo.png"))
    print("Generated manh_dan_phao_vo.png")

if __name__ == "__main__":
    gen_room_right_bg()
    gen_desk_right_zoom_bg()
    gen_all_flasks()
    gen_burner_stand()
    gen_gas_tubes()
    gen_trays()
    gen_notes_and_mementos()
    print("ALL ASSETS ACCORDING TO USER'S ART STYLE GENERATED SUCCESSFULLY!")
