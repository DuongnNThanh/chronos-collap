"""Render den con (co kieng), lo thuy tinh niem phong, manh dan vo bang Blender.
Chay: blender.exe -b -P tools/blender_props.py -- <thu_muc_ra> [burner|vial|shell|all]
"""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_flasks as bf
from blender_flasks import reset, mat, lathe, setup_scene, INK

OUT, WHAT = bf.OUT, bf.WHAT

def burner():
    reset()
    setup_scene(760, 1000, cam_loc=(0, -9, 3.2), ortho_scale=5.2, cam_target=(0, 0, 2.0))
    steel = mat("steel", (0.25, 0.26, 0.28), rough=0.35, metal=0.9)
    glass = mat("glass", (0.85, 0.95, 1.0), rough=0.03, trans=1.0)
    spirit = mat("spirit", (0.85, 0.9, 0.95), rough=0.1, emit=0.15, alpha=1.0)
    # than den con (binh thuy tinh bau)
    lathe("lamp", [(0.0, 0.0), (0.7, 0.0), (1.05, 0.25), (1.2, 0.7), (1.0, 1.15), (0.55, 1.4), (0.38, 1.5)], glass, thickness=0.05)
    lathe("alcohol", [(0.0, 0.05), (0.62, 0.05), (1.0, 0.28), (1.12, 0.62), (0.0, 0.62)], spirit)
    # co kim loai + bac
    lathe("collar", [(0.26, 1.42), (0.46, 1.42), (0.46, 1.68), (0.30, 1.76), (0.26, 1.76)], steel)
    wick = mat("wick", (0.8, 0.74, 0.58), rough=0.95)
    lathe("wick", [(0.0, 1.5), (0.1, 1.5), (0.1, 1.98), (0.0, 1.98)], wick)
    # kieng 3 chan + vong
    for k in range(3):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.06, depth=1, location=(0, 0, 0))
        bpy.context.object.data.materials.append(steel)
    import mathutils
    for k in range(3):
        a = math.tau * k / 3 + math.radians(90)
        bot = mathutils.Vector((1.5 * math.cos(a), 1.5 * math.sin(a), 0.0))
        top = mathutils.Vector((1.0 * math.cos(a), 1.0 * math.sin(a), 3.3))
        mid = (bot + top) / 2; d = top - bot
        leg = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.startswith("Cylinder")][k]
        leg.location = mid; leg.scale = (1, 1, d.length)
        leg.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
        bpy.ops.object.shade_smooth()
    bpy.ops.mesh.primitive_torus_add(major_radius=1.05, minor_radius=0.07, location=(0, 0, 3.3))
    ring = bpy.context.object; ring.data.materials.append(steel); bpy.ops.object.shade_smooth()
    bpy.context.scene.render.filepath = os.path.join(OUT, "chem_burner.png")
    bpy.ops.render.render(write_still=True); print("OK burner")

def vial():
    reset()
    bf.setup_scene(840, 1120, cam_loc=(0, -8, 2.3), ortho_scale=4.6, cam_target=(0, 0, 1.6))
    glass = mat("glass", (0.85, 0.95, 1.0), rough=0.03, trans=1.0)
    lathe("bottle", [(0.0, 0.0), (0.9, 0.0), (1.1, 0.2), (1.1, 1.9), (0.5, 2.5), (0.38, 2.7), (0.38, 3.0), (0.46, 3.1)], glass, thickness=0.05)
    liq = mat("liq", (0.95, 0.78, 0.12), rough=0.1, emit=0.5)
    lathe("liquid", [(0.0, 0.06), (0.92, 0.06), (1.04, 0.22), (1.04, 1.5), (0.0, 1.5)], liq)
    cork = mat("cork", (0.32, 0.18, 0.09), rough=0.9)
    lathe("cork", [(0.0, 2.95), (0.34, 2.95), (0.42, 3.4), (0.0, 3.4)], cork, smooth=False)
    wax = mat("wax", (0.35, 0.02, 0.02), rough=0.35)
    lathe("wax", [(0.0, 3.3), (0.5, 3.1), (0.56, 3.3), (0.48, 3.5), (0.0, 3.55)], wax)
    lab = mat("label", (0.88, 0.82, 0.68), rough=0.9)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, -1.14, 1.0), rotation=(math.radians(90), 0, 0))
    p = bpy.context.object; p.scale = (1.5, 0.9, 1); p.data.materials.append(lab)
    bpy.ops.object.text_add(location=(0, -1.16, 0.97), rotation=(math.radians(90), 0, 0))
    t = bpy.context.object; t.data.body = "HNO3"; t.data.size = 0.5; t.data.extrude = 0.01
    t.data.align_x = "CENTER"; t.data.align_y = "CENTER"; t.data.materials.append(mat("ink", INK, rough=0.7))
    bpy.context.scene.render.filepath = os.path.join(OUT, "item_lo_thuy_tinh.png")
    bpy.ops.render.render(write_still=True); print("OK vial")

def shell():
    """Manh vo dan phao: tam kim loai cong, canh lom chom, an mon bi axit."""
    import bmesh, random, mathutils
    random.seed(5)
    reset()
    bf.setup_scene(1360, 920, cam_loc=(0, -9, 5.5), ortho_scale=6.4, cam_target=(0, 0, 0.3))
    bpy.context.view_layer.freestyle_settings.linesets[0].select_crease = False
    # vien lom chom (da giac loi theo goc)
    n = 14; pts = []
    for i in range(n):
        a = math.tau * i / n
        r = random.uniform(0.82, 1.18)
        pts.append((math.cos(a) * r * 2.6, math.sin(a) * r * 1.55, 0))
    me = bpy.data.meshes.new("shard"); o = bpy.data.objects.new("shard", me); bpy.context.collection.objects.link(o)
    bm = bmesh.new(); vs = [bm.verts.new(p) for p in pts]; bm.faces.new(vs)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    bm.to_mesh(me); bm.free()
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    # chia nho mat de uon cong
    sd = o.modifiers.new("sub", "SUBSURF"); sd.levels = 3; sd.render_levels = 3; sd.subdivision_type = "SIMPLE"
    bpy.ops.object.modifier_apply(modifier="sub")
    bend = o.modifiers.new("bend", "SIMPLE_DEFORM"); bend.deform_method = "BEND"; bend.angle = math.radians(70); bend.deform_axis = "Y"
    bpy.ops.object.modifier_apply(modifier="bend")
    so = o.modifiers.new("solid", "SOLIDIFY"); so.thickness = 0.22; so.offset = 0
    bpy.ops.object.modifier_apply(modifier="solid")
    tex = bpy.data.textures.new("n", "CLOUDS"); tex.noise_scale = 0.8; tex.noise_depth = 2
    d = o.modifiers.new("d", "DISPLACE"); d.texture = tex; d.strength = 0.12; d.mid_level = 0.5
    bpy.ops.object.modifier_apply(modifier="d")
    bpy.ops.object.shade_smooth()
    o.rotation_euler = (math.radians(72), math.radians(6), math.radians(-8)); o.location = (0, 0, 0.3)
    # kim loai toi + gi set cam
    m = bpy.data.materials.new("iron"); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    noise = nt.nodes.new("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value = 2.2; noise.inputs["Detail"].default_value = 8
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.05, 0.05, 0.055, 1); ramp.color_ramp.elements[0].position = 0.5
    ramp.color_ramp.elements[1].color = (0.22, 0.09, 0.04, 1); ramp.color_ramp.elements[1].position = 0.6
    tc = nt.nodes.new("ShaderNodeTexCoord"); nt.links.new(tc.outputs["Object"], noise.inputs["Vector"])
    nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"]); nt.links.new(ramp.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.7; b.inputs["Metallic"].default_value = 0.25
    o.data.materials.append(m)
    bpy.context.scene.render.filepath = os.path.join(OUT, "item_manh_dan_vo.png")
    bpy.ops.render.render(write_still=True); print("OK shell")

if WHAT in ("burner", "all"): burner()
if WHAT in ("vial", "all"): vial()
if WHAT in ("shell", "all"): shell()
