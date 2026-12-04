"""Render khay, nen zoom ban thi nghiem, nen man thuong, giay, so tay bang Blender.
Chay: blender.exe -b -P tools/blender_scene.py -- <thu_muc_ra> [tray|zoom|reward|papers|book|all]
Can chay tools/make_textures.py truoc (lop chu cho giay)."""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_flasks as bf
from blender_flasks import reset, mat, lathe, setup_scene, INK
OUT, WHAT = bf.OUT, bf.WHAT
TEX = os.path.join(OUT, "tex")

def render(name, samples=40):
    sc = bpy.context.scene
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    sc.cycles.samples = samples
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True); print("OK", name)

def tone(light=1.0):
    sc = bpy.context.scene
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    for o in bpy.context.scene.objects:
        if o.type == "LIGHT": o.data.energy *= light

def apply_scale(ob):
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

def box(name, size, loc, material, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.object; o.name = name; o.scale = size; apply_scale(o)
    if bevel:
        b = o.modifiers.new("bev", "BEVEL"); b.width = bevel; b.segments = 3
        bpy.ops.object.modifier_apply(modifier="bev")
    o.data.materials.append(material); bpy.ops.object.shade_smooth()
    return o

def wood_mat(name, c1, c2, mortar, plank_len=7.0, plank_w=1.5):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    br = nt.nodes.new("ShaderNodeTexBrick")
    br.inputs["Color1"].default_value = (*c1, 1); br.inputs["Color2"].default_value = (*c2, 1)
    br.inputs["Mortar"].default_value = (*mortar, 1)
    br.inputs["Scale"].default_value = 1.0; br.inputs["Mortar Size"].default_value = 0.012
    br.inputs["Brick Width"].default_value = plank_len; br.inputs["Row Height"].default_value = plank_w
    br.offset = 0.5; br.offset_frequency = 2
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 18; nz.inputs["Detail"].default_value = 6
    mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (0.25, 2.5, 1.0)  # van keo doc theo thanh go
    nt.links.new(tc.outputs["Object"], br.inputs["Vector"])
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], nz.inputs["Vector"])
    mx = nt.nodes.new("ShaderNodeMixRGB"); mx.blend_type = "MULTIPLY"; mx.inputs["Fac"].default_value = 0.55
    nt.links.new(br.outputs["Color"], mx.inputs["Color1"]); nt.links.new(nz.outputs["Color"], mx.inputs["Color2"])
    nt.links.new(mx.outputs["Color"], b.inputs["Base Color"])
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.25
    nt.links.new(nz.outputs["Fac"], bump.inputs["Height"]); nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = 0.65
    return m

# ----------------------------------------------------------------- KHAY KIM LOAI
def tray():
    reset()
    setup_scene(1120, 500, cam_loc=(0, -9, 7.2), ortho_scale=6.1, cam_target=(0, 0, 0.1))
    steel = mat("steel", (0.30, 0.31, 0.33), rough=0.4, metal=0.85)
    inner = mat("inner", (0.38, 0.39, 0.41), rough=0.5, metal=0.7)
    W, D = 5.4, 3.0
    box("base", (W, D, 0.12), (0, 0, 0.06), steel, 0.04)
    box("floor", (W - 0.5, D - 0.5, 0.04), (0, 0, 0.14), inner, 0.02)
    t, h = 0.14, 0.42
    box("rimB", (W, t, h), (0, D / 2 - t / 2, h / 2), steel, 0.04)
    box("rimF", (W, t, h), (0, -D / 2 + t / 2, h / 2), steel, 0.04)
    box("rimL", (t, D, h), (-W / 2 + t / 2, 0, h / 2), steel, 0.04)
    box("rimR", (t, D, h), (W / 2 - t / 2, 0, h / 2), steel, 0.04)
    render("chem_tray", 48)

# ----------------------------------------------------------------- NEN ZOOM BAN
def zoom_bg():
    reset()
    a = math.radians(25)
    tgt = (0, 5, 0)
    loc = (tgt[0], tgt[1] - 25 * math.cos(a), tgt[2] + 25 * math.sin(a))
    setup_scene(1920, 1080, cam_loc=loc, ortho_scale=16, cam_target=tgt)
    bpy.context.view_layer.freestyle_settings.linesets[0].select_crease = False
    bpy.context.scene.render.film_transparent = False
    # tuong
    wall = mat("wall", (0.42, 0.41, 0.42), rough=0.95)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 5, 4), rotation=(math.radians(90), 0, 0))
    w = bpy.context.object; w.scale = (34, 9, 1); apply_scale(w); w.data.materials.append(wall)
    # ban go
    wood = wood_mat("wood", (0.05, 0.032, 0.024), (0.075, 0.048, 0.034), (0.008, 0.005, 0.004))
    box("table", (34, 16, 0.5), (0, -3, -0.25), wood, 0.03)
    # ke tren tuong + chai
    shelf = mat("shelf", (0.06, 0.035, 0.025), rough=0.7)
    box("shelf", (13, 0.9, 0.18), (-0.5, 4.55, 2.2), shelf, 0.03)
    cols = [(0.75, 0.55, 0.12), (0.35, 0.08, 0.42), (0.55, 0.78, 0.9), (0.2, 0.45, 0.35), (0.6, 0.18, 0.15), (0.75, 0.55, 0.12), (0.4, 0.62, 0.8)]
    for i, c in enumerate(cols):
        x = -6.5 + i * 1.95
        gm = mat("b%d" % i, c, rough=0.12)
        ob = lathe("bottle%d" % i, [(0, 0), (0.5, 0), (0.55, 0.1), (0.55, 1.0 + 0.1 * (i % 3)), (0.22, 1.5), (0.22, 1.85), (0.28, 1.9), (0.28, 1.98), (0, 1.98)], gm)
        ob.location = (x + 1.0, 4.55, 2.3)
    tone(0.55)
    render("chem_zoom_bg", 40)

# ----------------------------------------------------------------- NEN MAN THUONG: khay tren mat ban, nhin thang tu tren xuong
def reward_bg():
    reset()
    setup_scene(1920, 1080, cam_loc=(0, 0, 20), ortho_scale=16, cam_target=(0, 0, 0))
    bpy.context.scene.render.film_transparent = False
    bpy.context.view_layer.freestyle_settings.linesets[0].select_crease = False
    wood = wood_mat("wood", (0.05, 0.032, 0.024), (0.075, 0.048, 0.034), (0.008, 0.005, 0.004))
    box("table", (30, 20, 0.5), (0, 0, -0.25), wood, 0.0)
    steel = mat("steel", (0.30, 0.31, 0.33), rough=0.45, metal=0.85)
    inner = mat("inner", (0.13, 0.135, 0.14), rough=0.8, metal=0.3)
    W, D, t, h = 11.5, 6.6, 0.28, 0.5
    box("base", (W, D, 0.12), (0, 0, 0.06), steel, 0.05)
    box("floor", (W - 0.6, D - 0.6, 0.04), (0, 0, 0.14), inner, 0.02)
    box("rimB", (W, t, h), (0, D / 2 - t / 2, h / 2), steel, 0.06)
    box("rimF", (W, t, h), (0, -D / 2 + t / 2, h / 2), steel, 0.06)
    box("rimL", (t, D - 2 * t, h), (-W / 2 + t / 2, 0, h / 2), steel, 0.06)
    box("rimR", (t, D - 2 * t, h), (W / 2 - t / 2, 0, h / 2), steel, 0.06)
    tone(0.6)
    render("chem_reward_bg", 32)

# ----------------------------------------------------------------- GIAY
def paper_material(tex_path):
    m = bpy.data.materials.new("paper_" + os.path.basename(tex_path)); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = 0.92
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 5; nz.inputs["Detail"].default_value = 10
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.66, 0.54, 0.33, 1); ramp.color_ramp.elements[0].position = 0.3
    ramp.color_ramp.elements[1].color = (0.88, 0.78, 0.57, 1); ramp.color_ramp.elements[1].position = 0.72
    nt.links.new(nz.outputs["Fac"], ramp.inputs["Fac"])
    im = nt.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(tex_path); im.image.alpha_mode = "STRAIGHT"
    nt.links.new(tc.outputs["UV"], im.inputs["Vector"])
    mx = nt.nodes.new("ShaderNodeMixRGB")
    nt.links.new(im.outputs["Alpha"], mx.inputs["Fac"]); nt.links.new(ramp.outputs["Color"], mx.inputs["Color1"])
    nt.links.new(im.outputs["Color"], mx.inputs["Color2"]); nt.links.new(mx.outputs["Color"], b.inputs["Base Color"])
    return m

def paper_obj(name, w, h, tex, loc=(0, 0, 0), crumple=0.04, rot=0.0):
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=90, y_subdivisions=90, size=1, location=loc)
    o = bpy.context.object; o.name = name; o.scale = (w, h, 1); apply_scale(o)
    t = bpy.data.textures.new(name + "n", "CLOUDS"); t.noise_scale = 0.9; t.noise_depth = 2
    d = o.modifiers.new("d", "DISPLACE"); d.texture = t; d.strength = crumple; d.mid_level = 0.5
    bpy.ops.object.modifier_apply(modifier="d")
    so = o.modifiers.new("s", "SOLIDIFY"); so.thickness = 0.03
    bpy.ops.object.modifier_apply(modifier="s")
    bpy.ops.object.shade_smooth()
    o.data.materials.append(paper_material(os.path.join(TEX, tex)))
    o.rotation_euler = (0, 0, math.radians(rot))
    return o

def paper_scene(name, w, h, tex, k=120, rot=0.0, crumple=0.04):
    reset()
    mar = 1.06 + abs(rot) * 0.006
    rw, rh = int(w * mar * k), int(h * mar * k)
    setup_scene(rw, rh, cam_loc=(0, -2.5, 20), ortho_scale=max(w, h) * mar, cam_target=(0, 0, 0))
    bpy.context.view_layer.freestyle_settings.linesets[0].select_crease = False
    paper_obj(name, w, h, tex, rot=rot, crumple=crumple)
    tone(0.4)
    render(name, 40)

def papers():
    paper_scene("chem_recipe_note", 11.0, 8.0, "tex_recipe.png", k=150, rot=0.0)
    paper_scene("chem_recipe_icon", 3.0, 3.6, "tex_icon.png", k=140, rot=-6.0)
    paper_scene("item_to_giay", 8.4, 11.4, "tex_giay.png", k=110, rot=1.5, crumple=0.06)

# ----------------------------------------------------------------- SO TAY
def book():
    reset()
    W, H = 15.4, 10.0
    k = 120
    rw, rh = int(W * 1.06 * k), int(H * 1.06 * k)
    setup_scene(rw, rh, cam_loc=(0, -2.5, 20), ortho_scale=W * 1.06, cam_target=(0, 0, 0))
    bpy.context.view_layer.freestyle_settings.linesets[0].select_crease = False
    leather = mat("leather", (0.07, 0.05, 0.06), rough=0.55)
    box("cover", (W, H, 0.3), (0, 0, -0.15), leather, 0.08)
    for side, tex in [(-1, "tex_book_l.png"), (1, "tex_book_r.png")]:
        pw, ph = W / 2 - 0.55, H - 0.7
        cx = side * (pw / 2 + 0.06)
        box("stack%d" % side, (pw, ph, 0.18), (cx, 0, 0.09), mat("pg", (0.80, 0.72, 0.55), rough=0.9), 0.02)
        paper_obj("page%d" % side, pw, ph, tex, loc=(cx, 0, 0.2), crumple=0.03)
    box("spine", (0.12, H - 0.5, 0.3), (0, 0, 0.12), mat("sp", (0.03, 0.02, 0.03), rough=0.6), 0.02)
    tone(0.4)
    render("chem_book_note", 40)

if WHAT in ("tray", "all"): tray()
if WHAT in ("zoom", "all"): zoom_bg()
if WHAT in ("reward", "all"): reward_bg()
if WHAT in ("papers", "all"): papers()
if WHAT in ("book", "all"): book()
