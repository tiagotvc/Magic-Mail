import bpy,sys,numpy as np,tempfile,math,hashlib,json
from pathlib import Path
root=Path(__file__).resolve().parent
tmp=Path(tempfile.gettempdir())/'MM-Crimson-Capsule'
sc=bpy.context.scene
ob=bpy.data.objects['Mesh_0']
mesh=ob.data
src=np.load(tmp/'source.npz')
p=np.empty_like(src['p']);f=np.empty_like(src['f'])
mesh.vertices.foreach_get('co',p.ravel());mesh.loops.foreach_get('vertex_index',f)
assert np.array_equal(p,src['p']) and np.array_equal(f,src['f'])
glass=mesh.materials[1]
bot=mesh.shape_keys.key_blocks['Botao']
ph=glass.node_tree.nodes['Fase'].outputs[0]
curve=[]
for frame in (1,30,60,77,80,90,103,109,120,121):
    sc.frame_set(frame)
    dg=bpy.context.evaluated_depsgraph_get()
    verts=ob.evaluated_get(dg).data.vertices
    q=np.empty_like(p);verts.foreach_get('co',q.ravel())
    assert abs(q[:,2].max()-p[:,2].max()+bot.value*.100)<.0001
    assert np.array_equal(q[p[:,2]<-.55],p[p[:,2]<-.55])
    curve.append([frame,bot.value,float(q[:,2].max()),ph.default_value])
assert curve[4][1]==1 and curve[0][1]==curve[-1][1]==0
(root/'teste-blender.json').write_text(json.dumps(dict(vertices=len(p),faces=len(f)//3,animation=curve),indent=2))
sc.frame_set(1)
sc.render.resolution_x=sc.render.resolution_y=512
sc.eevee.taa_render_samples=8
mesh.shape_keys.animation_data_clear()
def render(name):
    sc.render.filepath=str(tmp/(name+'.png'))
    bpy.ops.render.render(write_still=True)
for i in range(8):
    bot.value=i/7
    render('click%d'%i)
bot.value=0.
for i,mat in enumerate(mesh.materials):
    nt=mat.node_tree
    e=nt.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value=(i,i,i,1.)
    nt.links.new(e.outputs[0],nt.nodes['Material Output'].inputs[0])
sc.view_settings.view_transform='Raw'
sc.render.dither_intensity=0.
render('tube')
