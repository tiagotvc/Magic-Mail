import bpy,numpy as np, json, math, hashlib,sys
from pathlib import Path
root=Path(__file__).resolve().parent
sc=bpy.context.scene
obj=bpy.data.objects['geometry_0']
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
assert len(bpy.data.meshes)==1 and top.data==m and base.data==m
assert m.shape_keys.key_blocks[1].value==1.
assert len(m.polygons)==2770156
assert len(m.vertices)==1385052
assert len({o.modifiers[0].vertex_group for o in (top,base,obj)})==3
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
(root/'verificacao.json').write_text(json.dumps({'preserved':before,'rotation_and_mask_test':stats},indent=2))
if 'render' in sys.argv:
    sc.render.engine='BLENDER_EEVEE'
    sc.render.resolution_x=sc.render.resolution_y=800
    sc.render.filepath=str(root/'Orb_Blender.png')
    if hasattr(sc,'eevee'):sc.eevee.taa_render_samples=8
    bpy.ops.render.render(write_still=True)
