"""GPU turntable of the actual, original indexed mesh with the local colour correction."""
from pathlib import Path
import moderngl as gl, numpy as np, tempfile
from PIL import Image
import math,sys
tmp=Path(tempfile.gettempdir())
root=Path(__file__).resolve().parent
o=np.load(tmp/'orb_meshy_1412.npz');a=np.load(tmp/'orb_retouch1412.npz')
pos=a['co'];n=a['normal'];ao=a['ao'];typ=a['kind']
col=np.clip((o['col']+.055)/1.055,0,1)**2.4
mix=a['mask'][:,None]
base=col*(1.-mix)+mix*a['tone']
tri=np.load(tmp/'orb_faces1412.npy')
ctx=gl.create_standalone_context()
prg=ctx.program(vertex_shader="""#version 330
in vec3 p,normal,albedo;
in float occ,kind;
uniform float angle,az,elev;
out vec3 n,base;
out float shade,style,level;
mat3 rot(float a){return mat3(cos(a),sin(a),0,-sin(a),cos(a),0,0,0,1);}
void main(){
    float lat=radians(elev);
    mat3 view=mat3(1,0,0, 0,sin(lat),-cos(lat), 0,cos(lat),sin(lat))*rot(-radians(az)+angle);
    vec3 q=view*p;
    gl_Position=vec4(q.xy/1.12,-q.z*.8,1.);
    n=view*normal; base=albedo;shade=occ;style=kind;level=p.z;
}""",fragment_shader="""#version 330
in vec3 n,base; in float shade,style,level;
out vec4 color;
uniform int part;
float g(float q){return exp(-q*q);}
void main(){
    if(part==0 && abs(level)>.1195 || part==1 && level<.116 || part==2 && level>-.116)discard;
    vec3 m=normalize(n);
    vec3 key=normalize(vec3(-.45,.85,.55));
    float lam=dot(m,key), h=max(dot(m,normalize(key+vec3(0,0,1))),0.);
    float rim=pow(1.-abs(m.z),2.);
    float body=max(0.,1.-abs(style));
    float jewel=max(0.,1.-abs(style-2.));
    float metal=max(0.,1.-abs(style-1.));
    vec3 refl=reflect(vec3(0,0,-1),m);
    float strip=g((refl.y-.76)/.098)*smoothstep(-.7,.42,refl.z)*(.85-.27*refl.x);
    float edge=smoothstep(.4,.98,refl.x)*g((refl.y-.36)/.52);
    vec3 c=base*(.75+.43*lam);
    c+=vec3(.080,.020,.145)*body;
    c+=metal*vec3(.145,.028,-.081);
    c+=vec3(.088,.071,.123)*pow(h,15.);
    c+=vec3(.43,.51,.60)*pow(h,118.);
    c+=vec3(.14,.16,.26)*pow(max(0.,dot(m,normalize(vec3(.72,.49,.52)))),33.);
    c+=vec3(.9,.94,1.)*jewel*pow(max(0.,dot(m,normalize(vec3(-.35,.44,.835)))),155.);
    c+=vec3(.9,.94,1.)*jewel*pow(max(0.,dot(m,normalize(vec3(-.056,.53,.846)))),310.);
    c+=vec3(.23,.15,.11)*jewel*pow(max(0.,dot(m,normalize(vec3(.36,-.61,.71)))),24.);
    c+=vec3(.37,.32,.25)*metal*pow(max(0.,dot(m,normalize(vec3(-.41,0,.91)))),90.);
    c=mix(c,base*vec3(1.06,1.18,1.17),max(0.,1.-abs(style-3.)));
    color=vec4(clamp(c*shade,0.,1.),1.);
}""")
vbo=ctx.buffer(np.column_stack([pos,n,base,ao,typ]).astype('f'))
def vao(faces):
    return ctx.vertex_array(prg,[(vbo,'3f 3f 3f 1f 1f','p','normal','albedo','occ','kind')],ctx.buffer(faces.astype('i')))
z=pos[tri,2]
va=[vao(tri[(z.max(1)>-.121)&(z.min(1)<.121)]),vao(tri[z.max(1)>.115]),vao(tri[z.min(1)<-.115])]
ctx.enable(gl.DEPTH_TEST)
res=1200
buf=ctx.simple_framebuffer((res,res),components=4);buf.use()
def render(az=71,el=5.15,t=0,b=0,size=900):
    buf.clear(0,0,0,0,depth=1.)
    prg['az']=az;prg['elev']=el
    for i,obj in enumerate(va):
        prg['part']=i;prg['angle']=[0.,t,b][i]
        obj.render()
    pic=Image.frombytes('RGBA',(res,res),buf.read(components=4),'raw','RGBA',0,-1)
    return pic.resize((size,size),Image.Resampling.LANCZOS)
if __name__=='__main__':
    for j,(az,el) in enumerate([(71,5.15),(197,41),(123,-50)]):render(az,el).save(root/('teste%d.png'%j))
