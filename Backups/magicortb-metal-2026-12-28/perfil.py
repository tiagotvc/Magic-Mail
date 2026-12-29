from pathlib import Path
import os,sys
sys.path.insert(0,os.path.join(os.environ['TEMP'],'Magicortb-20261228-0854','lib'))
import numpy as np
from scipy import ndimage
from math import pi
sn,cs=np.sin,np.cos
src=Path('../magicortb-2026-12-28/edit.py').read_text(encoding='utf-8-sig')
exec(src[src.index('def ease'):src.index('def mix')])
exec(src[src.index('def vec'):src.index('def circle')])
exec(src[src.index('J=96'):src.index('def belt(sgn)')])
belt=eval(src.split('for rad,wide,depth,dark,light,mat in ')[1].split(']:')[0]+']')
groove=eval(src.split('for rad,wide,dep,dark,light in ')[1].split(']:')[0]+']')
points=[]
for i,(rad,wide,depth,*_) in enumerate(belt):
 S,Zb=position(rad,wide,0)
 if wide==0 and depth>450:Zb=np.maximum(Zb,(depth-450)*.029)
 p=beltmap(S,Zb,depth)
 if i==0:p[:,1]+=2*(1-ease(100,184,abs(S)))
 points.append(p)
for rad,wide,dep,*_ in groove:
 S,Zb=position(rad,wide,0)
 theta=(S/490)*(1+.062*(1-ease(125,410,abs(S))))
 rr=np.sqrt((460+dep)**2-Zb**2)
 p=vec(sn(theta)*rr,-cs(theta)*rr,Zb)
 points.append(p)
points=np.array(points)
print(points.shape)
np.savez('curvas',orig=points,depth=[row[2] for row in belt])

