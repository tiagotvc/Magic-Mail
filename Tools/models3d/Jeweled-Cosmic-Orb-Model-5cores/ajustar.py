"""Run on Meshy_AI_Jeweled_Cosmic_Orb_Model_20261214_image-to-3d-texture.blend with scripts disabled."""
from pathlib import Path
import bpy,numpy as np, math,hashlib,tempfile,json,sys,gc
from mathutils import Vector
root=Path(__file__).resolve().parent
tmp=Path(tempfile.gettempdir())/'MM-Orb-Model-1614'
sc=bpy.context.scene
src=Path(bpy.data.filepath)
assert src.name=='Meshy_AI_Jeweled_Cosmic_Orb_Model_20261214_image-to-3d-texture.blend'
obj=bpy.data.objects['Mesh_0']
mesh=obj.data
assert len(mesh.vertices)==1732287 and len(mesh.polygons)==3464570
def digest(x):return hashlib.sha256(memoryview(x)).hexdigest()
def hashes(m):
    out={}
    for k,arr,n,d,attr in [('position',m.vertices,3,'f','co'),('triangles',m.loops,1,'i','vertex_index'),('UVMap',m.uv_layers.active.data,2,'f','uv')]:
        a=np.empty(len(arr)*n,d)
        arr.foreach_get(attr,a)
        out[k]=digest(a)
        del a
    out['Image_0']=digest(bpy.data.images['Image_0'].packed_file.data)
    return out
before=hashes(mesh)
assert before['triangles']==digest(np.load(tmp/'input.npz')['f'])
assert before['position']==digest(np.load(tmp/'input.npz')['p'])
(root/'origem.json').write_text(json.dumps(before,indent=2))
print('HASH OK',flush=True)
data=np.load(tmp/'body.npz')
orig=obj.shape_key_add(name='Basis | Meshy intacto',from_mix=False)
repair=obj.shape_key_add(name='Encaixes | recolher originais',from_mix=False)
repair.data.foreach_set('co',data['co'].ravel())
repair.value=1.0
obj.active_shape_key_index=1
for k,lab in [('normal','MM_Normal'),('tone','MM_Cor'),('mask','MM_Retoque'),('kind','MM_Regiao'),('ao','MM_Contato')]:
    vec=data[k]
    isvec=(vec.ndim==2)
    attr=mesh.attributes.new(lab,'FLOAT_VECTOR' if isvec else 'FLOAT','POINT')
    attr.data.foreach_set('vector' if isvec else 'value',vec.ravel())
del vec
# Existing UV set, material, image node and original BSDF all kept.
mat=mesh.materials[0];nt=mat.node_tree;nodes=nt.nodes;links=nt.links
old=nodes['Principled BSDF'];out=nodes['Material Output'];tex=nodes['Image Texture']
old.location=(1300,870);tex.location=(-1770,980);out.location=(2100,340)
def link(sock,val):
    if isinstance(val,bpy.types.NodeSocket):links.new(val,sock)
    else:sock.default_value=val
def node(k,x,y,label=''):
    a=nodes.new(k);a.location=(x,y);a.label=label
    return a
def attrib(key,y,slot='Fac'):
    a=node('ShaderNodeAttribute',-1690,y,key);a.attribute_name=key
    return a.outputs[slot]
def v(a,op,b,x,y):
    n=node('ShaderNodeVectorMath',x,y)
    n.operation=op;n.hide=True
    link(n.inputs[0],a);link(n.inputs[1],b)
    return n.outputs[1 if op=='DOT_PRODUCT' else 0]
def f(a,op,b,x,y):
    n=node('ShaderNodeMath',x,y)
    n.operation=op;n.hide=True
    link(n.inputs[0],a);link(n.inputs[1],b)
    return n.outputs[0]
def mix(a,b,w,x,y,label):
    n=node('ShaderNodeMixRGB',x,y,label)
    link(n.inputs[0],w);link(n.inputs[1],a);link(n.inputs[2],b)
    return n.outputs[0]
def gamma(a,exp,x,y):
    n=node('ShaderNodeGamma',x,y)
    link(n.inputs[0],a);n.inputs[1].default_value=exp
    return n.outputs[0]
tint=attrib('MM_Cor',600,'Vector')
mask=attrib('MM_Retoque',320)
style=attrib('MM_Regiao',-50)
shade=attrib('MM_Contato',-315)
normal=attrib('MM_Normal',-625,'Vector')
colorKnob=node('ShaderNodeValue',-1420,325,'Correcao de cor | 0-1')
colorKnob.outputs[0].default_value=1
objcolor=node('ShaderNodeObjectInfo',-1810,-910,'Cor individual da gema')
isgem=f(f(style,'SUBTRACT',2.,-1460,-80),'ABSOLUTE',0.,-1250,-80)
tint=mix(v(tint,'MULTIPLY',objcolor.outputs['Color'],-1290,530),tint,f(isgem,'MINIMUM',1.,-1210,460),-1100,630,'Cinco cores')
paint=mix(gamma(tex.outputs[0],1/2.2,-1390,920),tint,f(mask,'MULTIPLY',colorKnob.outputs[0],-1170,320),-930,735,'Retoque sobre Image_0')
# Use camera-space normals, so the highlight stays put as the real halves turn.
tr=node('ShaderNodeVectorTransform',-1450,-540,'Espaco da camera')
tr.vector_type='NORMAL';tr.convert_from='OBJECT';tr.convert_to='CAMERA'
link(tr.inputs[0],normal)
n=v(tr.outputs[0],'MULTIPLY',(1.,1.,-1.),-1180,-525)
def dot(axis,y):return v(n,'DOT_PRODUCT',Vector(axis).normalized(),-970,y)
def region(i,y):
    diff=f(style,'SUBTRACT',i,-1440,y)
    val=f(diff,'ABSOLUTE',0.,-1260,y)
    return f(f(1.,'SUBTRACT',val,-1090,y),'MAXIMUM',0.,-910,y)
shell=region(0,155);gold=region(1,70);jewel=region(2,-15);center=region(3,-100)
key=Vector((-.45,.85,.55)).normalized()
half=(key+Vector((0.,0.,1.))).normalized()
power=f(.75,'ADD',f(dot(key,-260),'MULTIPLY',.43,-740,-260),-550,-260)
color=v(paint,'MULTIPLY',power,-460,705)
color=v(color,'ADD',v(shell,'MULTIPLY',(.080,.020,.145),-460,405),-250,680)
color=v(color,'ADD',v(gold,'MULTIPLY',(.145,.028,-.081),-420,303),-86,638)
def shine(base,axis,hard,tint,y,x,zone=None):
    a=f(dot(axis,y),'MAXIMUM',0,-763,y)
    a=f(a,'POWER',hard,-572,y)
    if zone is not None:a=f(a,'MULTIPLY',zone,-390,y)
    return v(base,'ADD',v(a,'MULTIPLY',tint,-192,y),x,580-(x*.29))
color=shine(color,half,15,(.088,.071,.123),-393,46)
color=shine(color,half,118,(.43,.51,.60),-500,216)
color=shine(color,(.72,.49,.52),33,(.14,.16,.26),-607,386)
color=shine(color,(-.35,.44,.835),155,(.88,.94,1.),-714,556,jewel)
color=shine(color,(-.056,.53,.846),310,(.93,.98,1.),-821,726,jewel)
color=shine(color,(.36,-.61,.71),32,(.36,.265,.185),-928,896,jewel)
color=shine(color,(-.41,0,.91),90,(.37,.32,.25),-1035,1066,gold)
color=shine(color,(.04,-.76,.65),11,(.135,.10,.065),-1142,1190,jewel)
color=shine(color,(-.52,.06,.85),42,(.38,.285,.12),-1249,1300,gold)
color=mix(color,v(paint,'MULTIPLY',(1.06,1.04,1.06),807,-13),center,1255,268,'Canal original')
color=v(color,'MULTIPLY',shade,1260,-20)
radial=attrib('MM_Raio',-1590)
edge=f(f(radial,'SUBTRACT',.1588,-1400,-1580),'ABSOLUTE',0.,-1210,-1580)
gap=f(f(edge,'MULTIPLY',235,-1000,-1580),'MINIMUM',1.,-820,-1580)
contact=f(.53,'ADD',f(.47,'MULTIPLY',gap,-630,-1580),-440,-1580)
color=v(color,'MULTIPLY',contact,1430,-190)
emit=node('ShaderNodeEmission',1570,246,'Luz | Line Cleaner')
link(emit.inputs[0],gamma(color,2.2,1390,10))
switch=node('ShaderNodeMixShader',1820,405,'0 = Meshy | 1 = retoque')
switch.inputs[0].default_value=1
link(switch.inputs[1],old.outputs[0]);link(switch.inputs[2],emit.outputs[0])
link(out.inputs[0],switch.outputs[0])
nodes.active=tex
print('Material ready',flush=True)
# Mask weights make a sub-triangle seam at the pre-existing recess.
for label in ['Topo','Base','Centro']:
    h=data[label]
    group=obj.vertex_groups.new(name=label)
    bins=np.rint(32*np.clip(.5+h/.009,0.,1.)).astype('i')
    for i in range(1,33):
        sel=np.flatnonzero(bins==i)
        for j in range(0,len(sel),50000):group.add(sel[j:j+50000].tolist(),i/32,'REPLACE')
del h,bins
# All objects use the same original datablock. The linked settings are extracted below.
def duplicate(name):
    part=obj.copy();part.name=name
    obj.users_collection[0].objects.link(part)
    return part
top=duplicate('Topo | giro Z')
base=duplicate('Base | giro Z')
for o,label,sgn in [(obj,'Centro',0),(top,'Topo',1),(base,'Base',-1)]:
    m=o.modifiers.new('Isolar | '+label,'MASK')
    m.vertex_group=label;m.use_smooth=True;m.threshold=.5
    o['Parte']=label
    o.rotation_mode='XYZ'
    if sgn:
        for frame in (1,145):
            o.rotation_euler.z=(frame-1)*math.tau*sgn/144
            o.keyframe_insert(data_path='rotation_euler',index=2,frame=frame)
        act=o.animation_data.action;act.name=label+' | 360 graus'
        for layer in act.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        for k in curve.keyframe_points:k.interpolation='LINEAR'
                        curve.modifiers.new(type='CYCLES')
    o.rotation_euler.z=0
    o.select_set(False)
assert obj.data==top.data==base.data
print('Masks ready',flush=True)
from mathutils import Matrix
setting=np.load(tmp/'setting.npz')
mm=bpy.data.meshes.new('Aro mestre | joia azul Meshy')
mm.from_pydata(setting['co'].tolist(),[],setting['tri'].tolist())
mm.update()
mm.polygons.foreach_set('use_smooth',np.ones(len(mm.polygons),dtype=bool))
uv=np.empty((len(mesh.loops),2),'f')
mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
dest=np.zeros((len(mm.loops),2),'f')
dest[:3*len(setting['fi'])]=uv.reshape(-1,3,2)[setting['fi']].reshape(-1,2)
mm.uv_layers.new(name='UVMap').data.foreach_set('uv',dest.ravel())
del uv,dest
mm.attributes.new('Vertice_Meshy','INT','POINT').data.foreach_set('value',np.r_[setting['vi'],-1].astype('i'))
for k,lab in [('normal','MM_Normal'),('tone','MM_Cor'),('mask','MM_Retoque'),('kind','MM_Regiao'),('ao','MM_Contato')]:
    vec=setting[k]
    isvec=(vec.ndim==2)
    attr=mm.attributes.new(lab,'FLOAT_VECTOR' if isvec else 'FLOAT','POINT')
    attr.data.foreach_set('vector' if isvec else 'value',vec.ravel())
mm.attributes.new('MM_Raio','FLOAT','POINT').data.foreach_set('value',setting['radial'].ravel())
mm.materials.append(mat)
mm.update()
palette={'Azul':(.048,.644,1.),'Roxo':(.676,.17,1.),'Vermelho':(1.,.055,.095),'Verde':(.035,.94,.36),'Amarelo':(1.,.897,.03)}
colors=json.loads((root/'cores.json').read_text())['cor']
for i,key in enumerate(colors):
    child=bpy.data.objects.new('Aro %02d | %s'%(i+1,key),mm)
    obj.users_collection[0].objects.link(child)
    child.parent=top if i<14 else base
    child.rotation_mode='QUATERNION'
    child.rotation_quaternion=Matrix(setting['basis'][i]).to_quaternion()
    child.location=setting['pos'][i]
    child.color=(*palette[key],1.)
    child['Cor']=key
    child['Indice']=i
assert mm.users==28
sc.frame_start=1;sc.frame_end=144;sc.render.fps=30
cam=bpy.data.objects.new('Camera | previa',bpy.data.cameras.new('Orb'))
sc.collection.objects.link(cam);sc.camera=cam
cam.data.type='ORTHO';cam.data.ortho_scale=2.24
az=math.radians(45.54)
cam.location=(7*math.sin(az),-7*math.cos(az),.63)
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='BLENDER_EEVEE'
if hasattr(sc,'eevee'):sc.eevee.taa_render_samples=12
sc.render.film_transparent=True
sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA'
sc.render.resolution_percentage=100
sc.render.resolution_x=sc.render.resolution_y=900
sc.view_settings.view_transform='Standard'
sc.view_settings.look='None'
sc.render.filepath='//quadros/Orb_'
sc.frame_set(1)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            v3=area.spaces.active
            v3.overlay.show_overlays=False
            v3.region_3d.view_perspective='CAMERA'
            v3.region_3d.view_camera_zoom=8.
            v3.shading.type='MATERIAL'
bpy.context.view_layer.objects.active=top
top.select_set(True)
bpy.data.texts.new('LEIA-ME | Light Ball').write("""Light Ball | Magic Mail

As 28 joias usam uma unica malha vinculada, extraida do encaixe azul
Aro 01 do Meshy. Para editar todas, selecione qualquer uma e use Tab.
A cor de cada gema vem de Object Properties > Viewport Display > Color.
Use Material Preview ou F12 para conferir a luz e os reflexos.

Mesh_0 mantem a geometria original na Basis, as UVs e as texturas.
Os encaixes antigos sao recolhidos pela segunda Shape Key.
Os modificadores Mask separam as metades e o centro fixo.
Para ver o original, oculte as duas hierarquias Topo e Base, desative
Mask em Mesh_0, coloque a segunda Shape Key em zero e selecione o
Principled original usando o fator zero no Mix Shader final.

O giro ocorre ao redor de Z em canais separados de Topo e Base.
O loop usa os quadros 1 a 144, com retorno ao primeiro no quadro 145.
""")
assert hashes(mesh)==before
assert len(bpy.data.meshes)==2
bpy.context.preferences.filepaths.save_version=0
target=root/(src.stem+'_5cores.blend')
assert target.resolve()!=src.resolve()
bpy.ops.wm.save_as_mainfile(filepath=str(target),compress=True)
print('SAVED | original mesh, UVs, texture and face list preserved.',flush=True)
