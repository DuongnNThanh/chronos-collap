"""Che do hoat hinh (giong cuon_sach.png): mau phang 2 tong (sang/toi), vien muc day run tay, khong phan chieu.
Dung lai cac ham dung hinh trong blender_flasks / blender_props / blender_scene, chi thay vat lieu + engine.
Chay: blender.exe -b -P tools/blender_toon.py -- <thu_muc_ra> <viec>
viec: test | t_flasks | t_props | t_tray | t_all  (tien to t_ de khong kich hoat render Cycles khi import module khac)"""
import bpy, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_flasks as bf

OUT, WHAT = bf.OUT, bf.WHAT
_orig_setup = bf.setup_scene

def toon_mat(name, color, rough=0.4, trans=0.0, ior=1.45, emit=0.0, alpha=1.0, metal=0.0):
    """Vat lieu hoat hinh: anh sang -> Shader to RGB -> ramp 2 nac (toi/sang) -> emission. Kinh = xanh nhat ban trong."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    dif = nt.nodes.new("ShaderNodeBsdfDiffuse")
    s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.interpolation = "CONSTANT"
    glass = trans > 0.5
    base = (0.80, 0.90, 0.95) if glass else color
    dark = tuple(c * (0.62 if not metal else 0.45) for c in base)
    ramp.color_ramp.elements[0].color = (*dark, 1); ramp.color_ramp.elements[0].position = 0.0
    ramp.color_ramp.elements[1].color = (*base, 1); ramp.color_ramp.elements[1].position = 0.22
    if metal:  # them nac sang cho kim loai
        e = ramp.color_ramp.elements.new(0.7); e.color = (*[min(1, c * 1.6 + 0.15) for c in base], 1)
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(dif.outputs[0], s2r.inputs[0]); nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], em.inputs["Color"])
    a = 0.16 if glass else alpha
    if a < 1.0:
        tr = nt.nodes.new("ShaderNodeBsdfTransparent"); mix = nt.nodes.new("ShaderNodeMixShader")
        mix.inputs["Fac"].default_value = a
        nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2])
        nt.links.new(mix.outputs[0], out.inputs["Surface"])
        try: m.surface_render_method = "BLENDED"
        except Exception: m.blend_method = "BLEND"
    else:
        nt.links.new(em.outputs[0], out.inputs["Surface"])
    return m

def toon_setup(*args, **kw):
    _orig_setup(*args, **kw)
    sc = bpy.context.scene
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try: sc.render.engine = eng; break
        except Exception: pass
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    sc.render.line_thickness = 3.4
    ls = bpy.context.view_layer.freestyle_settings.linesets[0].linestyle
    ls.color = (0.008, 0.006, 0.01); ls.thickness = 4.5
    if not ls.geometry_modifiers.get("run"):
        g = ls.geometry_modifiers.new(name="run", type="PERLIN_NOISE_1D"); g.amplitude = 0.7; g.frequency = 6
        t = ls.thickness_modifiers.new(name="day", type="NOISE"); t.amplitude = 0.9; t.period = 60

def toon_wood(name, c1, c2, mortar, plank_len=7.0, plank_w=1.5):
    """Go/van san hoat hinh: van go mau phang + ranh toi, nhan voi 2 tong sang/toi."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    br = nt.nodes.new("ShaderNodeTexBrick")
    br.inputs["Color1"].default_value = (*c1, 1); br.inputs["Color2"].default_value = (*c2, 1)
    br.inputs["Mortar"].default_value = (*mortar, 1); br.inputs["Mortar Size"].default_value = 0.02
    br.inputs["Brick Width"].default_value = plank_len; br.inputs["Row Height"].default_value = plank_w
    br.offset = 0.5; br.offset_frequency = 2
    nt.links.new(tc.outputs["Object"], br.inputs["Vector"])
    dif = nt.nodes.new("ShaderNodeBsdfDiffuse"); s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].color = (0.62, 0.62, 0.62, 1); ramp.color_ramp.elements[1].color = (1, 1, 1, 1)
    ramp.color_ramp.elements[1].position = 0.22
    mx = nt.nodes.new("ShaderNodeMixRGB"); mx.blend_type = "MULTIPLY"; mx.inputs["Fac"].default_value = 1.0
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(dif.outputs[0], s2r.inputs[0]); nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])
    nt.links.new(br.outputs["Color"], mx.inputs["Color1"]); nt.links.new(ramp.outputs["Color"], mx.inputs["Color2"])
    nt.links.new(mx.outputs["Color"], em.inputs["Color"]); nt.links.new(em.outputs[0], out.inputs["Surface"])
    return m

def toon_style():
    """Doi engine + kieu net muc cho scene hien tai (dung cho cac scene tu dung camera rieng)."""
    sc = bpy.context.scene
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try: sc.render.engine = eng; break
        except Exception: pass
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    ls = bpy.context.view_layer.freestyle_settings.linesets[0].linestyle
    ls.color = (0.008, 0.006, 0.01); ls.thickness = 6.0
    if not ls.geometry_modifiers.get("run"):
        g = ls.geometry_modifiers.new(name="run", type="PERLIN_NOISE_1D"); g.amplitude = 1.2; g.frequency = 8
        t = ls.thickness_modifiers.new(name="day", type="NOISE"); t.amplitude = 1.4; t.period = 80

bf.mat = toon_mat
bf.setup_scene = toon_setup
# cac module khac import ten truc tiep -> thay luon trong module do
import blender_scene as bs; bs.mat = toon_mat; bs.setup_scene = toon_setup; bs.wood_mat = toon_wood
import blender_props as bp; bp.mat = toon_mat; bp.setup_scene = toon_setup
bf.mat = toon_mat

if WHAT == "test":
    bf.render_flask("toon_test_flask", "1", liquid=(0.95, 0.60, 0.02), level=0.62)
if WHAT in ("t_flasks", "t_all"):
    bf.flasks()
if WHAT == "t_burner":
    bp.burner()
if WHAT in ("t_props", "t_all"):
    bp.burner(); bp.vial()
if WHAT in ("t_tray", "t_all"):
    bs.tray()

if WHAT == "t_room":
    import blender_room_right as rr
    rr.mat = toon_mat
    bf.reset()
    rr.setup(False)
    toon_style()
    rr.room()
    bpy.context.scene.render.filepath = os.path.join(OUT, "toon_phong_phai.png")
    bpy.ops.render.render(write_still=True); print("OK toon room")
