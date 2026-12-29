import bpy,bmesh,math,numpy as np,sys,os
from mathutils import Vector,Quaternion
from mathutils.bvhtree import BVHTree
data=np.load('edit.npz')
ob=bpy.data.objects['magic orb 3d model'];m=ob.data
base=m.materials[0];tex=bpy.data.images['magic_orb_3d_model_basecolor']
# Keep the imported material and all original packed maps available for editing
base.use_fake_user=True
s=bpy.context.scene
s.view_settings.view_transform='Standard'
s.view_settings.look='None'
def linear(c):
 a=np.array(c)/255
 return np.where(a<.04045,a/12.92,((a+.055)/1.055)**2.4)
def rgb(hex):return tuple(linear(list(bytes.fromhex(hex))))+(1.,)
def paint(i,label):
 ma=bpy.data.materials.new(label);ma.use_nodes=True
 nt=ma.node_tree;nodes=nt.nodes;link=nt.links.new
 def node(kind,x,y):
  n=nodes.new(kind);n.location=x,y;return n
 bs=nodes.get('Principled BSDF');bs.location=(550,330)
 nodes.get('Material Output').location=(860,315)
 col=node('ShaderNodeVertexColor',-240,550);col.layer_name='Pintura';out=col.outputs[0]
 if i>=3:
  img=node('ShaderNodeTexImage',-1060,225);img.image=tex;img.label='Tripo | pintura frontal original';src=img.outputs[0]
  if i>4:
   # Recolour the original UV paint while retaining its highlight mask and shading.
   sep=node('ShaderNodeSeparateColor',-740,240);link(src,sep.inputs[0])
   ramp=node('ShaderNodeValToRGB',-505,250);link(sep.outputs[1],ramp.inputs[0])
   cols=[
    ('120e8d','103bdc','007dff','00b4ff','36e1ff'),
    ('550a85','8205ba','bc0aed','dd40ff','f590ff'),
    ('962100','db3500','ff6501','ff9710','ffcf4b'),
    ('0e4800','187300','48bd01','79e109','c1ff41'),
    ('700009','ae000a','f3120a','ff3720','ff8261'),
    ('6f0047','9b005a','df0085','ff29b5','ff80dd')][i-5]
   cr=ramp.color_ramp;cr.interpolation='B_SPLINE'
   for j,(t,c) in enumerate(zip([0,.22,.48,.79,1],cols)):
    e=cr.elements[0] if j==0 else cr.elements[-1] if j==4 else cr.elements.new(t)
    e.color=rgb(c)
   hi=node('ShaderNodeMath',-470,-90);hi.operation='POWER';hi.inputs[1].default_value=.65;link(sep.outputs[2],hi.inputs[0])
   glow=node('ShaderNodeMixRGB',-134,170);glow.inputs[2].default_value=(1,.99,.96,1)
   link(hi.outputs[0],glow.inputs[0]);link(ramp.outputs[0],glow.inputs[1]);src=glow.outputs[0]
  blend=node('ShaderNodeMixRGB',290,375);blend.label='Pintura original e acabamento das bordas'
  link(col.outputs[1],blend.inputs[0]);link(out,blend.inputs[1]);link(src,blend.inputs[2]);out=blend.outputs[0]
 link(out,bs.inputs['Base Color']);link(out,bs.inputs['Emission Color'])
 bs.inputs['Emission Strength'].default_value=.80 if i!=3 else .97
 bs.inputs['Metallic'].default_value=[.15,.44,.48,.1][min(i,3)]
 bs.inputs['Roughness'].default_value=[.39,.28,.28,.35,.235][min(i,4)]
 bs.inputs['Specular IOR Level'].default_value=.23 if i in (1,2) else .16
 bs.inputs['Coat Weight'].default_value=.06 if i>=4 else .025
 bs.inputs['Coat Roughness'].default_value=.23
 ma.diffuse_color=rgb(['763a9a','ffac0a','d0c9e3','ffbb15','ffdf09','00b6ff','b601f6','ff7e00','66dd08','f81608','fd0c95'][i])
 return ma
m.materials.clear()
for i,title in enumerate(['Esmalte violeta','Ouro','Prata','Raio original','Amarela original','Azul','Violeta','Laranja','Verde','Vermelha','Rosa']):
 m.materials.append(paint(i,title))
# Retain original object, mesh datablock, scene, camera and light
m.clear_geometry()
for a in list(m.attributes):
 if not a.is_required and a.name!='position':
  try:m.attributes.remove(a)
  except:pass
pos=data['v'];tri=data['f'];n=len(tri)
m.vertices.add(len(pos));m.vertices.foreach_set('co',pos.ravel())
m.loops.add(n*3);m.loops.foreach_set('vertex_index',tri.astype(np.int32).ravel())
m.polygons.add(n);m.polygons.foreach_set('loop_start',np.arange(n,dtype=np.int32)*3)
m.polygons.foreach_set('material_index',data['m'].astype(np.int32))
m.update(calc_edges=True)
layer=m.uv_layers.new(name='UVMap');layer.data.foreach_set('uv',data['uv'].ravel())
ca=m.color_attributes.new(name='Pintura',type='FLOAT_COLOR',domain='POINT')
ca.data.foreach_set('color',np.c_[linear(data['color']),data['weight']].astype('f').ravel())
gr=m.attributes.new('Elemento','INT','POINT');gr.data.foreach_set('value',data['group'].astype(np.int32))
m.update()
print('Mesh',m.name,len(m.vertices),len(m.polygons),m.attributes.keys(),flush=True)
ob.location=(.000031,-.000366,.51592);ob.rotation_euler=(0,0,0);ob.scale=(1,1,1)
ob['Parte']='Superior | 6 + 1';ob['Giro']='Eixo Z local. Origem no meio do raio.'
low=ob.copy();low.data=m.copy();ob.users_collection[0].objects.link(low);low.name='magic orb 3d model | Inferior';low['Parte']='Inferior | 6 + 1'
def cut(obj,sgn):
 mesh=obj.data
 bm=bmesh.new();bm.from_mesh(mesh)
 print('input non manifold',sum(not e.is_manifold for e in bm.edges),flush=True)
 bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],dist=1.e-8,plane_co=(0,0,sgn*.00112),plane_no=(0,0,sgn),clear_inner=True)
 ed=[e for e in bm.edges if e.is_boundary]
 caps=bmesh.ops.holes_fill(bm,edges=ed,sides=0)['faces']
 print('cut opening',len(ed),'caps',len(caps),'residual',sum(not e.is_manifold for e in bm.edges),flush=True)
 for face in caps:face.material_index=0
 bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
 if bm.calc_volume(signed=True)<0:bmesh.ops.reverse_faces(bm,faces=bm.faces[:])
 print('volume',bm.calc_volume(signed=True),'manifold',sum(not x.is_manifold for x in bm.verts))
 bm.to_mesh(mesh);bm.free()
 mesh.polygons.foreach_set('use_smooth',np.ones(len(mesh.polygons),bool))
 for p in mesh.polygons:
  if len(p.vertices)>10:p.use_smooth=False
 mesh.update()
 print('attributes',mesh.attributes.keys(),flush=True)
cut(ob,1);cut(low,-1)
for obj in (ob,low):
 a=obj.data.attributes['Elemento'];groups=np.zeros(len(a.data),np.int32);a.data.foreach_get('value',groups)
 for g in sorted(set(groups)):
  name='Casco' if g==0 else 'Raio' if g==15 else 'Aro dourado' if g==16 else 'Polo' if g in (7,14) else 'Gema %02d'%((g-1)%7+1)
  obj.vertex_groups.new(name=name).add(np.flatnonzero(groups==g).tolist(),1.0,'REPLACE')
for o in s.objects:o.select_set(False)
bpy.context.view_layer.objects.active=ob
s.cursor.location=ob.location
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type!='VIEW_3D':continue
  space=area.spaces.active
  space.region_3d.view_rotation=Quaternion((1,0,0),math.radians(83))
  space.region_3d.view_location=ob.location
  space.region_3d.view_distance=1.84
  space.region_3d.view_perspective='ORTHO'
  space.overlay.show_overlays=False;space.show_region_ui=False
  space.shading.type='MATERIAL';space.shading.studio_light='studio.exr'
  space.shading.studiolight_intensity=.5
  space.shading.studiolight_background_alpha=0.
s.render.engine='CYCLES'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('revisao.blend'),relative_remap=False,copy=True)

