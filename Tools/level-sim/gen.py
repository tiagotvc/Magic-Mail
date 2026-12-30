# Gera Level_N.asset e TargetLevelN.asset a partir de um mapa de letras, no mesmo formato que o Editor de fases grava.
import re,os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
ROOT=None
def L(n): return os.path.join(ROOT,'Assets/SweetSugar/Resources/Levels',f'Level_{n}.asset')
def T(n): return os.path.join(ROOT,'Assets/SweetSugar/Resources/Levels/Targets',f'TargetLevel{n}.asset')
rd=lambda p:open(p,encoding='utf-8',newline='').read()
def wr(p,t): open(p,'w',encoding='utf-8',newline='').write(t)
BASE={'c':[4],'d':[4,4],'C':[2,2,4],'D':[2,2,4,4],'g':[2,2],'v':[26],'V':[2,2,26],'h':[27],'f':[22],'s':[23],'B':[24],'b':[25],'r':[38],
      '5':[28],'6':[29],'7':[30],'8':[32],'R':[33],'Y':[34],'G':[35],'P':[37]}
ITEM={'>':5,'^':4,'*':3,'F':2,'M':1}
GOALTYPE={'SolidBlock':4,'Vases':21,'Bees':24,'ColorCrates':26,'Potions':25,'Bamboo':23,'Runes':27,'SugarSquare':2,'Foliage':20,'Moss':19}
def goals_of(rows,cover):
    m=''.join(rows);cv=m+''.join(cover or [])
    g=[]
    if any(x in m for x in 'cdCD'): g.append('SolidBlock')
    if any(x in m for x in 'vV'): g.append('Vases')
    if 'h' in m: g.append('Bees')
    if any(x in m for x in 'RYGP'): g.append('ColorCrates')
    if any(x in m for x in '5678'): g.append('Potions')
    if 'b' in m: g.append('Bamboo')
    if 'r' in m: g.append('Runes')
    if any(x in m for x in 'gCDVB'): g.append('SugarSquare')
    if 'f' in cv: g.append('Foliage')
    if 's' in cv: g.append('Moss')
    return g
def count(goal,rows,cover,bees):
    m=''.join(rows);cv=m+''.join(cover or [])
    if goal=='Bees': return bees
    if goal=='Vases': return sum(m.count(x) for x in 'vV')
    if goal=='ColorCrates': return sum(m.count(x) for x in 'RYGP')
    if goal=='Potions': return sum(m.count(x) for x in '5678')//4*6
    if goal=='Bamboo': return sum(r.count('b')-1 for r in rows if 'b' in r)
    if goal=='Runes': return m.count('r')
    if goal=='Foliage': return cv.count('f')
    return 0
_cache={}
def harvest():
    if _cache: return _cache
    plain=hole=None;items={};tsec={};subs={};tblk={}
    for n in range(41,101):
        t=rd(L(n))
        if '\r\n' in t: raise SystemExit('CRLF em '+L(n))
        fb=t.split('\n    - maxRows: ')[1]
        cs=fb.split('\n      - blocks:')[1:];cs[-1]=cs[-1].split('\n      bombTimer')[0]
        for cb in cs:
            ty=re.findall(r'squareType: (\d+)',cb.split('spawners:')[0]);it=int(re.search(r'ItemType: (\d+)',cb)[1])
            if ty==['1'] and it==0 and plain is None and 'isEnterTeleport: 0' in cb and 'LinkedBack: {x: -1' in cb: plain=cb
            if ty==['0'] and hole is None: hole=cb
            if it and it not in items: items[it]=re.search(r'\n        item:\n.*?\n        startWithoutItem',cb,re.S)[0]
        name=re.search(r'\n    target:\n      name: (\w+)',t)[1]
        a=t.index('\n    target:\n');b=t.index('\n    limitType:');c=t.index('\n    subTargetsContainers:');d=t.index('\n    generateIngredientOnlyFromSpawner')
        tsec.setdefault(name,t[a:b]);subs.setdefault(name,t[c:d])
        tt=rd(T(n));parts=tt.split('\n    - targetType:\n')
        for p in parts[1:]:
            ty=int(re.match(r'\s+type: (\d+)',p)[1]);p=re.sub(r'(CountDrawer:\n\s+count: )-?\d+',r'\g<1>COUNT',p)
            p=p.rstrip('\n');tblk.setdefault(ty,p)
        _cache['thead']=parts[0]
    _cache.update(plain=plain,hole=hole,items=items,tsec=tsec,subs=subs,tblk=tblk);return _cache
def cell_text(h,c,r,types,enter,item=0,link=None,back=None,ishole=False):
    if ishole:
        s=h['hole'];s=re.sub(r'position: \{x: \d+, y: \d+\}',f'position: {{x: {c}, y: {r}}}',s);return s
    s=h['plain']
    extra=''.join(f"\n        - squareType: {t}\n          anotherSquare: 0\n          originalPos: {{x: {c}, y: {r}}}\n          rotate: 0\n          size: {{x: 1, y: 1}}" for t in types)
    i=s.index('\n        spawners:');s=s[:i]+extra+s[i:]
    s=re.sub(r'\n        position: \{x: \d+, y: \d+\}',f'\n        position: {{x: {c}, y: {r}}}',s)
    s=re.sub(r'enterSquare: \d',f'enterSquare: {1 if enter else 0}',s)
    if link: s=s.replace('isEnterTeleport: 0','isEnterTeleport: 1').replace('teleportCoordinatesLinked: {x: -1, y: -1}',f'teleportCoordinatesLinked: {{x: {link[0]}, y: {link[1]}}}')
    if back: s=s.replace('teleportCoordinatesLinkedBack: {x: -1, y: -1}',f'teleportCoordinatesLinkedBack: {{x: {back[0]}, y: {back[1]}}}')
    if item:
        s=re.sub(r'\n        item:\n.*?\n        startWithoutItem',lambda m:h['items'][item],s,flags=re.S)
    return s
def build(n,rows,cover,bees,moves,colors,diff,stars=None,goals=None,primary=None,counts=None):
    h=harvest();t=rd(L(n));R=len(rows);C=len(rows[0]);cover=cover or ['.'*C]*R
    pos={ch:(c,r) for r,row in enumerate(rows) for c,ch in enumerate(row) if ch in '1234wxyz'}
    link={};back={}
    for a,b in zip('1234','wxyz'):
        if a in pos: link[pos[a]]=pos[b];back[pos[b]]=pos[a]
    def hole(c,r): return rows[r][c]=='-'
    cells=[];layers=1
    total=max(81,R*C)
    for i in range(total):
        c,r=i%C,i//C
        if r>=R or hole(c,r): cells.append(cell_text(h,c,r,[],0,ishole=True));continue
        ch=rows[r][c];types=list(BASE.get(ch,[]));cv=cover[r][c]
        if cv=='f': types.append(22)
        if cv=='s': types.append(23)
        enter=ch!='h' and (r==0 or hole(c,r-1) or rows[r-1][c]=='h') and (c,r) not in back
        cells.append(cell_text(h,c,r,types,enter,ITEM.get(ch,0),link.get((c,r)),back.get((c,r))))
        layers=max(layers,1+len(types))
    a=t.index('\n    - maxRows: ');b=t.index('\n      bombTimer')
    field=f"\n    - maxRows: {R}\n      maxCols: {C}\n      noRegenLevel: 0\n      scrollLevel: 0\n      levelSquares:"+''.join('\n      - blocks:'+x for x in cells)
    t=t[:a]+field+t[b:]
    t=re.sub(r'(\n      bombTimer: \d+\n      layers: )\d+',lambda m:m[1]+str(layers),t,count=1)
    goals=goals or goals_of(rows,cover);primary=primary or goals[0]
    a=t.index('\n    target:\n');b=t.index('\n    limitType:');t=t[:a]+h['tsec'][primary]+t[b:]
    a=t.index('\n    subTargetsContainers:');b=t.index('\n    generateIngredientOnlyFromSpawner');t=t[:a]+h['subs'][primary]+t[b:]
    t=re.sub(r'(\n  levelData:\n    difficulty: )\d',lambda m:m[1]+str(diff),t,count=1)
    t=re.sub(r'(\n    limit: )\d+',lambda m:m[1]+str(moves),t,count=1);t=re.sub(r'(\n    colorLimit: )\d+',lambda m:m[1]+str(colors),t,count=1)
    if stars:
        for k,v in zip((1,2,3),stars): t=re.sub(r'(\n    star%d: )\d+'%k,lambda m:m[1]+str(v),t,count=1)
    tt=h['thead']
    tt=re.sub(r'm_Name: TargetLevel\d+',f'm_Name: TargetLevel{n}',tt)
    for g in goals:
        cnt=(counts or {}).get(g,count(g,rows,cover,bees))
        tt+='\n    - targetType:\n'+h['tblk'][GOALTYPE[g]].replace('COUNT',str(cnt))
    return t,tt+'\n',goals
