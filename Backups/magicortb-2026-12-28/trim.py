from core import *
def patch(U,V,W,r0):
 sel=(np.load('labels.npy')==0)&(np.hypot(U,V)<r0)&(W>.4)
 idx=np.where(sel[l[f]].all(1))[0]
 tri=l[f[idx]]
 edges=np.vstack((tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]))
 edge,count=np.unique(np.sort(edges,axis=1),axis=0,return_counts=True)
 eb=edge[count==1];ids=np.unique(eb)
 if len(ids)!=len(eb):raise ValueError('branch')
 nn={i:[] for i in ids}
 for i,j in eb:nn[i].append(j);nn[j].append(i)
 order=[ids[0],nn[ids[0]][0]]
 while len(order)<len(eb):
  nxt=next(i for i in nn[order[-1]] if i!=order[-2])
  if nxt==order[0]:raise ValueError('holes')
  order.append(nxt)
 ids=np.array(order)
 ang=np.unwrap(np.arctan2(V[ids],U[ids]))
 if ang[-1]<ang[0]:ids=ids[::-1]
 return idx,ids
if __name__=='__main__':
 for U,V,W,r0 in [(-u,-t,d,.087),(x+.002,z+.008,y,.103)]:
  idx,ids=patch(U,V,W,r0)
  ang=np.unwrap(np.arctan2(V[ids],U[ids]))
  print(len(ids),len(idx),np.sum(np.diff(ang)<0),np.percentile(np.diff(ang),[0,1,10,90,100]),np.percentile(np.hypot(U[ids],V[ids]),[0,1,10,90,100]),W[ids].min(),W[ids].max())
  print('colors',np.percentile(C[ids],[0,10,50,90,100],axis=0))


