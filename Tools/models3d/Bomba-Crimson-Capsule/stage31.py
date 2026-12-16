from pathlib import Path
import shutil,re,sys,hashlib,json
root=Path(__file__).resolve().parent
proj=root.parents[2]
bk=proj/'Backups/bomba-rubi-2d-20261214-31'
out=root/'Candidate'
art='Assets/RoyalAves/Art/Specials/dinamite-idle.png'
prefab='Assets/SweetSugar/Resources/Items/PACKAGE.prefab'
fx='Assets/RoyalAves/Scripts/Effects/'
ed='Assets/RoyalAves/Editor/'
it='Assets/SweetSugar/Scripts/Items/'
assets='Assets/Royal Postman Art/Resources/Boosters/RubyBomb'
def get(file):return (bk/file).read_text(encoding='utf-8-sig')
def write(file,s):
    path=out/file
    path.parent.mkdir(exist_ok=True,parents=True)
    orig=(bk/file).read_bytes()
    raw=s.replace('\n','\r\n' if b'\r\n' in orig else '\n').encode('utf-8')
    if orig.startswith(b'\xef\xbb\xbf'):raw=b'\xef\xbb\xbf'+raw
    path.write_bytes(raw)
def sub(file,changes):
    s=get(file)
    for a,b in changes:
        assert a in s, (file,a)
        s=s.replace(a,b)
    write(file,s)
# The static sprite is shared with the UI, animator and catalog. Keep its GUID.
sub(art+'.meta',[('spriteMeshType: 1','spriteMeshType: 0'),('spritePivot: {x: 0.5025, y: 0.45}','spritePivot: {x: 0.5, y: 0.493}'),('spritePixelsToUnits: 262.6904','spritePixelsToUnits: 461.76047'),('textureCompression: 2\n    compressionQuality: 50','textureCompression: 0\n    compressionQuality: 50')])
shutil.copyfile(root/'Bomba_31.png',out/art)
shutil.copytree(root/'Unity31',out/assets,dirs_exist_ok=True)
shutil.copyfile(root/'RubyBomb.meta',out/(assets+'.meta'))
sub(prefab,[('a97c105638bdf8b4a8650670310a4cd3','810ecbba67fe5d91b8d2589fb7663441')])
sub(ed+'RoyalAvesAssetImporter.cs',[
('settings.spritePivot = RoyalAvesDinamiteBuilder.SpritePivot;', '''// A cápsula precisa das UVs do quadro inteiro para o vidro e o botão.
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spritePivot = new Vector2(.5f, .493f);'''),
('if (assetPath.StartsWith("Assets/RoyalAves/Art/Pieces/"))\n            {\n                // Preserve','if (assetPath == RoyalAvesDinamiteBuilder.IdlePath || assetPath.StartsWith("Assets/RoyalAves/Art/Pieces/"))\n            {\n                // Preserve')])
write(fx+'BombPress.cs',(root/'BombPress.cs').read_text())
sub(it+'ItemPackage.cs',[('RoyalAves.Effects.TntFuseFlame.Attach(this);','RoyalAves.Effects.BombPress.Bind(GetSpriteRenderer());')])
s=get(it+'ItemDestroyAnimation.cs')
assert s.count('if(press!=null)press.Set(click);')==2
s=s.replace('if(press!=null)press.Set(click);','press?.Set(grow);',1).replace('if(press!=null)press.Set(click);','press?.Set(t / ClickAt);')
s=s.replace('                    RoyalAves.Effects.TntBox.StepUse(mainVisual,time,anticipation,Time.deltaTime);      // caixa TNT: gira cada vez mais rápido até explodir\n','')
s=s.replace('            RoyalAves.Effects.TntBox.EndUse(mainVisual);\n','').replace('RoyalAves.Effects.TntBox.EndUse(mainVisual);','')
s=s.replace('// (o pavio queimando era da arte antiga, a dinamite; o barril novo arma com o clique da tampa)','// O botão termina de descer no instante do som, tanto no uso simples quanto no duplo.')
write(it+'ItemDestroyAnimation.cs',s)
s=get(fx+'TntBox.cs')
s='// Bomba Rubi. O sprite mantém o nome e o GUID compartilhados pela UI e pelo Animator.\n// Os pontos do relógio e do pavio só existem para compatibilidade com os componentes antigos.\n'+s[s.index('using UnityEngine;'):]
s=s[:s.index('        /// Ativação da bomba sozinha')].rstrip()+'\n    }\n}\n'
write(fx+'TntBox.cs',s)
sub(fx+'PowerUpVfx.cs',[('            BombClock.Sweep(a, seconds);      // o ponteiro dá a volta e o mostrador fica vermelho até a explosão\n','')])
# Do not draw a second, unpressed button or a copy of the static liquid during charging.
s=get(fx+'PowerUpVfxPlayerBomb.cs')
a=s.index('        sealed class BombArmEffect')
head,s=s[:a],s[a:]
s=s.replace('ring, star, hot, lit;', 'ring, star, hot;')
s=s.replace('            readonly SpriteRenderer[] outline = new SpriteRenderer[3];\n','')
s=s.replace('                for (var i = 0; i < outline.Length; i++) outline[i] = Add(GlowDot, 1);\n                lit = Add(GlowDot, 11);\n','')
a=s.index('                var scale = follow')
b=s.index('                var size = cell',a)
s=s[:a]+'''                // O shader acende a cápsula. Sobrepor a arte em repouso duplicaria o botão.
                var charge = f * f;
'''+s[b:]
s=s.replace('var top = center + Vector3.up * (radius * 0.95f);','''var top = center;
                if (source != null && source.sprite != null)
                {
                    // Centro do botão pressionado no quadro inclinado, em UV do sprite.
                    var sprite = source.sprite;
                    var local = (Vector2.Scale(sprite.rect.size, new Vector2(.604f, .801f)) - sprite.pivot) / sprite.pixelsPerUnit;
                    if (source.flipX) local.x = -local.x;
                    if (source.flipY) local.y = -local.y;
                    top = source.transform.TransformPoint(local);
                }''').replace('ringSize * 0.55f, A(X(Color.Lerp(s.glowCore, Color.white, 0.4f), warm), 1f - Smooth(k)));','ringSize * 0.55f, A(X(Color.Lerp(s.glowCore, Color.white, 0.4f), warm), 1f - Smooth(k)), -18f);')
write(fx+'PowerUpVfxPlayerBomb.cs',head+s)
s=get(fx+'PowerUpVfxPlayerPresence.cs')
a=s.index('        sealed class DoubleBombChargeEffect')
b=s.index('        sealed class DoubleBombBurstEffect')
part=s[a:b]
part=part.replace('source = new SpriteRenderer[2], back = new SpriteRenderer[2], lit = new SpriteRenderer[2];','back = new SpriteRenderer[2];')
part=re.sub(r'(?m)^ +(?:source\[i\] = t.GetComponent|lit\[i\] = Add|p.PlaceLit\(lit\[i\]).*\n','',part)
write(fx+'PowerUpVfxPlayerPresence.cs',s[:a]+part+s[b:])
s=get(ed+'PowerUpVfxPreviewWindow.cs')
s=s.replace('            if (texture == null) return spriteMaterial;','''            if (texture == null) return spriteMaterial;
            if (TntBox.IsRest(sprite) && BombPress.RubyMaterial != null) return BombPress.RubyMaterial;''',1)
a=s.index('        // Fogo do pavio da caixa TNT:')
s=s[:a]+s[s.index('        // Poção de cores (líquido',a):]
a=s.index('            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(false))\n                if (sr.enabled && TntBox.IsRest')
s=s[:a]+s[s.index('            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(false))\n                if (sr.enabled && ColorPotion.IsRest',a):]
a=s.index('            for (var i = fuses.Count')
s=s[:a]+s[s.index('            ColorPotion.ManualTime(dt);',a):]
s=s.replace('                    BombClock.Sweep(main.transform, s.doubleChargeSeconds);      // o ponteiro dá a volta e o mostrador fica vermelho\n','')
s=s.replace('                    // o clique de granada: a tampa afunda e salta fora girando, quadro a quadro','                    // O botão já está abaixado no clique, como na partida.')
s=s.replace('BombPress.Begin(main, MaterialFor)','BombPress.Begin(main)').replace('var pressStart = clock + s.doubleChargeSeconds * clickAt;','var pressStart = clock;').replace('var pressSeconds = s.doubleChargeSeconds * (1f - clickAt);','var pressSeconds = s.doubleChargeSeconds * clickAt;')
write(ed+'PowerUpVfxPreviewWindow.cs',s)
print('staged',len(list(out.rglob('*.*'))))
