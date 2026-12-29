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
 if name=='superior':s.render.resolution_y=756
 s.render.filepath=os.path.abspath(name+'.png');bpy.ops.render.render(write_still=True)
if 'finais' in sys.argv:
 render('jogo',1190,samples=14)
 render('superior',1000,1.13,dy=.49,samples=12)
 render('amarela',600,.365,dy=.365,samples=10)
 render('lateral',780,ang=53,samples=10)
 render('peca',112,samples=12)
 sys.exit(0)
if 'cima' in sys.argv:
 render('superior',1100,1.145,dy=.505,samples=15)
 render('lateral',680,1.17,ang=53,samples=9)
 render('vermelha',490,.405,dy=.54,dx=-.302,samples=10)
 sys.exit(0)
render('medalhao',880,.65,dy=-.459,samples=12)
render('peca',112,samples=12)
if 'extra' in sys.argv:render('amarela',640,.365,dy=.365)
if 'all' in sys.argv:
 render('jogo',1280,samples=14)
 render('angulo-direito',840,ang=-37,samples=8)
 render('angulo-esquerdo',840,ang=40,samples=8)
 render('verso',840,ang=180,samples=8)





