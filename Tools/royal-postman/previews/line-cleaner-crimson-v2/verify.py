from export import layouts, root, Image, ff, frame
from PIL import ImageChops, ImageStat
from zipfile import ZipFile, ZIP_DEFLATED
import subprocess

def delta(a,b):
    return sum(ImageStat.Stat(ImageChops.difference(a,b)).mean)

zipname=root/'Line-Cleaner-Unity.zip'
with ZipFile(zipname,'w',compression=ZIP_DEFLATED) as z:
    z.write(root/'LEIA-ME.md','LEIA-ME.md')
    z.write(root/'CrimsonLineSprite.cs','CrimsonPreview/CrimsonLineSprite.cs')
    for style,vertical in layouts:
        key=style+('-V' if vertical else '-H')
        path=root/('atlas-'+key+'.png')
        atlas=Image.open(path)
        assert atlas.size==(2048,2048) and atlas.mode=='RGBA'
        poses=[]
        for i in range(64):
            x,y=(i%8)*256,(i//8)*256
            img=atlas.crop((x,y,x+256,y+256))
            a,b,c,d=img.getbbox()
            assert min(a,b,256-c,256-d)>0
            poses.append(img)
        diffs=[delta(poses[i-1],poses[i]) for i in range(64)]
        assert min(diffs)>0 and diffs[0]<1.2*max(diffs[1:])
        assert delta(poses[0],frame(style,vertical,1.,256,3))<.02
        print(key,'wrap vs min/max',*[round(s,3) for s in (diffs[0],min(diffs),max(diffs))])
        z.write(path,'CrimsonPreview/Resources/CrimsonLine/'+path.name)
        z.write(root/(key+'.png'),'PNG/'+key+'.png')
with ZipFile(zipname) as z:
    assert z.testzip() is None
video=root/'Line-Cleaner.mp4'
assert ff.count_frames_and_secs(str(video))[0]==192
assert Image.open(root/'Line-Cleaner.gif').n_frames==64
print('PASS')
