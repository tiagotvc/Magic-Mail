def reflect(m):
 tree=m.node_tree;nodes=tree.nodes;link=tree.links.new
 attr=nodes.new('ShaderNodeAttribute');attr.attribute_name='Reflexos';attr.location=(-2480,-250)
 split=nodes.new('ShaderNodeSeparateXYZ');split.location=(-2230,-260);link(attr.outputs['Vector'],split.inputs[0])
 x,y,z=split.outputs
 def fn(op,a,b,col,row):
  n=nodes.new('ShaderNodeMath');n.operation=op;n.location=(-2000+col*167,-row*195-200);n.hide=True
  for i,v in enumerate((a,b)):
   if isinstance(v,(float,int)):n.inputs[i].default_value=v
   else:link(v,n.inputs[i])
  return n.outputs[0]
 yy=fn('MULTIPLY',y,y,0,0)
 angle=fn('MULTIPLY',yy,.60,1,0)
 dy=fn('SUBTRACT',x,.615,1,1)
 dx=fn('ADD',dy,angle,2,0)
 xx=fn('MULTIPLY',dx,dx,3,0)
 dx2=fn('MULTIPLY',xx,66,4,0)
 dy2=fn('MULTIPLY',yy,10.4,4,1)
 ratio=fn('ADD',dx2,dy2,5,0)
 big=fn('SUBTRACT',1.3,ratio,6,0)
 big=fn('MULTIPLY',big,1.75,7,0);big.node.use_clamp=True
 dx=fn('SUBTRACT',x,.52,1,3)
 dy=fn('SUBTRACT',y,.44,1,4)
 dd=fn('MULTIPLY',dx,dx,2,3);ff=fn('MULTIPLY',dy,dy,2,4)
 r=fn('ADD',dd,ff,3,3)
 dot=fn('SUBTRACT',.005,r,4,3)
 dot=fn('MULTIPLY',dot,430.,5,3);dot.node.use_clamp=True
 dot=fn('MULTIPLY',dot,.67,6,3)
 sheen=fn('MAXIMUM',big,dot,8,1)
 sheen=fn('MULTIPLY',sheen,z,9,1)
 bs=nodes.get('Principled BSDF')
 orig=bs.inputs['Base Color'].links[0].from_socket
 bs.location=(260,300);nodes.get('Material Output').location=(615,310)
 blend=nodes.new('ShaderNodeMixRGB');blend.location=(-35,85)
 link(sheen,blend.inputs[0]);link(orig,blend.inputs[1]);blend.inputs[2].default_value=(1,.976,.89,1)
 for k in ['Emission Color','Base Color']:link(blend.outputs[0],bs.inputs[k])
for ma in list(mats)[4:11]:reflect(ma)

