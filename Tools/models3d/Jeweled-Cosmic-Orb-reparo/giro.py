from preview import render,root,tmp,math
import imageio_ffmpeg as ff
import subprocess
# Same source triangles, colour masks and opposing Z curves as the Blender scene.
# The first 144 frames are the loop. After that, demonstrate each pivot on its own.
size=640
path=root/'Giro_Meshy.mp4'
writer=ff.write_frames(str(path),(size,size),fps=30,codec='libx264',pix_fmt_in='rgba',pix_fmt_out='yuv420p',quality=None,output_params=['-crf','14','-threads','4','-movflags','+faststart'])
writer.send(None)
from PIL import Image
bg=Image.new('RGBA',(size,size),'#192649')
for i in range(288):
    if i<144: top=math.tau*i/144;bottom=-top
    else:
        h=(i-144)%72/72.
        angle=math.pi*(h-math.sin(math.tau*h)/math.tau)
        top=angle if i<216 else math.pi
        bottom=0 if i<216 else -angle
    sprite=render(t=top,b=bottom,size=size)
    out=Image.alpha_composite(bg,sprite)
    if i in (0,35,165,233):out.save(tmp/('OrbTeste%d.png'%i))
    writer.send(out.tobytes())
    if not i%48: print(i,flush=True)
writer.close()
print(ff.count_frames_and_secs(str(path)))
