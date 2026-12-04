"""Phong ben phai (phong thi nghiem) theo phong cach Rusty Lake: mau phang, vien muc day, goc nhin chinh dien.
Chay: blender.exe -b -P tools/blender_room_right.py -- <thu_muc_ra> [preview|final]
In ra toa do mat ban tren anh de ghep lop do vat (chem_ban_props)."""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_flasks as bf
import blender_scene as bs
from blender_flasks import reset, mat, lathe
from mathutils import Vector
OUT, WHAT = bf.OUT, bf.WHAT
INK = (0.05, 0.045, 0.06)

def flat(name, color, rough=0.9):
    return mat(name, color, rough=rough)

def setup(preview):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"
    sc.cycles.samples = 12 if preview else 48; sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = 2752, 1536
    sc.render.resolution_percentage = 25 if preview else 100
    sc.render.film_transparent = False
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    wd = bpy.data.worlds.new("w"); wd.use_nodes = True; sc.world = wd
    bg = wd.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.6, 0.6, 0.62, 1); bg.inputs[1].default_value = 0.55
    # anh sang deu, mem (giong tranh phang)
    for name, loc, e in [("k", (2, -6, 7.5), 700), ("f", (-5, -4, 4), 220)]:
        ld = bpy.data.lights.new(name, "AREA"); ld.energy = e; ld.size = 9
        lo = bpy.data.objects.new(name, ld); lo.location = loc; bpy.context.collection.objects.link(lo)
        lo.rotation_euler = (Vector((0, 4, 2)) - lo.location).to_track_quat("-Z", "Y").to_euler()
    cd = bpy.data.cameras.new("cam"); cd.lens = 30; cd.shift_y = 0.0
    co = bpy.data.objects.new("cam", cd); co.location = (0, -10, 4.4); co.rotation_euler = (math.radians(90), 0, 0)
    bpy.context.collection.objects.link(co); sc.camera = co
    sc.render.use_freestyle = True; sc.render.line_thickness_mode = "ABSOLUTE"; sc.render.line_thickness = 2.0
    vl = bpy.context.view_layer; vl.use_freestyle = True
    ls = vl.freestyle_settings.linesets[0] if vl.freestyle_settings.linesets else vl.freestyle_settings.linesets.new("ink")
    ls.select_silhouette = True; ls.select_border = True; ls.select_crease = True; ls.select_external_contour = True
    if ls.linestyle is None: ls.linestyle = bpy.data.linestyles.new("ink")
    ls.linestyle.color = INK; ls.linestyle.thickness = 5.0 if not preview else 2.0
    vl.freestyle_settings.crease_angle = math.radians(130)
    return co

def plane(name, size, loc, rot, material):
    bpy.ops.mesh.primitive_plane_add(size=1, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name; o.scale = (size[0], size[1], 1); bs.apply_scale(o)
    o.data.materials.append(material); return o

def room():
    WALL = flat("wall", (0.50, 0.48, 0.49))
    SIDE = flat("side", (0.36, 0.35, 0.36))
    BASE = flat("base", (0.035, 0.03, 0.032))
    floor = bs.wood_mat("floor", (0.032, 0.03, 0.032), (0.045, 0.042, 0.045), (0.006, 0.006, 0.007), plank_len=9, plank_w=0.9)
    # tuong sau, 2 tuong ben, san
    plane("back", (17, 12), (0, 6, 6), (math.radians(90), 0, 0), WALL)
    plane("left", (12, 12), (-8.5, 0, 6), (math.radians(90), 0, math.radians(90)), SIDE)
    plane("right", (12, 12), (8.5, 0, 6), (math.radians(90), 0, math.radians(90)), SIDE)
    fl = plane("floor", (16, 18), (0, -1, 0), (0, 0, math.radians(90)), floor)
    # len chan tuong
    bs.box("skirt", (17, 0.1, 0.35), (0, 5.95, 0.175), BASE)
    # ===== ban thi nghiem (giong ban go trong anh mau) =====
    WOOD = flat("wood", (0.075, 0.058, 0.052), 0.8)
    WOODD = flat("woodd", (0.05, 0.04, 0.036), 0.8)
    tx, ty, tw, td, th = 0.6, 3.4, 5.6, 2.4, 2.9
    bs.box("top", (tw, td, 0.22), (tx, ty, th - 0.11), WOOD, 0.05)
    bs.box("apron", (tw - 0.5, td - 0.4, 0.55), (tx, ty, th - 0.5), WOODD, 0.02)
    for sx in (-1, 1):
        for sy in (-1, 1):
            bs.box("leg", (0.26, 0.26, th - 0.2), (tx + sx * (tw / 2 - 0.35), ty + sy * (td / 2 - 0.3), (th - 0.2) / 2), WOODD, 0.02)
    # ===== tu kinh dung thuoc (ben trai) =====
    CAB = flat("cab", (0.07, 0.05, 0.042), 0.8)
    GL = flat("glass", (0.16, 0.19, 0.19), 0.6)
    cx, cy = -5.6, 5.2
    # tu mo: vach sau + 2 vach ben + noc + day
    bs.box("cab_back", (2.3, 0.1, 5.6), (cx, cy + 0.55, 2.8), CAB, 0.02)
    bs.box("cab_l", (0.14, 1.2, 5.6), (cx - 1.08, cy, 2.8), CAB, 0.03)
    bs.box("cab_r", (0.14, 1.2, 5.6), (cx + 1.08, cy, 2.8), CAB, 0.03)
    bs.box("cab_t", (2.4, 1.3, 0.18), (cx, cy, 5.6), CAB, 0.03)
    bs.box("cab_b", (2.3, 1.2, 0.5), (cx, cy, 0.25), CAB, 0.03)
    cols = [(0.6, 0.45, 0.1), (0.3, 0.07, 0.35), (0.35, 0.52, 0.42), (0.55, 0.15, 0.12)]
    for r, z in enumerate([1.15, 2.35, 3.55, 4.75]):
        bs.box("sh%d" % r, (2.0, 1.0, 0.08), (cx, cy, z - 0.05), CAB)
        for k in range(4):
            c = cols[(r + k) % 4]
            o = lathe("jar%d%d" % (r, k), [(0, 0), (0.17, 0), (0.17, 0.55 + 0.1 * (k % 2)), (0.08, 0.72), (0, 0.72)], flat("j%d%d" % (r, k), c, 0.4))
            o.location = (cx - 0.7 + k * 0.47, cy - 0.15, z)
    # ===== ke tuong + chai (sau ban) =====
    bs.box("shelf", (4.2, 0.6, 0.14), (0.6, 5.7, 5.3), CAB, 0.02)
    for k, c in enumerate([(0.6, 0.45, 0.1), (0.42, 0.55, 0.6), (0.3, 0.07, 0.35), (0.35, 0.52, 0.42), (0.6, 0.45, 0.1)]):
        o = lathe("btl%d" % k, [(0, 0), (0.24, 0), (0.24, 0.6), (0.1, 0.85), (0.1, 1.05), (0, 1.05)], flat("b%d" % k, c, 0.4))
        o.location = (-1.0 + k * 0.8, 5.65, 5.37)
    # ===== bang go treo tuong voi so do binh (khong chu) =====
    bs.box("board", (2.6, 0.08, 1.9), (4.8, 5.95, 5.2), CAB, 0.03)
    plane("chart", (2.2, 1.5), (4.8, 5.9, 5.2), (math.radians(90), 0, 0), flat("paper", (0.45, 0.38, 0.25)))
    # ===== ghe dau tron (ben phai) =====
    bs.box("stool_t", (1.1, 1.1, 0.16), (5.3, 2.6, 1.6), WOOD, 0.08)
    for sx, sy in [(-1, -1), (1, -1), (-1, 1), (1, 1)]:
        bs.box("sl", (0.12, 0.12, 1.55), (5.3 + sx * 0.38, 2.6 + sy * 0.38, 0.78), WOODD)
    # ===== den tran treo =====
    lathe("shade", [(0, 7.6), (0.9, 6.9), (0.95, 6.85), (0, 6.85)], flat("shade", (0.2, 0.21, 0.22), 0.5))
    bs.box("cord", (0.04, 0.04, 3), (0, 0, 9.1), BASE)
    for o in bpy.context.scene.objects:
        if o.name in ("shade",): o.location = (0.6, 3.4, 0.4)
    return (tx, ty, tw, td, th)

def project(co, p):
    from bpy_extras.object_utils import world_to_camera_view
    v = world_to_camera_view(bpy.context.scene, co, Vector(p))
    return (round(v.x * 2752), round((1 - v.y) * 1536))

if __name__ == "__main__":
    reset()
    preview = WHAT != "final"
    co = setup(preview)
    tx, ty, tw, td, th = room()
    for name, p in [("top_back_left", (tx - tw / 2, ty + td / 2, th)), ("top_back_right", (tx + tw / 2, ty + td / 2, th)),
                    ("top_front_left", (tx - tw / 2, ty - td / 2, th)), ("top_front_right", (tx + tw / 2, ty - td / 2, th)),
                    ("top_mid", (tx, ty, th)), ("floor_back", (0, 6, 0))]:
        print("PROJ", name, project(co, p))
    bpy.context.scene.render.filepath = os.path.join(OUT, "phong_phai_bg" + ("_preview" if preview else "") + ".png")
    bpy.ops.render.render(write_still=True); print("OK room")
