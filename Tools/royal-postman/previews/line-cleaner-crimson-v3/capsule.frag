#version 330
// Procedural 3D turntable. Axis X, camera on Z. Profile in units of half model length.
in vec2 uv;
out vec4 pixel;
uniform float cycle;
uniform float yaw, focal, offset, extentX;
vec3 tilt(vec3 p,float a){
    float c=cos(a),s=sin(a);
    return vec3(c*p.x+s*p.z,p.y,-s*p.x+c*p.z);
}
uniform int vertical, liquid;
// 30 percent shorter glass. Each fixed-width cap moves in by 30% of the half gap.
const float glassScale = .70;
const float capOffset = .303*(1.-glassScale);
const float pi=3.14159265, tau=6.28318531;
#define S smoothstep
#define sat(x) clamp(x,0.,1.)
float sq(float x){return x*x;}
float g(float x){return exp(-x*x);}
float band(float x,float w,float b){return 1.-S(w-b,w+b,abs(x));}
float box(vec2 p,vec2 size,float r){
    vec2 d=abs(p)-size+r;
    return length(max(d,0.))+min(max(d.x,d.y),0.)-r;
}
vec2 toScreen(vec2 p){return vertical==1?vec2(-p.y,p.x):p;}
vec2 toModel(vec2 p){return vertical==1?vec2(p.y,-p.x):p;}
vec3 screen(vec3 p){
    p=tilt(p,yaw);
    return vec3(toScreen(p.xy),p.z);
}
vec2 pick(vec2 a, vec2 b){return a.x<b.x?a:b;}
vec2 object(vec3 pos){
    float x=abs(pos.x)+capOffset, r=length(pos.yz);
    vec2 q=vec2(x,r);
    vec2 d=vec2(max(r-.531,x-.409),0.);
    // Gold collar, gasket and polished violet rotor, stepped down to a silver button.
    d=pick(d,vec2(box(q-vec2(.424,.295),vec2(.121,.35-.018*sq((x-.42)/.14)),.046),1.));
    d=pick(d,vec2(box(q-vec2(.55,.25),vec2(.046,.347),.023),2.));
    d=pick(d,vec2(box(q-vec2(.617,.25),vec2(.075,.355-.018*(x-.56)/.125),.036),3.));
    d=pick(d,vec2(box(q-vec2(.725,.214),vec2(.097,.333-.029*(x-.68)/.135),.055),4.));
    d=pick(d,vec2(box(q-vec2(.84,.158),vec2(.09,.245-.027*(x-.81)/.115),.069),5.));
    d=pick(d,vec2(box(q-vec2(.92,.09),vec2(.082,.137),.054),6.));
    return d;
}
vec3 normalAt(vec3 p){
    vec2 e=vec2(.0004,0.);
    return normalize(vec3(object(p+e.xyy).x-object(p-e.xyy).x,object(p+e.yxy).x-object(p-e.yxy).x,object(p+e.yyx).x-object(p-e.yyx).x));
}
float turn(){return cycle*tau;}
float phase(vec3 p){return atan(p.y,p.z)+sign(p.x)*turn();}
float cell(float angle,float n){return mod(angle+pi/n,tau/n)-pi/n;}
float lens(vec3 p){return box(vec2(abs(p.x)-.616,cell(phase(p),4.)*.595),vec2(.037,.135),.035);}
float panel(vec3 p,float id){
    float a=phase(p);
    return abs(cell(a+.53+1.8*(abs(p.x)-.75),6.))*(id<4.5?.53:.39);
}
vec3 ramp(vec3 a,vec3 b,vec3 c,float v){return mix(mix(a,b,S(-.14,.5,v)),c,S(.46,1.,v));}
vec3 material(vec3 p,vec3 n,vec3 v,float id){
    p.x+=sign(p.x)*capOffset;
    float x=abs(p.x), l=lens(p), seam=panel(p,id);
    bool gold=id==1., silver=id==6., lamp=id==3., shell=id==4.||id==5.;
    vec3 tangent=vec3(0.,normalize(p.zy)*vec2(1.,-1.));
    if(lamp){
        vec2 h=vec2(x-.616,cell(phase(p),4.)*.595);
        vec2 side=normalize(vec2(h.x,h.y-clamp(h.y,-.098,.098))+1e-6);
        vec3 dir=vec3(sign(p.x)*side.x,0,0)+tangent*side.y;
        n=normalize(n+dir*(.43*g((l+.005)/.008)-.67*g((l-.014)/.008)));
    }else if(shell){
        float dir=sign(cell(phase(p)+.53+1.8*(x-.75),6.));
        n=normalize(n-(tangent+vec3(sign(p.x)*.78,0,0))*dir*.39*g((seam-.012)/.009));
    }
    n=screen(n);v=screen(v);
    vec3 key=normalize(vec3(-.45,.85,.55));
    float ndl=dot(n,key), ndv=sat(dot(n,v)), rim=pow(1.-ndv,2.);
    vec3 refl=reflect(-v,n);
    float h=dot(n,normalize(key+v));
    float val=.215+.65*ndl+.10*n.y;
    vec3 c=ramp(vec3(.118,.033,.292),vec3(.384,.115,.692),vec3(.69,.353,.94),val);
    if(lamp)c*=vec3(1.09,1.16,1.05);
    if(id==5.)c*=vec3(.92,.9,.97);
    if(gold)c=ramp(vec3(.56,.159,.012),vec3(.984,.537,.045),vec3(1.,.836,.23),val);
    if(silver)c=ramp(vec3(.17,.21,.41),vec3(.55,.75,.91),vec3(.89,.99,1.),val);
    float ao=1.;
    if(!gold){
        float edge=lamp?.545:(id==4.?.691:(id==5.?.82:.93));
        ao=1.-.59*exp(-max(0.,x-edge)*24.);
        if(shell)ao*=1.-.38*g(seam/.008);
        if(lamp)ao*=.26+.74*S(.005,.025,l);
    }
    if(id==2.)c=vec3(.14,.045,.25);
    c*=ao;
    float broad=pow(max(0.,h),13.);
    float spot=pow(max(0.,h),118.);
    float strip=g((refl.y-.76)/.098)*S(-.7,.42,refl.z)*(.85-.27*refl.x);
    float edgeLight=S(.4,.98,refl.x)*g((refl.y-.36)/.52);
    float bounce=g((refl.y+.80)/.18)*(1.-S(-.72,-.1,n.y));
    c+=vec3(.12,.096,.14)*broad;
    c+=vec3(.47,.59,.66)*spot;
    c+=(gold?vec3(.12,.21,.33):vec3(.21,.18,.31))*strip;
    c+=vec3(.24,.20,.30)*edgeLight;
    c+=(gold?vec3(.38,.24,.035):vec3(.21,.065,.18))*bounce;
    c+=rim*(gold?vec3(.42,.38,.13):vec3(.35,.20,.43));
    if(gold){
        float lip=abs(x-.424);
        float mapped=vertical==1?-(p.y/.65):(p.y/.65);
        float reflected=vertical==1?-.48:.43;
        float f=mapped-reflected;
        c*=1.-.25*S(.094,.117,lip);
        c.gb*=1.-.15*S(.04,.87,mapped);
        c.gb*=1.-.115*g((lip-.06)/.034);
        c=mix(c,vec3(1.,.97,.70),.54*g((lip-.093)/.005)*(.45+.55*ndv));
        c+=vec3(.17,.17,.21)*g((lip-.07)/.008)*(.5+.5*n.y);
        c+=vec3(.3,.24,.32)*g(f/.16)*band(x-.415,.083,.009);
        c+=vec3(.47,.54,.58)*g((f-.055)/.032)*band(x-.415,.071,.009);
        c+=vec3(.22,.14,.03)*g((mapped+.75)/.064);
        c*=1.-.19*g((mapped+.46)/.21)*S(-.16, .6,n.z);
        c+=vec3(.18,.13,.018)*g((mapped+.7)/.23);
        c+=vec3(.16,.063,.0)*g((x-.302)/.028);
    }
    float pulse=.86+.14*cos(2.*turn());
    if(lamp){
        vec3 cyan=mix(vec3(.0,.68,.95),vec3(.73,1.,1.),S(.0,.025,-l));
        c=mix(c,cyan*(.72+.28*pulse),1.-S(-.002,.002,l));
    }
    if(id>0.&&id<5.)c+=vec3(.035,.47,.65)*pulse*exp(-abs(l)*29.)*S(.05,.62,p.z/.6);
    if(lamp)c=mix(c,vec3(.84,1.,1.),.57*g((x-.609)/.012)*S(.002,.022,-l));
    return c;
}

// Clear cylinder. Fresnel rim, reflected environment, curved inner wall and contents.
float hash(float n){return fract(sin(n*71.73)*3414.13);}
float opacity=1.;
vec3 tube(vec3 p){
    float x=p.x/glassScale,y=p.y/.531,u=abs(y),a=turn(),d=abs(x)/.308;
    vec2 s=toScreen(p.xy);
    vec2 extent=abs(toScreen(vec2(.309*glassScale,.531)));
    vec2 q=s/extent;
    float height=q.y, width=q.x;
    
    float wall=pow(sat(d),7.);
    vec3 glass=ramp(vec3(.14,.075,.29),vec3(.306,.34,.64),vec3(.53,.80,.96),.47+.50*height);
    glass+=vec3(.25,.28,.29)*g((u-.87)/.061);
    glass=mix(glass,vec3(.64,.24,.30),wall*.66);
    vec3 c=glass;
    if(liquid==1){
        float wave=.405+.058*sin(a*2.+width*3.4)+.028*cos(a*3.-width*4.1)+.09*pow(width,6.);
        float f=height-wave;
        float back=wave+.14*sqrt(max(0.,1.-width*width))+.024*sin(width*4.-a*2.);
        vec3 ruby=ramp(vec3(.47,.001,.076),vec3(.96,.007,.099),vec3(1.,.46,.31),.33+.55*height+.21*cos(width*2.7));
        ruby+=vec3(.62,.125,.014)*g((height+.64+.11*cos(3.*width+a*2.))/.24);
        ruby+=vec3(.24,.08,.04)*g((height+.35-.13*sin(width*4.-a*2.))/.06)*(.5+.5*sin(width*4.+a));
        float ribbon=height+.21+.17*sin(width*3.+a*2.+height*3.)+.093*cos(width*4.-height*6.-a);
        ruby+=vec3(.31,.125,.024)*g(ribbon/.144)+vec3(.14,.115,.049)*g((ribbon+.10)/.026);
        ruby+=vec3(.16,.18,.058)*g((height+.82+.09*sin(width*4.+a))/.05);
        ruby*=1.-.26*pow(abs(width),3.);
        ruby+=vec3(.4,.21,.14)*g((width-.82)/.061);
        ruby=mix(ruby,vec3(1.,.46,.40),S(-.02,.025,f));
        ruby+=vec3(.21,.43,.39)*g(f/.025);
        ruby+=vec3(.05,.27,.26)*g((height-back)/.027);
        // Bubbles rise vertically for either direction of play.
        for(int i=0;i<11;i++){
            float j=float(i)+1.;
            float age=fract(cycle*(1.+floor(hash(j)*2.))+hash(j*6.));
            float bx=.74*(fract(j*.618)*2.-1.)+.055*sin(age*6.28+4.*j);
            float by=mix(-.93,.38,age);
            vec2 b=s-vec2(bx,by)*extent;
            float size=(.010+.038*pow(hash(j*7.),2.))*(.66+.34*age);
            float z=length(b)/size;
            float fade=S(.0,.16,age)*(1.-S(.89,1.,age));
            ruby+=fade*(vec3(.09,.24,.18)*g((z-.88)/.155)+vec3(.42,.72,.67)*g(length(b/size-vec2(-.31,.50))/.29)-vec3(.15,.05,.025)*g(z/.62));
        }
        opacity=1.-.38*S(back+.004,back+.055,height)*(1.-S(.78,.96,u))*(1.-wall);
        c=mix(glass,ruby,(1.-S(back,back+.014,height))*(1.-S(.87,.938,u)));
    }else{
        float pulse=.50+.5*cos(a*2.);
        float r=.487+.022*pulse+.012*cos(x*9.-a*2.);
        float b=y/r;
        vec3 red=ramp(vec3(.61,.001,.079),vec3(1.,.009,.071),vec3(1.,.22,.16),1.-abs(b));
        float swirl=y-.12*sin(8.*x-a*2.)+.046*sin(13.*x+a);
        red+=vec3(.21,.40,.31)*g(swirl/.09)+vec3(.2,.38,.40)*g(swirl/.036);
        red+=vec3(.18,.23,.12)*g((y+.23*sin(8.*x-a*2.))/.025);
        red+=vec3(.26,.08,.11)*g((y+.23*sin(8.*x-a*2.))/.073);
        red+=vec3(.17,.29,.13)*g((b-.87)/.085);
        red+=vec3(.13,.15,.07)*g((b+.86)/.072);
        glass=mix(glass,vec3(.86,.015,.15),.93*g((u-r)/.15));
        opacity=1.-.28*S(.61,.8,u)*(1.-S(.8,.94,u))*(1.-wall);
        c=mix(glass,red,1.-S(.976,1.03,abs(b)));
        c+=vec3(.36,.21,.14)*pulse*g(u/.43);
        c+=vec3(.4,.16,.085)*g((u-r)/.017);
        c+=vec3(.35,.19,.18)*g((d-.836)/.036)*g(u/.59);
        for(int i=0;i<10;i++) {
            float k=float(i)+1.;
            float age=fract(cycle*(1.+mod(k,2.))+k*.618);
            vec2 delta=vec2(p.x-.52*glassScale*(age-.5),p.y-.18*sin(13.*k+age*3.));
            c+=vec3(.96,.69,.46)*g(length(delta)/(.004+.008*hash(k)))*sin(pi*age);
        }
    }
    c*=1.-.44*wall;
    c+=vec3(.27,.12,.05)*g((d-.90)/.025);
    // Fixed softbox highlights on the air/glass boundary.
    float tilt=(vertical==1?.55:.314)+.09*x-.54*x*x;
    float refl=band(y-tilt,.092,.035)*band(x+.046,.204,.033);
    float shine=g((y-tilt)/.15)*g((x+.09)/.21);
    float rim=g((u-.967)/.028);
    c=mix(c,vec3(.96,1.,1.),sat(.28*refl+.22*shine+.61*rim+.42*g((y+.79)/.044)));
    c+=vec3(.36,.42,.42)*g((y-tilt-.057)/.02)*band(x+.10,.122,.045);
    c+=vec3(.26,.32,.38)*g((y+.59+.08*x)/.17)*g((x-.17)/.083);
    c+=vec3(.49,.54,.52)*g((y-tilt-.048)/.061)*g((x+.17)/.044);
    c+=vec3(.35,.29,.26)*g((u-.877)/.016);
    opacity=mix(opacity,1.,S(.55,1.,c.g));
    c+=vec3(.34,.38,.48)*g((y-.727-.045*x)/.023)*band(x-.008,.173,.06);
    return c;
}
void main(){
    vec2 coord=toModel(uv)*extentX+vec2(offset,0.);
    vec3 ray=tilt(normalize(vec3(coord,-focal)),-yaw);
    vec3 p=tilt(vec3(coord*(1.-1.15/focal),1.15),-yaw);
    for(int i=0;i<124;i++){
        float dist=object(p).x;
        if(dist<.00007||p.z< -1.1)break;
        p+=ray*dist*.84;
    }
    if(object(p).x>.00012){pixel=vec4(0);return;}
    vec3 n=normalAt(p);
    float id=object(p).y;
    vec3 c=id==0.?tube(p):material(p,n,-ray,id);
    pixel=vec4(sat(c),opacity);
}
