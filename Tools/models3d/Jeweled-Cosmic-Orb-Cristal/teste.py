import bpy,numpy as np, json, math, hashlib,sys
from pathlib import Path
root=Path(__file__).resolve().parent
sc=bpy.context.scene
obj=bpy.data.objects['Mesh_0']
top=bpy.data.objects['Topo | giro Z']
base=bpy.data.objects['Base | giro Z']
m=obj.data
def digest(x):return hashlib.sha256(memoryview(x)).hexdigest()
before=json.loads((root/'origem.json').read_text())
for k,arr,n,d,attr in [('position',m.vertices,3,'f','co'),('position',m.shape_keys.key_blocks[0].data,3,'f','co'),('triangles',m.loops,1,'i','vertex_index'),('UVMap',m.uv_layers.active.data,2,'f','uv')]:
    a=np.empty(len(arr)*n,d);arr.foreach_get(attr,a)
    print(k,digest(a)==before[k],flush=True)
    assert digest(a)==before[k]
    del a
assert digest(bpy.data.images['Image_0'].packed_file.data)==before['Image_0']
assert len(bpy.data.meshes)==2 and top.data==m and base.data==m
assert m.shape_keys.key_blocks[1].value==1.
assert len(m.polygons)==3464570
assert len(m.vertices)==1732287
assert len({o.modifiers[0].vertex_group for o in (top,base,obj)})==3
gems=sorted([o for o in sc.objects if 'Indice' in o],key=lambda o:o['Indice'])
model=json.loads((root/'matriz.json').read_text())
mm=gems[0].data
p=np.empty((len(mm.vertices),3),'f')
mm.vertices.foreach_get('co',p.ravel())
t=np.empty(len(mm.loops),'i')
mm.loops.foreach_get('vertex_index',t)
assert hashlib.sha256(p.tobytes()+t.tobytes()).hexdigest()==model['aro']
assert np.allclose([o.matrix_local[:] for o in gems],model['pose'],atol=1.e-5)
assert np.array_equal([list(o.color) for o in gems],model['cores'])
assert mm.materials[0]!=m.materials[0]
assert mm.materials[0].node_tree.nodes['Cristal'].inputs['Cristal'].default_value==1
colors=json.loads((root/'cores.json').read_text())
assert len(gems)==28 and len(set(o.data for o in gems))==1
assert len(set(tuple(o.color) for o in gems))==5
for i,o in enumerate(gems):
    assert tuple(o.scale)==(1,1,1) and o.parent==(top if i<14 else base)
    assert o['Cor']==colors['cor'][i]
for i,j in colors['arestas']:assert tuple(gems[i].color)!=tuple(gems[j].color)
import bmesh
bm=bmesh.new()
bm.from_mesh(gems[0].data)
assert all(e.is_manifold and e.is_contiguous for e in bm.edges)
bm.free()
stats=[]
for frame in (1,37,73,109,145,1):
    sc.frame_set(frame)
    ev=bpy.context.evaluated_depsgraph_get()
    ang=[o.rotation_euler.z for o in (top,base,obj)]
    counts=[len(o.evaluated_get(ev).data.polygons) for o in (top,base,obj)]
    print(frame,ang,counts,flush=True)
    assert min(counts)>50000
    assert abs(ang[0]-math.tau*(frame-1)/144)<.0001 and abs(ang[0]+ang[1])<.0001 and ang[2]==0
    stats.append([frame,ang,counts])
(root/'verificacao.json').write_text(json.dumps({'aros':len(gems),'cores':colors['contagem'],'preserved':before,'rotation_and_mask_test':stats},indent=2))
if 'render' in sys.argv:
    sc.render.engine='BLENDER_EEVEE'
    sc.render.resolution_x=sc.render.resolution_y=960
    sc.render.filepath=str(root/'Orb_Blender.png')
    if hasattr(sc,'eevee'):sc.eevee.taa_render_samples=8
    bpy.ops.render.render(write_still=True)
    if 'close' in sys.argv:
        from mathutils import Vector
        cam=sc.camera
        cam.data.ortho_scale=.64
        focus=Vector(gems[0].location)
        cam.location=focus.normalized()*7.
        cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.location+=focus
        sc.render.resolution_x=sc.render.resolution_y=720
        sc.render.filepath=str(root/'Detalhe.png')
        bpy.ops.render.render(write_still=True)
