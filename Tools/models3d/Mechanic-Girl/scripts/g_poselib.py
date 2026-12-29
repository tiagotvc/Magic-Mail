import bpy, numpy as np, math
from mathutils import Matrix
ORDER = ['hips','spine','chest','head'] + [b+'.'+s for s in 'LR' for b in ('upperarm','forearm','hand','thigh','shin','foot')]
def rot(axis, deg):
    a = math.radians(deg); c,s = math.cos(a), math.sin(a)
    v = np.array(axis, float); v/=np.linalg.norm(v); X,Y,Z = v
    return np.array([[c+X*X*(1-c), X*Y*(1-c)-Z*s, X*Z*(1-c)+Y*s],[Y*X*(1-c)+Z*s, c+Y*Y*(1-c), Y*Z*(1-c)-X*s],[Z*X*(1-c)-Y*s, Z*Y*(1-c)+X*s, c+Z*Z*(1-c)]])
AX = {'x':(1,0,0),'y':(0,1,0),'z':(0,0,1)}
def apply(ao, pose, frame=None):
    """pose: {bone: [[axis, deg], ...], 'hips_move':[dx,dy,dz]} rotations in world axes about the bone head, parent-first."""
    G = {}
    for name in ORDER:
        pb = ao.pose.bones[name]; b = pb.bone
        rest = np.array(b.matrix_local); head = rest[:3,3].copy()
        tw = np.array(b.tail_local) - head
        R = np.eye(3)
        for ax,deg in pose.get(name, []):
            R = rot(tw if ax=='t' else AX[ax], deg) @ R
        M = np.eye(4); M[:3,:3] = R; M[:3,3] = head - R@head
        if name == 'hips' and 'hips_move' in pose: M[:3,3] += np.array(pose['hips_move'])
        Gp = G[b.parent.name] if b.parent else np.eye(4)
        G[name] = Gp @ M
        pb.matrix = Matrix((G[name] @ rest).tolist())
        bpy.context.view_layer.update()
        if frame is not None:
            pb.keyframe_insert('rotation_quaternion', frame=frame)
            if name == 'hips': pb.keyframe_insert('location', frame=frame)
