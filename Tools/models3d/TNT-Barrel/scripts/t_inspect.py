import bpy
from mathutils import Vector
print("INFO ver", bpy.data.version, "scenes", [s.name for s in bpy.data.scenes])
for o in bpy.data.objects:
    line = f"INFO obj {o.name!r} {o.type} loc={tuple(round(v,3) for v in o.location)} rot={tuple(round(v,3) for v in o.rotation_euler)} scale={tuple(round(v,3) for v in o.scale)} parent={o.parent.name if o.parent else None}"
    if o.type == 'MESH':
        m = o.data
        bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
        mn = [round(min(v[i] for v in bb),3) for i in range(3)]; mx = [round(max(v[i] for v in bb),3) for i in range(3)]
        line += f" v={len(m.vertices)} f={len(m.polygons)} bb={mn}..{mx} mats={[s.material.name if s.material else None for s in o.material_slots]} uv={[u.name for u in m.uv_layers]} col={[c.name for c in m.color_attributes]}"
    if o.type == 'CAMERA': line += f" type={o.data.type} ortho={o.data.ortho_scale} lens={o.data.lens}"
    if o.type == 'LIGHT': line += f" {o.data.type} E={o.data.energy}"
    print(line)
for m in bpy.data.materials:
    if m.node_tree: print("INFO mat", m.name, [(n.type, getattr(getattr(n,'image',None),'name',None)) for n in m.node_tree.nodes])
for i in bpy.data.images: print("INFO img", i.name, tuple(i.size), i.source, bool(i.packed_file), i.filepath[:80])
