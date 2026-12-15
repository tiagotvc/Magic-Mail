"""Build the comparison reel, contact sheet, and transparent 8x8 atlases."""
from render import root, frame
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import imageio_ffmpeg as ff
import math, subprocess, sys

assets=root.parents[3]/'Assets'
art=assets/'Royal Postman Art'/'Base pieces'
font=assets/'RoyalAves'/'Fonts'/'LilitaOne-Regular.ttf'
W,H=1440,1000
N=64
variants=['liquido','nucleo']
layouts=[(name,v) for name in variants for v in (False,True)]
L=Image.Resampling.LANCZOS

def put(scene,img,cx,cy,w,shadow=0):
    h=round(img.height*w/img.width)
    img=img.resize((w,h),L)
    pos=(cx-w//2,cy-h//2)
    if shadow:
        shade=Image.new('RGBA',(w,h),(10,9,52,0))
        shade.putalpha(img.getchannel('A').point(lambda a: int(a*.43)))
        pad=4*shadow
        layer=Image.new('RGBA',(w+2*pad,h+2*pad))
        layer.alpha_composite(shade,(pad,pad))
        scene.alpha_composite(layer.filter(ImageFilter.GaussianBlur(shadow)),(pos[0]-pad,pos[1]-pad+shadow))
    scene.alpha_composite(img,pos)

def base_scene():
    bg=Image.new("RGBA",(W,H),"#132048")
    d=ImageDraw.Draw(bg)
    for y in range(H):
        f=math.exp(-((y-325)/390)**2)
        d.line((0,y,W,y),fill=(int(16+17*f),int(23+37*f),int(61+59*f)))
    def label(x,y,txt,px,fill):
        f=ImageFont.truetype(str(font),px)
        d.text((x,y+4),txt,font=f,fill='#0c1740',anchor='mm')
        d.text((x,y),txt,font=f,fill=fill,anchor='mm')
    label(720,48,"MAGIC MAIL    /    LINE CLEANER",27,"#95dfff")
    d.line((720,112,720,919),fill='#485994',width=2)
    icons={s[0]:Image.open(art/(s+'.png')).convert("RGBA") for s in ('red','blue','green','orange','yellow')}
    for cx,title in zip((374,1066),('L\u00edquido rubi','N\u00facleo de energia')):
        label(cx,119,title,56,"#fff3cf")
        x0,y0=cx-294,646
        for margin,color in [(9,'#101636'),(6,'#c5782d'),(4,'#ffdb86'),(1,'#835735'),(0,'#c2d6ee')]:
            d.rounded_rectangle((x0-margin,y0-margin,x0+588+margin,y0+252+margin),radius=16+margin,fill=color)
        for j,row in enumerate(['obrgyob','gyHobVr','brgyrbg']):
            for i,ch in enumerate(row):
                x,y=x0+84*i,y0+j*84
                d.rounded_rectangle((x+1,y+1,x+82,y+82),radius=7,fill='#afc9e7' if (i+j)%2==0 else '#b5cfeb')
                if ch in icons:
                    put(bg,icons[ch],x+42,y+42,66,2)
    return bg

def scene(base,frames):
    out=base.copy()
    for idx,cx in enumerate([374,1066]):
        put(out,frames[idx],cx,383,614,14)
        for v in [0,1]:
            put(out,frames[2+2*idx+v],cx+(-84 if not v else 168),772,72,2)
    return out.convert("RGB")

def main():
    base=base_scene()
    test='--test' in sys.argv
    if not test:
        sheets={k:Image.new("RGBA",(2048,2048)) for k in layouts}
        video=ff.write_frames(str(root/'comparacao.mp4'),(W,H),fps=30,codec="libx264",pix_fmt_out='yuv420p',quality=None,macro_block_size=1,output_params=['-crf','14','-preset','fast','-movflags','+faststart'])
        video.send(None)
        proof=Image.new('RGBA',(1120,560),'#abc8ec')
    for k in range(N):
        t=k/N
        hi=[frame(name,False,t,640,3) for name in variants]
        small=[frame(name,v,t,256,3) for name,v in layouts]
        pic=scene(base,hi+small)
        if k==0:
            pic.save(root/'comparacao.png')
            if test: return
        if k%4==0: print(k,flush=True)
        for idx,key in enumerate(layouts):
            sheets[key].paste(small[idx],(256*(k%8),256*(k//8)))
            if k%2==0 and k<16:
                put(proof,small[idx],70+140*(k//2),70+140*idx,132)
        video.send(pic.tobytes())
    video.close()
    proof.save(root/'giro.png')
    for (name,v),img in sheets.items():
        img.save(root/('atlas-'+name+('-V' if v else '-H')+'.png'))
    exe=ff.get_ffmpeg_exe()
    def encode(*args):
        subprocess.run([exe,'-loglevel','error','-y',*args],check=True)
    one=root/'comparacao.mp4'
    encode('-stream_loop','2','-i',str(one),'-c','copy','-movflags','+faststart',str(root/'Line-Cleaner.mp4'))
    one.unlink()
    encode('-i',str(root/'Line-Cleaner.mp4'),'-frames:v','64','-filter_complex',
        'scale=864:600:flags=lanczos,split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=bayer:bayer_scale=3',
        '-loop','0',str(root/'Line-Cleaner.gif'))
if __name__=='__main__': main()
