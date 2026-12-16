from pathlib import Path
import imageio_ffmpeg as ff
import tempfile, subprocess,json
from zipfile import ZipFile, ZIP_DEFLATED
from PIL import Image, ImageChops, ImageStat

root=Path(__file__).resolve().parent
seq=Path(tempfile.gettempdir())/'magic-mail-joias-141226'
def encode(*args):
    subprocess.run([ff.get_ffmpeg_exe(),'-loglevel','error','-y','-threads','4',*map(str,args)],check=True,cwd=root)
def text(content,px,cx,cy,ink):
    return "drawtext=fontfile=../../../Assets/RoyalAves/Fonts/LilitaOne-Regular.ttf:text='"+content+f"':fontsize={px}:fontcolor={ink}:shadowcolor=0x0c133d:shadowy=3:x={cx}-tw/2:y={cy}-th/2"
def bg(dim,cx,cy):
    return f"gradients=s={dim}:c0=0x304e92:c1=0x101637:x0={cx}:y0={cy}:x1=0:y1=0:speed=0.00001:type=radial:r=30,format=rgba"
encode('-f','lavfi','-i',bg('1400x840',700,375),'-i','Meshy.png','-i','Light_Ball.png','-filter_complex',
    "[1:v]scale=650:650:flags=lanczos[left];[2:v]scale=650:650:flags=lanczos[right];"
    "[0:v][left]overlay=25:140:format=rgb[a];[a][right]overlay=725:140:format=rgb,"+
    text('MAGIC MAIL     /     LIGHT BALL',27,700,47,'0x9edcff')+','+
    text('Original do Meshy',47,350,121,'0xfff3d0')+','+
    text('Modelo corrigido',47,1050,121,'0xfff3d0')+
    ',drawbox=x=699:y=87:w=2:h=680:color=0x50659b:t=fill,format=rgb24',
    '-frames:v','1','Antes_e_depois.png')
encode('-f','lavfi','-i',bg('800x800',400,344),'-framerate','30','-start_number','1','-i',seq/'frame-%04d.png',
       '-filter_complex','[0:v][1:v]overlay=40:40:format=rgb:shortest=1,format=yuv420p',
       '-frames:v','144','-c:v','libx264','-preset','fast','-threads','5','-crf','14',seq/'once.mp4')
encode('-stream_loop','1','-i',seq/'once.mp4','-c','copy','-movflags','+faststart','Light_Ball.mp4')
encode('-i',seq/'once.mp4','-filter_complex','scale=440:440:flags=lanczos,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=bayer:bayer_scale=3','-loop','0','Light_Ball.gif')
assert ff.count_frames_and_secs(str(root/'Light_Ball.mp4'))[0]==288
def diff(a,b): return sum(ImageStat.Stat(ImageChops.difference(a,b)).mean)
for name in ('topo','base'):
    encode('-framerate','30','-start_number','1','-i',seq/(name+'-%04d.png'),'-vf','format=rgba,tile=12x12','-frames:v','1',seq/(name+'.png'))
    with Image.open(seq/(name+'.png')) as atlas:
        assert atlas.size==(1920,1920) and atlas.mode=='RGBA'
        frames=[atlas.crop((160*(k%12),160*(k//12),160*(k%12+1),160*(k//12+1))) for k in range(144)]
        for frame in frames:assert frame.getbbox() is not None
        diffs=[diff(frames[k],frames[k-1]) for k in range(144)]
        print(name,min(diffs),max(diffs),diffs[0],frames[0].getbbox())
        assert min(diffs)>.25 and diffs[0]<1.25*max(diffs[1:])
with Image.open(seq/'centro.png') as x:
    print('centro',x.getbbox())
    assert x.size==(160,160)
with ZipFile(root/'Light_Ball_2D.zip','w',compression=ZIP_DEFLATED) as z:
    for f in ('topo.png','base.png','centro.png'):z.write(seq/f,f)
    z.write(root/'Light_Ball.png','Light_Ball.png')
    z.writestr('LEIA-ME.txt',"""Magic Mail | Light Ball
Duas folhas RGBA com 12 colunas e 12 linhas de 160 x 160 px.
A ordem dos quadros vai da esquerda para a direita, de cima para baixo.
Cada folha tem uma volta de 144 quadros a 30 fps (4,8 s).
Use os mesmos pivôs no centro e a mesma escala para os três sprites.
Desenhe topo e base primeiro e o centro fixo por cima, sem rotação.
Os giros opostos já estão nos quadros. Use dois relógios independentes.
Para mudar o sentido de uma parte, percorra seus quadros em ordem inversa.
No Unity, use NPOT None, Max Size 2048 ou maior, alpha e sem mipmaps.
A imagem Light_Ball.png é um ícone de alta resolução.
""")
print('PASS')
