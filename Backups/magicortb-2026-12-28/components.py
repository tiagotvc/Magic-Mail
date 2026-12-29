from trim import *
import scipy.sparse as sp
tri=l[f];edges=np.vstack((tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]))
n,lab=sp.csgraph.connected_components(sp.coo_matrix((np.ones(len(edges)),edges.T),shape=(len(v),len(v))),directed=False)
print(n,np.sort(np.bincount(lab))[-20:])
edge,count=np.unique(np.sort(edges,axis=1),axis=0,return_counts=True)
print(np.unique(count,return_counts=True))
print(P[edge[count!=2][:10]])
for j in np.argsort(np.bincount(lab))[-10:]:
 print(j,np.sum(lab==j),P[lab==j].min(0),P[lab==j].max(0))
np.save("labels",lab)

