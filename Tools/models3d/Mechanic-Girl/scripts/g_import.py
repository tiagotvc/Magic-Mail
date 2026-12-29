import bpy, sys, os, numpy as np
args = sys.argv[sys.argv.index("--")+1:]
src, outblend = args[0], args[1]
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.fbx(filepath=src)
for o in bpy.data.objects:
    print("GI OBJ", o.name, o.type, "parent", o.parent.name if o.parent else None, "loc", tuple(round(v,3) for v in o.location), "rot", tuple(round(v,3) for v in o.rotation_euler), "scale", tuple(round(v,4) for v in o.scale), "dims", tuple(round(v,3) for v in o.dimensions))
    if o.type=='MESH':
        m=o.data; print("   verts", len(m.vertices), "polys", len(m.polygons), "mats", [s.material.name if s.material else None for s in o.material_slots], "uv", [u.name for u in m.uv_layers], "vcol", [a.name for a in m.color_attributes])
    if o.type=='ARMATURE': print("   bones", len(o.data.bones))
for mat in bpy.data.materials:
    if mat.node_tree: print("GI MAT", mat.name, [(n.type, n.image.name if getattr(n,'image',None) else None) for n in mat.node_tree.nodes])
for img in bpy.data.images: print("GI IMG", img.name, tuple(img.size), img.filepath)
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=outblend, compress=False)
