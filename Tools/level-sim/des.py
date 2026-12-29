import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));import sim,designs,importlib
from multiprocessing import Pool
K={0:1.75,1:1.35,2:1.1}
def spec(d):
    rows=d['rows'];portals={}
    pos={ch:(c,r) for r,row in enumerate(rows) for c,ch in enumerate(row)}
    for a,b in zip('1234','wxyz'):
        if a in pos: portals[pos[a]]=pos[b]
    rows=[''.join('.' if ch in '1234wxyz' else ch for ch in row) for row in rows]
    return sim.Spec(rows,d['cover'],d['bees'],d['moves'],d['colors'],None,None,portals)
def one(a):
    n,games=a;d=designs.DES[n];m=sim.measure(spec(d),games);return n,d,m
if __name__=='__main__':
    games=int(sys.argv[1]);which=[int(x) for x in sys.argv[2:]] or sorted(designs.DES)
    with Pool(4) as p:
        for n,d,m in p.imap(one,[(n,games) for n in which]):
            k=K[d['diff']]
            print(f"{n:3d} dif {d['diff']} jogadas {d['moves']:2d}  bot p25 {m['p25']:2d} med {m['med']:2d} p75 {m['p75']:2d}  razao {d['moves']/m['med']:.2f} (alvo {k})  sugerido {round(m['med']*k):2d}  trab {m['w0']:2d}  travou {m['stuck']*100:.0f}%",flush=True)
