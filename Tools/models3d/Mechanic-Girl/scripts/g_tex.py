import bpy, sys, os, json, numpy as np, colorsys
sys.path.insert(0, os.path.dirname(__file__))
import mlib
args = sys.argv[sys.argv.index("--")+1:]
outblend = args[0]; REG = json.loads(open(args[1]).read())
ob = [o for o in bpy.data.objects if o.type=='MESH'][0]; m = ob.data
img = bpy.data.images['mechanic_girl_3d_model_basecolor']
w,h = img.size
px = np.empty(w*h*4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h,w,4)
co, lv, uv = mlib.arrays(m); T = lv.reshape(-1,3); UV = uv.reshape(-1,3,2)
vuv = np.zeros((len(co),2), np.float32); vuv[lv] = uv
xi = np.clip((vuv[:,0]%1.0)*w,0,w-1).astype(np.int32); yi = np.clip((vuv[:,1]%1.0)*h,0,h-1).astype(np.int32)
col = px[yi,xi,:3]
def hsv(c):
    mx = c.max(-1); mn = c.min(-1); d = mx-mn
    s = d/(mx+1e-6)
    r,g,b = c[...,0],c[...,1],c[...,2]
    hh = np.where(mx==r, ((g-b)/(d+1e-9))%6, np.where(mx==g, (b-r)/(d+1e-9)+2, (r-g)/(d+1e-9)+4))/6.0
    return hh, s, mx
def rgb(hh,s,v):
    i = np.floor(hh*6).astype(int)%6; f = hh*6-np.floor(hh*6)
    p = v*(1-s); q = v*(1-f*s); t = v*(1-(1-f)*s)
    out = np.empty(hh.shape+(3,), np.float32)
    for k,(a,b,c) in enumerate([(v,t,p),(q,v,p),(p,v,t),(p,q,v),(t,p,v),(v,p,q)]):
        mk = i==k; out[mk,0]=a[mk]; out[mk,1]=b[mk]; out[mk,2]=c[mk]
    return out
H,Sat,V = hsv(col)
E = np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]])
def grow(mask, allowed, n):
    for _ in range(n):
        g = mask.copy(); g[E[mask[E[:,1]],0]] = True; g[E[mask[E[:,0]],1]] = True; mask = g&allowed
    return mask
def shrink(mask, n):
    inv = ~mask
    for _ in range(n):
        g = inv.copy(); g[E[inv[E[:,1]],0]] = True; g[E[inv[E[:,0]],1]] = True; inv = g
    return ~inv
EXTRA = {}
for R in REG:
    b = R['box']; box = (co[:,0]>b[0])&(co[:,0]<b[1])&(co[:,1]>b[2])&(co[:,1]<b[3])&(co[:,2]>b[4])&(co[:,2]<b[5])
    hr = R['h']; 
    hok = ((H>=hr[0])&(H<=hr[1])) if hr[0]<=hr[1] else ((H>=hr[0])|(H<=hr[1]))
    seed = box&hok&(Sat>=R['s'][0])&(Sat<=R['s'][1])&(V>=R['v'][0])&(V<=R['v'][1])
    k = R.get('close',6)
    mask = shrink(grow(seed, box, k), k) | seed
    if R.get('near'):
        from mathutils import kdtree
        rad, frac = R['near']
        bi = np.where(box)[0]; kd = kdtree.KDTree(len(bi))
        for i,v in enumerate(bi): kd.insert(co[v], i)
        kd.balance(); sb = seed[bi]; add = 0
        for i,v in enumerate(bi):
            if mask[v]: continue
            res = kd.find_range(co[v], rad)
            if len(res) and sum(sb[r[1]] for r in res)/len(res) >= frac: mask[v] = True; add += 1
        print("TEX   near added", add)
    sel = np.where(mask[T].all(1))[0]
    # median of seed texels
    sc = col[seed]; sh,ss_,sv = hsv(sc)
    mh = float(np.median(sh)); ms = float(np.median(ss_)); mv = float(np.median(sv))
    print("TEX", R['name'], "box verts", box.sum(), "seed", seed.sum(), "mask", mask.sum(), "faces", len(sel), "median hsv", round(mh,3), round(ms,3), round(mv,3))
    # texel mask from face uv samples
    tm = np.zeros((h,w), bool)
    U = UV[sel]
    P = U.copy(); P[...,0] = (P[...,0]%1)*w; P[...,1] = (P[...,1]%1)*h
    size = (P.max(1)-P.min(1)).max(1)
    okf = size < 80; P = P[okf]; size = size[okf]
    nn = np.clip(np.ceil(size*1.5).astype(int)+2, 3, 200)
    for n in np.unique(nn):
        F = P[nn==n]
        ii,jj = np.meshgrid(np.arange(n+1), np.arange(n+1)); ok = (ii+jj)<=n
        a = (ii[ok]/n).astype(np.float32); b = (jj[ok]/n).astype(np.float32); c = 1-a-b
        pts = F[:,0,None,:]*a[None,:,None] + F[:,1,None,:]*b[None,:,None] + F[:,2,None,:]*c[None,:,None]
        pts = pts.reshape(-1,2)
        tm[np.clip(pts[:,1],0,h-1).astype(int), np.clip(pts[:,0],0,w-1).astype(int)] = True
    print("TEX   max tri size px", float(size.max()))
    # close 1px
    d = tm.copy()
    for dy,dx in ((0,1),(0,-1),(1,0),(-1,0)): d |= np.roll(tm,(dy,dx),(0,1))
    tm = d
    ys,xs = np.where(tm)
    c = px[ys,xs,:3]; ch,cs,cv = hsv(c)
    if R.get('onlyh'):
        oh = R['onlyh']; okt = ((ch>=oh[0])&(ch<=oh[1])) | (cs < R.get('orsat',0.0))
        ys,xs = ys[okt],xs[okt]; c = c[okt]; ch,cs,cv = ch[okt],cs[okt],cv[okt]
    keep = R.get('keepv',0.5)   # how much original value variation to keep
    lo = R.get('vlo',0.9)
    nv = mv + keep*(cv-mv); nv = np.maximum(nv, mv*lo)
    bad = (np.abs(cs-ms) > R.get('stol',0.12))
    nv = np.where(bad, np.maximum(nv, mv*0.97), nv)
    px[ys,xs,:3] = rgb(np.full_like(cv,mh), np.full_like(cv,ms), nv.astype(np.float32))
    print("TEX   texels", len(ys), "bad", int(bad.sum()))
    for nm in ('mechanic_girl_3d_model_metallic','mechanic_girl_3d_model_roughness'):
        im2 = bpy.data.images[nm]
        if nm not in EXTRA:
            a = np.empty(im2.size[0]*im2.size[1]*4, np.float32); im2.pixels.foreach_get(a); EXTRA[nm] = a.reshape(im2.size[1], im2.size[0], 4)
        A = EXTRA[nm]; sy = (ys*A.shape[0]//h); sx = (xs*A.shape[1]//w)
        vals = A[sy,sx,0]; med = float(np.median(vals))
        print("TEX   ", nm[-9:], "median", round(med,3), "p1/p99", np.round(np.percentile(vals,[1,99]),3))
        A[sy,sx,:3] = med
def replace_image(old, arr, fname):
    hh, ww = arr.shape[:2]
    ni = bpy.data.images.new(fname, ww, hh, alpha=False)
    ni.colorspace_settings.name = old.colorspace_settings.name
    ni.pixels.foreach_set(arr.ravel()); ni.update()
    ni.filepath_raw = os.path.join(os.path.dirname(outblend), fname + ".png"); ni.file_format = 'PNG'; ni.save()
    for mat in bpy.data.materials:
        if mat.node_tree:
            for nd in mat.node_tree.nodes:
                if nd.type == 'TEX_IMAGE' and nd.image == old: nd.image = ni
    ni.pack()
    print("TEX replaced", old.name, "->", ni.name)
replace_image(img, px, "girl_basecolor_fix")
for nm,A in EXTRA.items():
    replace_image(bpy.data.images[nm], A, "girl_" + nm.split('_')[-1] + "_fix")
bpy.ops.wm.save_as_mainfile(filepath=outblend, compress=False)
print("TEX saved")
