from pathlib import Path
import os,uuid,json,shutil,re
base=Path(__file__).resolve().parent
src=Path(os.environ['LOCALAPPDATA'])/'MagicMailRubyTest1214/Preview/Assets/MagicMailRuby'
stage=base/'Unity31'
shader=(base/'RubyCapsule.shader').read_text().replace('Magic Mail/Ruby Capsule','RoyalAves/RubyBomb').replace('= 0.669','= 0.609')
a=shader.index('                float2 key')
b=shader.index('                if (c.a',a)
shader=shader[:a]+"""                // Eight camera-aligned crops of the plunger. UVs use the original 900 px canvas.
                float2 local = (uv - float2(.4,.68)) / float2(.4,.32);
                UNITY_BRANCH if (stroke > .5 && all(local > .008) && all(local < .992))
                {
                    float row = floor(stroke * .25);
                    float2 tile = float2(stroke - 4.*row, 1.-row);
                    c = tex2Dlod(_Button, float4((tile + local) * float2(.25,.5), 0, 0));
                }
"""+shader[b:]
a=shader.index('                    // Orthographic')
b=shader.index('                    #ifndef',a)
shader=shader[:a]+"""                    // Undo the signed camera offset and 18 degree roll before projecting
                    // the front of the tube (radius .689) at 31 degrees elevation.
                    float2 p = (uv-.5)*2.43 - float2(.037,.085);
                    float x = clamp(dot(p,float2(.951056516,-.309016994))/.689,-1.,1.);
                    float y = dot(p,float2(.309016994,.951056516));
                    float v = (y*1.1666334 + .689*.60086062*sqrt(saturate(1.-x*x))+.510)/.758;
                    float clock = (_Seconds<0. ? _Time.y : _Seconds);
                    float3 liquid = RubyTube(x, saturate(v), frac(clock*.25*_Speed), _Fill+.268*x, _Charge);
"""+shader[b:]
(stage/'RubyGlass.shader').write_text(shader)
mapping={}
for k in ['Button.png','Tube.png','Ruby.mat','RubyGlass.shader','RubyTube.cginc']:
    file=k+'.meta'
    text=(src/file).read_text()
    old=re.search('guid: ([a-f0-9]{32})',text).group(1)
    new=uuid.uuid5(uuid.NAMESPACE_URL,'magicmail/rubybomb31/'+k).hex
    mapping[old]=new
    (stage/file).write_text(text.replace(old,new))
mat=(src/'Ruby.mat').read_text().replace('0.669','0.609')
for a,b in mapping.items():mat=mat.replace(a,b)
(stage/'Ruby.mat').write_text(mat)
(base/'RubyBomb.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid5(uuid.NAMESPACE_URL,'magicmail/rubybomb31').hex+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
print('mat',mapping['20e08ac88bad92c4da7096abcce10dfa'])
