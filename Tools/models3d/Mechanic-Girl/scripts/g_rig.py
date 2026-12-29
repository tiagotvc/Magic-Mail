import bpy, sys, os, numpy as np, math
sys.path.insert(0, os.path.dirname(__file__))
import mlib
from mathutils import Vector, Matrix
def ss(t):
    t = np.clip(t,0,1); return t*t*(3-2*t)
YB = -0.068
J = {'hips':(0,YB,0.50),'spine':(0,YB,0.56),'chest':(0,YB,0.63),'neck':(0,-0.062,0.745),'headtop':(0,-0.062,0.93),
     'sh':(0.095,-0.06,0.685),'el':(0.17,-0.04,0.585),'wr':(0.235,-0.07,0.49),'tip':(0.287,-0.08,0.42),
     'hip':(0.07,YB,0.465),'knee':(0.072,-0.065,0.29),'ankle':(0.078,-0.05,0.105),'toe':(0.086,-0.13,0.02)}
J = {k:np.array(v,float) for k,v in J.items()}
def side(p, sg): return p*np.array([sg,1,1])
# bone table: name, head, tail, parent
def bones():
    B = [('hips',J['hips'],J['spine'],None),('spine',J['spine'],J['chest'],'hips'),('chest',J['chest'],J['neck'],'spine'),('head',J['neck'],J['headtop'],'chest')]
    for s,sg in (('L',1),('R',-1)):
        B += [('upperarm.'+s,side(J['sh'],sg),side(J['el'],sg),'chest'),('forearm.'+s,side(J['el'],sg),side(J['wr'],sg),'upperarm.'+s),('hand.'+s,side(J['wr'],sg),side(J['tip'],sg),'forearm.'+s),
              ('thigh.'+s,side(J['hip'],sg),side(J['knee'],sg),'hips'),('shin.'+s,side(J['knee'],sg),side(J['ankle'],sg),'thigh.'+s),('foot.'+s,side(J['ankle'],sg),side(J['toe'],sg),'shin.'+s)]
    return B
def polyline(co, pts):
    best = np.full(len(co), 1e9); sbest = np.zeros(len(co)); acc = 0.0
    for a,b in zip(pts[:-1], pts[1:]):
        d = b-a; L = np.linalg.norm(d); t = np.clip(((co-a)@d)/(L*L), 0, 1)
        dist = np.linalg.norm(co-(a+t[:,None]*d), axis=1)
        m = dist<best; best[m] = dist[m]; sbest[m] = acc + t[m]*L; acc += L
    return best, sbest
def weights(co):
    x,y,z = co[:,0],co[:,1],co[:,2]; ax = np.abs(x); W = {}
    hair = (y>0.012)&(z>0.66)
    wh = np.where(hair, 1.0, ss((z-0.735)/0.035)); W['head'] = wh
    arms = np.zeros(len(co))
    for s,sg in (('L',1),('R',-1)):
        pts = [side(J[k],sg) for k in ('sh','el','wr','tip')]
        d, sl = polyline(co, pts)
        LE = np.linalg.norm(pts[1]-pts[0]); LW = LE + np.linalg.norm(pts[2]-pts[1])
        wa = ss((0.078-d)/0.02)*ss((ax-0.082)/0.035)*(x*sg>0)*(1-wh)
        wf = ss((sl-(LE-0.02))/0.04); wd = ss((sl-(LW-0.012))/0.024)
        W['hand.'+s] = wa*wd; W['forearm.'+s] = wa*wf*(1-wd); W['upperarm.'+s] = wa*(1-wf)
        arms += wa
    legs = np.zeros(len(co))
    for s,sg in (('L',1),('R',-1)):
        wl = ss((0.49-z)/0.07)*ss((x*sg+0.012)/0.024)*(1-arms)*(1-wh)
        wsh = ss((0.315-z)/0.05); wft = ss((0.125-z)/0.03)
        W['foot.'+s] = wl*wft; W['shin.'+s] = wl*wsh*(1-wft); W['thigh.'+s] = wl*(1-wsh)
        legs += wl
    rem = np.clip(1-wh-arms-legs, 0, 1)
    wc = ss((z-0.57)/0.08); wsp = ss((z-0.49)/0.07)
    W['chest'] = rem*wc; W['spine'] = rem*(1-wc)*wsp; W['hips'] = rem*(1-wc)*(1-wsp)
    return W
if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--")+1:]; outblend = args[0]
    ob = [o for o in bpy.data.objects if o.type=='MESH'][0]; m = ob.data
    co, lv, uv = mlib.arrays(m)
    W = weights(co.astype(np.float64))
    tot = sum(W.values()); print("RIG weight sum min/max", tot.min(), tot.max())
    arm = bpy.data.armatures.new("GirlRig"); ao = bpy.data.objects.new("GirlRig", arm); bpy.context.scene.collection.objects.link(ao)
    bpy.context.view_layer.objects.active = ao; bpy.ops.object.mode_set(mode='EDIT')
    for name,h,t,par in bones():
        eb = arm.edit_bones.new(name); eb.head = Vector(h); eb.tail = Vector(t); eb.roll = 0
        if par: eb.parent = arm.edit_bones[par]
    bpy.ops.object.mode_set(mode='OBJECT')
    Q = 32
    for name,w in W.items():
        vg = ob.vertex_groups.new(name=name)
        q = np.rint(np.clip(w/np.maximum(tot,1e-6),0,1)*Q).astype(np.int32)
        for L in range(1,Q+1):
            idx = np.where(q==L)[0]
            if len(idx): vg.add(idx.tolist(), L/Q, 'REPLACE')
        print("RIG group", name, int((q>0).sum()))
    md = ob.modifiers.new("Armature", 'ARMATURE'); md.object = ao
    ob.parent = ao
    for pb in ao.pose.bones: pb.rotation_mode = 'QUATERNION'
    bpy.ops.wm.save_as_mainfile(filepath=outblend, compress=False)
    print("RIG saved")
