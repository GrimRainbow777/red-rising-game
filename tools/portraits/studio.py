"""Camera, light and brush: scene() opens an empty studio, shoot() renders it, and paint.py makes a painting of it."""
import math, os, sys, time
import bpy, numpy as np
from mathutils import Vector, Matrix

W, H = 640, 768
FRAME = .235 / .45          # height of the picture in meters at the plane of the face: the head fills 45 percent
TOP = 1.735 + .040          # upper edge of the picture

def scene():
    """Everything out, Cycles on, camera in place."""
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = "CYCLES"; c = s.cycles; c.device = "CPU"
    c.use_denoising = True; c.denoiser = "OPENIMAGEDENOISE"; c.denoising_input_passes = "RGB_ALBEDO_NORMAL"; c.denoising_prefilter = "ACCURATE"; c.use_adaptive_sampling = True; c.adaptive_threshold = .02
    c.max_bounces = 6; c.diffuse_bounces = 2; c.glossy_bounces = 3; c.transmission_bounces = 4; c.transparent_max_bounces = 24; c.volume_bounces = 0; c.sample_clamp_indirect = 3; c.sample_clamp_direct = 12; c.caustics_reflective = c.caustics_refractive = False; c.blur_glossy = .5
    s.render.film_transparent = True; s.view_settings.view_transform = "Standard"; s.view_settings.look = "None"; s.render.image_settings.file_format = "OPEN_EXR"; s.render.image_settings.color_mode = "RGBA"; s.render.image_settings.color_depth = "16"
    s.render.use_persistent_data = False; s.render.threads_mode = "AUTO"; c.pixel_filter_type = "BLACKMAN_HARRIS"; c.filter_width = 1.4
    w = bpy.data.worlds.new("room"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.10, .12, .16, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .40
    return s

def camera(size=FRAME, top=TOP, x=0., dist=2.1, height=1.60):
    """Portrait lens, far enough that noses stay small. The picture plane stays upright (shift instead of tilt)."""
    c = bpy.data.cameras.new("cam"); o = bpy.data.objects.new("cam", c); bpy.context.scene.collection.objects.link(o); y = -.13
    o.location = (x, y - dist, height); o.rotation_euler = (math.pi / 2, 0, 0); c.sensor_fit = "VERTICAL"; c.sensor_height = 24; c.lens = 24 * dist / size; c.shift_y = ((top - size / 2) - height) / size; c.clip_start = .1
    bpy.context.scene.camera = o; return o

def area(name, at, look, size, power, color, spread=math.pi, shape="DISK"):
    l = bpy.data.lights.new(name, "AREA"); l.shape = shape; l.size = size; l.energy = power; l.color = color; l.spread = spread; o = bpy.data.objects.new(name, l); bpy.context.scene.collection.objects.link(o)
    o.location = at; o.rotation_euler = (Vector(look) - Vector(at)).to_track_quat("-Z", "Y").to_euler(); return o

FACE = (0, -.12, 1.62)
def lights(key=40, fill=1.6, rim=30, warm=(1, .86, .70), cool=(.62, .76, 1), skim=0):
    """The light of the old masters: one warm window high on the left, almost nothing against it, a cold thin edge from behind on the right."""
    area("key", (-1.35, -1.05, 2.55), FACE, .50, key, warm); area("fill", (1.6, -1.9, 1.5), FACE, 1.6, fill, (.75, .84, 1)); area("rim", (.85, 1.25, 1.95), (.02, -.05, 1.6), .40, rim, cool)
    if skim: area("back", (-1.1, 1.0, 1.9), (0, 0, 1.55), .4, skim, warm)

def shoot(path, samples=64, w=W, h=H, scale=1.):
    s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, int(scale * 100); s.cycles.samples = samples; s.render.filepath = str(path); t = time.time(); bpy.ops.render.render(write_still=True); return time.time() - t

def read(path):
    """An EXR as (h, w, 4) floats, first row on top, premultiplied."""
    i = bpy.data.images.load(str(path), check_existing=False); i.colorspace_settings.name = "Non-Color"; w, h = i.size; a = np.empty(w * h * 4, "f"); i.pixels.foreach_get(a); bpy.data.images.remove(i); return a.reshape(h, w, 4)[::-1].copy()

def srgb(a): a = np.clip(a, 0, 1); return np.where(a < .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)
