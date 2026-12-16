from PIL import Image
from pathlib import Path
import tempfile, zipfile,numpy as np, json
root=Path(__file__).resolve().parent
imgs=sorted((Path(tempfile.gettempdir())/'MM-Orb-Cristal-1614'/'giro').glob('orb????.png'))
assert len(imgs)==144
y,x=np.ogrid[-320:320,-320:320]
inside=(x*x+y*y)<215**2
stats=[]
with zipfile.ZipFile(root/'LightBall_Cristal_PNG.zip','w',compression=zipfile.ZIP_STORED) as z:
    for i,item in enumerate(imgs,1):
        assert item.stem=='orb%04d'%i
        a=np.asarray(Image.open(item))
        assert a.shape==(640,640,4)
        assert a[0,0,3]==0
        stats.append(int((a[:,:,3][inside]<255).sum()))
        z.write(item,item.name)
with zipfile.ZipFile(root/'LightBall_Cristal_PNG.zip') as z:assert not z.testzip()
print(len(imgs),'frames, highest interior transparent pixel count',max(stats))
(root/'loop.json').write_text(json.dumps(dict(fps=30,frames=len(imgs),duration=4.8,canvas=[640,640],interior_radius=215,interior_nonopaque_max=max(stats)),indent=2))
