// Bomba TNT (barril roxo com cinta dourada; arte em Art/Specials/dinamite-idle.png): fogo roxo-rosado queimando na
// ponta do pavio o tempo todo enquanto ela está no tabuleiro (e durante a ativação, até explodir).
// Três chamas em gota sobrepostas (roxa por fora, rosa no meio, miolo quase branco), em modo aditivo, tremulando e
// balançando cada uma no seu ritmo; um brilho violeta em volta e brasas subindo.
// Só visual: não decide nada do jogo. Os valores ficam em PowerUpVfxPlayer > Bomba TNT: fogo do pavio.
using System;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class TntFuseSettings
        {
            [Tooltip("Liga o fogo no pavio.")]
            public bool enabled = true;
            [Tooltip("Ponta do pavio no desenho (0-1, a partir do canto de baixo à esquerda).")]
            public Vector2 tip = new Vector2(0.35f, 0.85f);      // ponta do pavio na caixa TNT de frente (virada para a frente e para a esquerda)
            [Tooltip("Altura da chama, em fração da altura do desenho da bomba.")]
            [Range(0.05f, 0.6f)] public float size = 0.3f;
            [Tooltip("Inclinação da chama, em graus (positivo = para a esquerda, para fora da ponta cortada).")]
            [Range(-45f, 45f)] public float lean = 15f;
            public Color outer = new Color(1f, 0.32f, 0.04f);
            public Color middle = new Color(1f, 0.68f, 0.1f);
            public Color core = new Color(1f, 0.97f, 0.72f);
            [Range(0f, 1.5f)] public float alpha = 1f;
            [Tooltip("Tremulação: quantas vezes por segundo a chama estica e encolhe.")]
            [Min(0f)] public float flicker = 9f;
            [Tooltip("Quanto ela balança para os lados, em graus.")]
            [Range(0f, 25f)] public float sway = 7f;
            [Tooltip("Brilho violeta em volta da ponta.")]
            [Range(0f, 1.5f)] public float glow = 0.55f;
            [Tooltip("Brasas subindo da chama.")]
            [Range(0, 24)] public int embers = 14;
            [Tooltip("Tamanho da chama em relação ao conjunto (o resto são as faíscas).")]
            [Range(0f, 1f)] public float flameScale = 0f;      // 0 = sem chama: só um brilho na ponta do pavio e as faíscas
            [Tooltip("Tamanho do brilho na ponta do pavio (quando não há chama), em alturas de chama.")]
            [Range(0.1f, 2f)] public float tipGlow = 0.75f;
            [Tooltip("Abertura do leque das faíscas, em graus.")]
            [Range(20f, 300f)] public float sparkFan = 190f;
            [Tooltip("Comprimento de cada faísca ao nascer, em alturas de chama.")]
            [Range(0.1f, 1.5f)] public float sparkLength = 0.55f;
            [Tooltip("Largura de cada faísca, em alturas de chama.")]
            [Range(0.02f, 0.3f)] public float sparkWidth = 0.13f;
            [Tooltip("Até onde as brasas sobem, em alturas de chama.")]
            [Min(0f)] public float emberRise = 1.3f;
        }

        [Header("Bomba TNT: fogo do pavio")]
        public TntFuseSettings tntFuse = new TntFuseSettings();
    }

    public sealed class TntFuseFlame : MonoBehaviour
    {
        const string ArtName = "dinamite-idle";      // só acende no desenho do barril TNT

        static PowerUpVfxPlayer.TntFuseSettings fallback;
        static PowerUpVfxPlayer.TntFuseSettings Settings =>
            PowerUpVfx.IsAvailable ? PowerUpVfx.Player.tntFuse : fallback ?? (fallback = new PowerUpVfxPlayer.TntFuseSettings());

        static Sprite tear, dot;

        /// Gota de fogo: bojo redondo embaixo, ponta fina em cima, borda macia. Pivô na base do bojo.
        static Sprite Tear => tear != null ? tear : tear = Make(96, 160, new Vector2(0.5f, 0.12f), (x, v) =>
        {
            const float bulb = 0.26f;
            var width = v < bulb ? 0.46f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((bulb - v) / bulb, 2f)))
                                 : 0.46f * Mathf.Pow(Mathf.Max(0f, 1f - (v - bulb) / (1f - bulb)), 1.4f);
            if (width <= 0.001f) return 0f;
            var edge = Mathf.Abs(x) / width;
            var a = Mathf.Clamp01((1f - edge) / 0.55f);
            return a * a * (3f - 2f * a) * Mathf.Clamp01(v / 0.05f);
        });

        /// Brilho redondo macio.
        static Sprite Dot => dot != null ? dot : dot = Make(64, 64, new Vector2(0.5f, 0.5f), (x, v) =>
        {
            var y = v * 2f - 1f;
            var r = Mathf.Sqrt(x * x * 4f + y * y);
            return r >= 1f ? 0f : Mathf.Pow(1f - r, 2f);
        });

        // x: -0,5..0,5 da largura; v: 0 (base) a 1 (topo)
        static Sprite Make(int w, int h, Vector2 pivot, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / w - 0.5f, (y + 0.5f) / h)));
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), pivot, h, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        ItemPackage bomb;
        SpriteRenderer view, halo, outer, middle, core;
        SpriteRenderer[] embers = new SpriteRenderer[0];
        Transform root;
        float clock, seed, shownAt;
        PowerUpArrivalMotion arrival;
        /// Tempo, em segundos, para o pavio pegar fogo depois que a bomba para de girar.
        public static float Ignite = 0.3f;
        bool shown, reported, lit, manual;
        // Mesma faísca em outra peça (a antena do seeker lanterna): ponta, inclinação, tamanho e que desenho conta como parado.
        bool other; Vector2 otherTip; float otherLean, otherScale = 1f; Func<Sprite, bool> otherRest;
        Vector2 Tip => other ? otherTip : TntBox.FuseTip;
        float Lean => other ? otherLean : TntBox.FuseLean;
        float manualDt;
        Func<Sprite, Material> materialFor;

        public static void Attach(ItemPackage bomb)
        {
            if (bomb == null) return;
            var flame = bomb.GetComponent<TntFuseFlame>();
            if (flame == null) flame = bomb.gameObject.AddComponent<TntFuseFlame>();
            flame.bomb = bomb;
            flame.seed = UnityEngine.Random.value * 10f;
            flame.reported = flame.lit = true;      // sem aviso no console a cada bomba
            flame.arrival = bomb.GetComponent<PowerUpArrivalMotion>();
            if (!TntBox.Barrel) BombClock.Attach(bomb);      // ponteiro e miolo do relógio (só a bomba antiga)
        }

        SpriteRenderer Layer(string name, Sprite sprite, float depth, bool additive = true)
        {
            var go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.0005f * depth);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            // (as chamas ficam em mistura normal: em soma de luz elas somem sobre o tabuleiro claro; só o brilho e as brasas somam)
            if (additive && PowerUpVfx.IsAvailable) { var material = PowerUpVfx.Player.AdditiveFor(sprite.texture); if (material != null) sr.sharedMaterial = material; }
            if (!additive && materialFor != null) sr.sharedMaterial = materialFor(sprite);
            return sr;
        }

        void Build()
        {
            root = new GameObject("TNT (fogo do pavio)").transform;
            root.gameObject.hideFlags = HideFlags.DontSave;
            root.SetParent(view.transform, false);
            halo = Layer("Brilho", Dot, 1);
            outer = Layer("Chama de fora", Tear, 2, false);
            middle = Layer("Chama do meio", Tear, 3, false);
            core = Layer("Miolo", Tear, 4, false);
        }

        void Hide()
        {
            if (!shown) return;
            shown = false;
            if (root != null) root.gameObject.SetActive(false);
        }

        /// Um passo fora do jogo (teste no editor).
        public void ManualStep() => LateUpdate();

        /// Para a janela de preview, que não tem a peça do jogo: o fogo num desenho solto da caixa TNT.
        /// Quem chama ManualStep(dt) a cada quadro é a janela. materialFor: o material que a janela usa por textura.
        public static TntFuseFlame Preview(SpriteRenderer view, Func<Sprite, Material> materialFor)
        {
            if (view == null) return null;
            var flame = view.GetComponent<TntFuseFlame>();
            if (flame == null) flame = view.gameObject.AddComponent<TntFuseFlame>();
            flame.view = view; flame.manual = true; flame.reported = flame.lit = true; flame.materialFor = materialFor;
            return flame;
        }

        public void ManualStep(float dt) { manualDt = dt; LateUpdate(); }

        /// Apaga já (a peça saiu voando ou sumiu): fora do jogo ninguém dá o passo que apagaria sozinho.
        public void Douse() => Hide();

        /// A faísca do pavio da TNT na ponta de outra peça. tip: ponto no desenho (0..1); lean: graus (0 = para cima);
        /// scale: tamanho em relação ao da TNT; isRest: que desenhos contam como a peça parada (fora deles, apaga).
        /// No jogo ela anda sozinha; fora do jogo (preview), quem chama ManualStep(dt) é o dono.
        public static TntFuseFlame On(SpriteRenderer view, Vector2 tip, float lean, float scale, Func<Sprite, bool> isRest, Func<Sprite, Material> materialFor = null)
        {
            if (view == null) return null;
            var flame = view.GetComponent<TntFuseFlame>();
            if (flame == null) { flame = view.gameObject.AddComponent<TntFuseFlame>(); flame.seed = UnityEngine.Random.value * 10f; }
            flame.view = view; flame.other = true; flame.otherTip = tip; flame.otherLean = lean; flame.otherScale = scale; flame.otherRest = isRest;
            flame.manual = !Application.isPlaying; flame.reported = flame.lit = true;
            if (materialFor != null) flame.materialFor = materialFor;
            return flame;
        }

        void LateUpdate()
        {
            var s = Settings;
            if (bomb == null && !manual && !other) return;
            if (view == null && bomb != null) view = bomb.GetSpriteRenderer();
            // girando na chegada (ou já usada): o pavio só acende com o barril parado
            if (bomb != null && arrival == null) arrival = bomb.GetComponent<PowerUpArrivalMotion>();
            var busy = bomb != null && (bomb.IsAppearing || (arrival != null && arrival.IsPlaying));
            if (busy || !s.enabled || view == null || !view.enabled || !view.gameObject.activeInHierarchy || !(other ? otherRest != null && otherRest(view.sprite) : TntBox.IsRest(view.sprite)))
            {
                // uma vez por bomba: por que o fogo não acendeu (para conferir no console)
                if (!reported && view != null && view.enabled && !TntBox.IsFrame(view.sprite))
                {
                    reported = true;
                    Debug.Log("[FogoTNT] apagado: ligado=" + s.enabled + " ativo=" + view.gameObject.activeInHierarchy + " sprite=" + (view.sprite != null ? view.sprite.name : "null") + " textura=" + (view.sprite != null && view.sprite.texture != null ? view.sprite.texture.name : "null"), this);
                }
                Hide(); return;
            }
            if (root == null) Build();
            if (!shown)
            {
                root.gameObject.SetActive(true); shown = true; shownAt = clock;
                if (!lit) { lit = true; Debug.Log("[FogoTNT] aceso: sprite=" + view.sprite.name + " camada=" + view.sortingLayerName + " ordem=" + view.sortingOrder + " mascara=" + view.maskInteraction + " escala=" + view.transform.lossyScale, this); }
            }
            clock += manual ? manualDt : Time.deltaTime;

            // ponta do pavio no espaço do desenho (acompanha escala, giro e esmagamento da peça)
            var sprite = view.sprite;
            var tip = (Vector2.Scale(Tip, sprite.rect.size) - sprite.pivot) / sprite.pixelsPerUnit;
            root.localPosition = new Vector3(tip.x, tip.y, -0.001f);
            var height = sprite.rect.height / sprite.pixelsPerUnit * s.size * (other ? otherScale : 1f);
            if (!manual && Ignite > 0f) height *= Mathf.SmoothStep(0f, 1f, (clock - shownAt + Time.deltaTime) / Ignite);      // acende crescendo
            var order = view.sortingOrder + 1;
            if (bomb != null) foreach (var drawn in bomb.GetSpriteRenderers()) if (drawn != null && !drawn.transform.IsChildOf(root) && drawn.sortingLayerID == view.sortingLayerID && drawn.sortingOrder >= order) order = drawn.sortingOrder + 1;

            var t = clock + seed;
            float Wave(float speed, float phase) => 0.5f + 0.5f * Mathf.Sin(t * speed + phase);
            var flick = 0.82f + 0.18f * Mathf.Sin(t * s.flicker * Mathf.PI * 2f) * Mathf.Sin(t * s.flicker * 1.37f + 1.1f);
            void Use(SpriteRenderer sr, Sprite sprite)
            {
                if (sr.sprite == sprite) return;
                sr.sprite = sprite;
                if (materialFor != null) sr.sharedMaterial = materialFor(sprite);
            }
            void Flame(SpriteRenderer sr, float scale, float widthScale, float speed, float phase, Color color, float alpha)
            {
                var stretch = flick * (0.9f + 0.2f * Wave(speed * 1.7f, phase));
                var size = height * scale * s.flameScale;
                Use(sr, Tear);
                sr.transform.localScale = new Vector3(size * widthScale * (1.05f - 0.1f * stretch), size * stretch, 1f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, Lean + s.sway * Mathf.Sin(t * speed + phase) * (0.6f + 0.4f * Mathf.Sin(t * 2.3f + phase)));
                sr.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha * s.alpha));
                sr.sortingLayerID = view.sortingLayerID; sr.sortingOrder = order;
                sr.maskInteraction = view.maskInteraction;
            }
            Flame(outer, 1f, 0.8f, 5.1f, 0f, s.outer, 0.95f);
            Flame(middle, 0.72f, 0.75f, 6.7f, 1.7f, s.middle, 0.95f);
            Flame(core, 0.4f, 0.7f, 8.3f, 3.1f, s.core, 0.9f);
            if (s.flameScale <= 0.01f)
            {
                // sem chama: um brilho redondo na ponta do pavio (laranja macio por fora, miolo claro), tremulando de leve
                void Glow(SpriteRenderer sr, float scale, Color color, float alpha)
                {
                    Use(sr, Dot);
                    var size = height * s.tipGlow * scale * (0.88f + 0.24f * flick);
                    sr.transform.localScale = new Vector3(size, size, 1f);
                    sr.transform.localRotation = Quaternion.identity;
                    sr.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha * s.alpha));
                }
                Glow(outer, 1.5f, s.outer, 0.45f);
                Glow(middle, 1f, s.middle, 0.8f);
                Glow(core, 0.5f, s.core, 1f);
            }

            var haloSize = height * (1.5f + 0.15f * flick);
            halo.transform.localScale = new Vector3(haloSize, haloSize, 1f);
            halo.transform.localPosition = new Vector3(0f, height * 0.18f, halo.transform.localPosition.z);
            halo.color = new Color(s.outer.r, s.outer.g, s.outer.b, Mathf.Clamp01(s.glow * (0.75f + 0.25f * flick) * s.alpha));
            halo.sortingLayerID = view.sortingLayerID; halo.sortingOrder = order; halo.maskInteraction = view.maskInteraction;

            // brasas: cada uma sobe da chama, desvia para o lado, encolhe e apaga; depois nasce de novo
            if (embers.Length != s.embers)
            {
                foreach (var ember in embers) if (ember != null) { if (Application.isPlaying) Destroy(ember.gameObject); else DestroyImmediate(ember.gameObject); }
                embers = new SpriteRenderer[s.embers];
                for (var i = 0; i < embers.Length; i++) embers[i] = Layer("Faísca " + (i + 1), Dot, 5, false);
            }
            for (var i = 0; i < embers.Length; i++)
            {
                // faísca alongada: salta da ponta do pavio numa direção do leque, freando, e vai encurtando até apagar
                var life = 0.22f + 0.22f * Hash(i, 1);
                var at = (clock + life * Hash(i, 2)) / life;
                var u = Mathf.Repeat(at, 1f);
                var cycle = (int)Mathf.Floor(at);
                var angle = Lean + (Hash(i, cycle * 3 + 4) - 0.5f) * s.sparkFan;      // 0 = para cima
                var radians = angle * Mathf.Deg2Rad;
                var direction = new Vector3(-Mathf.Sin(radians), Mathf.Cos(radians), 0f);
                var reach = height * s.emberRise * (0.45f + 0.55f * Hash(i, cycle * 5 + 6));
                var travelled = reach * (1f - (1f - u) * (1f - u));
                var length = Mathf.Max(height * s.sparkWidth, height * s.sparkLength * (0.6f + 0.4f * Hash(i, 5)) * (1f - u));
                var position = direction * (height * 0.08f + travelled);
                position.z = embers[i].transform.localPosition.z;
                embers[i].transform.localPosition = position;
                embers[i].transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                embers[i].transform.localScale = new Vector3(height * s.sparkWidth * (1f - 0.5f * u), length, 1f);
                var color = Color.Lerp(s.core, i % 3 == 0 ? s.outer : s.middle, 0.1f + 0.6f * u);      // claras: sobre a madeira, faísca laranja some
                embers[i].color = new Color(color.r, color.g, color.b, Mathf.Clamp01(s.alpha * Mathf.Clamp01(u / 0.06f) * (1f - u * u) * 1.3f));
                embers[i].sortingLayerID = view.sortingLayerID; embers[i].sortingOrder = order; embers[i].maskInteraction = view.maskInteraction;
            }
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        void OnDisable() => Hide();
    }
}
