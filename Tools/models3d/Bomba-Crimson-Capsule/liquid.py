# One analytic liquid surface compiled to Blender nodes and to HLSL.
import bpy
from pathlib import Path
def liquid():
    code=['// Generated from liquid.py. Gamma colour, normalized cylindrical coordinates.',
          'float3 RubyTube(float x, float v, float phase, float level, float press) {']
    tree=bpy.data.node_groups.new('Rubi | Vidro e liquido','ShaderNodeTree')
    def port(key,typ='Float',out=False):
        tree.interface.new_socket(name=key,in_out='OUTPUT' if out else 'INPUT',socket_type='NodeSocket'+typ)
    for name in ['x','v','phase','level','press']:port(name)
    port('Cor','Vector',True)
    nodes=tree.nodes
    start=nodes.new('NodeGroupInput')
    end=nodes.new('NodeGroupOutput')
    positions={}
    class V:
        def __init__(self,t,s,layer=0,vec=False):self.t=t;self.s=s;self.layer=layer;self.vec=vec
        def __add__(self,b):return op('ADD',self,b)
        def __sub__(self,b):return op('SUBTRACT',self,b)
        def __mul__(self,b):return op('MULTIPLY',self,b)
        __radd__=__add__
        __rmul__=__mul__
        def __rsub__(self,b):return op('SUBTRACT',b,self)
        def __neg__(self):return self*(-1.)
    def var(a):
        if isinstance(a,V):return a
        if isinstance(a,tuple):return V('float3('+','.join(str(float(i)) for i in a)+')',a,0,True)
        return V(str(float(a)),float(a))
    names=dict(ADD='+',SUBTRACT='-',MULTIPLY='*',ABSOLUTE='abs',EXPONENT='exp',SINE='sin',SQRT='sqrt',MAXIMUM='max',MINIMUM='min',FRACT='frac',FLOOR='floor')
    def op(k,a,b=None):
        a,b=var(a),var(b if b is not None else 0)
        vec=a.vec or b.vec
        q=nodes.new('ShaderNodeVectorMath' if vec else 'ShaderNodeMath')
        q.operation=k;q.hide=True
        for i,n in enumerate([a,b]):
            if isinstance(n.s,bpy.types.NodeSocket):tree.links.new(n.s,q.inputs[i])
            else:q.inputs[i].default_value=(n.s,)*3 if vec and not n.vec else n.s
        layer=1+max(a.layer,b.layer)
        j=positions.get(layer,0)
        positions[layer]=j+1
        q.location=(layer*168,-j*53)
        sym=names[k]
        expr=a.t+sym+'('+b.t+')' if len(sym)==1 else sym+'('+a.t+(','+b.t if k in ('MAXIMUM','MINIMUM') else '')+')'
        key='l'+str(len(code))
        code.append('    '+('float3 ' if vec else 'float ')+key+' = '+expr+';')
        return V(key,q.outputs[0],layer,vec)
    x,v,P,level,press=[V(s.name,s) for s in start.outputs[:5]]
    def sin(a):return op('SINE',a)
    def sat(a):return op('MINIMUM',1.,op('MAXIMUM',0.,a))
    def g(a,w):return op('EXPONENT',(a*a)*(-1./(w*w)))
    def mix(a,b,k):return a*(1.-k)+b*k
    def S(a,lo,hi):
        k=sat((a-lo)*(1./(hi-lo)))
        return k*k*(3.-2.*k)
    def sq(a):return a*a
    def sqrt(a):return op('SQRT',op('MAXIMUM',a,.000001))
    def frac(a):return op('FRACT',a)
    u=op('ABSOLUTE',x)
    t=P*6.283185307
    depth=sqrt(1.-x*x)
    wave=level+(.044+press*.036)*sin(5.6*x+t)+.018*sin(9.4*x-2.*t)+.054*sq(x*x)
    d=v-wave
    # Narrow, luminous surface and the back of the liquid visible through the glass.
    back=d-.132*depth-.024*sin(5.*x-t)
    glass=mix((.245,.22,.51),(.69,.91,1.),S(v,.67,1.03))
    glass=glass*(.73+.27*depth)
    glass=glass+(.42,.13,.11)*g(back,.085)
    red=mix((.45,.001,.069),(.99,.011,.083),.21+.669*depth)
    red=red*(.64+.34*S(v,.96,.23))
    swirl=.053*sin(6.*x+2.*t+v*4.)+.08*sin(x*3.-t+v*2.)
    red=red+(.21,.069,.018)*g(v-.255+swirl,.133)
    red=red+(.21,.129,.059)*g(v-.158+swirl,.036)
    red=red+(.25,.158,.055)*g(v-.069-.025*sin(5.*x+t),.055)
    red=red+(.25,.115,.071)*g(d+.11,.20)
    red=red+(.22,.075,.025)*g(d+.061,.023)
    red=red+(.275,.093,.025)*press
    top=mix((.94,.045,.106),(1.,.50,.39),S(d,-.05,.153))
    top=top+(.19,.27,.22)*g(back,.012)
    c=mix(glass,top,S(back,.014,-.008))
    c=mix(c,red,S(d,.006,-.005))
    c=c+(.38,.58,.53)*g(d,.012)+(.32,.128,.108)*g(d,.036)
    # Curved bubble walls, a small glint and a warm crescent. Three independent
    # upward streams. Use a periodic cell index so the loop closes exactly.
    for j,(nx,ny,rate,amp) in enumerate([(2.,1.43,1.,1.),(3.5,2.45,2.,.77),(6.2,3.2,3.,.45)]):
        a=x*nx+(.61*j+.168)*1.3+.078*sin(6.*v+t*(1.+j))
        b=v*ny-P*rate+.313*j
        i=op('FLOOR',a)
        off=sin(i*4.73+1.9*j)
        b=b+.399*off
        dx=(frac(a)-.5-.166*off)*(1./nx)
        dy=(frac(b)-.5)*(1.13/ny)
        size=(.070 if j==0 else (.034 if j==1 else .014))
        # Inverse radius can vary with column and with ascent.
        scale=(1.17+.43*sin(i*8.5+j*1.67)+.28*sin(t+i*3.))*(1./size)
        bx=dx*scale;by=dy*scale
        radius=sqrt(sq(bx)+sq(by))
        fade=S(d,.009,-.042)*S(v,.016,.112)*S(u,.97,.824)*amp
        c=c*(1.-.18*fade*g(radius,.83))
        c=c+(.46,.26,.195)*(g(radius-.88,.139 if j<2 else .34)*fade)
        c=c+(.47,.32,.29)*(g(radius-.78,.226)*S(by,0.,-.66)*fade)
        c=c+(1.,.88,.86)*(op('EXPONENT',-13.*(sq(bx+.306)+sq(by-.42)))*fade)
    # Rolled edges and fixed reflections in camera space.
    c=c*(1.-.42*S(u,.765,.98))*(1.-.39*S(v,.91,1.))
    c=mix(c,(.67,.85,1.),.39*S(u,.905,.996))
    c=c+(.37,.53,.59)*g(u-.95,.019)+(.4,.33,.35)*g(u-.989,.008)
    c=c+(.6,.25,.13)*g(u-.815,.023)*g(v-.29,.25)
    c=c+(.4,.51,.57)*g(v-.955,.022)
    h=v-.844+.068*x*x-.007*x
    soft=g(x+.535,.302)*g(h,.144)
    stripe=g(x+.646,.084)*S(v,.54,.71)*S(v,.989,.90)
    strip=g(h,.036)*S(x,-.809,-.672)*S(x,.227,.045)
    sheen=soft*.36+stripe*.34+strip*.64
    sheen=sheen+g(x-.758,.056)*g(v-.472,.355)*.32
    c=mix(c,(.99,1.,1.),sat(sheen))
    c=c+(.91,.926,1.)*g(x+.59,.069)*g(h,.064)
    c=c+(.54,.55,.6)*g(h-.015,.014)*g(x+.25,.254)
    c=c+(.59,.55,.52)*g(x+.738,.021)*g(v-.516,.245)
    c=c+(.43,.38,.42)*g(x-.722,.021)*g(v-.352,.165)
    c=c+(.68,.45,.37)*g(v-.052,.016)*g(x-.36,.37)
    tree.links.new(c.s,end.inputs[0])
    start.location=(-245,0)
    end.location=(c.layer*168+280,0)
    code+=['    return saturate('+c.t+');','}']
    (Path(__file__).resolve().parent/'RubyTube.cginc').write_text('\n'.join(code)+'\n')
    return tree
