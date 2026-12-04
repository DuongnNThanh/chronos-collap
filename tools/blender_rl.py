"""Phong cach Rusty Lake: mau phang tram, bong rat nhe, net vien den deu va gon (khong run/thon).
Chay: blender.exe -b -P tools/blender_rl.py -- <thu_muc_ra> <viec>   (viec: rl_room_preview | rl_room)"""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_flasks as bf
OUT, WHAT = bf.OUT, bf.WHAT
INK = (0.006, 0.004, 0.004)

# bang mau lay tu anh Rusty Lake (tuong xanh reu, go nau do, san nau)
PALETTE = {
    "wall": (0.20, 0.29, 0.21), "side": (0.14, 0.21, 0.15), "base": (0.30, 0.13, 0.09),
    "wood": (0.20, 0.10, 0.06), "woodd": (0.13, 0.065, 0.04), "cab": (0.16, 0.08, 0.05),
    "paper": (0.06, 0.07, 0.05), "shade": (0.10, 0.11, 0.10), "glass": (0.16, 0.19, 0.19),
}

def rl_mat(name, color, rough=0.4, trans=0.0, ior=1.45, emit=0.0, alpha=1.0, metal=0.0):
    """Mau phang + 1 bac bong nhe, chuyen mem (khong gat nhu hoat hinh)."""
    base = PALETTE.get(name, color)
    if trans > 0.5: base = (0.55, 0.66, 0.70)
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    dif = nt.nodes.new("ShaderNodeBsdfDiffuse"); s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.interpolation = "EASE"
    e = ramp.color_ramp.elements
    e[0].position = 0.05; e[0].color = (*[c * 0.72 for c in base], 1)
    e[1].position = 0.45; e[1].color = (*base, 1)
    if metal:
        h = e.new(0.8); h.color = (*[min(1, c * 1.35) for c in base], 1)
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(dif.outputs[0], s2r.inputs[0]); nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], em.inputs["Color"])
    a = 0.17 if trans > 0.5 else alpha
    if a < 1:
        tr = nt.nodes.new("ShaderNodeBsdfTransparent"); mix = nt.nodes.new("ShaderNodeMixShader")
        mix.inputs["Fac"].default_value = a
        nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], out.inputs["Surface"])
        try: m.surface_render_method = "BLENDED"
        except Exception: m.blend_method = "BLEND"
    else:
        nt.links.new(em.outputs[0], out.inputs["Surface"])
    return m

def rl_wood(name, c1, c2, mortar, plank_len=7.0, plank_w=1.5):
    """San go: 2 sac nau gan nhau + ranh manh, bong nhe."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); tc = nt.nodes.new("ShaderNodeTexCoord")
    br = nt.nodes.new("ShaderNodeTexBrick")
    br.inputs["Color1"].default_value = (0.17, 0.10, 0.07, 1); br.inputs["Color2"].default_value = (0.19, 0.115, 0.08, 1)
    br.inputs["Mortar"].default_value = (0.05, 0.03, 0.02, 1); br.inputs["Mortar Size"].default_value = 0.015
    br.inputs["Brick Width"].default_value = plank_len; br.inputs["Row Height"].default_value = plank_w
    br.offset = 0.5; br.offset_frequency = 2
    nt.links.new(tc.outputs["Object"], br.inputs["Vector"])
    em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(br.outputs["Color"], em.inputs["Color"])
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    return m

def rl_style():
    sc = bpy.context.scene
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try: sc.render.engine = eng; break
        except Exception: pass
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    sc.render.line_thickness_mode = "ABSOLUTE"; sc.render.line_thickness = 1.0
    fs = bpy.context.view_layer.freestyle_settings
    fs.crease_angle = math.radians(140)
    ls = fs.linesets[0]
    ls.select_silhouette = True; ls.select_border = True; ls.select_crease = True; ls.select_external_contour = True
    st = ls.linestyle; st.color = INK; st.thickness = 5.0; st.caps = "ROUND"
    for mlist in (st.geometry_modifiers, st.thickness_modifiers):
        for mod in list(mlist): mlist.remove(mod)

bf.mat = rl_mat
import blender_scene as bs; bs.mat = rl_mat; bs.wood_mat = rl_wood
import blender_room_right as rr; rr.mat = rl_mat

def extra_room_details():
    """Chi tiet kien truc kieu Rusty Lake: len chan tuong cao, phao tran, khung tranh vang."""
    BASE = rl_mat("base", (0, 0, 0)); GOLD = rl_mat("gold", (0.42, 0.28, 0.07), metal=1)
    bs.box("skirt_hi", (17, 0.16, 0.9), (0, 5.92, 0.45), BASE, 0.02)
    bs.box("skirt_cap", (17, 0.24, 0.12), (0, 5.9, 0.92), BASE, 0.02)
    bs.box("crown", (17, 0.3, 0.35), (0, 5.85, 9.4), BASE, 0.03)
    bs.box("crown2", (17, 0.2, 0.12), (0, 5.88, 9.15), BASE, 0.02)
    b = bpy.data.objects.get("board")
    if b: b.data.materials.clear(); b.data.materials.append(GOLD)

if WHAT.startswith("rl_room"):
    preview = WHAT == "rl_room_preview"
    bf.reset()
    rr.setup(preview)
    rl_style()
    rr.room()
    extra_room_details()
    bpy.context.scene.render.resolution_percentage = 50 if preview else 100
    bpy.context.scene.render.filepath = os.path.join(OUT, "rl_phong_phai" + ("_preview" if preview else "") + ".png")
    bpy.ops.render.render(write_still=True); print("OK rl room")

# ----------------------------------------------------------------- BINH (dung lai hinh trong blender_flasks)
_orig_setup = bf.__dict__.get("_rl_orig_setup") or bf.setup_scene
bf._rl_orig_setup = _orig_setup

def rl_setup(*a, **k):
    _orig_setup(*a, **k); rl_style()
    bpy.context.view_layer.freestyle_settings.linesets[0].linestyle.thickness = 3.5

def rl_flasks(names=None):
    import blender_comic as bc          # muon ham ve vet sang kinh
    bf.mat = rl_mat; bf.setup_scene = rl_setup; bf.PRE_RENDER = bc.glass_highlights
    jobs = [("flask_1_yellow", "1", dict(liquid=(0.88, 0.56, 0.04), level=0.62)),
            ("flask_1_clear", "1", {}),
            ("flask_1_brown", "1", dict(gas=(0.45, 0.17, 0.04, 0.85))),
            ("flask_2_purple", "2", dict(liquid=(0.26, 0.06, 0.30), level=0.58)),
            ("flask_2_white", "2", dict(liquid=(0.80, 0.80, 0.76), level=0.42, sediment=(0.08, 0.33, 0.16))),
            ("flask_3_water", "3", dict(liquid=(0.38, 0.55, 0.66), level=0.6)),
            ("flask_3_hno3", "3", dict(liquid=(0.80, 0.68, 0.22), level=0.62))]
    for n, lab, kw in jobs:
        if names is None or n in names: bf.render_flask("rl_" + n, lab, **kw)

if WHAT == "rl_flask1": rl_flasks(["flask_1_yellow"])
if WHAT == "rl_flasks": rl_flasks()

# ----------------------------------------------------------------- KIEU ROOTS (toi, xin, to khoi mem nhu phun son)
def _desat(c, k=0.3):
    g = sum(c) / 3; return tuple(x * (1 - k) + g * k for x in c)

def rl2_mat(name, color, rough=0.4, trans=0.0, ior=1.45, emit=0.0, alpha=1.0, metal=0.0):
    glass = trans > 0.5
    base = (0.40, 0.46, 0.46) if glass else _desat(color, 0.3)
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    # 1. sang/toi mem theo anh sang
    dif = nt.nodes.new("ShaderNodeBsdfDiffuse"); s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    lit = nt.nodes.new("ShaderNodeValToRGB"); lit.color_ramp.interpolation = "EASE"
    lit.color_ramp.elements[0].position = 0.0; lit.color_ramp.elements[0].color = (0.62, 0.62, 0.62, 1)
    lit.color_ramp.elements[1].position = 0.7; lit.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1)
    nt.links.new(dif.outputs[0], s2r.inputs[0]); nt.links.new(s2r.outputs["Color"], lit.inputs["Fac"])
    # 2. toi dan ra mep (phun son), giua sang
    lw = nt.nodes.new("ShaderNodeLayerWeight"); lw.inputs["Blend"].default_value = 0.5
    rim = nt.nodes.new("ShaderNodeValToRGB"); rim.color_ramp.interpolation = "EASE"
    rim.color_ramp.elements[0].position = 0.15; rim.color_ramp.elements[0].color = (1.08, 1.08, 1.08, 1)
    rim.color_ramp.elements[1].position = 0.95; rim.color_ramp.elements[1].color = (0.5, 0.5, 0.5, 1)
    nt.links.new(lw.outputs["Facing"], rim.inputs["Fac"])
    # 3. loang lo nhe
    tc = nt.nodes.new("ShaderNodeTexCoord"); nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 3.0; nz.inputs["Detail"].default_value = 4
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    mot = nt.nodes.new("ShaderNodeValToRGB")
    mot.color_ramp.elements[0].color = (0.9, 0.9, 0.9, 1); mot.color_ramp.elements[1].color = (1, 1, 1, 1)
    nt.links.new(nz.outputs["Fac"], mot.inputs["Fac"])
    col = nt.nodes.new("ShaderNodeRGB"); col.outputs[0].default_value = (*base, 1)
    m1 = nt.nodes.new("ShaderNodeMixRGB"); m1.blend_type = "MULTIPLY"; m1.inputs["Fac"].default_value = 1
    m2 = nt.nodes.new("ShaderNodeMixRGB"); m2.blend_type = "MULTIPLY"; m2.inputs["Fac"].default_value = 0.0 if glass else 1
    m3 = nt.nodes.new("ShaderNodeMixRGB"); m3.blend_type = "MULTIPLY"; m3.inputs["Fac"].default_value = 1
    nt.links.new(col.outputs[0], m1.inputs[1]); nt.links.new(lit.outputs["Color"], m1.inputs[2])
    nt.links.new(m1.outputs[0], m2.inputs[1]); nt.links.new(rim.outputs["Color"], m2.inputs[2])
    nt.links.new(m2.outputs[0], m3.inputs[1]); nt.links.new(mot.outputs["Color"], m3.inputs[2])
    em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(m3.outputs[0], em.inputs["Color"])
    shader = em.outputs[0]
    if glass:
        # kinh: trong o giua, duc dan ra mep
        lw2 = nt.nodes.new("ShaderNodeLayerWeight"); lw2.inputs["Blend"].default_value = 0.4
        a = nt.nodes.new("ShaderNodeValToRGB"); a.color_ramp.elements[0].position = 0.3
        a.color_ramp.elements[0].color = (0.12, 0, 0, 1); a.color_ramp.elements[1].color = (0.7, 0, 0, 1)
        nt.links.new(lw2.outputs["Facing"], a.inputs["Fac"])
        tr = nt.nodes.new("ShaderNodeBsdfTransparent"); mix = nt.nodes.new("ShaderNodeMixShader")
        nt.links.new(a.outputs["Color"], mix.inputs["Fac"])
        nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2]); shader = mix.outputs[0]
        try: m.surface_render_method = "BLENDED"
        except Exception: m.blend_method = "BLEND"
    nt.links.new(shader, out.inputs["Surface"])
    return m

def rl2_setup(*a, **k):
    _orig_setup(*a, **k); rl_style()
    fs = bpy.context.view_layer.freestyle_settings
    ls = fs.linesets[0]; ls.select_crease = False; ls.select_material_boundary = False
    ls.linestyle.color = (0.012, 0.010, 0.010); ls.linestyle.thickness = 3.0
    inner = fs.linesets.new("inner"); inner.select_silhouette = False; inner.select_border = False
    inner.select_crease = True; inner.select_material_boundary = True
    inner.linestyle = bpy.data.linestyles.new("inner"); inner.linestyle.color = (0.02, 0.017, 0.017); inner.linestyle.thickness = 1.6

def rl2_flasks(names=None):
    import blender_comic as bc
    bf.mat = rl2_mat; bf.setup_scene = rl2_setup; bf.PRE_RENDER = bc.glass_highlights
    jobs = [("flask_1_yellow", "1", dict(liquid=(0.72, 0.48, 0.06), level=0.62)),
            ("flask_1_clear", "1", {}),
            ("flask_1_brown", "1", dict(gas=(0.40, 0.15, 0.05, 0.85))),
            ("flask_2_purple", "2", dict(liquid=(0.24, 0.07, 0.26), level=0.58)),
            ("flask_2_white", "2", dict(liquid=(0.70, 0.70, 0.66), level=0.42, sediment=(0.08, 0.28, 0.15))),
            ("flask_3_water", "3", dict(liquid=(0.34, 0.46, 0.52), level=0.6)),
            ("flask_3_hno3", "3", dict(liquid=(0.68, 0.58, 0.22), level=0.62))]
    for n, lab, kw in jobs:
        if names is None or n in names: bf.render_flask("roots_" + n, lab, **kw)

if WHAT == "roots_flask1": rl2_flasks(["flask_1_yellow"])
if WHAT == "roots_flasks": rl2_flasks()
