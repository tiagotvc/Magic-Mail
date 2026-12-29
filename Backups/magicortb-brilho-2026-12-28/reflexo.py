# Shared analytic camera-aware cartoon reflection in tangent space
def glossgroup():
 tree=bpy.data.node_groups.new('Vidro | Reflexos de estudio','ShaderNodeTree')
 nodes=tree.nodes;link=tree.links.new
 for name in ['Brilho','Luz difusa','Borda']:
  tree.interface.new_socket(name=name,in_out='OUTPUT',socket_type='NodeSocketFloat')
 slots={}
 def new(tp,X,caption=''):
  n=nodes.new(('' if tp=='GroupOutput' else 'Shader')+'Node'+tp)
  n.location=(X*170,-slots.get(X,0)*185);slots[X]=slots.get(X,0)+1
  if caption:n.label=caption
  return n
 def con(x,socket):
  if isinstance(x,(float,int)):socket.default_value=x
  else:link(x,socket)
 def mathNode(op,a,b=0):
  col=int(max([q.node.location.x/170 for q in (a,b) if not isinstance(q,(float,int))]+[0]))+1
  m=new('Math',col);m.operation=op
  con(a,m.inputs[0]);con(b,m.inputs[1]);return m.outputs[0]
 def add(a,b):return mathNode('ADD',a,b)
 def sub(a,b):return mathNode('SUBTRACT',a,b)
 def mul(a,b):return mathNode('MULTIPLY',a,b)
 def sq(a):return mul(a,a)
 def small(a,b):return mathNode('MINIMUM',a,b)
 def large(a,b):return mathNode('MAXIMUM',a,b)
 def smooth(a,start,end):
  n=new('MapRange',int(a.node.location.x/170)+1);n.interpolation_type='SMOOTHSTEP';n.clamp=True
  con(a,n.inputs[0]);con(start,n.inputs[1]);con(end,n.inputs[2]);return n.outputs[0]
 def attr(name):
  nd=new('Attribute',0,name);nd.attribute_name=name;return nd.outputs['Vector']
 def dot(a,b):
  nd=new('VectorMath',2);nd.operation='DOT_PRODUCT'
  con(a,nd.inputs[0]);con(b,nd.inputs[1]);return nd.outputs['Value']
 geo=new('NewGeometry',0)
 tr=new('VectorTransform',1);tr.vector_type='VECTOR';tr.convert_from='WORLD';tr.convert_to='OBJECT'
 con(geo.outputs['Incoming'],tr.inputs[0])
 vx=dot(attr('Horizontal da gema'),tr.outputs[0]);vz=dot(attr('Vertical da gema'),tr.outputs[0])
 uv=new('SeparateXYZ',1)
 con(attr('Reflexos'),uv.inputs[0]);x,y,pole=uv.outputs
 # Shift and bank the glint to follow visible convex glass rather than the flat mounting plane
 side=smooth(sq(vx),.005,.57)
 head=mul(sub(1,side),.325)
 rear=mul(side,smooth(vz,.16,.55))
 cx=sub(mul(sub(.869,mul(rear,.068)),vx),head)
 cz=add(add(sub(.553,mul(side,.245)),mul(vz,.265)),mul(small(0,add(vz,.23)),.80))
 cz=sub(cz,add(mul(.049,pole),mul(.06,rear)))
 dx=sub(x,cx);dz=sub(y,cz)
 # lateral highlight axis inclines inward; the polar lens catches an oblique oval
 rx=add(cx,mul(.094,pole))
 rz=add(add(cz,mul(side,.185)),mul(1.05,pole))
 mag=mathNode('SQRT',add(sq(rx),sq(rz)))
 nx=mathNode('DIVIDE',rx,large(mag,.001));nz=mathNode('DIVIDE',rz,large(mag,.001))
 u=add(mul(dx,nx),mul(dz,nz));t=sub(mul(dz,nx),mul(dx,nz))
 # Soft pill-shaped reflection following the curvature of the glass
 radial=add(u,mul(sq(t),add(add(.29,mul(.64,sub(side,rear))),mul(.38,rear))))
 back=mul(side,smooth(vz,.21,.55))
 radial2=mul(sq(radial),add(add(75,mul(side,85)),mul(back,-13)))
 along2=mul(sq(t),add(sub(14.3,mul(side,2.75)),mul(pole,3.2)))
 box=sub(side,rear)
 ratio=add(add(mul(radial2,sub(1,mul(box,.81))),mul(sq(radial2),mul(.81,box))),add(mul(along2,sub(1,mul(.78,box))),mul(sq(along2),mul(.78,box))))
 highlight=smooth(ratio,1.19,.68)
 # the small secondary reflection is independently oriented and offset
 dotu=add(u,.025);dott=sub(t,sub(.447,mul(.034,pole)))
 scatter=smooth(add(mul(sq(dotu),225),mul(sq(dott),100)),1.35,.43)
 shine=large(mul(highlight,sub(.68,mul(side,.387))),mul(scatter,sub(.51,mul(.462,side))))
 halo=smooth(add(radial2,along2),4.65,.42)
 fade=smooth(add(sq(x),sq(y)),.96,.72)
 # gentle return through the translucent lower edge
 shine=mul(shine,fade)
 out=new('GroupOutput',int(shine.node.location.x/170)+2)
 con(shine,out.inputs[0]);con(mul(halo,fade),out.inputs[1]);con(fade,out.inputs[2])
 return tree
group=glossgroup()
def gem(mat,col):
 nt=mat.node_tree;nodes=nt.nodes;nodes.clear();link=nt.links.new
 def nd(tp,x,y):
  n=nodes.new(('' if tp=='GroupOutput' else 'Shader')+'Node'+tp);n.location=x,y;return n
 vc=nd('VertexColor',-950,30);vc.layer_name='Pintura'
 gloss=nd('Group',-986,420);gloss.node_tree=group
 layer=nd('LayerWeight',-980,-230)
 fres=nd('MapRange',-720,-200);fres.interpolation_type='SMOOTHSTEP'
 fres.inputs[1].default_value=.58;fres.inputs[2].default_value=.92;link(layer.outputs['Facing'],fres.inputs[0])
 edge=nd('MixRGB',-474,-55);edge.inputs[2].default_value=(*linear(rgb(col)),1)
 link(vc.outputs[0],edge.inputs[1]);link(fres.outputs[0],edge.inputs[0])
 a=nd('Math',-720,250);a.operation='MULTIPLY';a.inputs[1].default_value=.043;link(gloss.outputs[1],a.inputs[0])
 halo=nd('MixRGB',-245,110);link(a.outputs[0],halo.inputs[0]);link(edge.outputs[0],halo.inputs[1]);halo.inputs[2].default_value=(1,.91,.82,1)
 glint=nd('MixRGB',-45,320);link(gloss.outputs[0],glint.inputs[0]);link(halo.outputs[0],glint.inputs[1]);glint.inputs[2].default_value=(1,.98,.91,1)
 bs=nd('BsdfPrincipled',195,300);out=nd('OutputMaterial',514,310);link(bs.outputs[0],out.inputs[0])
 for k in ['Base Color','Emission Color']:link(glint.outputs[0],bs.inputs[k])
 for k,value in [('Emission Strength',.79),('Metallic',.27),('Specular IOR Level',.18),('Roughness',.285),('Coat Weight',.09),('Coat Roughness',.275)]:bs.inputs[k].default_value=value







