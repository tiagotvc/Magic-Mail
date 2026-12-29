import bpy,os,math,sys
from mathutils import Vector
s=bpy.context.scene
cam=s.camera
upper=bpy.data.objects['magic orb 3d model']
lower=bpy.data.objects['magic orb 3d model | Inferior']
def render(name,px,scale=1.17,dy=0,dx=0,ang=0,samples=10):
 cam.location=upper.location+Vector((dx,-math.cos(math.radians(23.8))*4+dy,math.sin(math.radians(23.8))*4))
 cam.data.ortho_scale=scale
 upper.rotation_euler.z=lower.rotation_euler.z=math.radians(ang)
 s.render.resolution_x=s.render.resolution_y=px;s.cycles.samples=samples
 s.render.filepath=os.path.abspath(name+'.png');bpy.ops.render.render(write_still=True)
render('medalhao',880,.65,dy=-.459,samples=12)
render('peca',112,samples=12)
if 'extra' in sys.argv:render('amarela',640,.365,dy=.365)
if 'all' in sys.argv:
 render('jogo',1280,samples=14)
 render('angulo-direito',840,ang=-37,samples=8)
 render('angulo-esquerdo',840,ang=40,samples=8)
 render('verso',840,ang=180,samples=8)


