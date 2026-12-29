import bpy, numpy as np
def arrays(m):
    n = len(m.vertices)
    co = np.empty(n*3, np.float32); m.vertices.foreach_get('co', co); co = co.reshape(-1,3)
    nl = len(m.loops)
    lv = np.empty(nl, np.int32); m.loops.foreach_get('vertex_index', lv)
    uv = np.empty(nl*2, np.float32); m.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1,2)
    return co, lv, uv
def vert_colors(m, img_name='Image_0'):
    co, lv, uv = arrays(m)
    img = bpy.data.images[img_name]
    w,h = img.size
    px = np.empty(w*h*4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h,w,4)
    vuv = np.zeros((len(co),2), np.float32); vuv[lv] = uv
    x = np.clip((vuv[:,0]%1.0)*w, 0, w-1).astype(np.int32); y = np.clip((vuv[:,1]%1.0)*h, 0, h-1).astype(np.int32)
    return co, px[y,x,:3], vuv
def tris(m):
    # mesh assumed triangulated
    nl = len(m.loops); lv = np.empty(nl, np.int32); m.loops.foreach_get('vertex_index', lv)
    return lv.reshape(-1,3)
def select_faces(m, fmask):
    m.vertices.foreach_set('select', np.zeros(len(m.vertices), bool))
    m.edges.foreach_set('select', np.zeros(len(m.edges), bool))
    m.polygons.foreach_set('select', np.ascontiguousarray(fmask, dtype=bool)); m.update()
def select_verts(m, vmask):
    m.polygons.foreach_set('select', np.zeros(len(m.polygons), bool))
    m.edges.foreach_set('select', np.zeros(len(m.edges), bool))
    m.vertices.foreach_set('select', np.ascontiguousarray(vmask, dtype=bool)); m.update()
