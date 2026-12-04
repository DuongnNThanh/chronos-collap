"""Kieu ve 'truyen tranh to mau' (giong dan_phao.png / hom_khoa.png):
- vien muc manh, thon 2 dau, co net ben trong (dai, go, ranh)
- to mau loang mem 4 tang (toi sau / toi / mau goc / sang), khong phai 2 mang phang
- cham ban + gi set tren kim loai, vet sang tren kinh
Chay: blender.exe -b -P tools/blender_comic.py -- <thu_muc_ra> <viec>   (viec: c_test | c_flasks | c_props | c_tray | c_room)"""
import bpy, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_flasks as bf
OUT, WHAT = bf.OUT, bf.WHAT
_orig_setup = bf.setup_scene
INK = (0.004, 0.003, 0.005)

def _shade_ramp(nt, base, metal):
    """anh sang -> ramp 4 tang tuyen tinh (loang mem)."""
    dif = nt.nodes.new("ShaderNodeBsdfDiffuse"); s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.interpolation = "EASE"
    e = ramp.color_ramp.elements
    e[0].position = 0.0; e[0].color = (*[c * 0.35 for c in base], 1)
    e[1].position = 0.95; e[1].color = (*[min(1, c * (1.45 if metal else 1.15)) for c in base], 1)
    m = e.new(0.35); m.color = (*[c * 0.62 for c in base], 1)
    m2 = e.new(0.65); m2.color = (*base, 1)
    nt.links.new(dif.outputs[0], s2r.inputs[0]); nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])
    return ramp.outputs["Color"]

def _noise(nt, scale, detail=8):
    tc = nt.nodes.new("ShaderNodeTexCoord"); n = nt.nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = detail
    nt.links.new(tc.outputs["Object"], n.inputs["Vector"]); return n.outputs["Fac"]

def comic_mat(name, color, rough=0.4, trans=0.0, ior=1.45, emit=0.0, alpha=1.0, metal=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    glass = trans > 0.5
    base = (0.60, 0.70, 0.76) if glass else color
    col = _shade_ramp(nt, base, metal)
    # toi dan ra mep vat the (to khoi tron nhu tranh ve)
    lw0 = nt.nodes.new("ShaderNodeLayerWeight"); lw0.inputs["Blend"].default_value = 0.5
    rim = nt.nodes.new("ShaderNodeValToRGB"); rim.color_ramp.interpolation = "EASE"
    rim.color_ramp.elements[0].position = 0.25; rim.color_ramp.elements[0].color = (1, 1, 1, 1)
    rim.color_ramp.elements[1].position = 0.9; rim.color_ramp.elements[1].color = (0.42, 0.4, 0.4, 1)
    nt.links.new(lw0.outputs["Facing"], rim.inputs["Fac"])
    mr = nt.nodes.new("ShaderNodeMixRGB"); mr.blend_type = "MULTIPLY"; mr.inputs["Fac"].default_value = 0.0 if glass else 1.0
    nt.links.new(col, mr.inputs["Color1"]); nt.links.new(rim.outputs["Color"], mr.inputs["Color2"]); col = mr.outputs["Color"]
    # cham ban (grime): nhan voi nhieu thap -> loang mau nhu son
    g = nt.nodes.new("ShaderNodeValToRGB"); g.color_ramp.elements[0].color = (0.78, 0.76, 0.74, 1); g.color_ramp.elements[1].color = (1, 1, 1, 1)
    g.color_ramp.elements[0].position = 0.35; g.color_ramp.elements[1].position = 0.65
    nt.links.new(_noise(nt, 6.0), g.inputs["Fac"])
    if name in ("liq", "sed", "gas", "label"): g.color_ramp.elements[0].color = (0.93, 0.92, 0.9, 1)
    mul = nt.nodes.new("ShaderNodeMixRGB"); mul.blend_type = "MULTIPLY"; mul.inputs["Fac"].default_value = 1.0
    nt.links.new(col, mul.inputs["Color1"]); nt.links.new(g.outputs["Color"], mul.inputs["Color2"]); col = mul.outputs["Color"]
    if metal and not glass:
        # gi set: mang cam nau loang
        r = nt.nodes.new("ShaderNodeValToRGB"); r.color_ramp.interpolation = "LINEAR"
        r.color_ramp.elements[0].position = 0.56; r.color_ramp.elements[1].position = 0.64
        nt.links.new(_noise(nt, 3.5, 12), r.inputs["Fac"])
        rust = nt.nodes.new("ShaderNodeMixRGB"); rust.inputs["Color2"].default_value = (0.30, 0.11, 0.03, 1)
        nt.links.new(r.outputs["Color"], rust.inputs["Fac"]); nt.links.new(col, rust.inputs["Color1"]); col = rust.outputs["Color"]
    em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(col, em.inputs["Color"])
    shader = em.outputs[0]
    if glass:
        # kinh: gan trong suot, vien kinh sang hon (fresnel) nhu net to sang
        lw = nt.nodes.new("ShaderNodeLayerWeight"); lw.inputs["Blend"].default_value = 0.35
        rr = nt.nodes.new("ShaderNodeValToRGB"); rr.color_ramp.elements[0].position = 0.45
        rr.color_ramp.elements[0].color = (0.30, 0, 0, 1); rr.color_ramp.elements[1].color = (0.9, 0, 0, 1)
        nt.links.new(lw.outputs["Facing"], rr.inputs["Fac"])
        tr = nt.nodes.new("ShaderNodeBsdfTransparent"); mix = nt.nodes.new("ShaderNodeMixShader")
        nt.links.new(rr.outputs["Color"], mix.inputs["Fac"])  # dung kenh do lam do dac
        nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2]); shader = mix.outputs[0]
        try: m.surface_render_method = "BLENDED"
        except Exception: m.blend_method = "BLEND"
    elif alpha < 1:
        tr = nt.nodes.new("ShaderNodeBsdfTransparent"); mix = nt.nodes.new("ShaderNodeMixShader")
        mix.inputs["Fac"].default_value = alpha
        nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2]); shader = mix.outputs[0]
        try: m.surface_render_method = "BLENDED"
        except Exception: m.blend_method = "BLEND"
    nt.links.new(shader, out.inputs["Surface"])
    return m

def comic_lines():
    sc = bpy.context.scene
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try: sc.render.engine = eng; break
        except Exception: pass
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    sc.render.line_thickness_mode = "ABSOLUTE"; sc.render.line_thickness = 1.0
    vl = bpy.context.view_layer; fs = vl.freestyle_settings
    fs.crease_angle = __import__("math").radians(150)   # ve ca go/dai ben trong
    ls = fs.linesets[0]
    ls.select_silhouette = True; ls.select_border = True; ls.select_external_contour = True
    ls.select_crease = False; ls.select_material_boundary = False
    inner = fs.linesets.get("inner") or fs.linesets.new("inner")
    inner.select_silhouette = False; inner.select_border = False
    inner.select_crease = True; inner.select_material_boundary = True
    for lset, th in [(ls, 5.0), (inner, 2.2)]:
        if lset.linestyle is None or lset.linestyle == ls.linestyle and lset is inner:
            lset.linestyle = bpy.data.linestyles.new("ink_" + lset.name)
        st = lset.linestyle; st.color = INK; st.thickness = th; st.caps = "ROUND"
        if not st.thickness_modifiers.get("thon"):
            t = st.thickness_modifiers.new(name="thon", type="ALONG_STROKE"); t.mapping = "CURVE"; t.blend = "MULTIPLY"
            pts = t.curve.curves[0].points; pts[0].location = (0, 0.4); pts[1].location = (1, 0.4)
            pts.new(0.5, 1.0); t.curve.update()
            n = st.thickness_modifiers.new(name="day", type="NOISE"); n.amplitude = th * 0.25; n.period = 40
            g = st.geometry_modifiers.new(name="run", type="PERLIN_NOISE_1D"); g.amplitude = 0.5; g.frequency = 5

def glass_highlights():
    """2 vet sang trang tren kinh (than + co binh), khong ve vien muc."""
    import math
    coll = bpy.data.collections.get("highlight") or bpy.data.collections.new("highlight")
    if coll.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(coll)
    m = bpy.data.materials.new("hl"); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (1, 1, 1, 1); tr = nt.nodes.new("ShaderNodeBsdfTransparent"); mix = nt.nodes.new("ShaderNodeMixShader")
    mix.inputs["Fac"].default_value = 0.8
    nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], out.inputs["Surface"])
    try: m.surface_render_method = "BLENDED"
    except Exception: m.blend_method = "BLEND"
    def r_body(z): return 1.04 - 0.74 * (z - 0.22) / 1.63 + 0.03
    for name, prof, ang, width in [
        ("hl_body", [(r_body(z), z) for z in [0.45, 0.8, 1.15, 1.45]], -128, 9),
        ("hl_body2", [(r_body(z), z) for z in [0.35, 0.55]], -118, 4),
        ("hl_neck", [(0.335, z) for z in [1.95, 2.2, 2.4]], -122, 16)]:
        me = bpy.data.meshes.new(name); verts = [(r, 0, z) for r, z in prof]
        me.from_pydata(verts, [(i, i + 1) for i in range(len(verts) - 1)], [])
        o = bpy.data.objects.new(name, me); coll.objects.link(o)
        bpy.context.view_layer.objects.active = o
        sc_ = o.modifiers.new("s", "SCREW"); sc_.angle = math.radians(width); sc_.steps = 8; sc_.render_steps = 8; sc_.axis = "Z"
        o.rotation_euler = (0, 0, math.radians(ang - width / 2))
        o.data.materials.append(m)
    for lset in bpy.context.view_layer.freestyle_settings.linesets:
        lset.select_by_collection = True; lset.collection = coll; lset.collection_negation = "EXCLUSIVE"

def comic_setup(*a, **k):
    _orig_setup(*a, **k); comic_lines()

bf.mat = comic_mat; bf.setup_scene = comic_setup
import blender_scene as bs; bs.mat = comic_mat; bs.setup_scene = comic_setup
import blender_props as bp; bp.mat = comic_mat; bp.setup_scene = comic_setup

bf.PRE_RENDER = glass_highlights

if WHAT == "c_flask1":
    bf.render_flask("comic_flask", "1", liquid=(0.95, 0.60, 0.02), level=0.62)
if WHAT == "c_test":
    bf.render_flask("comic_flask", "1", liquid=(0.95, 0.60, 0.02), level=0.62)
    bp.burner()
if WHAT in ("c_flasks",): bf.flasks()
if WHAT in ("c_props",): bp.burner(); bp.vial(); bp.shell()
if WHAT in ("c_tray",): bs.tray()
