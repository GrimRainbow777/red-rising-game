"""The forge: renders a relief in Blender Cycles as metal and enamel, seen from straight above in a small photo studio.

Input is a .npz with  H (heights, canvas units), color (n x n x 3, linear), look (n x n x 3: metal, roughness, clear coat) under (fine pattern below the coat)
and span (how many canvas units the square shows, 1024 for the whole).
usage: python forge.py IN.npz OUT.npy [pixels] [samples]          writes linear light as float32, pixels x pixels x 3
"""
import math, os, sys, tempfile
import bpy, numpy as np
from studio import studio

CANVAS = 1024.0


def image(name, a, data=True):
    a = np.asarray(a, np.float32); h, w = a.shape[:2]
    if a.ndim == 2: a = np.repeat(a[..., None], 3, 2)
    i = bpy.data.images.new(name, w, h, alpha=False, float_buffer=True, is_data=data); i.colorspace_settings.name = "Non-Color" if data else "Linear Rec.709"
    i.pixels.foreach_set(np.concatenate([a[::-1], np.ones((h, w, 1), np.float32)], 2).ravel()); i.pack(); return i

def plate(H, span=CANVAS):
    """The height map as a mesh that spans 0..1 in x and y."""
    n = H.shape[0]; c = (np.arange(n, dtype=np.float32) + .5) / n; X, Y = np.meshgrid(c, 1 - c); co = np.stack([X, Y, H.astype(np.float32) / span], 2).reshape(-1, 3)
    i = np.arange(n * n, dtype=np.int32).reshape(n, n); quads = np.stack([i[1:, :-1], i[1:, 1:], i[:-1, 1:], i[:-1, :-1]], 2).reshape(-1)
    m = bpy.data.meshes.new("relief"); m.vertices.add(n * n); m.vertices.foreach_set("co", co.ravel()); q = len(quads) // 4
    m.loops.add(len(quads)); m.loops.foreach_set("vertex_index", quads); m.polygons.add(q); m.polygons.foreach_set("loop_start", np.arange(0, q * 4, 4, dtype=np.int32))
    m.update(calc_edges=True); m.polygons.foreach_set("use_smooth", np.ones(q, bool)); uv = m.uv_layers.new(name="uv"); uv.data.foreach_set("uv", co[quads, :2].ravel())
    ob = bpy.data.objects.new("relief", m); bpy.context.scene.collection.objects.link(ob); return ob

def material(d, span=CANVAS):
    m = bpy.data.materials.new("all"); m.use_nodes = True; t = m.node_tree; N, L = t.nodes, t.links; b = N["Principled BSDF"]
    def tex(name, a, data=True): x = N.new("ShaderNodeTexImage"); x.image = image(name, a, data); x.interpolation = "Cubic" if name == "under" else "Linear"; return x
    c = tex("color", d["color"], False); L.new(c.outputs[0], b.inputs["Base Color"]); s = N.new("ShaderNodeSeparateColor"); L.new(tex("look", d["look"]).outputs[0], s.inputs[0])
    L.new(s.outputs[0], b.inputs["Metallic"]); L.new(s.outputs[1], b.inputs["Roughness"]); L.new(s.outputs[2], b.inputs["Coat Weight"]); b.inputs["Coat Roughness"].default_value = .04; b.inputs["Coat IOR"].default_value = 1.55
    if "under" in d: p = N.new("ShaderNodeBump"); p.inputs["Strength"].default_value = 1; p.inputs["Distance"].default_value = 1 / span; L.new(tex("under", d["under"]).outputs[0], p.inputs["Height"]); L.new(p.outputs[0], b.inputs["Normal"])
    return m

def render(d, pixels=1024, samples=96, mesh=1536, exposure=1.0):
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; H = d["H"]
    if H.shape[0] > mesh: import cv2; H = cv2.resize(H, (mesh, mesh), interpolation=cv2.INTER_AREA)
    span = float(d.get("span", CANVAS)); ob = plate(H, span); ob.data.materials.append(material(d, span))
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; e = w.node_tree.nodes.new("ShaderNodeTexEnvironment"); e.image = image("studio", studio()[::-1], False); w.node_tree.links.new(e.outputs[0], w.node_tree.nodes["Background"].inputs[0])
    cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = 1; o = bpy.data.objects.new("c", cam); o.location = (.5, .5, 2); s.collection.objects.link(o); s.camera = o
    s.render.engine = "CYCLES"; c = s.cycles; c.samples = samples; c.use_adaptive_sampling = True; c.adaptive_threshold = .015; c.use_denoising = True; c.denoiser = "OPENIMAGEDENOISE"; c.denoising_input_passes = "RGB_ALBEDO_NORMAL"; c.max_bounces = 6; c.sample_clamp_indirect = 6
    s.render.resolution_x = s.render.resolution_y = pixels; s.render.resolution_percentage = 100; s.view_settings.view_transform = "Standard"; f = tempfile.mktemp(suffix=".exr"); s.render.image_settings.file_format = "OPEN_EXR"; s.render.image_settings.color_depth = "32"; s.render.filepath = f
    s.render.threads_mode = "FIXED"; s.render.threads = 3; bpy.ops.render.render(write_still=True); i = bpy.data.images.load(f); a = np.empty(pixels * pixels * i.channels, np.float32); i.pixels.foreach_get(a); os.unlink(f)
    return a.reshape(pixels, pixels, i.channels)[::-1, :, :3] * exposure


if __name__ == "__main__":
    a = sys.argv; d = dict(np.load(a[1])); np.save(a[2], render(d, int(a[3]) if len(a) > 3 else 1024, int(a[4]) if len(a) > 4 else 96, int(a[5]) if len(a) > 5 else 1536))
