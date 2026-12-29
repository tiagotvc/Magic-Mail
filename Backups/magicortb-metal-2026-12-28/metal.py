import bpy,sys,os,math,bmesh,numpy as np
from mathutils import Vector,Quaternion
sys.path.insert(0,os.getcwd())
from math import pi,cos,sin,acos
s=bpy.context.scene
upper=bpy.data.objects['magic orb 3d model']
lower=bpy.data.objects['magic orb 3d model | Inferior']
def rgb(h):return np.array(list(bytes.fromhex(h)),float)
def linear(c):
 c=np.clip(np.asarray(c)/255,0,1)
 return np.where(c<.04045,c/12.92,((c+.055)/1.055)**2.4)
def mix(a,b,t):
 t=np.asarray(t)[...,None];return (1-t)*np.asarray(a)+t*np.asarray(b)
def grad(t,*args):
 keys=np.array(args[::2]);vals=np.array([rgb(a) for a in args[1::2]])
 return np.stack([np.interp(t,keys,k) for k in vals.T],-1)
def easy(a,b,t):
 x=np.clip((t-a)/(b-a),0,1);return x*x*(3-2*x)
from mathutils.kdtree import KDTree
def norm(a):return np.linalg.norm(a,axis=-1)
def unit(a):return a/norm(a)[...,None]
def curve(a,center,width):return np.exp(-((a-center)/width)**2)
def beltData():
 src=np.load('curvas.npz');old=src['orig'];depth=src['depth']
 new=old.copy()
 for i,d in enumerate(depth):
  if i<3:continue
  # Replace the planar blend by one continuous symmetric front profile.
  x,y,z=old[i].T
  sag=np.sqrt(np.maximum(0,d*d-x*x))
  offset=14 if i>=4 else 13.2
  yy=sag-offset*np.exp(-.5*(x/99)**2)
  k=easy(336,268,abs(x))*(y<0)
  new[i,:,1]=y*(1-k)-yy*k
 # The original seam was cut through the first loft strips, so transform those vertices as well.
 values=[(p,t,i) for i,(row,targ) in enumerate(zip(old,new)) for p,t in zip(row,targ) if p[2]>1.11999]
 def crossing(ia,ja,ib,jb):
  p,q=old[ia,ja],old[ib,jb]
  if (p[2]-1.12)*(q[2]-1.12)>=0:return
  k=(1.12-p[2])/(q[2]-p[2])
  values.append(((1-k)*p+k*q,(1-k)*new[ia,ja]+k*new[ib,jb],ia+(ib-ia)*k))
 for i in range(4):
  for j in range(960):
   crossing(i,j,i,(j+1)%960);crossing(i,j,i+1,j);crossing(i,j,i+1,(j+1)%960)
 kdt=KDTree(len(values))
 for i,(p,q,ind) in enumerate(values):kdt.insert(p,i)
 kdt.balance()
 return kdt,np.array([x[1] for x in values]),np.array([x[2] for x in values])
tree,targets,profile=beltData()
def purple(p):
 x,y,z=unit(p).T
 a=np.arctan2(x,-y)
 c=grad(z,-1,'794070',-.91,'512863',-.73,'3a1d58',-.44,'2c154b',-.18,'230d3a',0,'2e0d45',.16,'3c175b',.38,'61267f',.59,'7e31a2',.78,'8e42b3',.96,'592282',1,'471860')
 # wide reflected lavender softbox, cooler shadows and reflected warm light at the bottom
 h=.5+.5*np.cos(4*a+.93)
 k=curve(z,.69,.225)*h**1.5
 c+=k[:,None]*[46,32,48]
 c+=(curve(z,.79,.103)*curve(np.sin(a+.58),0,.265))[:,None]*[38,29,42]
 c+=(curve(z,.858,.031)*curve(np.sin(a+.679),0,.079))[:,None]*[29,26,31]
 c+=curve(z,-.93,.105)[:,None]*[34,18,8]
 c+=curve(z,-.45,.28)[:,None]*(1-h[:,None])*[23,10,29]
 return c
def polished(m,met,rou,emit,spec,fres=0,shade='25133f'):
 bs=m.node_tree.nodes.get('Principled BSDF')
 for key,value in [('Metallic',met),('Roughness',rou),('Emission Strength',emit),('Specular IOR Level',spec),('Coat Weight',.11),('Coat Roughness',.29)]:bs.inputs[key].default_value=value
 if not fres:return
 tree=m.node_tree;nodes=tree.nodes;link=tree.links.new
 vc=next(n for n in nodes if n.type=='VERTEX_COLOR')
 vc.location=(-720,110)
 facing=nodes.new('ShaderNodeLayerWeight');facing.location=(-980,385)
 facing.inputs[0].default_value=.5
 power=nodes.new('ShaderNodeMath');power.operation='POWER';power.location=(-755,390)
 link(facing.outputs['Facing'],power.inputs[0]);power.inputs[1].default_value=fres
 outline=nodes.new('ShaderNodeMapRange');outline.location=(-660,710);outline.interpolation_type='SMOOTHSTEP'
 outline.inputs[1].default_value=.63;outline.inputs[2].default_value=.81
 link(facing.outputs['Facing'],outline.inputs[0])
 outlineMax=nodes.new('ShaderNodeMath');outlineMax.operation='MAXIMUM';outlineMax.location=(-523,425)
 link(outline.outputs[0],outlineMax.inputs[0]);link(power.outputs[0],outlineMax.inputs[1])
 tint=nodes.new('ShaderNodeMixRGB');tint.location=(-370,325)
 link(outlineMax.outputs[0],tint.inputs[0]);link(vc.outputs[0],tint.inputs[1]);tint.inputs[2].default_value=(*linear(rgb(shade)),1)
 for k in ['Base Color','Emission Color']:link(tint.outputs[0],bs.inputs[k])
mats=upper.data.materials
polished(mats[0],.54,.32,.66,.275,2.05,'230f38')
polished(mats[1],.65,.285,.82,.27,2.35,'68290d')
polished(mats[2],.7,.265,.7,.26,2.9,'231634')
for m in list(mats)[4:11]:polished(m,.39,.31,.77,.25,2.7,'351444')
# Turn down the previously white lamp at the bottom of the real inset
bs=mats[13].node_tree.nodes.get('Principled BSDF');bs.inputs['Emission Strength'].default_value=1.31
bs=mats[12].node_tree.nodes.get('Principled BSDF');bs.inputs['Emission Strength'].default_value=2.1
colors=[
 ('9d4e02','dd8203','fabd00','ffe318','fff36d'),
 ('152075','063abe','006ccc','009eec','4bdbf6'),
 ('4a0e67','8603c3','bb15e5','d843ff','f78aff'),
 ('992812','d74300','f97400','ffae20','ffcf63'),
 ('064620','10811e','289209','61d008','98f333'),
 ('700817','ac0710','de0a08','fe2719','ff6c43'),
 ('730b52','ab0275','e90292','ff30ba','ff91e5')]
exec(compile(open('gloss.py',encoding='utf-8-sig').read(),'gloss.py','exec'))
def paint(ob,sgn):
 m=ob.data;n=len(m.vertices)
 v=np.zeros(n*3,'f');m.vertices.foreach_get('co',v);v=v.reshape(-1,3).astype(float)*1000
 g=np.zeros(n,'i');m.attributes['Elemento'].data.foreach_get('value',g)
 ed=np.empty(len(m.edges)*2,np.int32);m.edges.foreach_get('vertices',ed)
 ed=ed.reshape(-1,2)
 refl=np.zeros((n,3),'f')
 ca=m.color_attributes['Pintura'];rgba=np.zeros(n*4,'f');ca.data.foreach_get('color',rgba);rgba=rgba.reshape(-1,4)
 def fill(mask,c):rgba[mask,:3]=linear(c);rgba[mask,3]=1.
 mask=g==16;p=v[mask].copy();p[:,2]*=sgn
 lookup=[tree.find(point) for point in p]
 ids=np.array([k for _,k,d in lookup]);dist=np.array([d for _,k,d in lookup]);idx=profile[ids]
 print('max curve deviation',dist.max(),p[dist.argmax()],flush=True)
 assert dist.max()<.001
 p=targets[ids].copy();p[:,2]*=sgn
 v[mask]=p
 x,y,z=p.T
 a=np.arctan2(x,-y)
 # A continuous band of gold, with dark returns and one uninterrupted highlight per bevel.
 if sgn==1:
  c=grad(idx,0,'562122',3,'682408',4,'742700',5,'8b3400',6,'ad5103',7,'d37800',8,'e59a06',9,'e39b00',10,'dd8b00',12,'d98c00',14,'e89600',15,'eea700',16,'ffcb15',17,'fff07c',18,'ffe04c',19,'f39a00',20,'c56a00',21,'8b3904',22,'5b1d10',25,'3b1127')
 else:
  c=grad(idx,0,'57201a',3,'63230a',4,'752804',5,'9a3d00',6,'c46a01',7,'eb9200',8,'ffd644',9,'f8ad01',10,'de7a00',13,'d67600',15,'da7d00',17,'ca6a01',19,'a84601',21,'803701',23,'5b2113',25,'3e1529')
 # broad dark and bright reflections along the length
 k=(.5+.5*np.cos(4*a+.96))
 c*= (.69+.31*k[:,None])
 c+=curve(np.sin(a+.32),0,.25)[:,None]*[16,14,5]*easy(3,9,idx)[:,None]
 c+=curve(np.sin(a-.94),0,.16)[:,None]*[28,27,9]*easy(4,9,idx)[:,None]
 c+=curve(idx,17 if sgn>0 else 8,.76)[:,None]*(.34+.66*curve(np.sin(a+.43),0,.29))[:,None]*[61,66,68]
 c*=np.where(abs(z)<2,.69,1.)[:,None]
 c*=np.where(idx>20,.74,1.)[:,None]
 if sgn<0:
  c+=curve(idx,17,.9)[:,None]*[14,12,4]
  c*=np.where(idx>=18,.54,1.)[:,None]
  c*=np.where(idx>=16,.82,1.)[:,None]
 groove=grad(idx,25,'3c1324',26,'290f30',27,'260e3d',28,'38134d',29,'5a2279',30,'a854bf',31,'7d3c99',32,'68288d')
 c=np.where((idx>=26)[:,None],mix(groove,purple(p),easy(29.7,33,idx)),c)
 fill(mask,c)
 # Widen all fourteen seats in the existing surface without pushing down into the trim.
 axes=[];tangents=[]
 for j in range(7):
  az=j*pi/3;lat=sgn*(pi/2 if j==6 else math.radians(42.2))
  axes.append(np.array([sin(az)*cos(lat),-cos(az)*cos(lat),sin(lat)]))
  tangents.append(np.array([cos(az),sin(az),0]))
 mask=g==0;p=v[mask];u=unit(p)
 dists=u@np.array(axes).T
 near=dists.argmax(1);ax=np.array(axes)[near];td=np.arccos(dists.max(1))
 nextangle=np.arccos(np.partition(dists,-2,axis=1)[:,-2])
 t0=np.arcsin(147/460);delta=np.arcsin(154/460)-t0
 wall=targets[profile==33]
 waist=np.arctan2(wall[:,0],-wall[:,1])
 order=np.argsort(waist)
 space=np.maximum(0,abs(p[:,2])-np.interp(np.arctan2(p[:,0],-p[:,1]),waist[order],wall[order,2]))
 compression=space/(space+np.maximum(0,td-t0)*460)
 t=td+delta*easy(.433,t0,td)*easy(.0,.069,nextangle-td)*compression
 p=460*(np.cos(t)[:,None]*ax+np.sin(t)[:,None]*unit(u-ax*np.sum(ax*u,1)[:,None]))
 v[mask]=p
 c=purple(p)
 c*= (1-.23*curve(t,.345,.018))[:,None]
 fill(mask,c)
 for j,(axis,side) in enumerate(zip(axes,tangents)):
  mask=g==(j+1+(0 if sgn>0 else 7));p=v[mask]
  up=np.cross(axis,side)
  u,t,d=p@side,p@up,p@axis;r=np.hypot(u,t)
  # Retain original topology, center, and seam. Reprofile the original convex glass cap.
  R=np.interp(r,[0,99,104,123,134,147],[0,111.5,116,134,143.5,154])
  scale=R/np.maximum(r,1.e-5)
  X=u*scale;Z=t*scale
  # Smooth the four localized reversals in the subdivided dome, leaving the circular bezel locked.
  index=np.full(len(g),-1,'i');index[mask]=np.arange(len(p))
  e=index[ed[mask[ed].all(axis=1)]];a,b=np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]]
  degree=np.maximum(1,np.bincount(a,minlength=len(p)))
  strength=.64*easy(102,99,R)*easy(84,92,R)
  for step in range(5):
   X+=strength*(np.bincount(a,weights=X[b],minlength=len(p))/degree-X)
   Z+=strength*(np.bincount(a,weights=Z[b],minlength=len(p))/degree-Z)
  R=np.hypot(X,Z)
  H=d-2.45*easy(121,147,r)
  height=57.25;rc=(111.5**2+height**2)/(2*height)
  curveH=471.25+height-rc+np.sqrt(np.maximum(0,rc**2-R**2))
  H=np.where(r<99.01,curveH,H)
  H+=easy(100,107,r)*easy(134,119,r)*.65
  H+=easy(145,147,r)*(math.sqrt(460**2-154**2)-(math.sqrt(460**2-147**2)-2.45))
  q=X[:,None]*side+Z[:,None]*up+H[:,None]*axis
  v[mask]=q
  x=X/111.5;z=Z/111.5
  azimuth=np.arctan2(t,u)
  color=([0,1,2,6,4,5,3] if sgn==1 else [4,6,5,2,0,1,3])[j]
  dark,deep,med,lit,hot=colors[color]
  orient=math.cos(j*pi/3) if j!=6 else 1
  tilt=(math.sin(j*pi/3) if j!=6 else 0)
  # Jelly enamel: broad body highlight, transmitted lower crescent and a tall softbox.
  k=np.clip(.74+.31*z-(.10+.15*tilt)*x-.52*(R/111.5)**2,0.,1.)
  c=grad(k,0,dark,.16,deep,.42,med,.77,lit,1,hot)
  shift=.13+.17*tilt
  lobe=curve(np.hypot(x+.16,z-.19),1.04,.105)*easy(-.18,.42,-z+.4*x)
  bounce=[255,217,65] if color==0 else [167,143,247] if color==1 else [255,184,134] if color==3 else rgb(hot)
  c=mix(c,bounce,lobe*.76)
  c=mix(c,rgb(dark),easy(87,101,r)*.68)
  c+=curve(r,95,2.4)[:,None]*[12,7,4]
  # Highlight location follows dome azimuth so the gems describe one lighting setup.
  phase=2.12+.88*tilt
  if j==6:phase=3.63
  if sgn<0:phase=1.94+.80*tilt
  h0=x*np.cos(phase)+z*np.sin(phase)
  h1=-x*np.sin(phase)+z*np.cos(phase)
  a0=.31+.07*abs(tilt)
  lum=np.hypot((h0-.61+.72*h1*h1)/.12,h1/a0)
  glint=np.hypot((h0-.49)/.082,(h1-.42)/.084)
  c=mix(c,[255,254,239],.12*curve(lum,0,1.63))
  refl[mask]=np.c_[h0,h1,np.full(len(h0),.63 if j==0 or j==6 else .49)]
  if j==6:refl[mask,0]+=.151
  if sgn<0:refl[mask,0]-=.153
  light=.5+.5*np.sin(azimuth-.41+.48*tilt)
  silver=grad(r,99,'552637',101,'482230',102,'6c363b',104,'937982',106,'fcf0d8',108,'c9bdd4',111,'8b819f',120,'696487',123,'8f8bab',125,'564f77',129,'74769d',132,'eca743',134,'392547')
  silver2=grad(r,99,'7b431c',101,'58281b',103,'b99875',106,'fff5e6',108,'edeaff',112,'c7c6e8',120,'b6b4d2',123,'eeeaff',125,'918aad',129,'6c668f',132,'655581',134,'302044')
  ring=mix(silver,silver2,light)
  spec=(.5+.5*np.sin(azimuth-.74+.4*tilt))**8
  ring+=spec[:,None]*[45,47,40]
  ring-=curve(np.sin(azimuth+1.2),0,.32)[:,None]*[29,26,18]
  ring*=np.where((r>=133.5)|(r<103),.78,1)[:,None]
  c=np.where((r>99.35)[:,None],ring,c)
  seat=grad(r,134,'251439',136,'190b30',138,'1f0b2d',140,'251039',142,'3c1b67',144,'8552a8',146,'652c88')
  seat=mix(seat,purple(q)*.78,easy(143,147,r))
  c=np.where((r>134.14)[:,None],seat,c)
  fill(mask,c)
 attr=m.attributes.new('Reflexos','FLOAT_VECTOR','POINT');attr.data.foreach_set('vector',refl.ravel())
 matid=np.zeros(len(m.polygons),np.int32);m.polygons.foreach_get('material_index',matid)
 if sgn==1:
  prev=matid.copy()
  for a,b in [(4,6),(6,2),(2,4)]:matid[prev==4+a]=4+b
  # Continue the reflection over the full convex glass, up to the inner lip of the socket.
 loopv=np.empty(len(m.loops),'i');m.loops.foreach_get('vertex_index',loopv)
 start=np.empty(len(m.polygons),'i');m.polygons.foreach_get('loop_start',start)
 zone=g[loopv[start]]
 for i,color in enumerate([0,1,2,6,4,5,3] if sgn==1 else [4,6,5,2,0,1,3]):
  matid[(matid==1)&(zone==(i+1+(0 if sgn==1 else 7)))]=4+color
 m.polygons.foreach_set('material_index',matid)
 m.vertices.foreach_set('co',(v/1000).astype('f').ravel())
 ca.data.foreach_set('color',rgba.ravel());m.update()
for ob,sign in [(upper,1),(lower,-1)]:
 paint(ob,sign);ob.location.z=.5285
# Adapt reflections and background separately
cam=s.camera;center=upper.location.copy()
angle=math.radians(23.8)
cam.location=center+Vector((0,-cos(angle),sin(angle)))*4
cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=1.17
cam.name='Camera | Jogo 23,8 graus'
s['Camera de jogo']='Frontal inclinada 23,8 graus para baixo'
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':
   sp=area.spaces.active;sp.region_3d.view_rotation=cam.rotation_euler.to_quaternion();sp.region_3d.view_location=center
   sp.shading.studiolight_intensity=.39
nt=s.world.node_tree
path=nt.nodes.new('ShaderNodeLightPath');path.location=(-780,200)
col=nt.nodes.new('ShaderNodeMixRGB');col.location=(-510,190)
col.inputs[1].default_value=(.087,.082,.12,1);col.inputs[2].default_value=(*linear(rgb('ededed')),1)
nt.links.new(path.outputs['Is Camera Ray'],col.inputs[0]);nt.links.new(col.outputs[0],nt.nodes.get('Background').inputs['Color'])
for ob in s.objects:
 if ob.type!='LIGHT':continue
 ob.data.energy*=1.2;ob.data.size*=1.24
 if ob.name=='Light':ob.data.energy=19;ob.data.size=2.35
 if ob.name=='Reflexo':ob.data.energy=10;ob.data.color=(1,.54,.26)
s.cycles.samples=20
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('previa.blend'),relative_remap=False,copy=True)
s.render.filepath=os.path.abspath('estudo.png')
s.render.resolution_x=s.render.resolution_y=800;s.cycles.samples=9
bpy.ops.render.render(write_still=True)







