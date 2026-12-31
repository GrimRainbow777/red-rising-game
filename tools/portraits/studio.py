"""Camera, light and brush: scene() opens an empty studio, shoot() renders it, and paint.py makes a painting of it."""
import math, os, sys, time
import bpy, cv2, numpy as np
from mathutils import Vector, Matrix

W, H = 640, 768
FRAME = .235 / .45          # height of the picture in meters at the plane of the face: the head fills 45 percent
TOP = 1.735 + .040          # upper edge of the picture

def gpu():
    """The graphics card, if RR_GPU names its language (OPTIX, CUDA, HIP, ONEAPI)."""
    t = os.environ.get("RR_GPU")
    if not t: return "CPU"
    import addon_utils
    if "cycles" not in bpy.context.preferences.addons: addon_utils.enable("cycles", default_set=True)
    p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = t; p.refresh_devices(); on = [d for d in p.devices if d.type == t]
    for d in p.devices: d.use = d.type == t
    print("  card:", ", ".join(d.name for d in on) or "none", flush=True); return "GPU" if on else "CPU"

def scene():
    """Everything out, Cycles on, camera in place."""
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = "CYCLES"; c = s.cycles; c.device = gpu()
    c.use_denoising = True; c.denoiser = "OPENIMAGEDENOISE"; c.denoising_input_passes = "RGB_ALBEDO_NORMAL"; c.denoising_prefilter = "FAST"; c.use_adaptive_sampling = True; c.adaptive_threshold = .07; c.adaptive_min_samples = 6; c.denoising_quality = "BALANCED"; c.use_light_tree = False; s.cycles_curves.shape = "RIBBONS"
    c.max_bounces = 4; c.diffuse_bounces = 2; c.glossy_bounces = 2; c.transmission_bounces = 3; c.transparent_max_bounces = 24; c.volume_bounces = 0; c.sample_clamp_indirect = 3; c.sample_clamp_direct = 6; c.caustics_reflective = c.caustics_refractive = False; c.blur_glossy = .5
    s.render.film_transparent = True; s.view_settings.view_transform = "Standard"; s.view_settings.look = "None"; s.render.image_settings.file_format = "OPEN_EXR"; s.render.image_settings.color_mode = "RGBA"; s.render.image_settings.color_depth = "16"
    s.render.use_persistent_data = True; s.render.threads_mode = "FIXED" if "RR_THREADS" in os.environ else "AUTO"; s.render.threads = int(os.environ.get("RR_THREADS", 4)); c.pixel_filter_type = "BLACKMAN_HARRIS"; c.filter_width = 1.4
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
def lights(key=52, fill=4.0, rim=34, warm=(1, .87, .73), cool=(.66, .78, 1), skim=0, tone=.3, yaw=0.):
    """The light of the old masters: one warm window high on the left, almost nothing against it, a cold thin edge from behind on the right."""
    # tone: how light the skin is. In the shadow pale skin wants warm air, or it turns gray like the dead, dark skin a cool one, or it glows like copper.
    k = float(np.clip((tone - .10) / .35, 0, 1)); low = tuple((1 - k) * np.array([.84, .92, 1.]) + k * np.array([1., .86, .76])); bpy.context.scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*((1 - k) * np.array([.10, .125, .165]) + k * np.array([.165, .125, .115])), 1); deep = float(np.interp(tone, [.06, .15, .32], [1, .75, 0])); fill *= .9 + .25 * k + 2.6 * deep; rim *= 1 - .25 * deep      # and more of it: what is a soft shade on a pale cheek is a black hole on a dark one
    w = float(np.radians(np.interp(yaw, [-6, 3, 12], [0, 9, 15]))); x, y = -1.40 - FACE[0], -1.00 - FACE[1]                                      # who looks away from the window gets it moved a little to the front, or half of the face would drown
    area("key", (FACE[0] + x * np.cos(w) - y * np.sin(w), FACE[1] + x * np.sin(w) + y * np.cos(w), 2.50), FACE, .42, key, warm); area("fill", (1.6, -1.9, 1.5), FACE, 1.6, fill, low); area("rim", (.85, 1.25, 1.95), (.02, -.05, 1.6), .40, rim, cool)
    if skim: area("back", (-1.1, 1.0, 1.9), (0, 0, 1.55), .4, skim, warm)

def catch(objs, power=22):
    """The window in the eyes: a small lamp that only the wet film of the eyes can see, so that every glance has its spark at the same spot."""
    if not objs: return
    l = area("spark", (FACE[0] - .80, FACE[1] - 1.60, FACE[2] + .46), FACE, .75, power, (1, .95, .88), shape="SQUARE"); l.data.diffuse_factor = 0; c = bpy.data.collections.new("wet"); [c.objects.link(o) for o in objs]; l.light_linking.receiver_collection = c; return l

def own(name, objs, size, power, color, look):
    """The lamp of this name no longer falls on these objects, they get one of their own at the same place. Has to be said again for every picture."""
    old = bpy.data.objects[name]; old.light_linking.receiver_collection = None
    if not objs: return
    for l, state in ((old, "EXCLUDE"), (area(f"{name} of its own", old.location, look, size, power, color), "INCLUDE")):
        c = bpy.data.collections.new(f"{name} {state}"); [c.objects.link(o) for o in objs]; l.light_linking.receiver_collection = c
        for o in c.collection_objects: o.light_linking.link_state = state

def valet(objs, power):
    """A soft light that only falls on the clothes, from the front and from the side of the shadow, so that black cloth shows its folds. Large lamps: a polished breastplate mirrors them, and a small one burns a white hole into it."""
    c = bpy.data.collections.new("valets cloth"); [c.objects.link(o) for o in objs]; key = bpy.data.objects["key"].data; own("key", objs, 1.15, key.energy, tuple(key.color), FACE)
    for l in (area("valet", (-.9, -1.9, 1.75), (0, -.1, 1.40), 1.9, power, (1, .93, .85)), area("valet2", (1.5, -1.0, 1.55), (.1, -.05, 1.38), 1.3, power * .55, (.72, .83, 1))): l.light_linking.receiver_collection = c

def ember(objs, hair):
    """The cold rim makes red hair pink and lilac. Hair gets a rim of its own: the redder, the warmer. hair: linear color."""
    r, g, b = (float(x) ** (1 / 2.2) for x in hair); k = float(np.clip((min(r - g, r - b) / max(r, 1e-3) - .22) / .30, 0, 1)); old = bpy.data.objects["rim"]; cool = np.array(old.data.color)
    if k: old.data.color = tuple((1 - .45 * k) * cool + .45 * k * np.array([1, .80, .66]))      # and the skin at the roots, which turned gray
    own("rim", objs if k else [], old.data.size, old.data.energy * (1 - .35 * k), tuple((1 - k) * cool + k * np.array([1, .74, .50])), (.02, -.05, 1.6))

def project(p):
    """Places in the world (n, 3) -> pixels of a full size picture."""
    c = bpy.context.scene.camera; d = np.atleast_2d(p) - np.array(c.location); k = c.data.lens / c.data.sensor_height / d[:, 1]; s = bpy.context.scene.render; w, h = s.resolution_x, s.resolution_y; return np.stack([w / 2 + d[:, 0] * k * h - c.data.shift_x * h, h / 2 - d[:, 2] * k * h + c.data.shift_y * h], 1)

def shoot(path, samples=64, w=W, h=H, scale=1., face=None):
    """face: (x0, y0, x1, y1) in pixels of the finished picture. There all samples go, the rest gets a quarter of them: the brush hides what is missing on cloth and steel, but never in a face."""
    s = bpy.context.scene; r, c = s.render, s.cycles; r.resolution_x, r.resolution_y, r.resolution_percentage = w, h, round(scale * 100); t, u = time.time(), sum(os.times()[:2])
    def go(f, n): c.samples = n; r.filepath = str(f); bpy.ops.render.render(write_still=True)
    if c.device == "GPU": c.denoising_quality = "HIGH"; c.denoising_prefilter = "ACCURATE"; go(path, samples); face = None                # a graphics card has time for everything
    elif face is None: go(path, samples)
    else:
        W_, H_ = int(w * r.resolution_percentage / 100), int(h * r.resolution_percentage / 100); x0, y0, x1, y1 = (min(max(int(v), 0), m) for v, m in zip(face, (W_, H_, W_, H_))); go(path, max(samples // 4, 4)); a = read(path); a[..., 3:] = cv2.GaussianBlur(a[..., 3], (0, 0), .7)[..., None]; a[..., :3] = cv2.GaussianBlur(a[..., :3], (0, 0), .4)      # the denoiser leaves the edge of the figure alone
        r.use_border, r.use_crop_to_border = True, False; r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = x0 / W_, x1 / W_, 1 - y1 / H_, 1 - y0 / H_; c.denoising_quality = "HIGH"; c.denoising_prefilter = "ACCURATE"; go(path, samples); b = read(path); r.use_border = False; c.denoising_quality = "BALANCED"; c.denoising_prefilter = "FAST"
        X, Y = np.meshgrid(np.arange(W_), np.arange(H_)); e = 10 * scale; m = np.clip(np.minimum(np.minimum(X - x0, x1 - 1 - X), np.minimum(Y - y0, y1 - 1 - Y)) / e, 0, 1)[..., None].astype("f"); a = a * (1 - m) + b * m
    print(f'  shot {time.time() - t:.1f}s, {sum(os.times()[:2]) - u:.1f} cpu', flush=True); return a if face is not None else read(path)

def read(path):
    """An EXR as (h, w, 4) floats, first row on top, premultiplied."""
    i = bpy.data.images.load(str(path), check_existing=False); i.colorspace_settings.name = "Non-Color"; w, h = i.size; a = np.empty(w * h * 4, "f"); i.pixels.foreach_get(a); bpy.data.images.remove(i); return a.reshape(h, w, 4)[::-1].copy()

def srgb(a): a = np.clip(a, 0, 1); return np.where(a < .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)

def picture(h, out=None, scale=1., samples=24, zoom=None, keep=False, strength=1.):
    """Renders what is posed in the scene and paints it. h is the Head (for the places of eyes and mouth), out a path without ending. keep leaves the raw render as .exr."""
    import head, skin, paint, cv2
    [bpy.data.objects.remove(o, do_unlink=True) for o in [o for o in bpy.data.objects if o.type == "CAMERA"]]
    if zoom: z, cx, cz = zoom; f = FRAME / z; camera(f, cz + f / 2, cx)
    else:
        z = 1 / h.person.close; high = max([float(places[:, 2].max()) for o in bpy.data.objects if o.type == "CURVES" and len(o.data.curves) > 3000 for places in [np.empty((len(o.data.points), 3), "f")] if o.data.position_data.foreach_get("vector", places.ravel()) is None and len(places)] or [0]); high = max([high] + [float(np.array([v.co.z for v in o.data.vertices]).max()) for o in bpy.data.objects if h.person.wear.get("helm") and o.name.startswith("eye") and o.type == "MESH"]); c = h.person.close; camera(size=FRAME * c, top=max(TOP - (1 - c) * .03, min(high + .012, TOP + .05)))      # a crest needs room
    e = f"{out or str(__import__('base').CACHE / f'shot{os.getpid()}')}.exr"; k = []; at = lambda p: project(head.bend(np.atleast_2d(p), h.move))[0] * scale; u = scale * z; bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = h.person.frame; bpy.context.view_layer.update(); q = np.stack([at(np.array(h.marks[n])) for n in ("skull_top", "chin", "ear_out_l", "ear_out_r", "nose_tip")]); a = shoot(e, samples, *h.person.frame, scale=scale, face=(*(q.min(0) - [14 * u, 8 * u]), *(q.max(0) + [14 * u, (60 if h.person.wear.get("beard") else 16) * u])))
    for t in "lr": q = at(np.array(h.marks[f"eyeball_{t}"]) + [0, -.014, 0]); k.append((q[0], q[1], 30 * u, 15 * u, 1.))
    if h.person.brow:
        for f in (1, -1):
            for x, z in ((20, 747), (36, 750), (50, 746)): i = np.linalg.norm(h.map.R[:, [0, 2]] - [f * x, z], axis=1) + 9e9 * (h.map.R[:, 1] > 0); q = project(head.bend(h.P[[i.argmin()]], h.move))[0] * scale; k.append((q[0], q[1], 15 * u, 10 * u, .6))
    q = at(np.array(h.marks["mouth"])); k.append((q[0], q[1], 34 * u, 13 * u, .55))
    for c in ([skin.SCAR] if h.person.scar else []) + list(h.person.cuts):
        q = h.map.curve(c, step=6)[0] / 1000; i = [np.linalg.norm(h.map.R / 1000 - v, axis=1).argmin() for v in q]; k += [(*(project(v)[0] * scale), 7 * u, 7 * u, .9) for v in head.bend(h.P[i], h.move)]
    if h.person.ink: q = at([0, -.12, 1.66]); k.append((q[0], q[1], 95 * u, 150 * u, .5))
    k.append((np.mean([q[0] for q in k[:2]]), np.mean([q[1] for q in k[:2]]) - 5 * u, 125 * u, 165 * u, .45))      # the whole head a little crisper than the clothes
    import eyes; mood = {"hostile": .62, "doubtful": .85}.get(h.mood, 1.); sp = [(*(project(q)[0] * scale), 2.0 * u * big, .88 * w * mood) for q, big, w in eyes.sparks(h, head.bend) if not h.person.wear.get("helm")]
    f = paint.finish(a, k, strength, seed=h.person.seed, sparks=sp)
    if not keep: os.remove(e)
    if out: cv2.imwrite(f"{out}.webp", cv2.cvtColor(f, cv2.COLOR_RGBA2BGRA), [cv2.IMWRITE_WEBP_QUALITY, 88])
    return f
