import os
from PIL import Image, ImageDraw


SPRITES_DIR = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap\Assets\Sprites\man_1"
OUTLINE = (18, 16, 17, 255)
WOOD_DARK = (55, 43, 38, 255)
WOOD_LIGHT = (92, 70, 57, 255)
GLASS = (202, 220, 224, 105)
GLASS_HIGHLIGHT = (245, 248, 238, 170)
METAL = (92, 94, 94, 255)
METAL_LIGHT = (150, 151, 145, 255)
PAPER = (232, 220, 194, 255)


def save(name, size, draw_callback):
    image = Image.new("RGBA", size, (0, 0, 0, 0))
    draw_callback(ImageDraw.Draw(image))
    image.save(os.path.join(SPRITES_DIR, name))
    print("Generated " + name)


def bottle_rack(draw):
    draw.rectangle([28, 55, 372, 92], fill=WOOD_DARK, outline=OUTLINE, width=5)
    draw.rectangle([42, 84, 358, 112], fill=WOOD_LIGHT, outline=OUTLINE, width=4)
    for x in [78, 162, 246]:
        draw.rectangle([x, 18, x + 48, 84], fill=WOOD_DARK, outline=OUTLINE, width=4)
        draw.rectangle([x + 10, 5, x + 38, 25], fill=GLASS, outline=OUTLINE, width=3)
        draw.line([x + 17, 34, x + 17, 73], fill=GLASS_HIGHLIGHT, width=4)
    draw.line([55, 112, 42, 170], fill=OUTLINE, width=6)
    draw.line([345, 112, 358, 170], fill=OUTLINE, width=6)
    draw.line([42, 170, 88, 170], fill=OUTLINE, width=6)
    draw.line([312, 170, 358, 170], fill=OUTLINE, width=6)


def beaker(draw):
    draw.polygon([(34, 30), (176, 30), (164, 220), (46, 220)], fill=GLASS, outline=OUTLINE)
    draw.rectangle([27, 24, 183, 42], fill=GLASS, outline=OUTLINE, width=4)
    draw.polygon([(48, 132), (162, 132), (158, 214), (52, 214)], fill=(185, 196, 177, 150))
    draw.line([55, 95, 55, 198], fill=GLASS_HIGHLIGHT, width=5)
    for y in [104, 132, 160]:
        draw.line([166, y, 184, y], fill=OUTLINE, width=3)
    draw.line([62, 216, 150, 216], fill=OUTLINE, width=5)


def measuring_cylinder(draw):
    draw.rectangle([55, 22, 145, 246], fill=GLASS, outline=OUTLINE, width=5)
    draw.ellipse([55, 10, 145, 36], fill=GLASS, outline=OUTLINE, width=5)
    draw.rectangle([64, 135, 136, 238], fill=(206, 177, 91, 150))
    draw.ellipse([64, 125, 136, 145], fill=(220, 190, 100, 170), outline=OUTLINE, width=3)
    for y in range(60, 220, 32):
        draw.line([120, y, 140, y], fill=OUTLINE, width=3)
    draw.line([71, 55, 71, 225], fill=GLASS_HIGHLIGHT, width=5)
    draw.ellipse([35, 238, 165, 266], fill=METAL, outline=OUTLINE, width=5)


def stopper(draw):
    draw.ellipse([28, 55, 172, 92], fill=METAL_LIGHT, outline=OUTLINE, width=5)
    draw.rectangle([45, 70, 155, 140], fill=(157, 111, 69, 255), outline=OUTLINE, width=5)
    for x in range(58, 150, 20):
        draw.line([x, 76, x - 5, 134], fill=(104, 70, 44, 220), width=3)
    draw.ellipse([45, 125, 155, 151], fill=(123, 82, 50, 255), outline=OUTLINE, width=4)


def tongs(draw):
    draw.line([35, 210, 115, 55], fill=METAL, width=14)
    draw.line([215, 210, 135, 55], fill=METAL, width=14)
    draw.ellipse([91, 40, 159, 108], fill=METAL_LIGHT, outline=OUTLINE, width=5)
    draw.line([105, 78, 55, 230], fill=METAL_LIGHT, width=7)
    draw.line([145, 78, 195, 230], fill=METAL_LIGHT, width=7)
    draw.line([48, 228, 87, 190], fill=OUTLINE, width=8)
    draw.line([202, 228, 163, 190], fill=OUTLINE, width=8)


def tool_tray(draw):
    draw.rounded_rectangle([18, 48, 382, 198], radius=25, fill=METAL, outline=OUTLINE, width=6)
    draw.rounded_rectangle([38, 68, 362, 178], radius=18, fill=(124, 126, 124, 255), outline=OUTLINE, width=4)
    draw.line([65, 110, 340, 110], fill=(83, 84, 83, 255), width=3)
    draw.line([65, 145, 280, 145], fill=(83, 84, 83, 255), width=3)
    draw.rectangle([78, 84, 100, 158], fill=METAL_LIGHT, outline=OUTLINE, width=3)
    draw.ellipse([150, 86, 220, 154], fill=GLASS, outline=OUTLINE, width=4)
    draw.line([242, 90, 315, 155], fill=METAL_LIGHT, width=9)


if __name__ == "__main__":
    os.makedirs(SPRITES_DIR, exist_ok=True)
    save("chem_bottle_rack.png", (400, 190), bottle_rack)
    save("chem_beaker.png", (210, 250), beaker)
    save("chem_measuring_cylinder.png", (200, 290), measuring_cylinder)
    save("chem_rubber_stopper.png", (200, 180), stopper)
    save("chem_metal_tongs.png", (250, 260), tongs)
    save("chem_tool_tray.png", (400, 230), tool_tray)
