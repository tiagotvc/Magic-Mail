import re,sys,os
D='Assets/SweetSugar/Resources/Levels/'
TN=['CollectItems','Ingredients','Grama','Jelly','Caixa','Stars','Marsh','MachineLetters','Ice','Cubby','FlyingLetters','RoutePotions','Mailbags','BagOpenings','EnchStone','Inkwell','Safe','SortSignals','Tapes','Slime','Folhagem','Vasos','Arbustos','Bambu','Abelhas','Pocoes','Caixotes','Runas']
def parse(n):
    t=open(D+f'Level_{n}.asset',encoding='utf-8').read()
    fields=[]
    for fb in re.split(r'\n    - maxRows: ',t)[1:]:
        rows=int(fb.split('\n')[0]);cols=int(re.search(r'maxCols: (\d+)',fb)[1])
        cells=[]
        for cb in re.split(r'\n      - blocks:',fb)[1:]:
            types=[int(x) for x in re.findall(r'squareType: (\d+)',cb.split('spawners:')[0])]
            it=int(re.search(r'ItemType: (\d+)',cb)[1]);ent=int(re.search(r'enterSquare: (\d)',cb)[1])
            tp=int(re.search(r'isEnterTeleport: (\d)',cb)[1]);ln=re.search(r'teleportCoordinatesLinked: \{x: (-?\d+), y: (-?\d+)\}',cb)
            bk=re.search(r'teleportCoordinatesLinkedBack: \{x: (-?\d+), y: (-?\d+)\}',cb)
            cells.append(dict(types=types,item=it,enter=ent,tp=tp,link=(int(ln[1]),int(ln[2])),back=(int(bk[1]),int(bk[2]))))
        fields.append((rows,cols,cells))
    g=lambda k:re.search(r'\n    '+k+r': (\S*)',t)
    info=dict(limit=int(g('limit')[1]),colors=int(g('colorLimit')[1]),diff=int(re.search(r'difficulty: (\d)',t)[1]),stars=[int(g(f'star{i}')[1]) for i in (1,2,3)],primary=re.search(r'\n    target:\n      name: (\w+)',t)[1])
    tt=open(D+f'Targets/TargetLevel{n}.asset',encoding='utf-8').read()
    info['targets']=[(TN[int(a)],int(b)) for a,b in re.findall(r'targetType:\n\s+type: (\d+)\n.*?count: (-?\d+)',tt,re.S)]
    return fields,info
def letters(c):
    ty=[x for x in c['types'] if x not in(1,)]
    if not c['types'] or 0 in c['types'] and len(set(c['types']))==1: return '-',' '
    cover=' '
    if ty and ty[-1] in(22,23) and len(ty)>1: cover='f' if ty[-1]==22 else 's'; ty=ty[:-1]
    g=2 in ty; r=[x for x in ty if x!=2]
    if not r: b='g' if g else '.'
    else:
        x=r[0]
        if x==4: b=('cd'[min(len(r),2)-1]); b=b.upper() if g else b
        elif x==26: b='V' if g else 'v'
        elif x==27: b='h'
        elif x==22: b='f'
        elif x==23: b='s'
        elif x==24: b='B'
        elif x==25: b='b'
        elif x==38: b='r'
        elif 28<=x<=32: b='5678?'[[0,1,2,4,3].index(x-28)] if x-28 in(0,1,2,4) else '9'
        elif 33<=x<=37: b={0:'R',1:'Y',2:'G',3:'A',4:'P'}[x-33]
        else: b='?'+str(x)
        if g and b in 'fsBhr': b=b+'+g'
    if c['item']: b={5:'>',4:'^',3:'*',2:'F',1:'M'}.get(c['item'],'i%d'%c['item']) if b=='.' else b
    if c['tp']: b='@'
    if c['back']!=(-1,-1): b='o'
    return b,cover
def show(n):
    fields,info=parse(n)
    print(f"== Fase {n}  jogadas {info['limit']}  cores {info['colors']}  dif {info['diff']}  metas {info['targets']}  principal {info['primary']}  estrelas {info['stars']}")
    for rows,cols,cells in fields:
        cnt={}
        for r in range(rows):
            a='';b=''
            for c in range(cols):
                x,y=letters(cells[r*cols+c]);a+=x[0];b+=(y if y!=' ' else ('-' if x=='-' else '.'))
                for k in (x[0],y):
                    if k not in '.- ': cnt[k]=cnt.get(k,0)+1
            print('   '+a+'     '+b)
        print('   contagem',cnt)
if __name__=='__main__':
    for a in sys.argv[1:]:
        if '-' in a: lo,hi=map(int,a.split('-'));[show(i) for i in range(lo,hi+1)]
        else: show(int(a))
