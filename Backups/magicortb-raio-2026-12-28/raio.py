import bpy,sys,os,math,bmesh,numpy as np
from mathutils import Vector,Quaternion
sys.path.insert(0,os.getcwd())
from border import opened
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
def mat(label,col,emit=.84,rough=.44,metal=.1,spec=.13,attr=True):
 ma=bpy.data.materials.new(label);ma.use_nodes=True
 nt=ma.node_tree;bs=nt.nodes.get('Principled BSDF')
 ma.diffuse_color=(*linear(rgb(col)),1)
 for k in ('Base Color','Emission Color'):bs.inputs[k].default_value=ma.diffuse_color
 if attr:
  n=nt.nodes.new('ShaderNodeVertexColor');n.layer_name='Pintura';n.location=(-350,300)
  for k in ('Base Color','Emission Color'):nt.links.new(n.outputs[0],bs.inputs[k])
 bs.inputs['Emission Strength'].default_value=emit
 bs.inputs['Metallic'].default_value=metal
 bs.inputs['Specular IOR Level'].default_value=spec
 bs.inputs['Roughness'].default_value=rough
 return ma
materials=[mat('Violeta | Esmalte','9439de'),mat('Ouro | Aro','eda825',.87,.36,.35),mat('Prata | Encaixes','cdc3ed',.86,.33,.29),mat('Medalhao | Ambar','863310',.86,.4,.25)]
for co,name in zip(['ffcf11','00aeff','c515fc','ff7209','62dc05','fe2412','fa178d'],['Amarela','Azul','Violeta','Laranja','Verde','Vermelha','Rosa']):
 materials.append(mat('Gema | '+name,co,.87,.3,.07,.135))
materials.extend([mat('Raio | Chanfro','fcb71c',.88,.36,.28),mat('Raio | Luz dourada','ffac20',2.4,.34,.05,.09,False),mat('Raio | Nucleo emissivo','ffde75',1.92,.32,.05,.09,True),mat('Corte central | Bronze','4a1330',.67,.48,.08,.12,False)])
# clockwise, with rounded corners on the two hooks and the bottom point
outline=[(-13,72),(40,72),(10,16),(49,16),(-39,-82),(-13,-14),(-51,-14)]
def unit(a):return a/np.linalg.norm(a)
def path():
 pts=np.array(outline,float)
 arc=[]
 for i,p in enumerate(pts):
  a,b=unit(pts[i-1]-p),unit(pts[(i+1)%len(pts)]-p)
  radius=[5,4.6,7.5,4.6,3.1,7.3,4.6][i]
  half=acos(np.dot(a,b))/2
  length=radius/math.tan(half)
  c=p+unit(a+b)*radius/sin(half)
  start=unit(p+a*length-c);end=unit(p+b*length-c)
  theta=math.atan2(start[1],start[0]);delta=math.atan2(start[0]*end[1]-start[1]*end[0],np.dot(start,end))
  for phi in np.linspace(theta,theta+delta,13):
   v=np.array([cos(phi),sin(phi)])
   arc.append((c+v*radius,v*(-np.sign(delta))))
 return arc
profile=path()
def clip(d,sign):
 p=np.array([pt+normal*d for pt,normal in profile])
 cut=1.12
 k=np.where((p[:,1]*sign>=cut)&(np.roll(p[:,1],1)*sign<cut))[0]
 assert len(k)==1
 p=np.roll(p,-k[0],axis=0)
 def cross(a,b):return a+(b-a)*((cut*sign-a[1])/(b[1]-a[1]))
 end=np.where(p[:,1]*sign<cut)[0][0]
 curve=np.vstack([cross(p[-1],p[0]),p[:end],cross(p[end-1],p[end])])
 return curve if curve[0,0]<curve[-1,0] else curve[::-1]
def edit(ob,sign):
 me=ob.data
 for i,ma in enumerate(materials):
  if i<len(me.materials):me.materials[i]=ma
  else:me.materials.append(ma)
 bm=opened(ob)
 col=bm.verts.layers.float_color.get('Pintura');group=bm.verts.layers.int.get('Elemento');weights=bm.verts.layers.deform.verify()
 bolt_id=ob.vertex_groups['Raio'].index
 def vert(p,depth,color):
  v=bm.verts.new((p[0]*.001,-depth*.001,p[1]*.001))
  v[col]=(*linear(color),1.);v[group]=15;v[weights][bolt_id]=1;return v
 def face(verts,mat=3,smooth=True):
  f=bm.faces.new(verts);f.material_index=mat;f.smooth=smooth;return f
 def join(a,b,mat=3,smooth=True):
  assert len(a)==len(b)
  for i in range(len(a)-1):face([a[i],a[i+1],b[i+1],b[i]],mat,smooth)
 outer=sorted(set(v for e in bm.edges if e.is_boundary and max(abs(u.co.z) for u in e.verts)>.00113 for v in e.verts),key=lambda v:v.co.x)
 assert len(outer)==193
 for r,h,dim,shine in [(104,450,'5d1930','7b2812'),(103,461,'6a2115','9b3915'),(102.6,464,'933a11','be5914'),(101.6,466,'cc751f','ffd663'),(100.4,466.5,'efa628','fff09d'),(98.8,466.2,'a45015','ec9922'),(97.2,465,'6e2716','ae4312'),(95.5,463.7,'54202a','843019'),(93,463.2,'53132e','672125'),(90,463.1,'742020','8d2c12'),(86.6,463,'802319','98380f')]:
  phi=np.linspace(math.pi-math.asin(1.12/r),math.asin(1.12/r),len(outer))
  p=np.c_[r*np.cos(phi),sign*r*np.sin(phi)]
  light=.5+.5*np.sin(phi*sign-.87)
  q=[vert(v,h,c) for v,c in zip(p,mix(rgb(dim),rgb(shine),light))]
  join(outer,q,3);outer=q
 prev=None
 for offset,depth,dark,bright,mid in [(5.8,463,'9d3112','bc4812',3),(4,463,'c7500c','e46d0a',3),(3.7,463.2,'ffb627','e98e13',11),(2.7,463.6,'ffe487','ffca3a',11),(1.45,463.35,'f6a413','a13d04',11),(-.1,462,'a53106','60100e',11),(-.6,458,'81270b','470c19',11),(-.75,454,'b44005','813011',11),(-1.4,453.1,'ffbb22','ffb12e',12),(-2.55,453,'ffdd5e','ffdb6e',12)]:
  pts=clip(offset,sign)
  delta=np.gradient(pts,axis=0);norm=delta/np.linalg.norm(delta,axis=1)[:,None]
  lum=np.clip(.5+.5*sign*(.76*norm[:,0]+.65*norm[:,1]),0,1)
  painted=mix(rgb(dark),rgb(bright),lum)
  if offset<-2:painted=grad(pts[:,1],-76,'ffad24',-14,'ffca42',36,'ffda61',72,'fff1a4')
  q=[vert(v,depth,c) for v,c in zip(pts,painted)]
  if prev is None:
   plate=face(outer+q[::-1],3,False);plate.normal_update()
   bmesh.ops.triangulate(bm,faces=[plate],ngon_method='BEAUTY')
  else:join(prev,q,mid,False)
  prev=q
 core=face(prev,13,False);core.normal_update()
 bmesh.ops.triangulate(bm,faces=[core],ngon_method='BEAUTY')
 edges=[e for e in bm.edges if e.is_boundary]
 assert max(abs(abs(v.co.z)-.00112) for e in edges for v in e.verts)<1e-6
 caps=bmesh.ops.holes_fill(bm,edges=edges,sides=0)['faces']
 assert len(caps)==1
 for cap in caps:cap.material_index=14;cap.smooth=False
 bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
 if bm.calc_volume(signed=True)<0:bmesh.ops.reverse_faces(bm,faces=bm.faces[:])
 assert all(v.is_manifold for v in bm.verts)
 bm.to_mesh(me);bm.free();me.update()

def paint(ob,sgn):
 m=ob.data
 n=len(m.vertices)
 v=np.zeros(n*3,'f');m.vertices.foreach_get('co',v);v=v.reshape(-1,3).astype(float)*1000
 g=np.zeros(n,'i');m.attributes['Elemento'].data.foreach_get('value',g)
 ca=m.color_attributes['Pintura'];rgba=np.zeros(n*4,'f');ca.data.foreach_get('color',rgba);rgba=rgba.reshape(-1,4)
 def fill(mask,c):rgba[mask,:3]=linear(c);rgba[mask,3]=1
 def violet(p):
  x,y,z=p.T/460
  a=np.arctan2(x,-y)
  base=grad(z,-1,'9a4de5',-.83,'8138cb',-.57,'6021aa',-.31,'511a90',-.16,'411375',0,'451080',.18,'6221a4',.46,'8732cc',.69,'a945df',.85,'b35bea',1,'9851d7')
  # directional streaks on the purple enamel
  k=np.cos(6*a+.9)
  light=np.exp(-((z-.77)/.25)**2)*(.5+.5*k)
  c=base+light[:,None]*[20,21,17]
  facet=easy(.73,.76,z+.08*k)*easy(.99,.91,z)*(.5+.5*k)
  return c+facet[:,None]*[12,8,10]
 mask=g==0;fill(mask,violet(v[mask]))
 mask=g==16
 p=v[mask];x,y,z=p.T;aa=np.arctan2(x,-y)
 # Map the existing sculpted belt highlights into the other booster's amber/gold palette.
 old=rgba[mask,:3].copy()**(1/2.2)*255
 isgold=old[:,0]>old[:,2]*1.27
 light=(.5+.5*np.cos(aa*4+.67))**2
 k=old[:,1]
 c=grad(k,0,'631c15',50,'812c0f',90,'9b4211',110,'bd6014',140,'dc8319',165,'f7ad20',190,'ffcd35',218,'ffe971',245,'fff1a0')
 c+=light[:,None]*np.exp(-((k-151)/62)**2)[:,None]*[29,41,20]
 c+=easy(.77,.83,light)[:,None]*np.exp(-((k-172)/57)**2)[:,None]*[3,11,15]
 c*=np.where(abs(z)<3,.7,1.)[:,None]
 c*=np.where(z<0,.93,1.)[:,None]
 c+=easy(199,209,k)[:,None]*[2,7,17]
 h=grad(old[:,2],30,'2a0a46',65,'3c0e6a',90,'501087',120,'7626b2',160,'bd58ea',185,'e9a1ff')
 h=mix(h,violet(p),easy(456,460,np.linalg.norm(p,axis=1))*.63)
 fill(mask,np.where(isgold[:,None],c,h))
 palette=[
 ('db5e04','ffac01','ffde13','fff668'),
 ('1427b6','0062ea','06c1ff','66f6ff'),
 ('651292','a306d1','da34f8','fd97ff'),
 ('b82808','f85402','ff9823','ffdc6a'),
 ('12661a','45af04','7ce722','d4fd6d'),
 ('9e0524','e70920','ff3824','ff9273'),
 ('990754','d3087c','ff369a','ff93d4')]
 for j in range(7):
  mask=g==(j+1+(0 if sgn>0 else 7));p=v[mask]
  az=j*pi/3;lat=sgn*(pi/2 if j==6 else math.radians(42.2))
  axis=np.array([sin(az)*cos(lat),-cos(az)*cos(lat),sin(lat)])
  side=np.array([cos(az),sin(az),0])
  u,t,d=p@side,p@np.cross(axis,side),p@axis
  r=np.hypot(u,t);x=u/100;z=t/100
  azimuth=np.arctan2(t,u)
  light=.5+.5*np.sin(azimuth-.52)
  color=([0,1,6,4,2,5,3] if sgn==1 else [4,6,5,2,0,1,3])[j]
  dark,med,lit,hot=palette[color]
  k=np.clip(.8+.3*z-.19*x-.54*(r/100)**2,0.,1.)
  c=grad(k,0,dark,.33,med,.72,lit,1,hot)
  c+=np.exp(-((r-81)/8)**2)[:,None]*(1-light)[:,None]*[20,24,17]
  # curved reflected card and a small highlight
  dist=np.hypot((x+.34-.46*(z-.5))/.29,(z-.5+.23*(x+.34))/.118)
  dist2=np.hypot((x+.68)/.064,(z-.21)/.074)
  c=mix(c,[255,252,246],.73*easy(1.14,.78,dist)+.11*np.exp(-dist**2/3)+.57*easy(1.3,.75,dist2))
  shine=easy(.45,.52,z-.39*x+.2*x*x)*easy(94,77,r)
  c=mix(c,[255,243,255],.125*shine)
  c=mix(c,rgb(dark),easy(93,101,r)*.84)
  # silver edge with lavender bounce and crisp specular stripe
  darkside=grad(r,99,'5a2548',101,'451333',103,'785069',106,'e4cff8',108,'c1a8ec',111,'8270af',120,'8b73b5',123,'bfa3ea',125,'563582',130,'765396',133,'8e60af',134,'38105e',139,'38135e')
  brightside=grad(r,99,'d5932a',101,'9b5717',103,'db9840',106,'fffadf',108,'f8f6ff',111,'e6dfff',120,'e2d6fe',123,'fff9ff',125,'c3a9f0',130,'ad8ad7',133,'8263aa',134,'431870',139,'48187b')
  silver=mix(darkside,brightside,light)
  silver+=easy(.89,.92,light)[:,None]*[13,13,15]
  c=np.where((r>99.4)[:,None],silver,c)
  seat=grad(r,134,'2b094c',136,'2f0955',138,'461275',140,'632797',142,'9b4adc',144,'c26cf9',146,'873ad7',147,'873ad7')
  seat=mix(seat,violet(p),easy(143,147,r))
  c=np.where((r>134.1)[:,None],seat,c)
  fill(mask,c)
 ca.data.foreach_set('color',rgba.ravel());m.update()
for ob,sign in [(upper,1),(lower,-1)]:
 edit(ob,sign);paint(ob,sign)
 print(ob.name,len(ob.data.vertices),ob.data.materials.keys(),flush=True)
# Camera framing and neutral studio
bpy.ops.object.select_all(action='DESELECT')
center=upper.location.copy()
cam=s.camera
angle=math.radians(24)
def look(p):p.rotation_euler=(center-p.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=1.135
cam.location=center+Vector((0,-cos(angle),sin(angle)))*4;look(cam)
cam.name='Camera | Jogo 24 graus'
s.render.engine='CYCLES';s.cycles.samples=12;s.cycles.max_bounces=1;s.cycles.use_denoising=True
s.render.resolution_x=960;s.render.resolution_y=960;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG';s.render.film_transparent=False
bg=s.world.node_tree.nodes.get('Background')
bg.inputs[0].default_value=(.047,.051,.055,1);bg.inputs[1].default_value=1
def light(name,pos,power,size,tint,ob=None):
 if ob is None:
  ld=bpy.data.lights.new(name,'AREA');ob=bpy.data.objects.new(name,ld);s.collection.objects.link(ob)
 ob.location=center+Vector(pos);ob.data.type='AREA';ob.data.energy=power;ob.data.size=size;ob.data.shape='DISK';ob.data.color=tint;look(ob)
light('Luz',(-1.6,-1.75,2.2),16,1.9,(1,.96,.99),bpy.data.objects['Light'])
light('Preenchimento',(2.3,-1.2,.4),8,2.4,(.81,.83,1))
light('Recorte',(.6,2,1.9),17,1.9,(.85,.85,1))
light('Reflexo',(-.5,1,-2.8),7,2.1,(1,.68,.54))
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type!='VIEW_3D':continue
  sp=area.spaces.active
  sp.region_3d.view_rotation=cam.rotation_euler.to_quaternion()
  sp.region_3d.view_location=center
  sp.region_3d.view_perspective='ORTHO'
  sp.region_3d.view_distance=1.79
  sp.shading.type='MATERIAL';sp.shading.studiolight_intensity=.42
s['Camera de jogo']='Frontal inclinada 24 graus para baixo'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('previa.blend'),relative_remap=False,copy=True)
s.render.filepath=os.path.abspath('jogo.png');bpy.ops.render.render(write_still=True)



