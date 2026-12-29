import bpy, sys, numpy as np
a = sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=a[0])
for o in bpy.data.objects:
    print("OBJ", o.name, o.type, tuple(round(x,3) for x in o.location), tuple(round(x,3) for x in o.rotation_euler), tuple(round(x,3) for x in o.scale), o.parent.name if o.parent else None)
    if o.type == 'MESH':
        m = o.data; print("  verts", len(m.vertices), "polys", len(m.polygons), "mats", [s.material.name if s.material else None for s in o.material_slots])
        co = np.array([o.matrix_world @ v.co for v in m.vertices])
        print("  bbox", co.min(0).round(3), co.max(0).round(3))
        # perfil ao longo de cada eixo: raio máximo por fatia
        for ax in range(3):
            lo, hi = co[:, ax].min(), co[:, ax].max(); other = [i for i in range(3) if i != ax]
            ctr = co[:, other].mean(0); r = np.linalg.norm(co[:, other] - ctr, axis=1)
            bins = np.clip(((co[:, ax] - lo) / (hi - lo) * 24).astype(int), 0, 23)
            print("  axis", ax, " ".join("%.2f" % (r[bins == b].max() if (bins == b).any() else 0) for b in range(24)))
for m in bpy.data.materials:
    print("MAT", m.name, [(n.type, n.image.name if n.type == 'TEX_IMAGE' and n.image else '') for n in m.node_tree.nodes] if m.use_nodes else '')
bpy.ops.wm.save_as_mainfile(filepath=a[1])
