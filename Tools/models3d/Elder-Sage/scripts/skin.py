import bpy, numpy as np, math
import mlib
def ss(t):
    t = np.clip(t,0,1); return t*t*(3-2*t)
J = {  # rest joints, left side (+x); right is mirrored
 'chest': np.array([0,0.0,0.08]), 'neck': np.array([0,-0.03,0.56]),
 'sh': np.array([0.20,-0.04,0.43]), 'el': np.array([0.365,-0.07,0.225]), 'wr': np.array([0.525,-0.125,0.03]),
}
def classes(col):
    r,g,b = col[:,0],col[:,1],col[:,2]
    mx = col.max(1); mn = col.min(1); sat = (mx-mn)/(mx+1e-6)
    purple = (b>r*1.15)&(b>g*1.3)&(sat>0.3)
    skin = (r>0.45)&(g>0.25)&(b>0.2)&(b>0.42*r)&(g<0.85*r)&(sat>0.2)
    return purple, skin
def weights(co, col, handm):
    purple, skin = classes(col)
    x,y,z = co[:,0],co[:,1],co[:,2]; ax = np.abs(x)
    W = {}
    # head
    wh = ss((z-0.50)/0.09)
    wh = np.where(purple & (z<0.655), 0.0, wh)
    beard = (ax<0.17)&(y<-0.08)&(~purple)
    wh = np.where(beard, np.maximum(wh, ss((z-0.38)/0.16)), wh)
    W['head'] = wh
    for side,sg in (('L',1.0),('R',-1.0)):
        on = (x*sg>0); S = J['sh']*[sg,1,1]; Wr = J['wr']*[sg,1,1]
        line = 0.245-1.86*(ax-0.245)
        wa = ss((ax-0.17)/0.11)*np.maximum(ss((z-line+0.07)/0.09), ss((ax-0.33)/0.05)*(z>-0.34))*on
        wa = np.where(purple, wa*0.6*ss((z-0.28)/0.12)*ss((0.16-y)/0.1), wa)
        seg = Wr-S; tt = np.clip(((co-S)@seg)/(seg@seg), -0.3, 1.5); dist = np.linalg.norm(co-(S+tt[:,None]*seg), axis=1)
        wa = wa*ss((0.27-dist)/0.05)*(1-wh)
        S = J['sh']*[sg,1,1]; Wr = J['wr']*[sg,1,1]
        d = Wr-S; L = np.linalg.norm(d); u = ((co-S)@(d/L))/L
        wf = ss((u-0.40)/0.2)
        hand = handm&on
        whd = np.where(hand, 1.0, 0.0)*np.where(wa>0,1,0)
        W['hand'+side] = wa*whd
        W['fore'+side] = wa*wf*(1-whd)
        W['upper'+side] = wa*(1-wf)*(1-whd)
    rem = np.clip(1-W['head']-sum(W[k+s] for k in ('hand','fore','upper') for s in 'LR'),0,1)
    wc = ss((z+0.02)/0.3)
    W['chest'] = rem*wc; W['hips'] = rem*(1-wc)
    return W
def rot(axis, deg):
    a = math.radians(deg); c,s = math.cos(a), math.sin(a)
    if isinstance(axis,str):
        axis = {'x':(1,0,0),'y':(0,1,0),'z':(0,0,1)}[axis]
    v = np.array(axis, float); v/=np.linalg.norm(v); X,Y,Z = v
    return np.array([[c+X*X*(1-c), X*Y*(1-c)-Z*s, X*Z*(1-c)+Y*s],[Y*X*(1-c)+Z*s, c+Y*Y*(1-c), Y*Z*(1-c)-X*s],[Z*X*(1-c)-Y*s, Z*Y*(1-c)+X*s, c+Z*Z*(1-c)]])
def about(p, R):
    M = np.eye(4); M[:3,:3] = R; M[:3,3] = p - R@p; return M
def pose_mats(pose):
    def R(name, twist_axis=None):
        M = np.eye(3)
        for ax,deg in pose.get(name, []):
            M = rot(twist_axis if ax=='t' else ax, deg) @ M
        return M
    G = {'hips': np.eye(4)}
    G['hips'] = about(np.array([0,0,-0.95]), R('hips'))
    G['chest'] = G['hips'] @ about(J['chest'], R('chest'))
    G['head'] = G['chest'] @ about(J['neck'], R('head'))
    for side,sg in (('L',1.0),('R',-1.0)):
        S = J['sh']*[sg,1,1]; E = J['el']*[sg,1,1]; Wr = J['wr']*[sg,1,1]
        G['upper'+side] = G['chest'] @ about(S, R('upper'+side, E-S))
        G['fore'+side] = G['upper'+side] @ about(E, R('fore'+side, Wr-E))
        G['hand'+side] = G['fore'+side] @ about(Wr, R('hand'+side, Wr-E))
    return G
def apply(m, pose, relax=4):
    co, col, vuv = mlib.vert_colors(m)
    W = weights(co, col, hand_mask(m, co, col)); G = pose_mats(pose)
    out = np.zeros_like(co, dtype=np.float64); tot = np.zeros(len(co))
    for k,w in W.items():
        Mk = G[k]; out += w[:,None]*(co@Mk[:3,:3].T + Mk[:3,3]); tot += w
    out /= np.maximum(tot,1e-6)[:,None]
    m.vertices.foreach_set('co', out.astype(np.float32).ravel()); m.update()
    return W
def hand_mask(m, co, col):
    """largest connected skin-coloured patch on each side = the hand (drops gold specks on the cuff)"""
    r,g,b = col[:,0],col[:,1],col[:,2]
    cand = (np.abs(co[:,0])>0.40)&(co[:,2]<0.07)&(co[:,2]>-0.3)&(b>0.47*r)&(r>0.5)&(g<0.8*r)&(g>0.5*r)
    T = mlib.tris(m); E = np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]])
    E = E[cand[E[:,0]]&cand[E[:,1]]]
    idx = np.where(cand)[0]; remap = -np.ones(len(co), np.int64); remap[idx] = np.arange(len(idx))
    a, b2 = remap[E[:,0]], remap[E[:,1]]
    lab = np.arange(len(idx))
    for it in range(3000):
        l2 = lab.copy(); np.minimum.at(l2, a, lab[b2]); np.minimum.at(l2, b2, lab[a])
        for _ in range(4): l2 = l2[l2]
        if (l2==lab).all(): break
        lab = l2
    out = np.zeros(len(co), bool)
    for sg in (1,-1):
        sel = co[idx,0]*sg>0
        u,c = np.unique(lab[sel], return_counts=True)
        keep = u[np.argmax(c)]
        out[idx[sel&(lab==keep)]] = True
        print("SKIN hand side", sg, "verts", c.max(), "of", sel.sum())
    # grow into enclosed non-gold verts (nails, light spots)
    box = (np.abs(co[:,0])>0.38)&(co[:,2]<0.09)&(co[:,2]>-0.3)&(col[:,2]>0.42*col[:,0])
    E2 = np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]); E2 = E2[box[E2[:,0]]&box[E2[:,1]]]
    for _ in range(14):
        g2 = out.copy(); g2[E2[out[E2[:,1]],0]] = True; g2[E2[out[E2[:,0]],1]] = True; out = g2
    print('SKIN hand after grow', out.sum())
    return out
