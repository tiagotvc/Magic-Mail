import bpy,tempfile,sys,numpy as np,math
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parent
tmp=Path(tempfile.gettempdir())/'MM-Crimson-Capsule'
sys.path.insert(0,str(root))
from liquid import liquid
ob=bpy.data.objects['Mesh_0']
m=ob.data
src=np.load(tmp/'source.npz');A=np.load(tmp/'body.npz')
p=np.empty((len(m.vertices),3),'f');m.vertices.foreach_get('co',p.ravel())
assert np.array_equal(p,src['p'])
basis=ob.shape_key_add(name='Basis',from_mix=False)
tube=ob.shape_key_add(name='Vidro liso',from_mix=False)
tube.data.foreach_set('co',A['co'].ravel());tube.value=1.
press=ob.shape_key_add(name='Botao',from_mix=False)
press.data.foreach_set('co',(p+(A['down']-A['co'])).ravel())
for name,s in [('MM_Studio','n'),('MM_Finish','tone')]:
    m.attributes.new(name,'FLOAT_VECTOR','POINT').data.foreach_set('vector',A[s].ravel())
sc=bpy.context.scene
sc.frame_start=1;sc.frame_end=120;sc.render.fps=30
def key(socket,frames,prop='default_value'):
    for frame,val in frames:
        setattr(socket,prop,val);socket.keyframe_insert(data_path=prop,frame=frame)
def linear(block):
    for layer in block.animation_data.action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for f in bag.fcurves:
                    for k in f.keyframe_points:k.interpolation='LINEAR'
                    f.modifiers.new('CYCLES')
push=[(1,0.),(77,0.),(78,.12),(79,.62),(80,1.),(82,.89),(85,.965),(103,.965),(106,.40),(109,0.),(121,0.)]
charge=[(1,0.),(77,0.),(80,1.),(86,.59),(91,.90),(98,.63),(103,1.),(111,0.),(121,0.)]
key(press,push,'value')
linear(m.shape_keys)
for frame,name in [(1,'Repouso'),(77,'Ativar'),(80,'Clique'),(104,'Soltar')]:sc.timeline_markers.new(name,frame=frame)
def setup(mat):
    global tree,nodes
    tree=mat.node_tree;nodes=tree.nodes
def node(k,x=0,y=0,label=''):
    n=nodes.new('ShaderNode'+k);n.location=(x,y);n.label=label
    return n
def link(sock,a):
    if isinstance(a,bpy.types.NodeSocket):tree.links.new(a,sock)
    elif sock.type=='VECTOR' and isinstance(a,(int,float)):sock.default_value=(a,)*3
    elif sock.type=='RGBA':sock.default_value=(*a,1.)
    else:sock.default_value=a
def v(a,k,b,x,y):
    n=node('VectorMath',x,y);n.operation=k;n.hide=True
    link(n.inputs[0],a);link(n.inputs[1],b)
    return n.outputs[1 if k=='DOT_PRODUCT' else 0]
def f(a,k,b,x,y):
    n=node('Math',x,y);n.operation=k;n.hide=True
    link(n.inputs[0],a);link(n.inputs[1],b)
    return n.outputs[0]
def mix(a,b,t,x,y):
    n=node('MixRGB',x,y)
    for i,p in enumerate([t,a,b]):link(n.inputs[i],p)
    return n.outputs[0]
def gam(a,p,x,y):
    n=node('Gamma',x,y);link(n.inputs[0],a);n.inputs[1].default_value=p
    return n.outputs[0]
def cam(a,x,y):
    n=node('VectorTransform',x,y)
    n.convert_from='OBJECT';n.convert_to='CAMERA';n.vector_type='NORMAL';link(n.inputs[0],a)
    return v(n.outputs[0],'MULTIPLY',(1,1,-1),x+191,y)
def split(a,x,y):
    n=node('SeparateXYZ',x,y);link(n.inputs[0],a);return n.outputs[:]
def attrib(name,x,y):
    n=node('Attribute',x,y);n.attribute_name=name
    return n.outputs['Vector']
body=m.materials[0]
setup(body)
old=nodes['Principled BSDF'];out=nodes['Material Output'];tex=nodes['Image Texture']
old.location=(1350,850);tex.location=(-1800,920);out.location=(2800,190)
normal=cam(attrib('MM_Studio',-1760,260),-1530,260)
gold,button,cyan=split(attrib('MM_Finish',-1760,-146),-1500,-140)
def dot(a,y):return v(normal,'DOT_PRODUCT',Vector(a).normalized(),-1070,y)
light=f(.897,'ADD',f(dot((-.48,.87,.53),350),'MULTIPLY',.43,-853,350),-666,350)
original=gam(tex.outputs[0],1./2.2,-1450,840)
paint=mix(v(original,'MULTIPLY',(1.21,1.,1.29),-1160,840),(.302,.090,.556),.34,-943,810)
paint=mix(paint,(.962,.562,.096),gold,-719,825)
paint=mix(paint,(.402,.506,.676),button,-505,825)
c=v(paint,'MULTIPLY',light,-301,780)
c=v(c,'ADD',v(gold,'MULTIPLY',(.136,.012,.008),-601,494),-114,747)
c=v(c,'ADD',(.048,.014,.045),49,697)
def shine(c,a,p,col,x,y,region=None):
    k=f(f(dot(a,y),'MAXIMUM',0,-851,y),'POWER',p,-671,y)
    if region is not None:k=f(k,'MULTIPLY',region,-489,y)
    return v(c,'ADD',v(k,'MULTIPLY',col,-253,y),x,675-x*.21)
c=shine(c,(-.39,.17,.89),14,(.115,.091,.145),225,177)
c=shine(c,(-.508,.235,.879),71,(.265,.268,.34),398,93)
c=shine(c,(.686,.22,.71),33,(.18,.17,.25),566,12)
c=shine(c,(-.24,.632,.77),38,(.445,.444,.384),751,-67)
c=shine(c,(-.16,.94,.28),58,(.175,.195,.214),926,-145)
c=shine(c,(-.51,.20,.84),35,(.46,.38,.18),1122,-235,gold)
c=shine(c,(.82,.05,.58),36,(.46,.34,.13),1308,-325,gold)
c=shine(c,(.12,-.25,.96),42,(.21,.255,.27),1493,-415,button)
led=mix((.01,.796,1.),(.54,1.,1.),f(cyan,'POWER',5.,751,-565),990,-582)
c=mix(c,led,cyan,1690,218)
emit=node('Emission',2090,160,'Luz de estudio')
link(emit.inputs[0],gam(c,2.2,1895,145))
switch=node('MixShader',2430,357,'0 Meshy | 1 Estudio')
link(switch.inputs[1],old.outputs[0]);link(switch.inputs[2],emit.outputs[0])
switch.inputs[0].default_value=1.;link(out.inputs[0],switch.outputs[0])
nodes.active=tex
glass=bpy.data.materials.new('Tubo | Rubi')
glass.use_nodes=True
setup(glass)
nodes.remove(nodes['Principled BSDF'])
m.materials.append(glass)
m.polygons.foreach_set('material_index',A['inside'])
m.update()
coords=node('TexCoord',-1410,120).outputs['Object']
z=split(coords,-1100,-476)[2]
flat=v(coords,'MULTIPLY',(1.,1.,0.),-1160,161)
x=split(cam(flat,-951,164),-542,177)[0]
h=f(f(z,'ADD',.51,-916,-477),'MULTIPLY',1./.758,-687,-478)
phase=node('Value',-554,-41,'Tempo | 4 s');phase.name='Fase'
key(phase.outputs[0],[(1,0.),(121,1.)])
active=node('Value',-548,-187,'Ativacao');active.name='Carga'
key(active.outputs[0],charge)
linear(tree)
G=node('Group',-255,180,'Vidro + liquido vermelho')
G.node_tree=liquid();G.width=267;G.name='Liquido'
for name,a in [('x',x),('v',h),('phase',phase.outputs[0]),('level',.669),('press',active.outputs[0])]:link(G.inputs[name],a)
emit=node('Emission',309,200,'Rubi')
link(emit.inputs[0],gam(G.outputs[0],2.2,98,237))
out=nodes['Material Output'];out.location=(541,200);link(out.inputs[0],emit.outputs[0])
sc.render.engine='BLENDER_EEVEE'
sc.eevee.taa_render_samples=12
sc.render.film_transparent=True
sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA'
sc.render.resolution_percentage=100
sc.render.resolution_x=sc.render.resolution_y=860
sc.view_settings.view_transform='Standard'
sc.view_settings.look='None'
sc.render.filepath='//quadros/Bomba_'
camera=bpy.data.objects.new('Camera | Bomba',bpy.data.cameras.new('Capsula'))
sc.collection.objects.link(camera)
camera.data.type='ORTHO';camera.data.ortho_scale=2.245
camera.location=(0,-7,1.22)
camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler()
sc.camera=camera
sc.frame_set(1)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            sp=area.spaces.active
            sp.region_3d.view_perspective='CAMERA'
            sp.region_3d.view_camera_zoom=5.
            sp.overlay.show_overlays=False
            sp.shading.type='MATERIAL'
ob.active_material_index=1
ob.active_shape_key_index=2
ob.select_set(True);bpy.context.view_layer.objects.active=ob
bpy.data.texts.new('LEIA-ME | Bomba').write("""Bomba Rubi | Magic Mail
Use a barra de espaco para reproduzir. F12 renderiza o quadro atual.
O botao desce entre 77 e 80, fica pressionado e volta para repetir a previa.
Edite Botao em Shape Keys para mudar a animacao do clique.
Vidro liso guarda a correcao das bolhas em relevo. Basis guarda a malha Meshy.
Em Tubo | Rubi, o grupo Liquido usa level para a altura do liquido,
Fase para a animacao de bolhas e Carga para o brilho da ativacao.
O vidro e a profundidade sao simulados por shader para a camera do sprite.
""")
if 'save' in sys.argv:
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(root/'Bomba_Rubi.blend'),compress=True)
if 'preview' in sys.argv:
    sc.eevee.taa_render_samples=6
    for frame in (1,80):
        sc.frame_set(frame)
        sc.render.filepath=str(root/('Bomba%d.png'%frame))
        bpy.ops.render.render(write_still=True)
