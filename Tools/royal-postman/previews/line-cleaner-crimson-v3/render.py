"""Offline sprite renderer. Requires moderngl, Pillow and imageio-ffmpeg."""
from pathlib import Path
import sys
import moderngl as gl
from PIL import Image

root = Path(__file__).resolve().parent
ctx = gl.create_standalone_context()
prog = ctx.program(vertex_shader="""#version 330
out vec2 uv;
void main(){
    uv=vec2(gl_VertexID==1?3.:-1., gl_VertexID==2?3.:-1.);
    gl_Position=vec4(uv,0,1);
}""",fragment_shader=(root/'capsule.frag').read_text())
quad = ctx.vertex_array(prog, [])
buffers = {}
def frame(variant, vertical, t, size, ss=2, angle=23., focal=4.1, offset=0., extent=1.085):
    res=size*ss
    if res not in buffers:
        buffers[res]=ctx.simple_framebuffer((res,res),components=4)
    buf=buffers[res]
    buf.use()
    prog['cycle']=t
    prog['yaw']=angle*0.017453292519943295
    prog['focal']=focal
    prog['offset']=offset
    prog['extentX']=extent
    prog['vertical']=int(vertical)
    prog['liquid']=int(variant=='liquido')
    quad.render(vertices=3)
    return Image.frombytes("RGBA",(res,res),buf.read(components=4),"raw","RGBA",0,-1).resize((size,size),Image.Resampling.LANCZOS)

if __name__=='__main__':
    for variant in ['liquido','nucleo']:
        for v in [False,True]:
            img=frame(variant,v,float(sys.argv[1]) if len(sys.argv)>1 else 0.,768)
            img.save(root/(variant+('-V' if v else '-H')+'.png'))
