from pathlib import Path
import os,re,shutil
base=Path(__file__).resolve().parent
test=Path(os.environ['LOCALAPPDATA'])/'MagicMailRubyTest1214'/'Preview'
candidate=base/'Candidate'
for f in (candidate/'Assets').rglob('*'):
    if f.is_dir(): continue
    rel=f.relative_to(candidate)
    if f.suffix=='.cs' and f.name not in ('BombPress.cs','TntBox.cs'):continue
    t=test/rel;t.parent.mkdir(exist_ok=True,parents=True)
    if f.suffix!='.prefab':shutil.copyfile(f,t);continue
    # This isolated project only needs PACKAGE's transforms and two renderers.
    blocks=re.split(r'(?=^--- !u!)',f.read_text(),flags=re.M)
    items=[s for s in blocks if s.startswith(('%','--- !u!4 ','--- !u!1 ','--- !u!212 '))]
    ids=set(re.findall(r'^--- !u!\d+ &(\d+)',''.join(items),flags=re.M))
    yaml=re.sub(r'^  - component: \{fileID: (\d+)\}\n',lambda m:m[0] if m[1] in ids else '',''.join(items),flags=re.M)
    t.write_text(yaml.replace('m_TagString: PACKAGE','m_TagString: Untagged'))
shutil.copyfile(base/'RubyBoard31.cs',test/'Assets/MagicMailRuby/Editor/RubyBoard31.cs')
