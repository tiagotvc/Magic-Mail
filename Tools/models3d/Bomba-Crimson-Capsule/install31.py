from pathlib import Path
from hashlib import sha256
import shutil, json,sys
folder=Path(__file__).resolve().parent
repo=folder.parents[2]
backup=repo/'Backups/bomba-rubi-2d-20261214-31'
stage=folder/'Candidate'
items=sorted(p.relative_to(stage) for p in stage.rglob('*') if p.is_file())
def h(path):return sha256(path.read_bytes()).hexdigest() if path.is_file() else None
if '--install' in sys.argv:
    assert len(items)==23
    for f in items:
        assert h(repo/f)==h(backup/f),str(f)
        assert str(f).startswith('Assets')
    for f in items:
        (repo/f).parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(stage/f,repo/f)
for f in items:
    assert h(repo/f)==h(stage/f) or f.suffix=='.meta',str(f)
    if f.suffix=='.meta':
        def guid(path):return next(x for x in path.read_text().splitlines() if x.startswith('guid: '))
        assert guid(repo/f)==guid(stage/f)
evidence=[{'path':f.as_posix(),'prior':h(backup/f),'installed':h(repo/f),'staged':h(stage/f)} for f in items]
(folder/'installed31.json').write_text(json.dumps(evidence,indent=2))
print('checked',len(items),'files')
