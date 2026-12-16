import bpy,math,sys
from mathutils import Matrix
from pathlib import Path
root=Path(__file__).resolve().parent
sc=bpy.context.scene
cam=sc.camera
angle,elev,az=map(math.radians,(18,31,11))
cam.location=(7*math.sin(az),-7*math.cos(az),7*math.tan(elev))
cam.rotation_euler=((-cam.location).to_track_quat('-Z','Y').to_matrix() @ Matrix.Rotation(angle,3,'Z')).to_euler()
cam.data.ortho_scale=2.43
cam.location+=cam.rotation_euler.to_matrix() @ __import__('mathutils').Vector((-.037,-.085,0))
# Compensate camera roll when calculating the tube's horizontal coordinate.
tree=bpy.data.materials['Tubo | Rubi'].node_tree
G=tree.nodes['Liquido']
normal=G.inputs['x'].links[0].from_node.inputs[0].links[0].from_socket
dot=tree.nodes.new('ShaderNodeVectorMath')
dot.location=(-570,420)
dot.operation='DOT_PRODUCT'
dot.inputs[1].default_value=(math.cos(angle),-math.sin(angle),0.)
tree.links.new(normal,dot.inputs[0])
tree.links.new(dot.outputs[1],G.inputs['x'])
# Counter-tilt the free surface so the fluid pools toward the low side.
level=tree.nodes.new('ShaderNodeMath')
level.operation='MULTIPLY_ADD'
level.location=(-517,-332)
level.inputs[1].default_value=.268
level.inputs[2].default_value=.609
tree.links.new(dot.outputs[1],level.inputs[0])
tree.links.new(level.outputs[0],G.inputs['level'])
sc.render.resolution_x=sc.render.resolution_y=900
sc.render.engine='CYCLES'
sc.cycles.device='CPU'
sc.cycles.samples=5
sc.cycles.use_denoising=False
sc.cycles.use_adaptive_sampling=False
sc.cycles.max_bounces=0
sc.frame_set(1)

import tempfile
tmp=Path(tempfile.gettempdir())/'MM-Crimson-Capsule'/'tilt'
tmp.mkdir(parents=True,exist_ok=True)
mesh=bpy.data.objects['Mesh_0'].data
mesh.shape_keys.animation_data_clear()
bot=mesh.shape_keys.key_blocks['Botao']
def render(name):
    sc.render.filepath=str(tmp/(name+'.png'))
    bpy.ops.render.render(write_still=True)
sc.render.use_border=True;sc.render.use_crop_to_border=True
sc.render.border_min_x=360.1/900;sc.render.border_max_x=720.1/900
sc.render.border_min_y=612.1/900;sc.render.border_max_y=1.
sc.cycles.samples=12
for i in range(8):
    bot.value=i/7
    render('click%d'%i)
sc.render.use_border=False
bot.value=0.
for i,mat in enumerate(mesh.materials):
    nt=mat.node_tree
    e=nt.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value=(i,i,i,1.)
    nt.links.new(e.outputs[0],nt.nodes['Material Output'].inputs[0])
sc.view_settings.view_transform='Raw'
sc.render.dither_intensity=0.
sc.cycles.samples=5
render('tube')
