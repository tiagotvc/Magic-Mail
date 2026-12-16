"""Local vertex correction on the Meshy geometry. No geometry generation."""
from inspect_geo import p,ns,norm,col,r,dist,idx,f,np
from pathlib import Path
from scipy.optimize import least_squares
from scipy.sparse import coo_matrix
from scipy.spatial import cKDTree
import json
root=Path(__file__).resolve().parent
tris=np.load(f/'orb_faces1412.npy')
def smoothstep(l,h,x):
    t=np.clip((x-l)/(h-l),0,1)
    return t*t*(3-2*t)
def proj(q,n):
    u=norm(np.cross(n,[1.,0,0]));v=np.cross(n,u)
    return np.column_stack([u,v,n])
def circle(xy):
    return least_squares(lambda s:np.linalg.norm(xy-s[:2],axis=1)-s[2],np.r_[np.median(xy,0),.145],loss='soft_l1',f_scale=.0025).x
def fit(q,rad,i):
    n=ns[i]
    cloud=q[(rad>(.872 if i%15==14 else .909))&(rad<np.percentile(rad,80))]
    e=np.linalg.eigh(np.cov(cloud.T))[1][:,0]
    if e@n<0:e=-e
    if i%15==14:e=n
    for attempt in range(3):
        basis=proj(q,e)
        local=q@basis
        xy=local[:,:2]
        h=local[:,2]
        depth=np.max(h)-h
        center=circle(xy[(depth>.030)&(depth<.044)])
        xy-=center[:2]
        d=np.linalg.norm(xy,axis=1)
        # Align to the original socket's broad shoulder, not to a spherical grid.
        isrim=(d>.166)&(d<.189)&(depth>.042)&(depth<.095)
        if attempt==2 or isrim.sum()<100:break
        design=np.column_stack([xy[isrim],d[isrim]-.17,np.ones(isrim.sum())])
        fit=least_squares(lambda params:design@params-depth[isrim],[0,0,.55,.06],loss='soft_l1',f_scale=.002)
        de=fit.x[:2]
        if np.linalg.norm(de)>.14:break
        e=norm(e+.85*basis[:,:2]@de)
    return d,depth,xy,basis,center
def report():
 for i in range(30):
    m=(idx==i)&(dist<.28)
    d,t,xy,b,c=fit(p[m],r[m],i)
    z=[]
    for delta in [(.020,.028),(.035,.043),(.044,.05)]:
        a=(t>delta[0])&(t<delta[1])
        z.extend(np.percentile(d[a],[10,50,90]))
    close=(d>.159)&(d<.164)
    z.extend(np.percentile(t[close],[2,15]))
    print(i, np.round(b[:,2],2),np.round(np.array(z)*1000).astype(int))
def run():
    # Color label follows each original cabochon. Only corrupted patches get significant replacement.
    hue=['violeta','ciano','ciano','ciano','rubi','ciano','ciano','ciano',
         'amarelo','rubi','amarelo','amarelo','violeta','violeta','ciano',
         'violeta','ciano','ciano','ciano','ciano','ciano','ciano','ciano',
         'amarelo','amarelo','rubi','ciano','amarelo','ciano','ciano']
    colors={'violeta':[.62,.18,.92],'amarelo':[.99,.636,.035],'rubi':[.96,.16,.09],'ciano':[.025,.673,.829]}
    tone=np.zeros_like(p)
    kind=np.zeros(len(p))
    mix=np.zeros(len(p))
    soften=np.zeros(len(p))
    contact=np.ones(len(p))
    qfit=p.copy()
    records=[]
    height=abs(p[:,2])
    # Surface reference only for finding the bottom edge of individual settings.
    surface=np.interp(height/r,[.12,.24,.32,.4,.48,.55,.63,.7,.76,.80,.845,.9,.96,1],
                      [.907,.907,.907,.906,.903,.901,.900,.897,.893,.889,.883,.877,.870,.871])
    raised=r-surface
    # The belt differs slightly above and below. Follow its original texture boundary.
    band=(height<.113)|((height<.129)&(col[:,0]>col[:,2]+.19))
    kind[band]=1
    tone[band]=[.867,.54,.148];mix[band]=.16
    slot=(height<.014)|((height<.021)&(col[:,1]>.713))
    kind[slot]=3;mix[slot]=.45;tone[slot]=[.9,1.,.766]
    tone[~band]=[.302,.135,.39]
    mix[~band]=.0
    # The gold belt is one continuous part. Fix only the texture leak along its edges.
    mix[band & (col[:,2]>.31) & ~slot]=.95
    mix[slot & (col[:,1]<.74)]=.93
    for i in range(30):
        m=np.where((idx==i)&(dist<.287))[0]
        d,t,xy,b,c=fit(p[m],r[m],i)
        refD=c[2]+.0105
        near=(d>.157)&(d<.168)
        crest=np.clip(np.percentile(t[near],8),.047,.062)
        offset=raised[m]
        # Delimit the glass at the original ridge. Fit each piece separately.
        ongem=(t<crest+.008)&(d<refD+.002)
        # Height-based confidence also catches circular edges with the wrong UV colour.
        ongem|=(t<crest-.005)&(d<refD+.008)
        ongem&=(t<crest+.004+np.clip((refD-d)*1.4,-.006,.011))
        # Preserve the individual footprint of the gold on the original purple paint.
        metalBase=(col[m,0]>.41)&(col[m,0]-col[m,2]>.16)
        goldmask=((metalBase&(d<.241)) | ((offset>.013)&(d<.217)) | ((t<crest+.024)&(d<.198)))&~ongem
        goldmask &= (height[m]>.139)
        body=(~goldmask)&(~ongem)
        # Constrained local straightening of existing rim ridges. The centre of each
        # stone, the body, and the original topology/UVs are never resampled.
        side=(d>.173)&(t>crest+.014)&(offset>.005)&(offset<.03)
        radius=np.clip(np.median(d[side]) if side.sum()>25 else .191,.182,.204)
        skirt=smoothstep(.169,.187,d)*smoothstep(.001,.011,offset)*(1-smoothstep(radius+.009,radius+.025,d))
        skirt*=smoothstep(crest+.004,crest+.026,t)
        direction=xy/np.maximum(d[:,None],1.e-5)
        radial=(direction@b[:,:2].T)*(np.clip(radius-d,-.010,.010)*.75*skirt)[:,None]
        # Soften the jagged lip locally, respecting the sloped top of this bezel.
        pos=(d>.156)&(d<radius+.003)&(t<crest+.026)
        profile=np.polyfit(d[pos]-.16,t[pos],1) if pos.sum()>10 else (.48,crest)
        line=np.clip(profile[0],.18,.65)*(d-.16)+crest
        w=smoothstep(refD-.001,refD+.009,d)*(1-smoothstep(radius-.007,radius+.002,d))
        w*=(1-smoothstep(.009,.018,abs(t-line)))
        correction=radial+np.outer(.68*np.clip(t-line,-.007,.007)*w,b[:,2])
        # Heal chipped portions by sampling the *same* ring along its circumference.
        # A robust local median preserves the cross-section of each individual raised lip.
        midR=(radius+refD)*.5
        midZ=crest+.026
        x=d-midR
        y=midZ-t
        theta=np.arctan2(y,x)
        rho=np.hypot(x,y)
        bins=np.arange(-1.,2.99,.058)
        ref=[];da=[]
        for angle in bins:
            sel=goldmask&(abs(theta-angle)<.06)&(rho>.008)&(rho<.049)
            if sel.sum()>=10:
                da.append(angle);ref.append(np.median(rho[sel]))
        if len(da)>8:
            ref=np.convolve(np.pad(ref,3,mode='edge'),[.03,.09,.2,.36,.2,.09,.03],mode='valid')
            metric=np.interp(theta,da,ref)
            w=smoothstep(.002,.014,offset)*smoothstep(.010,.017,rho)*(1-smoothstep(.038,.051,rho))
            w*=smoothstep(-1.25,-.55,theta)*(1-smoothstep(2.71,3.05,theta))
            delta=.94*np.clip(metric-rho,-.011,.011)
            move=(direction@b[:,:2].T)*np.cos(theta)[:,None]+np.outer(np.sin(theta),b[:,2])
            correction=correction*(1-w[:,None])+move*(w*delta)[:,None]
        correction[~goldmask]=0.
        qfit[m]+=correction
        soften[m]=np.where(goldmask,1.,0.)
        stone=m[ongem];metal=m[goldmask];shell=m[body]
        kind[stone]=2;kind[metal]=1
        target=np.array(colors[hue[i]])
        # Do not replace any texture on unaffected areas. Colour difference controls
        # correction on each stone, preserving clean highlights and local value.
        tone[stone]=target
        tone[metal]=[.848,.553,.178]
        err=np.linalg.norm(col[stone]-target,axis=1)
        mix[stone]=.34+.66*smoothstep(.075,.29,err)
        mix[metal]=.14+.86*smoothstep(.09,.23,np.linalg.norm(col[metal]-tone[metal],axis=1))
        # Trace of old gold or glass on the purple backing just outside the socket.
        stain=(col[shell,0]-col[shell,2]>.01)|(col[shell,1]>.30)
        mix[shell[stain]]=.96
        contact[metal]=.84+.16*smoothstep(.003,.017,raised[metal])
        contact[stone]=1.-.14*smoothstep(refD-.018,refD,d[ongem])
        contact[shell]=1.-.18*np.exp(-np.maximum(0,d[body]-radius)*55.)
        records.append(dict(number=i+1,dominant=hue[i],gem=len(stone),bezel=len(metal),lip=round(crest,5),diameter=round(radius*2,5)))
    # Filter vertex noise using the real one-ring connectivity. Do not move the body or glass.
    rows=tris.ravel();cols=tris[:,[1,2,0]].ravel()
    adj=coo_matrix((np.ones(len(rows),np.float32),(rows,cols)),shape=(len(p),len(p))).tocsr()
    def unit(q):return q/np.maximum(np.linalg.norm(q,axis=1)[:,None],1e-12)
    weight=1./np.asarray(adj.sum(1)).reshape(-1,1)

    for j in range(28):
        qfit+=.44*soften[:,None]*((adj@qfit)*weight-qfit)
    moved=np.linalg.norm(qfit-p,axis=1)
    assert not np.any(moved[kind!=1]>1e-6)
    # Smooth only the shading across tessellation noise. Vertex positions on the gems stay intact.
    face=np.cross(qfit[tris[:,1]]-qfit[tris[:,0]],qfit[tris[:,2]]-qfit[tris[:,0]])
    normals=np.column_stack([sum(np.bincount(tris[:,j],face[:,k],minlength=len(p)) for j in range(3)) for k in range(3)])
    normals=unit(normals)
    print('normal',np.mean(np.sum(normals*p,axis=1)))
    for j in range(30):
        normals=unit(.33*normals+.67*(adj@normals)*weight)
    # A local leak mask carried by the source mesh. Zero leaves the original packed image untouched.
    mix[(kind==0)&(height<.14)&(col[:,0]>.48)]=1.
    # Antialias the colour boundary along the triangle connectivity rather than UV islands.
    gem=(kind==2).astype(float);gold=(kind==1).astype(float);light=(kind==3).astype(float)
    # Small flakes of projected gold outside the physical bezel lose support in this pass.
    for x in (gem,gold,light):
        for j in range(15):
            x[:]=x*.24+.76*(adj@x)*weight[:,0]
        x[:]=smoothstep(.34,.66,x)
    # The centre and both lips are fixed. Restore the colour edge at the original recess.
    beltArea=height<.137
    light[beltArea]=1.-smoothstep(.0158,.0198,height[beltArea])
    gold[beltArea]=1.-smoothstep(.1165,.1200,height[beltArea])
    gold*=1.-gem
    gold*=1.-light
    kind=gold+2*gem+3*light
    # Preserve the underlying texture unless its colour crosses a repaired edge.
    toneBase=np.array([.296,.141,.397])
    toneMetal=np.array([.853,.556,.164])
    tones=np.array([colors[hue[i]] for i in idx])
    tone=toneBase+(toneMetal-toneBase)*gold[:,None]+(tones-toneBase)*gem[:,None]+(np.array([.90,1.,.766])-toneBase)*light[:,None]
    mix=np.maximum(mix,smoothstep(.085,.22,np.linalg.norm(tone-col,axis=1)))
    # Keep the luminosity variation of the underlying paint when a gem was multi-coloured.
    intensity=col@np.array([.23,.60,.17])
    avg=intensity.copy()
    for j in range(8):avg=(adj@avg)*weight[:,0]
    tone*=np.clip(1.+.32*(avg-.5)*gem,.87,1.13)[:,None]
    tone=np.minimum(1.,tone)
    # The original wrap in the groove has a few specks. Blend them over the original gold.
    mix=np.maximum(mix,.65*gold+.42*gem+.96*light)
    # Carry a smooth local normal on the original vertices. This is for the lighting only.
    cap=(kind==0)&(np.abs(p[:,2])>.135)
    radial=unit(p)
    normals[cap]=unit(normals[cap]*.36+radial[cap]*.64)
    # Stabilize the normals at the straight channel.
    band=abs(p[:,2])<.11
    az=unit(np.column_stack([p[:,0],p[:,1],np.zeros(len(p))]))
    nz=normals[band,2]
    normals[band]=unit(az[band]*np.sqrt(np.clip(1.-nz**2,0.,1.))[:,None]+np.column_stack([np.zeros((len(nz),2)),nz]))
    np.savez(f/'orb_retouch1412.npz',co=qfit.astype('f'),normal=normals.astype('f'),tone=tone.astype('f'),
             mask=mix.astype('f'),kind=kind.astype('f'),ao=contact.astype('f'))
    stats={'vertices':len(p),'triangles':len(tris),'vertices_untouched':int(np.sum(moved==0)),
           'max_movement':float(moved.max()),'median_movement':float(np.median(moved[moved!=0])),
           'ring_count':len(records),'detail':records}
    print(list(stats.items())[:-1])
    (root/'ajustes.json').write_text(json.dumps(stats,indent=2))
if __name__=='__main__':run()
