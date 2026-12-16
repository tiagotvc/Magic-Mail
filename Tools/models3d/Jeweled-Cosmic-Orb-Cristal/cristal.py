"""Add a reversible art-directed glass material to the linked setting in the 5-color file."""
import bpy, math, sys, hashlib, json
from pathlib import Path
import numpy as np
root=Path(__file__).resolve().parent
source=Path(bpy.data.filepath)
assert source.stem.endswith('_5cores')
sc=bpy.context.scene
gems=sorted([o for o in sc.objects if 'Indice' in o],key=lambda o:o['Indice'])
assert len(gems)==28 and len(set(o.data for o in gems))==1
mesh=gems[0].data
prev=mesh.materials[0]
assert prev==bpy.data.objects['Mesh_0'].data.materials[0]
mat=prev.copy()
mat.name='Light Ball | Cristal'
mesh.materials[0]=mat
nt=mat.node_tree
main=nt.nodes
def attr(name):
    return next(n for n in main if n.type=='ATTRIBUTE' and n.attribute_name==name)
em=next(n for n in main if n.type=='EMISSION')
gam=em.inputs[0].links[0].from_node
old=gam.inputs[0].links[0].from_socket
normal=next(n for n in main if n.type=='VECT_TRANSFORM')
obj=next(n for n in main if n.type=='OBJECT_INFO')
glass=bpy.data.node_groups.new('Cristal | Luz e reflexos','ShaderNodeTree')
def port(name,kind='Float',value=None,output=False):
    q=glass.interface.new_socket(name=name,in_out='OUTPUT' if output else 'INPUT',socket_type='NodeSocket'+kind)
    if value is not None:q.min_value=0.;q.max_value=1.;q.default_value=value
for key in ['Cristal','Nucleo','Reflexo']:port(key,value={'Cristal':1.,'Nucleo':.82,'Reflexo':.97}[key])
for key,ty in [('Original','Color'),('Pigmento','Color'),('Normal','Vector'),('Raio','Float'),('Regiao','Float')]:port(key,ty)
port('Cor','Color',output=True)
def node(n):
    return glass.nodes.new(n)
def plug(t,s):
    if isinstance(s,bpy.types.NodeSocket):glass.links.new(s,t)
    elif t.type=='VECTOR' and isinstance(s,(float,int)):t.default_value=(s,s,s)
    else:t.default_value=(*s,1.) if t.type=='RGBA' and len(s)==3 else s
entry=node('NodeGroupInput')
out=node('NodeGroupOutput')
I=entry.outputs
def op(mode,a,b=None,vec=False):
    n=node('ShaderNodeVectorMath' if vec else 'ShaderNodeMath')
    n.operation=mode
    n.hide=True
    plug(n.inputs[0],a)
    if b is not None:plug(n.inputs[1],b)
    return n.outputs[0]
def add(a,b):return op('ADD',a,b)
def sub(a,b):return op('SUBTRACT',a,b)
def mul(a,b):return op('MULTIPLY',a,b)
def sat(t):return op('MINIMUM',1.,op('MAXIMUM',0.,t))
def sq(t):return mul(t,t)
def g(t,w):return op('EXPONENT',mul(sq(t),-1./(w*w)))
def smooth(t,a,b):
    x=sat(mul(sub(t,a),1./(b-a)))
    return mul(sq(x),sub(3.,mul(2.,x)))
def vs(a,b):return op('MULTIPLY',a,b,True)
def va(a,b):return op('ADD',a,b,True)
def mix(a,b,t):
    m=node('ShaderNodeMixRGB')
    for i,v in enumerate([t,a,b]):plug(m.inputs[i],v)
    m.hide=True
    return m.outputs[0]
def xyz(q):
    n=node('ShaderNodeSeparateXYZ')
    plug(n.inputs[0],q)
    return n.outputs[:]
def spot(x,y,h,k,w,d):return mul(g(sub(x,h),w),g(sub(y,k),d))
# Front reflections move with view direction. The central light is embedded
# in the local dome and moves with the model, giving parallax in the turn.
x,y,Z=xyz(op('NORMALIZE',I['Normal'],vec=True))
z=mul(Z,-1.)
tex=node('ShaderNodeTexCoord')
u,v,_=xyz(vs(tex.outputs['Object'],(6.43,6.43,6.43)))
r=mul(I['Raio'],6.43)
ink=I['Pigmento']
clear=(.89,.965,1.)
white=(1.,1.,1.)
cool=(.38,.67,.95)
axis=node('ShaderNodeVectorTransform')
axis.vector_type='NORMAL'
axis.convert_from='OBJECT'
axis.convert_to='CAMERA'
axis.inputs[0].default_value=(0.,0.,1.)
front=smooth(mul(-1.,xyz(axis.outputs[0])[2]),.03,.96)
# Tinted inner lens / optical thickness.
trans=smooth(z,-.18,.68)
center=g(add(r,mul(v,.22)),.665)
base=vs(ink,add(.48,mul(.53,trans)))
c=vs(base,add(.64,add(mul(.36,center),mul(.13,g(add(v,.38),.36)))))
c=va(c,vs((.065,.022,.128),smooth(r,.4,.97)))
c=va(c,vs(mix(ink,white,.18),mul(.395,center)))
c=vs(c,sub(1.,mul(.31,g(sub(r,.825),.092))))
# Curved transmitted light along the lower hemisphere.
lower=smooth(add(mul(v,-1.),mul(u,.36)),-.22,.79)
caustic=mul(g(sub(r,.725),.145),lower)
c=va(c,vs(mix(ink,white,.414),mul(caustic,.56)))
c=va(c,vs(mix(ink,white,.68),mul(mul(g(sub(r,.775),.033),lower),.327)))
# Small luminous heart and refracted threads, related to the Line Cleaner.
a=add(mul(u,.73),mul(x,.27))
b=add(mul(v,.73),mul(y,.27))
beam=sub(b,mul(.178,op('SINE',mul(a,3.12))))
dual=add(b,mul(.195,op('SINE',add(mul(a,4.35),.78))))
fall=mul(mul(smooth(r,.81,.40),I['Nucleo']),add(.51,mul(.49,front)))
band=add(mul(.56,g(beam,.034)),mul(.24,g(beam,.141)))
band=add(band,mul(.205,g(dual,.026)))
band=add(band,mul(.36,spot(a,b,.03,.012,.17,.092)))
c=va(c,vs(mix(ink,(1.,.97,.86),.78),mul(band,fall)))
for h,k,s in [(-.31,-.32,.025),(.39,.29,.018),(.22,-.24,.024)]:
    c=va(c,vs(white,mul(fall,add(mul(.8,spot(a,b,h,k,s,s)),mul(.22,spot(a,b,h,k,s*2.7,s*2.7))))))
# The outer glass catches a cool studio backdrop and the warm gold mount.
rim=g(sub(r,.927),.062)
c=mix(c,va(vs(ink,.42),vs(cool,add(.24,mul(.5,smooth(y,-.8,.8))))),mul(.86,rim))
c=va(c,vs(clear,mul(g(sub(r,.916),.019),add(.10,mul(.405,smooth(y,-.5,.65))))))
c=va(c,vs((.9,.68,.36),mul(.48,mul(g(sub(r,.966),.024),lower))))
c=vs(c,sub(1.,mul(.55,smooth(r,.955,1.025))))
# Camera-space rectangular softbox bent across the curved surface.
h=add(sub(y,.475),mul(.42,sq(add(x,.035))))
w=sub(x,-.145)
rectangle=mul(smooth(op('ABSOLUTE',h),.182,.092),smooth(op('ABSOLUTE',w),.562,.421))
ref=add(mul(.30,rectangle),mul(.25,spot(x,h,-.27,0.,.45,.218)))
ref=add(ref,mul(.58,mul(g(sub(h,.087),.032),g(add(x,.24),.31))))
ref=add(ref,mul(1.12,spot(x,h,-.377,.021,.116,.079)))
ref=add(ref,mul(.86,spot(x,y,-.56,.232,.046,.053)))
ref=add(ref,mul(.58,spot(x,y,.48,-.6,.113,.065)))
ref=add(ref,mul(.43,mul(g(sub(z,.39),.062),smooth(y,-.32,.82))))
ref=add(ref,mul(.32,spot(x,y,.77,.09,.105,.42)))
ref=mul(ref,mul(I['Reflexo'],smooth(z,-.16,.19)))
ref=mul(ref,add(.40,mul(.57,front)))
c=vs(c,add(.795,mul(.205,front)))
c=va(c,vs(clear,ref))
c=vs(c,sub(1.,mul(.3,smooth(r,.936,1.01))))
# Strictly limited to glass, keep the gold material at the seat.
gate=mul(I['Cristal'],smooth(I['Regiao'],1.42,1.985))
plug(out.inputs['Cor'],mix(I['Original'],c,gate))
# Arrange the group by data flow. Hide math sockets to keep the graph compact.
depth={}
def rank(n):
    if n not in depth:
        depth[n]=max([rank(l.from_node)+1 for q in n.inputs for l in q.links]+[0])
    return depth[n]
levels={}
for n in glass.nodes:
    levels.setdefault(rank(n),[]).append(n)
for k,arr in levels.items():
    for j,n in enumerate(arr):
        n.location=(k*205-2500,(len(arr)/2-j)*136)
tex.location.y-=380
G=main.new('ShaderNodeGroup')
G.node_tree=glass
G.name='Cristal'
G.label='Vidro | Light Ball'
G.width=255
G.location=(1660,-465)
G.use_custom_color=True
G.color=(.075,.31,.43)
for name,src in [('Original',old),('Pigmento',obj.outputs['Color']),('Normal',normal.outputs[0]),('Raio',attr('MM_Raio').outputs['Fac']),('Regiao',attr('MM_Regiao').outputs['Fac'])]:
    nt.links.new(src,G.inputs[name])
nt.links.new(G.outputs['Cor'],gam.inputs[0])
for n in [gam,em,em.outputs[0].links[0].to_node,main['Material Output']]:
    n.location.x+=675
for n in main:n.select=False
G.select=True
main.active=G
bpy.data.texts['LEIA-ME | Light Ball'].write("""
Material Light Ball | Cristal
Selecione um aro e abra Shader Editor. O grupo Vidro tem tres controles:
Cristal em 0 restaura as bolinhas anteriores. Nucleo regula os filamentos
e Reflexo controla a luz de estudio. O vidro e estilizado para sprites 2D.
""")
def hashmesh(m):
    buf=np.empty((len(m.vertices),3),'f')
    m.vertices.foreach_get('co',buf.ravel())
    tris=np.empty(len(m.loops),'i')
    m.loops.foreach_get('vertex_index',tris)
    return hashlib.sha256(buf.tobytes()+tris.tobytes()).hexdigest()
(root/'matriz.json').write_text(json.dumps(dict(aro=hashmesh(mesh),cores=[list(o.color) for o in gems],pose=[[list(row) for row in o.matrix_local] for o in gems]),indent=1))
bpy.context.preferences.filepaths.save_version=0
if 'save' in sys.argv:
    bpy.ops.wm.save_as_mainfile(filepath=str(root/'LightBall_Cristal.blend'),compress=True)
if 'preview' in sys.argv:
    sc.render.resolution_x=sc.render.resolution_y=900
    sc.eevee.taa_render_samples=6
    sc.render.filepath=str(root/'teste2.png')
    bpy.ops.render.render(write_still=True)
