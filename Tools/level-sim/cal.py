import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));import sim
from multiprocessing import Pool
def one(a):
    n,drop,games=a;sp,info=sim.from_asset(n,drop);m=sim.measure(sp,games)
    m['star3']=info['stars'][2];return n,info['limit'],m
if __name__=='__main__':
    lo,hi,games=int(sys.argv[1]),int(sys.argv[2]),int(sys.argv[3]);noslime=len(sys.argv)>4
    jobs=[(n,('slime',) if (noslime and n in range(74,81)) else (),games) for n in range(lo,hi+1)]
    with Pool(4) as p:
        for n,lim,m in p.imap(one,jobs):
            print(f"{n:3d} jogadas {lim:2d}  bot: p25 {m['p25']:2d} med {m['med']:2d} p75 {m['p75']:2d} media {m['mean']:.1f}  vence {m['win']*100:3.0f}%  limite/med {lim/m['med']:.2f}  trab {m['w0']} pec/jog {m['ppm']:.1f} E {100*m['w0']+10*m['ppm']*(lim-1)+100:.0f} star3 {m['star3']} travou {m['stuck']*100:.0f}%",flush=True)
