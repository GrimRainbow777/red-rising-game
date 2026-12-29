"""Writes assets/cityview/sizes.json: width, height and depth of every city model in meters, without the light that lamps throw on the ground.
Run it again whenever tools/city has built new models. The game would have to read all models back from the graphics card to learn this."""
import glob, json, os, struct

root = os.path.join(os.path.dirname(__file__), '..'); sizes = {}
for path in sorted(glob.glob(os.path.join(root, 'assets/city/*.glb'))):
    with open(path, 'rb') as f:
        head = f.read(20); g = json.loads(f.read(struct.unpack('<I', head[12:16])[0]))
    for node in g['nodes']:
        if 'mesh' not in node or node['name'].endswith(('_far', '_mid')): continue
        boxes = [g['accessors'][p['attributes']['POSITION']] for p in g['meshes'][node['mesh']]['primitives'] if g['materials'][p['material']]['name'] != 'glow']
        if boxes: sizes[node['name']] = [round(max(b['max'][i] for b in boxes) - min(b['min'][i] for b in boxes), 2) for i in range(3)]
json.dump(sizes, open(os.path.join(root, 'assets/cityview/sizes.json'), 'w'), indent=0)
print(len(sizes), 'models')
