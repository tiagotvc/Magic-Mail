from common import *
from scipy.spatial import ConvexHull
import itertools,json
dist=np.degrees(np.arccos(np.clip(axes@axes.T,-1,1)))
h=ConvexHull(axes)
neigh=set((int(i),int(j)) for t in h.simplices for i,j in itertools.combinations(sorted(t),2))
# Each equator must pass every colour of the opposite equator during rotation.
moving=set(itertools.product(range(8),range(14,22)))
edges=neigh | moving
def possibilities(offset,pal,limit):
    color=[-1]*14
    order=[0,1,2,3,4,5,6,7,13,8,9,10,11,12]
    adj=[[j for j in range(14) if j!=i and (dist[i+offset,j+offset]<limit or tuple(sorted([i+offset,j+offset])) in edges)] for i in range(14)]
    def fill(n):
        if n==14:
            yield tuple(color);return
        i=order[n];bad={color[j] for j in adj[i]}
        for v in (pal if i<8 else range(5)):
            if v in bad or color.count(v)>=6 or (n==0 and v!=pal[0]):continue
            color[i]=v
            yield from fill(n+1)
            color[i]=-1
    return list(fill(0))
def solve():
    for limit in (66,64,62,60,58,56,54,52,50,48,46,44,42,40):
        left=possibilities(0,[0,1],limit)
        right=possibilities(14,[2,3,4],limit)
        print(limit,len(left),len(right))
        if not left or not right:continue
        best=None;maxscore=-999
        for a in left:
            for b in right:
                c=a+b
                if max(map(c.count,range(5)))>6 or min(map(c.count,range(5)))<5:continue
                score=0
                for k in [0,1,2,6,7,8,9,12,14,15,16,20,21,22,23,26]:
                    same=[j for j in range(28) if j!=k and c[j]==c[k]]
                    score+=min(dist[k,same])
                if score>maxscore: maxscore=score;best=c
        if best:return best
c=solve()
assert c and all(c[i]!=c[j] for i,j in edges)
names=['Azul','Roxo','Vermelho','Verde','Amarelo']
print(c,[c.count(i) for i in range(5)],len(edges))
# Verify spherical neighbours through a complete relative revolution.
angles=np.radians(np.arange(0,361,0.5))
for a in angles:
    spun=axes.copy()
    spun[14:]=spun[14:]@np.array([[cos(a),sin(a),0],[-sin(a),cos(a),0],[0,0,1]])
    for t in ConvexHull(spun).simplices:assert len(set(c[i] for i in t))==3
(root/'cores.json').write_text(json.dumps(dict(cor=[names[j] for j in c],contagem={k:c.count(i) for i,k in enumerate(names)},arestas=sorted(edges),testes_de_giro=len(angles)),indent=2))
