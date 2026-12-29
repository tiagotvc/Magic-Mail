# Simulador aproximado das fases (jogador automático guloso) para comparar dificuldade entre fases.
import random,sys
BUSHG=1
CR={'R':0,'Y':1,'G':2,'P':3,'A':4}; SH={'5':0,'6':1,'7':2,'8':3,'9':4}
class Spec:
    def __init__(s,rows,cover=None,bees=0,moves=20,colors=4,goals=None,enter=None,portals=None):
        s.rows=rows;s.cover=cover or ['.'*len(rows[0])]*len(rows);s.bees=bees;s.moves=moves;s.colors=colors
        s.goals=goals;s.enter=enter;s.portals=portals or {}
class Game:
    def __init__(g,sp,rng):
        g.sp=sp;g.rng=rng;R=g.R=len(sp.rows);C=g.C=len(sp.rows[0]);g.nc=sp.colors
        g.hole=[[False]*C for _ in range(R)];g.pc=[[None]*C for _ in range(R)];g.grass=[[0]*C for _ in range(R)]
        g.cov=[[None]*C for _ in range(R)];g.blk=[[None]*C for _ in range(R)];g.grp={};g.bees=0;g.ent=[[False]*C for _ in range(R)]
        g.exit={}
        for (ec,er),(xc,xr) in sp.portals.items(): g.exit[(xr,xc)]=(er,ec)
        gid=0;seen={}
        for r in range(R):
            for c in range(C):
                ch=sp.rows[r][c];cv=sp.cover[r][c]
                if ch=='-': g.hole[r][c]=True;continue
                if cv in 'fs': g.cov[r][c]=cv
                if ch in 'fs': g.cov[r][c]=ch
                if ch in 'gCDV': g.grass[r][c]=2
                if ch in 'cC': g.blk[r][c]=['box',1,None,None]
                elif ch in 'dD': g.blk[r][c]=['box',2,None,None]
                elif ch in 'vV': g.blk[r][c]=['vase',2,None,None]
                elif ch=='h': g.blk[r][c]=['hive',1,None,None]
                elif ch=='r': g.blk[r][c]=['rune',1,None,None]
                elif ch in CR: g.blk[r][c]=['crate',1,None,CR[ch]]
                elif ch=='B' or ch in SH or ch=='b':
                    t='bush' if ch=='B' else 'bamboo' if ch=='b' else 'shelf'
                    if t=='bamboo': key=('b',r) if (c>0 and sp.rows[r][c-1]=='b' and ('b',r,c-1) in seen) else None
                    k=None
                    if t=='bamboo':
                        k=seen.get(('b',r,c-1))
                    else:
                        for dr,dc in((0,-1),(-1,0),(-1,-1)):
                            rr,cc=r+dr,c+dc
                            if rr>=0 and cc>=0 and sp.rows[rr][cc]==ch and (ch,rr,cc) in seen:
                                o=seen[(ch,rr,cc)]
                                if len(g.grp[o]['cells'])<4 and all(abs(r-a)<=1 and abs(c-b)<=1 for a,b in g.grp[o]['cells']): k=o;break
                    if k is None:
                        gid+=1;k=gid;g.grp[k]=dict(t=t,hp=5 if t=='bush' else 3 if t=='shelf' else 0,cells=[],color=SH.get(ch),alive=True)
                    g.grp[k]['cells'].append((r,c));seen[(ch if t!='bamboo' else 'b',r,c)]=k
                    g.blk[r][c]=[t,1,k,SH.get(ch)]
        for k,v in g.grp.items():
            if v['t']=='bamboo': v['hp']=len(v['cells'])-1;v['cells'].sort()
        for r in range(R):
            for c in range(C):
                if sp.enter is not None: g.ent[r][c]=bool(sp.enter[r][c])
                else: g.ent[r][c]=(not g.hole[r][c]) and sp.rows[r][c]!='h' and (r==0 or g.hole[r-1][c] or sp.rows[r-1][c]=='h') and (r,c) not in g.exit
        PU={'>':'H','^':'V','*':'B','F':'P','M':'M'}
        for r in range(R):
            for c in range(C):
                if g.hole[r][c] or g.blk[r][c]: continue
                ch=sp.rows[r][c]
                if ch in PU: g.pc[r][c]=(-1,PU[ch]);continue
                while True:
                    col=rng.randrange(g.nc)
                    if c>=2 and g.pc[r][c-1] and g.pc[r][c-2] and g.pc[r][c-1][0]==col==g.pc[r][c-2][0]: continue
                    if r>=2 and g.pc[r-1][c] and g.pc[r-2][c] and g.pc[r-1][c][0]==col==g.pc[r-2][c][0]: continue
                    if r>=1 and c>=1 and g.pc[r-1][c] and g.pc[r][c-1] and g.pc[r-1][c-1] and g.pc[r-1][c][0]==col==g.pc[r][c-1][0]==g.pc[r-1][c-1][0]: continue
                    break
                g.pc[r][c]=(col,0)
        g.goals=sp.goals;g.created=0;g.killed=0
    def clone(g):
        n=Game.__new__(Game);n.sp=g.sp;n.rng=g.rng;n.R=g.R;n.C=g.C;n.nc=g.nc;n.hole=g.hole;n.ent=g.ent;n.exit=g.exit;n.goals=g.goals
        n.pc=[x[:] for x in g.pc];n.grass=[x[:] for x in g.grass];n.cov=[x[:] for x in g.cov]
        n.blk=[[b[:] if b else None for b in x] for x in g.blk];n.grp={k:dict(v,cells=v['cells'][:]) for k,v in g.grp.items()};n.bees=g.bees;n.created=g.created;n.killed=g.killed
        return n
    # ---- trabalho restante
    def work(g,detail=False):
        d=dict(box=0,vase=0,crate=0,rune=0,potion=0,bamboo=0,grass=0,foliage=0,slime=0,bush=0,bee=0)
        for r in range(g.R):
            for c in range(g.C):
                b=g.blk[r][c]
                if b and b[0] in('box','vase'): d[b[0]]+=b[1]
                elif b and b[0] in('crate','rune'): d[b[0]]+=1
                d['grass']+=g.grass[r][c]
                if g.cov[r][c]=='f': d['foliage']+=1
                if g.cov[r][c]=='s': d['slime']+=1
        for v in g.grp.values():
            if not v['alive']: continue
            if v['t']=='shelf': d['potion']+=v['hp']
            if v['t']=='bamboo': d['bamboo']+=v['hp']
            if v['t']=='bush': d['bush']+=v['hp'];d['grass']+=8*BUSHG
        d['bee']=max(0,g.sp.bees-g.bees)
        if g.goals is not None:
            for k in d:
                if k not in g.goals and not(k=='bush' and 'grass' in g.goals): d[k]=0
        return d if detail else sum(d.values())
    def won(g): return g.work()==0
    # ---- golpes
    def damage(g,r,c,color,power,step):
        if g.hole[r][c]: return
        if g.cov[r][c]: g.cov[r][c]=None;return
        b=g.blk[r][c]
        if not b: return
        t=b[0]
        if t=='box' or t=='vase':
            b[1]-=1
            if b[1]<=0: g.blk[r][c]=None
        elif t=='hive': g.bees+=1
        elif t=='rune':
            if power: g.blk[r][c]=None
        elif t=='crate':
            if power or color==b[3]: g.blk[r][c]=None
        else:
            v=g.grp[b[2]]
            if v.get('step')==step: return
            if t=='shelf' and not(power or color==v['color']): return
            v['step']=step;v['hp']-=1
            if t=='bamboo':
                rr,cc=v['cells'].pop(0);g.blk[rr][cc]=None
                if v['hp']<=0:
                    for rr,cc in v['cells']: g.blk[rr][cc]=None
                    v['alive']=False
            elif v['hp']<=0:
                v['alive']=False
                for rr,cc in v['cells']: g.blk[rr][cc]=None
                if t=='bush':
                    r0=min(a for a,_ in v['cells'])-1;c0=min(b_ for _,b_ in v['cells'])-1
                    for rr in range(r0,r0+4):
                        for cc in range(c0,c0+4):
                            if 0<=rr<g.R and 0<=cc<g.C and not g.hole[rr][cc] and not g.blk[rr][cc] and not g.grass[rr][cc]: g.grass[rr][cc]=BUSHG
    def kill(g,r,c):
        if g.pc[r][c] is not None: g.killed+=1
        g.pc[r][c]=None;g.grass[r][c]=max(0,g.grass[r][c]-1)
    def phit(g,r,c,step,queue):
        if not(0<=r<g.R and 0<=c<g.C) or g.hole[r][c]: return False
        if g.cov[r][c]: g.cov[r][c]=None;return False
        b=g.blk[r][c]
        if b: g.damage(r,c,None,True,step);return b[0] in('box','crate')
        p=g.pc[r][c]
        if p:
            if p[1]!=0: queue.append((r,c,None))
            else: g.kill(r,c)
        else: g.grass[r][c]=max(0,g.grass[r][c]-1)
        return False
    def fire(g,r,c,step,swapcolor=None):
        queue=[(r,c,swapcolor)]
        while queue:
            r,c,sc=queue.pop(0);p=g.pc[r][c]
            if not p or p[1]==0: continue
            k=p[1];g.kill(r,c)
            if k in('H','V'):
                for d in(-1,1):
                    i=1
                    while True:
                        rr,cc=(r,c+d*i) if k=='H' else (r+d*i,c)
                        if not(0<=rr<g.R and 0<=cc<g.C): break
                        if g.phit(rr,cc,step,queue): break
                        i+=1
            elif k=='B':
                for rr in range(r-2,r+3):
                    for cc in range(c-2,c+3):
                        if (rr,cc)!=(r,c): g.phit(rr,cc,step,queue)
            elif k=='P':
                for dr,dc in((0,1),(0,-1),(1,0),(-1,0)): g.phit(r+dr,c+dc,step,queue)
                t=g.targets()
                if t: rr,cc=g.rng.choice(t);g.phit(rr,cc,step,queue)
            elif k=='M':
                if sc is None:
                    cnt={}
                    for rr in range(g.R):
                        for cc in range(g.C):
                            q=g.pc[rr][cc]
                            if q and q[1]==0 and not g.cov[rr][cc]: cnt[q[0]]=cnt.get(q[0],0)+1
                    sc=max(cnt,key=cnt.get) if cnt else 0
                cells=[(rr,cc) for rr in range(g.R) for cc in range(g.C) if g.pc[rr][cc] and g.pc[rr][cc]==(sc,0) and not g.cov[rr][cc]]
                for rr,cc in cells: g.kill(rr,cc)
                hit=set()
                for rr,cc in cells:
                    for dr,dc in((0,1),(0,-1),(1,0),(-1,0)):
                        a,b=rr+dr,cc+dc
                        if 0<=a<g.R and 0<=b<g.C and (a,b) not in hit and (g.blk[a][b] or g.cov[a][b]): hit.add((a,b));g.damage(a,b,sc,False,step)
    def targets(g):
        t=[];d=g.work(True)
        for r in range(g.R):
            for c in range(g.C):
                b=g.blk[r][c];cv=g.cov[r][c]
                if cv and (d['slime'] if cv=='s' else d['foliage']): t.append((r,c))
                elif cv: continue
                elif b:
                    key={'shelf':'potion','hive':'bee'}.get(b[0],b[0])
                    if d.get(key) or (b[0]=='bush' and d['grass']): t.append((r,c))
                elif g.grass[r][c] and d['grass']: t.append((r,c))
        return t
    # ---- combinações
    def ok(g,r,c):
        p=g.pc[r][c];return p is not None and p[1]==0 and not g.cov[r][c]
    def find(g):
        R,C=g.R,g.C;mark=[[0]*C for _ in range(R)]
        for r in range(R):
            c=0
            while c<C:
                if g.ok(r,c):
                    col=g.pc[r][c][0];e=c
                    while e+1<C and g.ok(r,e+1) and g.pc[r][e+1][0]==col: e+=1
                    if e-c>=2:
                        for i in range(c,e+1): mark[r][i]=max(mark[r][i],e-c+1)|64
                    c=e+1
                else: c+=1
        vm=[[0]*C for _ in range(R)]
        for c in range(C):
            r=0
            while r<R:
                if g.ok(r,c):
                    col=g.pc[r][c][0];e=r
                    while e+1<R and g.ok(e+1,c) and g.pc[e+1][c][0]==col: e+=1
                    if e-r>=2:
                        for i in range(r,e+1): vm[i][c]=e-r+1
                    r=e+1
                else: r+=1
        sq=[[False]*C for _ in range(R)]
        for r in range(R-1):
            for c in range(C-1):
                if g.ok(r,c) and g.ok(r+1,c) and g.ok(r,c+1) and g.ok(r+1,c+1):
                    col=g.pc[r][c][0]
                    if g.pc[r+1][c][0]==col==g.pc[r][c+1][0]==g.pc[r+1][c+1][0]:
                        sq[r][c]=sq[r+1][c]=sq[r][c+1]=sq[r+1][c+1]=True
        groups=[];seen=set()
        for r in range(R):
            for c in range(C):
                if (mark[r][c] or vm[r][c] or sq[r][c]) and (r,c) not in seen:
                    col=g.pc[r][c][0];st=[(r,c)];seen.add((r,c));cells=[]
                    while st:
                        a,b=st.pop();cells.append((a,b))
                        for dr,dc in((0,1),(0,-1),(1,0),(-1,0)):
                            x,y=a+dr,b+dc
                            if 0<=x<R and 0<=y<C and (x,y) not in seen and (mark[x][y] or vm[x][y] or sq[x][y]) and g.pc[x][y][0]==col: seen.add((x,y));st.append((x,y))
                    h=max((mark[a][b]&63) for a,b in cells);v=max(vm[a][b] for a,b in cells);s=any(sq[a][b] for a,b in cells)
                    kind='M' if max(h,v)>=5 else 'B' if (h>=3 and v>=3) else ('V' if h==4 else 'H') if max(h,v)==4 else 'P' if s else 0
                    groups.append((col,cells,kind))
        return groups
    def step_matches(g,step,pref=()):
        groups=g.find()
        if not groups: return False
        for col,cells,kind in groups:
            hit=set()
            for r,c in cells: g.kill(r,c)
            for r,c in cells:
                for dr,dc in((0,1),(0,-1),(1,0),(-1,0)):
                    a,b=r+dr,c+dc
                    if 0<=a<g.R and 0<=b<g.C and (a,b) not in hit and (g.blk[a][b] or g.cov[a][b]): hit.add((a,b));g.damage(a,b,col,False,step)
            if kind:
                spot=next((p for p in pref if p in cells),None) or g.rng.choice(cells)
                g.pc[spot[0]][spot[1]]=(-1,kind);g.created+={'H':6,'V':6,'B':9,'P':5,'M':10}[kind]
        return True
    def fixed(g,r,c): return g.cov[r][c]=='s'
    def gravity(g):
        R,C=g.R,g.C
        while True:
            moved=False
            for r in range(R-1,-1,-1):
                for c in range(C):
                    if g.hole[r][c] or g.blk[r][c] or g.pc[r][c] is not None: continue
                    if g.ent[r][c]: g.pc[r][c]=(g.rng.randrange(g.nc),0);moved=True;continue
                    if (r,c) in g.exit:
                        er,ec=g.exit[(r,c)]
                        if g.pc[er][ec] is not None and not g.fixed(er,ec): g.pc[r][c]=g.pc[er][ec];g.pc[er][ec]=None;moved=True
                        continue
                    if r>0 and g.pc[r-1][c] is not None and not g.fixed(r-1,c) and not g.hole[r-1][c]:
                        g.pc[r][c]=g.pc[r-1][c];g.pc[r-1][c]=None;moved=True
            if moved: continue
            for r in range(R-1,0,-1):
                for c in range(C):
                    if g.hole[r][c] or g.blk[r][c] or g.pc[r][c] is not None or g.ent[r][c]: continue
                    # só escorrega na diagonal quem não tem de onde receber por cima
                    if g.feeds(r-1,c): continue
                    for dc in (-1,1):
                        cc=c+dc
                        if 0<=cc<C and g.pc[r-1][cc] is not None and not g.fixed(r-1,cc) and not g.hole[r-1][cc] and not g.blk[r-1][cc]:
                            g.pc[r][c]=g.pc[r-1][cc];g.pc[r-1][cc]=None;moved=True;break
                    if moved: break
                if moved: break
            if not moved: return
    def feeds(g,r,c):
        # a casa (r,c) ainda pode entregar peça para baixo?
        while r>=0:
            if g.hole[r][c] or g.blk[r][c]: return False
            if g.pc[r][c] is not None: return not g.fixed(r,c)
            if g.ent[r][c] or (r,c) in g.exit: return True
            r-=1
        return False
    def resolve(g,pref=(),steps=99,grav=True):
        n=0
        while n<steps:
            n+=1;g.stepid=getattr(g,'stepid',0)+1
            if not g.step_matches(g.stepid,pref if n==1 else ()): break
            if grav: g.gravity()
            else: break
    # ---- jogadas
    def movable(g,r,c): return (not g.hole[r][c]) and g.pc[r][c] is not None and not g.cov[r][c]
    def would_match(g,r,c):
        if not g.ok(r,c): return False
        col=g.pc[r][c][0];R,C=g.R,g.C
        def same(a,b): return 0<=a<R and 0<=b<C and g.ok(a,b) and g.pc[a][b][0]==col
        n=1;i=1
        while same(r,c-i): n+=1;i+=1
        i=1
        while same(r,c+i): n+=1;i+=1
        if n>=3: return True
        n=1;i=1
        while same(r-i,c): n+=1;i+=1
        i=1
        while same(r+i,c): n+=1;i+=1
        if n>=3: return True
        for dr in(-1,1):
            for dc in(-1,1):
                if same(r+dr,c) and same(r,c+dc) and same(r+dr,c+dc): return True
        return False
    def moves(g):
        out=[]
        for r in range(g.R):
            for c in range(g.C):
                if not g.movable(r,c): continue
                for dr,dc in((0,1),(1,0)):
                    a,b=r+dr,c+dc
                    if not(a<g.R and b<g.C) or not g.movable(a,b): continue
                    p,q=g.pc[r][c],g.pc[a][b]
                    if p[1]!=0 or q[1]!=0: out.append((r,c,a,b,True));continue
                    if p[0]==q[0]: continue
                    g.pc[r][c],g.pc[a][b]=q,p
                    if g.would_match(r,c) or g.would_match(a,b): out.append((r,c,a,b,False))
                    g.pc[r][c],g.pc[a][b]=p,q
        return out
    def apply(g,m,full=True):
        r,c,a,b,pu=m;p,q=g.pc[r][c],g.pc[a][b];g.pc[r][c],g.pc[a][b]=q,p
        g.stepid=getattr(g,'stepid',0)+1
        if pu:
            for (x,y),other in(((r,c),(a,b)),((a,b),(r,c))):
                z=g.pc[x][y]
                if z and z[1]!=0:
                    o=g.pc[other[0]][other[1]]
                    g.fire(x,y,g.stepid,o[0] if (o and o[1]==0) else None)
            if full: g.gravity();g.resolve()
        else: g.resolve(pref=((r,c),(a,b)),steps=99 if full else 1,grav=full)
    def shuffle(g):
        cells=[(r,c) for r in range(g.R) for c in range(g.C) if g.ok(r,c)]
        for _ in range(200):
            cols=[g.pc[r][c] for r,c in cells];g.rng.shuffle(cols)
            for (r,c),p in zip(cells,cols): g.pc[r][c]=p
            if not g.find() and g.moves(): return True
        for r,c in cells: g.pc[r][c]=(g.rng.randrange(g.nc),0)
        g.resolve();return bool(g.moves())
    def choose(g):
        ms=g.moves()
        if not ms:
            if not g.shuffle(): return None
            ms=g.moves()
            if not ms: return None
        w0=g.work();best=None;bs=-1e9;runes=g.work(True)['rune']
        for m in ms:
            n=g.clone();c0=n.created;n.apply(m,full=False)
            prog=w0-n.work();made=n.created-c0
            s=prog*10+made*(2.5 if runes else 1.0)+g.rng.random()+m[0]*0.3
            if m[4] and prog<=0: s-=6      # não gastar power-up à toa
            if s>bs: bs=s;best=m
        return best
def play(sp,seed,cap=70):
    rng=random.Random(seed);g=Game(sp,rng);w0=g.work();g.resolve()
    if not g.moves(): g.shuffle()
    n=0;g.killed=0
    while not g.won() and n<cap:
        m=g.choose()
        if m is None: break
        g.apply(m);n+=1
    return (n if g.won() else cap+1, g.killed/max(1,n), w0)
def measure(sp,games=120,seed0=1,cap=70):
    raw=[play(sp,seed0+i,cap) for i in range(games)];res=sorted(x[0] for x in raw);ppm=sum(x[1] for x in raw)/len(raw);w0=raw[0][2]
    q=lambda f:res[min(len(res)-1,int(f*len(res)))]
    return dict(p25=q(.25),med=q(.5),p75=q(.75),mean=sum(res)/len(res),win=sum(1 for x in res if x<=sp.moves)/len(res),res=res,ppm=ppm,w0=w0,stuck=sum(1 for x in res if x>cap)/len(res))
GOALMAP={'Caixa':'box','Vasos':'vase','Abelhas':'bee','Caixotes':'crate','Pocoes':'potion','Bambu':'bamboo','Runas':'rune','Grama':'grass','Folhagem':'foliage','Slime':'slime','Arbustos':'bush'}
def from_asset(n,drop=()):
    import lv
    fields,info=lv.parse(n);rows_,cols_,cells=fields[0]
    rows=[];cover=[];enter=[];portals={}
    for r in range(rows_):
        a='';b='';e=[]
        for c in range(cols_):
            cell=cells[r*cols_+c];x,y=lv.letters(cell)
            if cell['tp']: portals[(c,r)]=cell['link'];x='.'
            if cell['back']!=(-1,-1): x='.'
            a+=x[0];b+=y if y!=' ' else '.';e.append(cell['enter'])
        rows.append(a);cover.append(b);enter.append(e)
    goals=set(GOALMAP[t] for t,_ in info['targets'] if t in GOALMAP)-set(drop)
    bees=dict(info['targets']).get('Abelhas',0)
    return Spec(rows,cover,bees,info['limit'],info['colors'],goals,enter,portals),info
