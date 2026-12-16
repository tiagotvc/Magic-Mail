"""Blender 5.2, procedural reconstruction of the measured Jeweled Cosmic Orb."""
import bpy, bmesh, math, json, sys, os
from math import sin, cos, pi, radians, sqrt, exp
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.name='Light Ball | Magic Mail'
sc.render.engine='CYCLES'
sc.cycles.samples=32
sc.cycles.use_denoising=False
sc.cycles.max_bounces=1
sc.cycles.use_adaptive_sampling=False
sc.render.resolution_x=sc.render.resolution_y=1200
sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGBA'
sc.render.film_transparent=True
sc.render.fps=30
sc.view_settings.view_transform='Standard'
sc.view_settings.look='None'
sc.render.filter_size=1.5
sc.render.use_file_extension=True
sc.frame_start=1
sc.frame_end=144
sc.render.filepath='//frames/LightBall_'
world=bpy.data.worlds.new("Azul da oficina")
world.color=(.013,.029,.084)
sc.world=world
def coll(name):
    c=bpy.data.collections.new(name)
    sc.collection.children.link(c)
    return c
rig=coll('00 | Controles')
north=coll('01 | Parte superior')
south=coll('02 | Parte inferior')
belt=coll('03 | Centro fixo')
studio=coll('04 | Camera')
def add(name,data,c,parent=None):
    obj=bpy.data.objects.new(name,data)
    c.objects.link(obj)
    if parent:obj.parent=parent
    return obj
def ctrl(name,size,parent=None):
    o=add(name,None,rig,parent)
    o.empty_display_type='CIRCLE'
    o.empty_display_size=size
    o.show_in_front=False
    return o
allparts=ctrl('LIGHT BALL | conjunto',1.18)
top=ctrl('Giro superior | Z',1.05,allparts)
bottom=ctrl('Giro inferior | Z',1.0,allparts)
mid=ctrl('Centro | fixo',.84,allparts)
# The top and bottom are sibling pivots rather than children of the belt.
for o,sign in [(top,1),(bottom,-1)]:
    o.rotation_mode='XYZ'
    for f in (1,145):
        o.rotation_euler.z=sign*math.tau*(f-1)/144
        o.keyframe_insert(data_path='rotation_euler',index=2,frame=f)
    act=o.animation_data.action
    act.name=o.name+' | 4,8 s'
    for layer in act.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for k in curve.keyframe_points:k.interpolation='LINEAR'
                    curve.modifiers.new(type='CYCLES')
    o.lock_rotation=(True,True,False)
sc.frame_set(1)
cam=add('Camera | tabuleiro',bpy.data.cameras.new('Ortografica'),studio)
cam.data.type='ORTHO'
cam.data.ortho_scale=2.24
cam.location=(0,-7,.63)
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
sc.camera=cam

def linear(c):
    if isinstance(c,str):c=[int(c[i:i+2],16)/255. for i in (0,2,4)]
    return tuple(((a+.055)/1.055)**2.4 if a>.04045 else a/12.92 for a in c)+(1.,)
def node(kind,x,y,label=''):
    n=nodes.new(kind)
    n.location=(x,y)
    n.label=label
    return n
def connect(out,inp):links.new(out,inp)
def ramp(value,stops,x,y,label):
    n=node('ShaderNodeValToRGB',x,y,label)
    n.width=245
    connect(value,n.inputs[0])
    r=n.color_ramp
    r.interpolation='EASE'
    for i,(at,col) in enumerate(stops):
        e=r.elements[i] if i<2 else r.elements.new(at)
        e.position=at
        e.color=linear(col)
    return n.outputs[0]
def mathop(what,a,b,x,y):
    n=node('ShaderNodeMath',x,y)
    n.operation=what
    connect(a,n.inputs[0]);n.inputs[1].default_value=b
    n.hide=True
    return n.outputs[0]
def calc(a,op,b,x,y,label=''):
    n=node('ShaderNodeVectorMath',x,y,label)
    n.operation=op
    connect(a,n.inputs[0])
    if isinstance(b,(list,tuple,Vector)): n.inputs[1].default_value=b
    else: connect(b,n.inputs[1])
    n.hide=True
    return n.outputs['Value' if op=='DOT_PRODUCT' else 'Vector']
def studioMaterial(name,stops,style):
    # Screen space axes (x, up, towards the camera), matching the Line Cleaner shader.
    global nodes,links
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nodes=m.node_tree.nodes
    links=m.node_tree.links
    nodes.clear()
    m.diffuse_color=linear(stops[len(stops)//2][1])
    geo=node('ShaderNodeNewGeometry',-1310,300,'Normal da superficie')
    trans=node('ShaderNodeVectorTransform',-1090,310,'Luz de estudio | camera')
    trans.vector_type='NORMAL'
    trans.convert_from='WORLD'
    trans.convert_to='CAMERA'
    connect(geo.outputs['Normal'],trans.inputs['Vector'])
    n=trans.outputs['Vector']
    key=Vector((-.45,.85,.55)).normalized()
    half=(key+Vector((0,0,1))).normalized()
    def dot(v,y):return calc(n,'DOT_PRODUCT',Vector((v[0],v[1],-v[2])).normalized(),-862,y)
    def remap(d,y):return mathop('ADD',mathop('MULTIPLY',d,.5,-674,y),.5,-500,y)
    base=remap(dot(key,410),410)
    c=ramp(base,stops,-290,510,'Cor | luz principal')
    if style=='jewel':
        # Thick glass has a saturated edge, a darker upper shoulder and a bright lower caustic.
        front=dot((0,0,1),175)
        mask=ramp(front,[(0,'c298bb'),(.38,'d4b1c9'),(.72,'ffffff'),(1,'ffffff')],-290,190,'Profundidade')
        c=calc(c,'MULTIPLY',mask,15,354)
    def shine(c,axis,exponent,color,index,label):
        y=-115-93*index
        fac=dot(axis,y)
        fac=mathop('MAXIMUM',fac,0,-665,y)
        fac=mathop('POWER',fac,exponent,-480,y)
        term=calc(fac,'MULTIPLY',color,-295,y,label)
        return calc(c,'ADD',term,180+165*index,331-65*index,label)
    if style=='shell':
        glints=[(half,17,(.059,.039,.110),'Verniz'),(half,110,(.26,.22,.38),'Luz principal'),
            ((.86,.42,.38),24,(.17,.10,.34),'Recorte frio'),((-.72,-.66,.25),18,(.11,.018,.085),'Rebatimento')]
    elif style=='gold':
        glints=[(half,23,(.46,.31,.16),'Ouro acetinado'),(half,175,(1.45,1.28,1.05),'Luz principal'),
            ((.68,.57,.48),27,(.68,.51,.23),'Reflexo'),((-.50,-.74,.51),24,(.68,.19,.012),'Rebatimento'),
            ((.84,-.25,.59),80,(.82,.43,.096),'Filete')]
    elif style=='jewel':
        glints=[(half,32,(.058,.074,.125),'Verniz'),
            ((-.35,.441,.835),158,(1.68,1.89,2.15),'Reflexo de vidro'),
            ((-.056,.53,.846),320,(1.3,1.39,1.45),'Ponto de luz'),
            ((.63,.50,.58),85,(.16,.28,.46),'Recorte lateral'),
            ((.36,-.61,.71),28,{'Rubi':(.87,.112,.027),'Mar':(.008,.65,.91),'Sol':(1.2,.73,.06),'Uva':(.52,.066,.9)}[name.split(' | ')[1]],'Caustica'),
            ((.23,-.74,.64),135,(.35,.21,.17),'Reflexo interno')]
    else:glints=[]
    for i,(v,e,col,label) in enumerate(glints):c=shine(c,v,e,col,i,label)
    if style in ('shell','gold'):
        axis=Vector((-.41,0,.91)) if style=='gold' else Vector((-.23,.49,.842))
        # A second narrow softbox and a flank reflection, matching the capsule.
        source=dot(axis,-800)
        rect=mathop('MAXIMUM',source,0,-660,-800)
        rect=mathop('POWER',rect,290 if style=='gold' else 104,-472,-800)
        gl=calc(rect,'MULTIPLY',(.98,1.,.81) if style=='gold' else (.08,.068,.13),-275,-800)
        c=calc(c,'ADD',gl,1012,154,'Recorte da janela')
        if style=='gold':
            side=mathop('MAXIMUM',dot((.38,-.05,.924),-875),0,-660,-875)
            side=mathop('POWER',side,66,-472,-875)
            c=calc(c,'ADD',calc(side,'MULTIPLY',(.33,.23,.09),-275,-875),1090,74,'Janela direita')
    if style in ('shell','gold','jewel'):
        at=node('ShaderNodeAttribute',1030,-310,'Sombra de contato')
        at.attribute_name='Occlusao'
        c=calc(c,'MULTIPLY',at.outputs['Fac'],1240,140)
    emit=node('ShaderNodeEmission',1440,160,'Cor final')
    connect(c,emit.inputs[0])
    out=node('ShaderNodeOutputMaterial',1650,160)
    connect(emit.outputs[0],out.inputs['Surface'])
    return m

shell=studioMaterial('01 | Esmalte violeta',[(0,'210b44'),(.32,'31095d'),(.5,'49138d'),(.72,'6520b5'),(.9,'8a42df'),(1,'b26bfa')],'shell')
gold=studioMaterial('02 | Ouro mel',[(0,'8a2a04'),(.24,'d25d09'),(.43,'f4870d'),(.60,'ff9810'),(.76,'ffc12d'),(1,'ffdf71')],'gold')
core=studioMaterial('03 | Luz central',[(0,'ffab31'),(.35,'ffe376'),(.7,'fffec4'),(1,'fffff6')],'core')
palettes={
 'Rubi':['7b0222','db052a','fa0d20','ff3526','ff7162'],
 'Sol':['b44900','f58100','ffb500','ffdf13','fff587'],
 'Mar':['01268e','006dda','00b9f4','05eafa','87ffff'],
 'Uva':['370383','7e06cb','ac22f0','db56ff','f7a2ff']}
gems={key:studioMaterial('Gema | '+key,list(zip((0,.30,.58,.82,1.),colors)),'jewel') for key,colors in palettes.items()}
# A closed profile of revolution. Axis points collapse to one shared vertex.
def lathe(name,profile,material,sides=80,loop=False,ao=None):
    verts=[];faces=[];values=[];rings=[]
    for i,row in enumerate(profile):
        r,z=row[:2]
        ring=[]
        for j in range(sides if r>1e-7 else 1):
            a=math.tau*j/sides
            p=(r*cos(a),r*sin(a),z)
            ring.append(len(verts));verts.append(p)
            values.append(ao(p) if ao else row[2] if len(row)>2 else 1.)
        rings.append(ring)
    for a,b in zip(rings,rings[1:]+(rings[:1] if loop else [])):
        for j in range(sides):
            ids=[a[j%len(a)],a[(j+1)%len(a)],b[(j+1)%len(b)],b[j%len(b)]]
            ids=list(dict.fromkeys(ids))
            if len(ids)>2:faces.append(ids)
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges),name
    assert bm.calc_volume()>0,name
    bm.to_mesh(mesh);bm.free()
    attr=mesh.attributes.new(name='Occlusao',type='FLOAT',domain='POINT')
    attr.data.foreach_set('value',values)
    mesh.materials.append(material)
    for f in mesh.polygons:f.use_smooth=True
    mesh.update()
    return mesh
# 8 + 6 + 1 settings on each half, as measured on the original.
layouts=[
    [(23.4,0,['Mar','Uva','Sol','Rubi','Mar','Sol','Mar','Rubi']),
     (53.5,28,['Sol','Rubi','Mar','Uva','Sol','Uva']),(90,0,['Mar'])],
    [(23.4,0,['Rubi','Mar','Sol','Uva','Rubi','Sol','Mar','Uva']),
     (53.5,28,['Uva','Rubi','Mar','Sol','Rubi','Sol']),(90,0,['Mar'])]]
# Ring has rolled outer lip, shaded skirt and continuous inside seat under the glass.
socket=lathe('Aro | perfil fechado',[
 (.150,-.043,.24),(.184,-.043,.24),(.193,-.036,.32),(.196,-.026,.46),
 (.196,-.015,.67),(.195,-.005,.80),(.191,.005,.94),(.189,.009,1),
 (.188,.014,1),(.184,.021,1),(.177,.024,1),(.167,.024,1),(.160,.022,.89),
 (.155,.017,.66),(.153,.012,.43),(.152,.003,.30),(.15,-.005,.25)],gold,80,True)
profile=[(0,-.023,.3),(.149,-.023,.34),(.154,-.012,.42),(.154,.0,.56),(.154,.010,.69)]
for i in range(1,19):
    angle=pi*.5*i/18
    profile.append((.154*cos(angle),.010+.081*sin(angle),min(1,.69+.105*i)))
jewels={k:lathe('Cabochao | '+k,profile,m,80) for k,m in gems.items()}
gemlist=[]
for side,(ctrlobj,group,sign) in enumerate(((top,north,1),(bottom,south,-1))):
    pos=[]
    for lat0,shift,palette in layouts[side]:
        for i,key in enumerate(palette):
            lat=radians(sign*lat0);az=radians(shift+360*i/len(palette))
            axis=Vector((cos(lat)*sin(az),-cos(lat)*cos(az),sin(lat)))
            pos.append(axis)
            prefix=('S' if sign>0 else 'I')+str(len(pos)).zfill(2)
            ring=add(prefix+' | Aro',socket,group,ctrlobj)
            ring.location=axis*.9
            ring.rotation_mode='QUATERNION'
            ring.rotation_quaternion=axis.to_track_quat('Z','Y')
            gem=add(prefix+' | '+key,jewels[key],group,ring)
            gemlist.append((prefix,key,axis,gem,ring))
    def contact(p):
        n=Vector(p).normalized()
        d=sqrt(max(0,2.-2.*max(n.dot(axis) for axis in pos)))*.9
        occ=.60*exp(-max(0,d-.191)*48)
        band=.44*exp(-max(0,abs(p[2])-.119)*46)
        return max(.25,1.-occ-band)
    base=[(0,.086*sign),(.84,.086*sign),(.876,.091*sign),(.889,.099*sign)]
    for i in range(99):
        lat=radians(7.0+(90.-7.)*i/98.)
        base.append((.9*cos(lat),.9*sin(lat)*sign))
    cap=add('Casco | '+group.name,lathe('Esmalte | '+group.name,base,shell,256,ao=contact),group,ctrlobj)

# Three fixed concentric elements, independent of both moving domes.
for zsign in (1,-1):
    rows=[(.800,.033,.58),(.858,.033,.67),(.879,.034,.85),(.893,.036,1),(.904,.041,1),
          (.910,.049,1),(.912,.060,1),(.912,.084,.94),(.910,.096,.94),(.903,.106,1),
          (.895,.110,.93),(.884,.111,.6),(.863,.109,.35),(.800,.106,.29)]
    rail=lathe('Friso '+str(zsign),[(r,z*zsign,m) for r,z,m in rows],gold,192,True)
    add('Friso central '+str(zsign),rail,belt,mid)
add('Faixa de luz',lathe('Lente central',[(0,-.072),(.827,-.072),(.862,-.058),(.871,-.031),(.872,0),(.871,.031),(.862,.058),(.827,.072),(0,.072)],core,192),belt,mid)
stats=dict(joias=len(gemlist),aros=len(gemlist),malhas_fechadas=len(bpy.data.meshes),triangulos=sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in sc.objects if o.type=='MESH'),cores={k:sum(g[1]==k for g in gemlist) for k in gems})
print(stats)
assert len(gemlist)==30
for i,(_,k,n,g,r) in enumerate(gemlist):
    assert g.parent==r
    assert all((n-m[2]).length*.86>.394 for m in gemlist[:i])
    assert abs(n.z)*.857-.196*sqrt(max(0,1-n.z*n.z))>.111
for f in (1,37,73,109,145):
    sc.frame_set(f)
    bpy.context.view_layer.update()
    assert abs(top.rotation_euler.z-(f-1)/144*math.tau)<.0001
    assert abs(bottom.rotation_euler.z+(f-1)/144*math.tau)<.0001
    assert mid.rotation_euler.z==0
sc.frame_set(1)
(root/'validacao.json').write_text(json.dumps(stats,indent=2))
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.region_3d.view_perspective='CAMERA'
            space.region_3d.view_camera_zoom=9
            space.overlay.show_overlays=False
            space.shading.type='MATERIAL'
            space.shading.background_type='WORLD'
            space.shading.studiolight_background_alpha=0.
bpy.context.view_layer.objects.active=top
top.select_set(True)
sc.timeline_markers.new('Inicio',frame=1)
sc.timeline_markers.new('1/4',frame=37)
sc.timeline_markers.new('1/2',frame=73)
sc.timeline_markers.new('3/4',frame=109)
bpy.data.texts.new('LEIA-ME').write("""LIGHT BALL   /   MAGIC MAIL

Na vista da camera, use Espaco para reproduzir e F12 para renderizar.
A volta fecha no quadro 145, igual ao primeiro. Exporte somente 1 a 144.
Em 00 | Controles ha tres objetos separados. Giro superior e Giro inferior
tem a propria curva Z. O centro nao herda nenhum desses movimentos.
Edite a curva de cada metade no Graph Editor. O objeto LIGHT BALL move tudo.

Os perfis sao compartilhados. Para trocar a cor de uma joia individual,
selecione a gema, mude o vinculo do material para Object e escolha outra cor.
Os materiais de estudio usam normais em relacao a camera e reflexos
procedurais. A luz esta nos materiais. Nao ha HDRI ou textura externa.
""")
# A clean file, independent of the imported textures.
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Light_Ball.blend'),compress=True)
sc.render.filepath=str(root/'Light_Ball.png')
bpy.ops.render.render(write_still=True)
