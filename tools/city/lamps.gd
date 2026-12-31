@tool
extends EditorScenePostImport
## Runs whenever a model of the city is imported: assets/city/*.glb.import names it. No game contains it.
## Lines of light are often thinner than a pixel. Drawn as they are, a few pixels hit them and most do not, so they break into dashes or vanish, most of all on Low.
## So every point of a thin lamp carries the way from the middle of its line to itself. town_wall.gdshaderinc never draws one narrower than a pixel, but takes away as much light as it makes it wider.
## Lamps have a plain color all over and need no place on a picture: UV holds that way, folded into two numbers, and UV2.y its length in meters: 2 and more for a flat strip, 10 and more for a bar or a tube, below -2 for a lamp that is no line but a spot.

const FIRST := 24.5
const LAST := 27.5

var body := PackedInt32Array()
var ends := PackedInt32Array()

func _post_import(scene: Node) -> Object:
	for node in scene.find_children("*", "MeshInstance3D", true, false):
		if node.mesh is ArrayMesh: node.mesh = fit(node.mesh)
	return scene

func fit(of: ArrayMesh) -> ArrayMesh:
	var all := []; var any := false
	for i in of.get_surface_count():
		var a := of.surface_get_arrays(i); var look := of.surface_get_material(i); all.append(a)
		if a[Mesh.ARRAY_TEX_UV2] != null and a[Mesh.ARRAY_INDEX] != null and (look == null or look.resource_name in ["", "wall"]): any = mark(a) or any
	if not any: return of
	var made := ArrayMesh.new(); made.resource_name = of.resource_name; var raw: Array = of.get("_surfaces")
	for i in of.get_surface_count():
		var lods := {}; var many := of.surface_get_array_len(i); var far: Array = raw[i].get("lods", [])   # the simpler forms that importing has made stay as they are
		for k in range(0, far.size() - 1, 2):
			var bytes: PackedByteArray = far[k + 1]; var ix := bytes.to_int32_array() if many > 65536 else PackedInt32Array()
			if many <= 65536:
				ix.resize(bytes.size() / 2)
				for j in ix.size(): ix[j] = bytes.decode_u16(j * 2)
			lods[far[k]] = ix
		made.add_surface_from_arrays(of.surface_get_primitive_type(i), all[i], [], lods, of.surface_get_format(i) & Mesh.ARRAY_FLAG_COMPRESS_ATTRIBUTES)
		made.surface_set_material(i, of.surface_get_material(i)); made.surface_set_name(i, of.surface_get_name(i))
	made.shadow_mesh = of.shadow_mesh; return made

func root(u: PackedInt32Array, i: int) -> int:
	while u[i] != i: i = u[i]
	return i

## Finds the lines and spots among the lamps of a mesh, and writes them into its UV. False when it has no lamps. Two points belong to the same end of a line when the edge between them is short beside the rest of its triangle.
func mark(a: Array) -> bool:
	var v: PackedVector3Array = a[Mesh.ARRAY_VERTEX]; var uv: PackedVector2Array = a[Mesh.ARRAY_TEX_UV]; var uv2: PackedVector2Array = a[Mesh.ARRAY_TEX_UV2]; var ix: PackedInt32Array = a[Mesh.ARRAY_INDEX]
	var tri := PackedInt32Array()
	for i in range(0, ix.size(), 3):
		if uv2[ix[i]].x > FIRST and uv2[ix[i]].x < LAST: tri.append(ix[i]); tri.append(ix[i + 1]); tri.append(ix[i + 2])
	if tri.is_empty(): return false
	# Every face has corners of its own. Those in the same place are one point.
	var places := {}; var p := PackedVector3Array(); var point := {}
	for i in tri:
		if point.has(i): continue
		var key := Vector3i((v[i] * 1000.0).round())
		if not places.has(key): places[key] = p.size(); p.append(v[i])
		point[i] = places[key]
	body = PackedInt32Array(range(p.size())); ends = body.duplicate()
	for i in range(0, tri.size(), 3):
		var q := [point[tri[i]], point[tri[i + 1]], point[tri[i + 2]]]; var side := [p[q[0]].distance_to(p[q[1]]), p[q[1]].distance_to(p[q[2]]), p[q[2]].distance_to(p[q[0]])]; var most: float = 0.4 * side.max()
		for k in 3:
			var s: int = q[k]; var t: int = q[(k + 1) % 3]; body[root(body, s)] = root(body, t)
			if side[k] < most: ends[root(ends, s)] = root(ends, t)
	# A line has nothing but long faces between its ends.
	var wide := {}; var whole := {}; var way := PackedVector3Array(); way.resize(p.size()); var size := PackedFloat32Array(); size.resize(p.size())
	for i in range(0, tri.size(), 3):
		var x := root(ends, point[tri[i]]); var y := root(ends, point[tri[i + 1]]); var z := root(ends, point[tri[i + 2]])
		if x != y and y != z and z != x: wide[root(body, point[tri[i]])] = true
	for i in p.size(): whole.get_or_add(root(body, i), {}).get_or_add(root(ends, i), PackedInt32Array()).append(i)
	for one in whole:
		var box := AABB(p[one], Vector3.ZERO); var mids := {}; var thick := 0.0; var middle := Vector3.ZERO; var count := 0
		for e in whole[one]:
			var mid := Vector3.ZERO
			for i in whole[one][e]: mid += p[i]; box = box.expand(p[i])
			middle += mid; count += whole[one][e].size(); mid /= whole[one][e].size(); mids[e] = mid
			for i in whole[one][e]: thick = maxf(thick, p[i].distance_to(mid))
		var length := box.size.length(); middle /= count
		if not wide.has(one) and thick < 2.5 and length > 10.0 * thick:
			for e in whole[one]:
				var far := Vector3.ZERO; var flat := true
				for i in whole[one][e]:
					if (p[i] - mids[e]).length() > far.length(): far = p[i] - mids[e]
				for i in whole[one][e]: flat = flat and (p[i] - mids[e]).cross(far.normalized()).length() < 0.25 * far.length()
				for i in whole[one][e]: way[i] = p[i] - mids[e]; size[i] = (2.0 if flat else 10.0) + way[i].length()
		elif length < 4.0:
			for e in whole[one]:
				for i in whole[one][e]: way[i] = p[i] - middle; size[i] = -2.0 - way[i].length()
	for i in point:
		var o := way[point[i]]; var sum := absf(o.x) + absf(o.y) + absf(o.z)
		if sum < 1e-4: uv2[i].y = 0.0; continue
		o /= sum; uv2[i].y = size[point[i]]
		uv[i] = Vector2(o.x, o.y) if o.z >= 0.0 else Vector2((1.0 - absf(o.y)) * (-1.0 if o.x < 0.0 else 1.0), (1.0 - absf(o.x)) * (-1.0 if o.y < 0.0 else 1.0))
	a[Mesh.ARRAY_TEX_UV] = uv; a[Mesh.ARRAY_TEX_UV2] = uv2; return true
