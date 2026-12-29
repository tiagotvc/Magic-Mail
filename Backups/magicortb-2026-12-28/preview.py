import bpy,math,os,sys
from mathutils import Vector
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=3;s.cycles.max_bounces=1;s.cycles.use_denoising=True
s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.render.film_transparent=False
s.world.use_nodes=True
bg=s.world.node_tree.nodes.get("Background")
bg.inputs[0].default_value=(.043,.047,.058,1);bg.inputs[1].default_value=1
light=bpy.data.objects['Light'];light.data.energy=0
cam=s.camera
cam.data.type='ORTHO'
orb=bpy.data.objects['magic orb 3d model'];center=orb.location.copy()
def look(p,o=center):
 p.rotation_euler=(o-p.location).to_track_quat('-Z','Y').to_euler()
def areaLight(pos,power,size,color):
 bpy.ops.object.light_add(type='AREA',location=center+Vector(pos));ob=bpy.context.object
 ob.data.energy=power;ob.data.size=size;ob.data.shape='DISK';ob.data.color=color;look(ob)
areaLight((-1.6,-1.75,2.2),18,1.6,(1,.96,.99))
areaLight((2.3,-1.2,.4),8,2.2,(.81,.83,1))
areaLight((.6,2,1.9),16,1.6,(.85,.85,1))
areaLight((-.5,1,-2.8),8,2.1,(1,.58,.39))
def preview(name,a,b,px=660,zoom=1.22,offset=(0,0,0)):
 cam.data.ortho_scale=zoom
 a,b=math.radians(a),math.radians(b)
 org=center+Vector(offset)
 cam.location=org+Vector((math.sin(a)*math.cos(b),-math.cos(a)*math.cos(b),math.sin(b)))*4
 look(cam,org);s.render.resolution_x=px;s.render.resolution_y=px
 s.render.filepath=os.path.abspath(name+'.png')
 bpy.ops.render.render(write_still=True)
preview('frente',0,4,840)
if 'all' in sys.argv:
 preview('costas',180,0)
 preview('lado',90,8)
 preview('topo',0,89.999)
 preview('baixo',0,-89.999)
 preview('detalhe',0,30,680,.48,(0,-.345,.282))
 orb.rotation_euler.z=math.radians(68)
 preview('giro',34,-3)

