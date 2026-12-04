"""Render binh Erlenmeyer + den con bang Blender (Cycles + Freestyle vien muc), nen trong suot.
Chay:  blender.exe -b -P tools/blender_flasks.py -- <thu_muc_ra> [flask|burner|all]
"""
import bpy, sys, math, os
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else os.path.abspath("render_out")
WHAT = argv[1] if len(argv) > 1 else "all"
os.makedirs(OUT, exist_ok=True)
INK = (0.07, 0.06, 0.09)
LABEL_FONT = r"C:\Windows\Fonts\palab.ttf"   # so tren nhan: Palatino dam
PRE_RENDER = None  # ham goi them truoc khi render binh (vd: ve vet sang kinh)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name, color, rough=0.4, trans=0.0, ior=1.45, emit=0.0, alpha=1.0, metal=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Transmission Weight"].default_value = trans
    b.inputs["IOR"].default_value = ior
    b.inputs["Alpha"].default_value = alpha
    if emit:
        b.inputs["Emission Color"].default_value = (*color, 1); b.inputs["Emission Strength"].default_value = emit
    return m

def lathe(name, profile, material, thickness=0.0, segments=64, smooth=True):
    """Tao vat the tron xoay tu profile [(r, z), ...] quanh truc Z."""
    mesh = bpy.data.meshes.new(name)
    verts = [(r, 0, z) for r, z in profile]
    edges = [(i, i + 1) for i in range(len(verts) - 1)]
    mesh.from_pydata(verts, edges, [])
    ob = bpy.data.objects.new(name, mesh); bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    s = ob.modifiers.new("screw", "SCREW"); s.angle = math.tau; s.steps = segments; s.render_steps = segments
    s.axis = "Z"; s.use_merge_vertices = True; s.use_normal_calculate = True
    bpy.ops.object.modifier_apply(modifier="screw")
    if thickness:
        so = ob.modifiers.new("solid", "SOLIDIFY"); so.thickness = thickness; so.offset = -1
        bpy.ops.object.modifier_apply(modifier="solid")
    if smooth: bpy.ops.object.shade_smooth()
    ob.data.materials.append(material)
    return ob

def setup_scene(w, h, cam_loc, ortho_scale, cam_target):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.use_denoising = True
    sc.cycles.device = "CPU"; sc.cycles.max_bounces = 12; sc.cycles.transmission_bounces = 12
    sc.cycles.transparent_max_bounces = 16
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
    sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    # moi truong sang trung tinh de kinh co phan chieu
    wd = bpy.data.worlds.new("w"); wd.use_nodes = True; sc.world = wd
    bg = wd.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.75, 0.74, 0.76, 1); bg.inputs[1].default_value = 1.0
    # den
    for name, loc, energy, size in [("key", (3, -4, 5), 600, 4), ("rim", (-4, 2, 3), 300, 3)]:
        ld = bpy.data.lights.new(name, "AREA"); ld.energy = energy; ld.size = size
        lo = bpy.data.objects.new(name, ld); lo.location = loc; bpy.context.collection.objects.link(lo)
        d = Vector(cam_target) - lo.location; lo.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    # camera truc giao
    cd = bpy.data.cameras.new("cam"); cd.type = "ORTHO"; cd.ortho_scale = ortho_scale
    co = bpy.data.objects.new("cam", cd); co.location = cam_loc; bpy.context.collection.objects.link(co)
    co.rotation_euler = (Vector(cam_target) - co.location).to_track_quat("-Z", "Y").to_euler()
    sc.camera = co
    # Freestyle: vien muc
    sc.render.use_freestyle = True; sc.render.line_thickness_mode = "ABSOLUTE"; sc.render.line_thickness = 2.6
    vl = bpy.context.view_layer; vl.use_freestyle = True
    ls = vl.freestyle_settings.linesets.new("ink") if not vl.freestyle_settings.linesets else vl.freestyle_settings.linesets[0]
    ls.select_silhouette = True; ls.select_border = True; ls.select_crease = True
    if ls.linestyle is None: ls.linestyle = bpy.data.linestyles.new("ink")
    ls.linestyle.color = INK; ls.linestyle.thickness = 3.0

# ------------------------------------------------------------------ BINH
def flask_profile(inner=False):
    # (ban kinh, cao): day tron, than non, co, mieng
    if not inner:
        return [(0.0, 0.0), (0.55, 0.0), (0.95, 0.08), (1.04, 0.22), (0.30, 1.85), (0.30, 2.55), (0.38, 2.62), (0.38, 2.72)]
    return [(0.0, 0.05), (0.52, 0.05)]

def render_flask(name, label, liquid=None, level=0.45, sediment=None, gas=None, w=640, h=880):
    reset()
    setup_scene(w, h, cam_loc=(0, -8, 1.9), ortho_scale=3.5, cam_target=(0, 0, 1.45))
    glass = mat("glass", (0.85, 0.95, 1.0), rough=0.02, trans=1.0, ior=1.45)
    body = lathe("body", flask_profile(), glass, thickness=0.05)
    # chat long: cat theo thanh non
    if liquid:
        top = level * 1.5  # chieu cao mat chat long
        def rad(z): return 1.0 - (1.0 - 0.30) * max(0.0, (z - 0.22)) / (1.85 - 0.22) - 0.06
        zs = [0.06, 0.2] + [0.22 + (top - 0.22) * i / 4 for i in range(1, 5)] if top > 0.22 else [0.06, top]
        prof = [(0.0, 0.06)] + [(rad(z) if z >= 0.22 else 0.95 - 0.06, z) for z in zs] + [(0.0, top)]
        lm = mat("liq", liquid[:3], rough=0.1, trans=0.0, alpha=1.0, emit=0.5)
        lathe("liquid", prof, lm)
    if sediment:
        sm = mat("sed", sediment[:3], rough=0.6, emit=0.5)
        lathe("sed", [(0.0, 0.06), (0.95, 0.06), (0.95, 0.16), (0.0, 0.16)], sm)
    if gas:
        gm = mat("gas", gas[:3], rough=0.8, trans=0.2, alpha=gas[3])
        lathe("gas", [(0.0, 0.1), (0.92, 0.1), (0.3, 1.8), (0.0, 1.8)], gm)
    # nut bac
    cork = mat("cork", (0.32, 0.18, 0.09), rough=0.9)
    lathe("cork", [(0.0, 2.45), (0.27, 2.45), (0.34, 2.9), (0.0, 2.9)], cork, smooth=False)
    # nhan giay + so
    lab = mat("label", (0.88, 0.82, 0.68), rough=0.9)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, -1.0, 0.7), rotation=(math.radians(90 - 12), 0, 0))
    p = bpy.context.object; p.scale = (0.72, 0.5, 1); p.data.materials.append(lab)
    bpy.ops.object.text_add(location=(0, -1.02, 0.66), rotation=(math.radians(90 - 12), 0, 0))
    t = bpy.context.object; t.data.body = label; t.data.size = 0.55; t.data.extrude = 0.01; t.data.offset = 0.02; t.data.align_x = "CENTER"; t.data.align_y = "CENTER"
    if os.path.exists(LABEL_FONT): t.data.font = bpy.data.fonts.load(LABEL_FONT)
    t.data.materials.append(mat("ink", INK, rough=0.7))
    if PRE_RENDER: PRE_RENDER()
    bpy.context.scene.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True); print("OK", name)

def flasks():
    render_flask("flask_1_yellow", "1", liquid=(0.95, 0.60, 0.02), level=0.62)
    render_flask("flask_1_clear", "1")
    render_flask("flask_1_brown", "1", gas=(0.62, 0.25, 0.04, 0.85))
    render_flask("flask_2_purple", "2", liquid=(0.30, 0.03, 0.42), level=0.58)
    render_flask("flask_2_white", "2", liquid=(0.95, 0.95, 0.9), level=0.42, sediment=(0.04, 0.5, 0.2))
    render_flask("flask_3_water", "3", liquid=(0.40, 0.70, 0.95), level=0.6)
    render_flask("flask_3_hno3", "3", liquid=(0.95, 0.78, 0.12), level=0.62)

if __name__ == "__main__":
    if WHAT == "test": render_flask("test_yellow", "1", liquid=(0.85, 0.65, 0.12), level=0.45)
    if WHAT in ("flask", "all"): flasks()
