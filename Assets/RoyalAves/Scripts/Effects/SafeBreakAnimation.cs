using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    // Visual controller only. Call Hit(true) from a valid special; Hit(false) only shakes.
    // Five static states, never a frame-by-frame sprite animation. No campaign/economy writes.
    // Arte V2: seis estados (o sexto é o cofre vazio) e seis peças soltas; a cada golpe a peça daquele estágio se
    // desprende e cai. Sem as peças, vale o comportamento antigo (lascas recortadas do próprio desenho).
    public sealed class SafeBreakAnimation : MonoBehaviour
    {
        [SerializeField] Sprite[] stages=new Sprite[5];
        [Tooltip("Arte V2: a peça que se solta em cada golpe (válvula, disco, miolo rachado, porta, moedas) e, por último, o corpo vazio.")]
        [SerializeField] Sprite[] parts=new Sprite[0];
        [SerializeField] Material paint;
        [SerializeField] float bodyWidth=1.8f;
        struct TimedBurst {public SafeDebrisEffect effect;public float start;}
        readonly List<TimedBurst> bursts=new List<TimedBurst>();
        sealed class FallingPart {public Transform node;public SpriteRenderer renderer;public Vector3 origin,velocity;public float spin,start,life;}
        readonly List<FallingPart> falling=new List<FallingPart>();
        // Cofre dos livros (moldura de 430 px): onde fica o centro de cada peça, em fração da largura da moldura a partir do
        // centro (x para a direita, y para cima). Ordem dos golpes: cadeado, porta, livros 03, 02, 01 e, por último, o cofre.
        static readonly Vector2[] PartOffset={new Vector2(.0105f,.1128f),new Vector2(.0093f,-.0291f),new Vector2(-.2105f,-.1163f),new Vector2(.0919f,.0023f),new Vector2(.1535f,-.0826f),Vector2.zero};
        // Impulso de cada peça (em larguras do cofre por segundo) e giro em graus por segundo. A porta cai para o lado das dobradiças.
        static readonly Vector2[] PartVelocity={new Vector2(.10f,1.00f),new Vector2(-.34f,.62f),new Vector2(-.30f,.95f),new Vector2(.05f,1.10f),new Vector2(.30f,.90f),new Vector2(0,.30f)};
        static readonly float[] PartSpin={-90,38,110,-60,-70,8};
        static Material plain;
        bool UseParts => parts!=null && parts.Length==6 && stages.Length==6 && Array.TrueForAll(parts,s=>s!=null);
        [SerializeField] SpriteRenderer view;
        int hits;
        float clock, lastHit=-10, lastDamage=-10, openedAt=-1;
        bool completed;
        public bool Automatic {get;set;}=true;
        public int Hits => hits;
        /// Golpes de especial até quebrar: um por estado da arte nova (seis), cinco na arte antiga.
        public int HitsToBreak => UseParts?stages.Length:5;
        public bool Completed => completed;
        public int BurstCount => bursts.Count;
        public event Action Finished;
        public SpriteRenderer View => view;
        public void Configure(Sprite[] images,Material material,Sprite[] looseParts=null)
        {
            if(images==null || (images.Length!=5 && images.Length!=6) || Array.Exists(images,s=>s==null))
                throw new ArgumentException("O cofre precisa de cinco estados estáticos (ou seis, com as peças soltas da arte V2).");
            stages=images;paint=material;parts=looseParts??new Sprite[0];EnsureView();ResetAnimation();
        }
        // A arte V2 é limpa: não precisa do corte de névoa do material antigo, que comeria as bordas macias.
        Material Paint()
        {
            if(!UseParts)return paint;
            if(plain==null)plain=new Material(Shader.Find("Sprites/Default")){hideFlags=HideFlags.HideAndDontSave};
            return plain;
        }
        void EnsureView()
        {
            if(view==null)
            {
                var child=new GameObject("SafeVisual");child.layer=gameObject.layer;child.transform.SetParent(transform,false);
                view=child.AddComponent<SpriteRenderer>();view.sharedMaterial=paint;
            }
            // Obstacles and their debris stay below flying power-ups. Apply this to the
            // serialized renderer too, so an existing prefab cannot retain the old tie.
            view.sortingLayerName=PowerUpEffectOrder.SortingLayer;
            view.sortingOrder=PowerUpEffectOrder.Value-10;
        }
        void Awake() {if(stages.Length>=5 && Array.TrueForAll(stages,s=>s!=null)){EnsureView();ResetAnimation();}}
        public void ResetAnimation()
        {
            foreach(var b in bursts)if(b.effect!=null)Release(b.effect.gameObject);
            bursts.Clear();ClearFalling();hits=0;clock=0;lastHit=lastDamage=-10;openedAt=-1;completed=false;
            EnsureView();SetStage(0);view.enabled=true;
        }
        void SetStage(int stage)
        {
            view.sprite=stages[stage];view.sharedMaterial=Paint();
            view.transform.localScale=Vector3.one*(bodyWidth/view.sprite.bounds.size.x);
            view.transform.localPosition=Vector3.zero;view.transform.localRotation=Quaternion.identity;
        }
        void Burst(Rect region,int count,int seed)
        {
            var effect=SafeDebrisEffect.Metal(view,region,count,seed);effect.Automatic=false;
            bursts.Add(new TimedBurst{effect=effect,start=clock});
        }
        void ClearFalling()
        {
            foreach(var part in falling)if(part.node!=null)Release(part.node.gameObject);
            falling.Clear();
        }
        // A peça do estágio se solta: dá um salto curto, gira e cai, sumindo no fim.
        void Drop(int index)
        {
            var sprite=parts[index];var stage=view.sprite;
            var node=new GameObject("SafePart"+(index+1));node.layer=gameObject.layer;node.transform.SetParent(transform,false);
            var renderer=node.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sharedMaterial=Paint();
            renderer.sortingLayerID=view.sortingLayerID;renderer.sortingOrder=view.sortingOrder+1+falling.Count;
            // Mesmo tamanho por pixel do desenho do cofre, qualquer que seja a importação de cada imagem.
            node.transform.localScale=Vector3.one*(bodyWidth/stage.rect.width*sprite.pixelsPerUnit);
            var origin=new Vector3(PartOffset[index].x,PartOffset[index].y)*bodyWidth+Vector3.back*.01f;
            node.transform.localPosition=origin;
            falling.Add(new FallingPart{node=node.transform,renderer=renderer,origin=origin,velocity=PartVelocity[index]*bodyWidth,spin=PartSpin[index],start=clock,life=index==5?.75f:.95f});
        }
        public bool Hit(bool special)
        {
            if(completed || openedAt>=0 || (special && clock-lastDamage<.2f))return false;
            lastHit=clock;
            if(!special)return false;
            lastDamage=clock;
            if(UseParts)
            {
                // Cada golpe solta a peça daquele estado; no último não sobra peça: o próprio cofre quebra (ver Shatter).
                if(hits<parts.Length-1)Drop(hits);
                hits++;
                if(hits<stages.Length)SetStage(hits);
                else openedAt=clock;
                return true;
            }
            switch(hits)
            {
                case 0:
                    Burst(new Rect(.1f,.4f,.28f,.23f),6,11);
                    Burst(new Rect(.62f,.4f,.28f,.23f),6,12);break;
                case 1:
                    Burst(new Rect(.39f,.57f,.06f,.05f),3,21);
                    Burst(new Rect(.55f,.4f,.05f,.05f),3,22);break;
                case 2: Burst(new Rect(.37f,.37f,.26f,.27f),9,31);break;
                case 3: Burst(new Rect(.19f,.19f,.62f,.63f),16,41);break;
            }
            hits++;
            if(hits<5)SetStage(hits);
            else openedAt=clock;
            return true;
        }
        void Shatter()
        {
            if(UseParts)
            {
                // Em jogo o cofre vazio estilhaça em cacos da própria arte; fora do Play (prévia do editor) ele só cai.
                if(Application.isPlaying)SpriteShatterEffect.Play(view);else Drop(parts.Length-1);
                view.enabled=false;completed=true;Finished?.Invoke();
                return;
            }
            // Only the four frame rails: the illustrated pile is replaced by independently flying coins.
            // Sample the clean closed-body texture for metal so coins painted over the bottom
            // rail in the concept never become stuck to a flying turquoise fragment.
            var openedSprite=view.sprite;
            view.sprite=stages[3];
            Burst(new Rect(0,0,.19f,1),6,51);
            Burst(new Rect(.81f,0,.19f,1),6,52);
            Burst(new Rect(.19f,0,.62f,.21f),6,53);
            Burst(new Rect(.19f,.81f,.62f,.19f),6,54);
            view.sprite=openedSprite;
            var coins=SafeDebrisEffect.Coins(view);coins.Automatic=false;
            bursts.Add(new TimedBurst{effect=coins,start=clock});
            view.enabled=false;completed=true;Finished?.Invoke();
        }
        public void Advance(float delta)
        {
            if(delta<0)throw new ArgumentOutOfRangeException(nameof(delta));
            clock+=delta;
            if(openedAt>=0 && !completed && clock-openedAt>=.16f)Shatter();
            if(view!=null && view.enabled)
            {
                float t=clock-lastHit;
                float shake=t<.18f?Mathf.Sin(t*100)*.035f*(1-t/.18f):0;
                view.transform.localPosition=new Vector3(shake,0);
            }
            for(int i=falling.Count-1;i>=0;i--)
            {
                var part=falling[i];float age=clock-part.start;
                if(part.node==null){falling.RemoveAt(i);continue;}
                if(age>=part.life){Release(part.node.gameObject);falling.RemoveAt(i);continue;}
                part.node.localPosition=part.origin+part.velocity*age+Vector3.down*(bodyWidth*2.6f*age*age);
                part.node.localRotation=Quaternion.Euler(0,0,part.spin*age);
                var color=Color.white;color.a=1-Mathf.Clamp01((age/part.life-.6f)/.4f);part.renderer.color=color;
            }
            for(int i=bursts.Count-1;i>=0;i--)
            {
                var b=bursts[i];float age=clock-b.start;
                if(age>=b.effect.Lifetime){Release(b.effect.gameObject);bursts.RemoveAt(i);}
                else b.effect.Sample(age);
            }
        }
        void Update() {if(Automatic && view!=null)Advance(Time.deltaTime);}
        static void Release(UnityEngine.Object value)
        {
            if(value is GameObject node)node.SetActive(false);
            if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);
        }
        void OnDestroy() {foreach(var b in bursts)if(b.effect!=null)Release(b.effect.gameObject);bursts.Clear();ClearFalling();}
    }
}
