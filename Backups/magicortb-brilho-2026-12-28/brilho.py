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
 for i,(p,q,ind) in enumerate(values):kdt.insert(q,i)
 kdt.balance()
 return kdt,np.array([x[1] for x in values]),np.array([x[2] for x in values])
tree,targets,profile=beltData()

exec(compile(open('reflexo.py',encoding='utf-8-sig').read(),'reflexo.py','exec'))
mats=upper.data.materials
for ma,c in zip(list(mats)[4:11],['944007','101e63','460971','98330d','084413','77121c','650f4b']):gem(ma,c)
def metal(ma,edge,rough,emission,met):
 nodes=ma.node_tree.nodes
 bs=nodes.get('Principled BSDF')
 bs.inputs['Roughness'].default_value=rough
 bs.inputs['Metallic'].default_value=met
 bs.inputs['Emission Strength'].default_value=emission
 bs.inputs['Specular IOR Level'].default_value=.225
 for n in nodes:
  if n.type=='MIX_RGB':n.inputs[2].default_value=(*linear(rgb(edge)),1)
  if n.type=='MATH' and n.operation=='POWER':n.inputs[1].default_value=3.7
  if n.type=='MAP_RANGE':n.inputs[1].default_value=.74;n.inputs[2].default_value=.944
metal(mats[1],'85410b',.34,.882,.63)
metal(mats[2],'564365',.33,.836,.63)
pal=[
 ['903807','d57d02','fcaf00','ffdb00','ffed37','fff175'],
 ['101a69','092686','0059c1','0099e4','0ec5fc','b899ff'],
 ['450974','6b06a0','a511eb','d32df8','f57dfc','ffa7fd'],
 ['8e2709','c33901','ed5400','ff8a00','ffbb38','ffca58'],
 ['064617','05811a','2cbb01','72d90a','c1ff4e','aded58'],
 ['6a071c','ac0407','c80505','fb230b','ff512a','ff6555'],
 ['790643','b00769','e9028b','ff2cb1','ff8dd8','fc97e9']]
def paint(ob,sign):
 me=ob.data;n=len(me.vertices)
 v=np.empty(n*3,'f');me.vertices.foreach_get('co',v);v=v.reshape(-1,3).astype(float)*1000
 g=np.empty(n,'i');me.attributes['Elemento'].data.foreach_get('value',g)
 ca=me.color_attributes['Pintura'];cl=np.zeros(n*4,'f');ca.data.foreach_get('color',cl);cl=cl.reshape(-1,4)
 ruv=np.zeros((n,3),'f');sidev=ruv.copy();upv=ruv.copy()
 def fill(mask,c):
  cl[mask,:3]=linear(c);cl[mask,3]=1.
 mask=g==16;p=v[mask].copy();p[:,2]*=sign
 pts=[tree.find(point) for point in p]
 ids=np.array([k for _,k,_ in pts]);dist=np.array([d for _,_,d in pts]);idx=profile[ids]
 print('Belt max deviation',dist.max());assert dist.max()<.001
 x,y,z=p.T;a=np.arctan2(x,-y)
 # Keep the machined contour and replace the dark upper return with honey through amber.
 if sign>0:
  c=grad(idx,0,'742f0b',3,'853405',4,'a34204',6,'be5704',7,'cd6a00',8,'da8001',10,'e59100',13,'ed9e00',15,'e79700',16,'ffb900',17,'ffe463',18,'ffdb36',19,'f5a100',20,'df8100',21,'d37200',22,'d77a01',23,'c96b02',24,'ba5801',25,'9b3d04',26,'642018')
 else:
  c=grad(idx,0,'562414',3,'782706',4,'9f4301',6,'d57600',8,'ffda42',9,'fda505',10,'ea8d02',13,'db7301',15,'ca6001',17,'b55c00',18,'a74d00',20,'914002',22,'74320c',25,'461320')
 light=.5+.5*np.cos(4*a+.94)
 c*=(.82+.18*light[:,None])
 c+=curve(np.sin(a+.31),0,.23)[:,None]*[10,16,9]*easy(3,9,idx)[:,None]
 c+=curve(np.sin(a-.91),0,.165)[:,None]*[28,31,11]*easy(4,9,idx)[:,None]
 c+=curve(idx,17 if sign>0 else 8,.83)[:,None]*(.31+.69*curve(np.sin(a+.44),0,.31))[:,None]*[48,54,73]
 c*=np.where(abs(z)<2,.66,1.)[:,None]
 sel=idx<=25;fill(np.flatnonzero(mask)[sel],c[sel])
 # Glass and machined inner chamfer. Radii in the tangent plane, heights along each local axis.
 for j in range(7):
  mask=g==(1+j+(7 if sign<0 else 0))
  az=j*pi/3;lat=sign*(pi/2 if j==6 else math.radians(42.2))
  axis=np.array([sin(az)*cos(lat),-cos(az)*cos(lat),sin(lat)])
  side=np.array([cos(az),sin(az),0.]);up=np.cross(axis,side)
  p=v[mask];u,t,h=p@side,p@up,p@axis
  old=np.hypot(u,t)
  r=np.interp(old,[0,111.5,116,134,143.5,154],[0,99,104,123,134,147])
  # Recover individual loops from the existing, shared 160-sided setting.
  r=np.where(old>111.2,np.round(r,1),r)
  angles=np.arctan2(t,u)
  radius=108.5
  sag=73.5
  apex=536.0
  rc=(radius**2+sag**2)/(2*sag)
  R=r*radius/99
  H=apex-rc+np.sqrt(np.maximum(0,rc*rc-R*R))
  # edge, contact groove, bevel, silver lip, outward slope, sidewall and warm reflected foot
  for oldr,newr,d in [(99.9,108.9,461.6),(101,109.8,461.15),(102,111.05,461.5),(103.3,112.3,463.15),(104.6,116.75,470.35),(106,118.4,472.15),(108,120.25,473.12),(111,122.15,473.51),(118,131.8,472.45),(121,134.8,471.87),(123,136.55,471.05),(124.5,138.25,469.25),(127,140.4,466.3),(130,142.65,462.85),(132.5,144.15,459.65),(133.6,144.6,457.2)]:
   which=np.isclose(r,oldr,atol=.026)
   assert which.sum()==160,(oldr,which.sum())
   R[which]=newr;H[which]=d
  # Original scan uses two loops at the same radius down the wall.
  H=np.where(r>=134,h,H);R=np.where(r>=134,old,R)
  R=np.where(r==134,144.62+(h-448)*.016,R)
  R=np.where(r==134.3,144.42,R)
  scale=R/np.maximum(old,.000001)
  uu=u*scale;tt=t*scale
  v[mask]=uu[:,None]*side+tt[:,None]*up+H[:,None]*axis
  x=uu/radius;z=tt/radius
  ruv[mask]=np.column_stack((x,z,np.full(len(x),1 if j==6 and sign==1 else 0)))
  sidev[mask]=side;upv[mask]=up
  color=([0,1,2,6,4,5,3] if sign==1 else [4,6,5,2,0,1,3])[j]
  dark,shadow,mid,lit,hot,bounce=pal[color]
  # Saturated glass volume with inner refraction under an arched strip light
  dist=R/radius
  f=np.sin(az) if j!=6 else 0.
  px=-.155-.31*f
  py=.295 if j!=6 else -.19
  if sign<0:py=.43
  k=.778-.63*dist**2+.40*(px*x+py*z)-.086*dist**3
  k+=.185*curve(np.hypot(x-px,z-py),0,.49)
  c=grad(k,-.02,dark,.19,shadow, .45,mid,.75,lit,1.05,hot)
  b=.15+.12*f
  outer=np.hypot(x+b,z-.225)
  k=curve(outer,1.04,.066)*easy(.08,.7,-z+.54*x-.27*f)
  # Broaden the returned reflection in the rounded edge.
  if j==6:
   k=curve(np.hypot(x+.24,z+.19),1.046,.067)*easy(.1,.72,x-.29*z)
  c=mix(c,rgb(bounce),(.68 if j==6 else .56)*k)
  c+=curve(outer,1.09,.125)[:,None]*[6,4,4]
  if j==6:c+=curve(np.hypot(x+.11,z+.04),.705,.155)[:,None]*[6,10,3]*easy(-.2,.8,z)[:,None]
  c+=curve(dist,.90,.043)[:,None]*[9,8,8]
  c=mix(c,rgb(dark),.81*easy(.895,1,dist))
  c+=curve(dist,.965,.017)[:,None]*[15,11,6]
  # A colored inner wall sits below the cool silver face.
  light=.5+.5*np.sin(angles-.67+.34*f)
  inner=mix(rgb(shadow),rgb(dark),light)
  inner=mix(inner,rgb('885038'),.22)
  wall=mix(inner,mix(rgb('ffdda4'),rgb('b0897c'),light),.31)
  shade=mix(rgb('6e5466'),rgb('594363'),light)
  c=np.where((r==99.9)[:,None],inner*.73,c)
  c=np.where((r==101)[:,None],shade*.72,c)
  c=np.where((r==102)[:,None],inner*.80,c)
  c=np.where((r==103.3)[:,None],wall*.85,c)
  c=np.where((r==104.6)[:,None],wall*1.04,c)
  c=np.where((r==106)[:,None],mix(wall,rgb('ddd1cf'),.47),c)
  dim=grad(r,108,'e3dbed',111,'b6b2cd',118,'8783ac',121,'9490b7',123,'aaa7c6',124.5,'6c6a94',127,'7e7da8',130,'a7a7c5',132.5,'a19fc0',133.6,'8c8ab0',134,'77769d')
  bright=grad(r,108,'f7f4ff',111,'ebedff',118,'b6b9e3',121,'bdbdea',123,'e4e5fd',124.5,'a8abd6',127,'a4a6d0',130,'9696bc',132.5,'8788ad',133.6,'7d7aa2',134,'635e88')
  silver=mix(dim,bright,light)
  soft=(.5+.5*np.sin(angles-.94+.42*f))**6
  silver+=soft[:,None]*[22,23,21]
  silver+=curve(r,129.5,3.8)[:,None]*(1-light)[:,None]**2*[8,9,11]
  silver+=curve(np.sin(angles+.42),.06,.37)[:,None]*[12,12,8]
  silver-=curve(np.sin(angles-1.3),0,.45)[:,None]*[9,8,2]
  c=np.where((r>=108)[:,None],silver,c)
  c=np.where((r==134)[:,None],mix(rgb('414061'),rgb('8585a4'),easy(442,456,h)),c)
  seat=grad(r,134.3,'332149',135,'281738',136.5,'251339',138,'301342',140,'3e1e63',142,'572d78',144,'9655ae',146,'643681')
  c=np.where((r>=134.3)[:,None],mix(seat,(np.maximum(0,cl[mask,:3])**(1/2.2))*255,easy(142,147,r)),c)
  fill(mask,c)
 for name,values in [('Reflexos',ruv),('Horizontal da gema',sidev),('Vertical da gema',upv)]:
  data=me.attributes.get(name) or me.attributes.new(name,'FLOAT_VECTOR','POINT')
  data.data.foreach_set('vector',values.ravel())
 me.vertices.foreach_set('co',(v*.001).astype('f').ravel())
 ca.data.foreach_set('color',cl.ravel());me.update()
for obj,sign in [(upper,1),(lower,-1)]:paint(obj,sign)
dz=.536-upper.location.z
for ob in s.objects:ob.location.z+=dz
s.cursor.location=upper.location
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':area.spaces.active.region_3d.view_location=upper.location
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('previa.blend'),relative_remap=False,copy=True)
s.render.filepath=os.path.abspath('teste.png')
s.render.resolution_x=s.render.resolution_y=860;s.cycles.samples=7
bpy.ops.render.render(write_still=True)




