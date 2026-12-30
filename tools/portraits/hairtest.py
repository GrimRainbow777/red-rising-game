"""Tries hair on bare heads: hairtest.py OUT.png "style:tone:seed:who:beard:ornament" ... [--yaw 0,-50] [--spp 24] [--zoom 1] [--size 320x384] [--opt "volume=1.2"]. The light and the camera are those of studio.py."""
import sys, os, time, argparse
import hair, base, studio, bpy, numpy as np
from PIL import Image
a = argparse.ArgumentParser(); a.add_argument("out"); a.add_argument("what", nargs="+"); a.add_argument("--yaw", default="0,-50"); a.add_argument("--spp", type=int, default=24); a.add_argument("--zoom", type=float, default=1); a.add_argument("--up", type=float, default=0); a.add_argument("--size", default="400x480"); a.add_argument("--cols", type=int, default=6); a.add_argument("--opt", default=""); a = a.parse_args()
w, h = map(int, a.size.split("x")); opt = eval(f"dict({a.opt})"); tiles = []


def mat(name, color, rough=.45, coat=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*color, 1); b.inputs["Roughness"].default_value = rough; b.inputs["Coat Weight"].default_value = coat; return m


def bust(who, shirt=True):
    """A plain body: skin without its depth, eyes with a disk of gold, and the tight suit of the MakeHuman helpers as a shirt."""
    b = base.load(base.sample(who)); b.obj.data.materials.append(mat("skin", (.55, .30, .185))); b.obj.modifiers.new("s", "SUBSURF").render_levels = 2; eye = mat("eye", (.62, .57, .52), .1, .5); iris = mat("iris", (.5, .28, .04), .2, .5); black = mat("black", (.002, .002, .002), .1, .5)
    for s in "lr":
        c = np.array(b.marks[f"eyeball_{s}"]); r = b.marks["eye_radius"] * .985
        for q, m, k in ((0, eye, 1), (.90, iris, 1.004), (.975, black, 1.008)):
            bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=48, radius=r * k, location=c, rotation=(np.pi / 2, 0, 0)); o = bpy.context.object; o.data.materials.append(m); o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
            if q: import bmesh; bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < r * k * q], context="VERTS"); bm.to_mesh(o.data); bm.free()
    return b


if __name__ == "__main__":
    for spec in a.what:
        name, tone, seed, who, beard, orn = (spec.split(":") + [""] * 5)[:6]; who = who or "gold_man"
        for y in map(float, a.yaw.split(",")):
            studio.scene(); t = time.time(); b = bust(who); H = hair.Head(b.co); t1 = time.time(); hair.dress_hair(H, name or None, tone or "honey", int(seed or 1), beard or None, ornament=orn, **opt); t2 = time.time()
            e = bpy.data.objects.new("turn", None); bpy.context.scene.collection.objects.link(e); [setattr(o, "parent", e) for o in list(bpy.context.scene.objects) if o is not e]; e.rotation_euler = (0, 0, np.radians(y)); f = studio.FRAME / a.zoom; studio.camera(f, studio.TOP + .035 - (studio.FRAME - f) * .12 + a.up); studio.lights(); bpy.context.scene.render.threads_mode = "FIXED"; bpy.context.scene.render.threads = 4
            p = f"/tmp/v6_hair/tile{os.getpid()}.exr"; r = studio.shoot(p, a.spp, w, h); im = studio.read(p); os.remove(p); back = np.array([.055, .05, .052]) * np.linspace(1.5, .6, h)[:, None, None]; im = studio.srgb(im[..., :3] + back * (1 - im[..., 3:])); tiles.append((im * 255).astype("uint8")); print(f"## {spec} yaw {y:.0f}: head {t1 - t:.1f} s, hair {t2 - t1:.1f} s, picture {r:.1f} s", flush=True)
            n = min(a.cols, len(tiles)); rows = -(-len(tiles) // a.cols); S = np.full((rows * (h + 6), n * (w + 6), 3), 30, "uint8")
            for i, q in enumerate(tiles): S[i // a.cols * (h + 6):, i % a.cols * (w + 6):][:h, :w] = q
            Image.fromarray(S).save(a.out)
