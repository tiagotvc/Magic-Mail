// Vitrine de power-up na tela "Novo item desbloqueado!" (só power-ups; obstáculos ficam com o brilho dourado):
// - aura de labaredas roxas atrás do ícone, com o mesmo shader da aura do Rompe Tormenta (RoyalAves/StormAura);
// - raios finos de energia tecnológica correndo pelo corpo, na cor de cada power-up (foguete dourado, line cleaner
//   azul, bomba vermelha, light ball roxa), desenhados POR CIMA do ícone (UIPowerUpArcs);
// - line cleaner e light ball tocam o giro original deles (os quadros do tabuleiro); foguete e bomba só flutuam.
// Tudo gerado em tempo de execução (nada salvo no prefab). Quem dá o tempo é ElementIntroScreen.Animate → Evaluate(t).
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    public sealed class UIPowerUpShowcase : MonoBehaviour
    {
        public enum Kind { Rocket, Line, Bomb, LightBall }

        // ---- ajustes (estáticos, como os outros efeitos)
        public static Color FireDeep = new Color(0.30f, 0.05f, 0.88f), FireMid = new Color(0.62f, 0.24f, 1f), FireHot = new Color(0.90f, 0.74f, 1f);
        /// Lado do quadro das labaredas em lados do ícone; força do shader; quanto o quadro sobe (fração do lado).
        public static float FireSize = 1.75f, FirePower = 1.15f, FireRise = 0.08f, FireAlpha = 1f;
        public static float Bob = 7f, BobSpeed = 0.5f;
        /// Line cleaner: velocidade do giro (1 = os 30 qps do tabuleiro). Light ball: voltas por segundo.
        public static float LineSpinSpeed = 1f, OrbTurnsPerSecond = 1.4f;
        /// Giro em ciclos, como no tabuleiro: a light ball gira OrbSpinSeconds; os dois descansam SpinRest entre um giro e outro.
        public static float OrbSpinSeconds = 1.6f, SpinRest = 0.9f;
        public static int Arcs = 3;
        /// Vida de cada raio (s, mín/máx), chance de a vaga acender, troca do traçado (s).
        public static Vector2 ArcLife = new Vector2(0.10f, 0.22f);
        public static float ArcChance = 0.45f, ArcFlicker = 0.04f;
        /// Larguras (px num ícone de 520): miolo, luz e névoa; quanto o traçado quebra.
        public static float ArcCore = 2.6f, ArcGlow = 10f, ArcHaze = 26f, ArcJitter = 0.05f;

        public static Kind? KindFor(string iconResource)
        {
            switch (iconResource)
            {
                case "Items/MARMALADE": return Kind.Rocket;
                case "Items/HORIZONTAL_STRIPED": case "Items/VERTICAL_STRIPED": return Kind.Line;
                case "Items/PACKAGE": return Kind.Bomb;
                case "Items/MULTICOLOR": return Kind.LightBall;
            }
            return null;
        }

        public static void Colors(Kind kind, out Color core, out Color glow)
        {
            switch (kind)
            {
                case Kind.Rocket: core = new Color(1f, 0.96f, 0.75f); glow = new Color(1f, 0.70f, 0.12f); break;
                case Kind.Line: core = new Color(0.82f, 0.96f, 1f); glow = new Color(0.2f, 0.55f, 1f); break;
                case Kind.Bomb: core = new Color(1f, 0.88f, 0.82f); glow = new Color(1f, 0.16f, 0.1f); break;
                default: core = new Color(0.96f, 0.86f, 1f); glow = new Color(0.68f, 0.3f, 1f); break;
            }
        }

        Image icon, fire;
        Material fireMaterial, glassMaterial, iconMaterial;
        UIPowerUpArcs arcs;
        Kind kind;
        Vector2 basePosition, baseSize;
        Sprite rest;
        Sprite[] orbFrames;
        bool lineAcross, lineSpin;
        float orbGrow = 1f;

        static readonly int FireT = Shader.PropertyToID("_T"), FirePowerId = Shader.PropertyToID("_Power"),
            FireDeepId = Shader.PropertyToID("_Deep"), FireMidId = Shader.PropertyToID("_Mid"), FireHotId = Shader.PropertyToID("_Hot"),
            RendererColor = Shader.PropertyToID("_RendererColor"), GlassSeconds = Shader.PropertyToID("_Seconds");

        /// Liga a vitrine no ícone (ou desliga, com kind = null). Seguro chamar de novo a cada Fill.
        public static UIPowerUpShowcase Apply(Image icon, Kind? kind, Material additive)
        {
            if (icon == null) return null;
            var show = icon.GetComponent<UIPowerUpShowcase>();
            if (kind == null) { if (show != null) show.Teardown(); return null; }
            if (show == null) { show = icon.gameObject.AddComponent<UIPowerUpShowcase>(); show.hideFlags = HideFlags.DontSave; }
            show.Setup(icon, kind.Value, additive);
            return show;
        }

        void Setup(Image target, Kind k, Material additive)
        {
            Teardown();
            icon = target; kind = k;
            basePosition = icon.rectTransform.anchoredPosition;
            baseSize = icon.rectTransform.sizeDelta;
            rest = icon.sprite;

            // giro original: line cleaner pelos quadros do CrimsonLine; light ball pelos quadros do giro do LightGlobe
            lineSpin = kind == Kind.Line && CrimsonLine.IsArt(rest);
            lineAcross = !lineSpin || CrimsonLine.IsHorizontal(rest);
            orbFrames = null; orbGrow = 1f;
            if (kind == Kind.LightBall && rest != null)
            {
                orbFrames = LightGlobe.SpinFrames(rest);
                // o ícone do orbe é a arte recortada na borda da bola; os quadros têm o enquadramento inteiro
                if (orbFrames != null && CosmicOrb.IsRest(rest) && rest.rect.width > 0f) orbGrow = rest.texture.width / rest.rect.width;
            }

            // bomba: o mesmo vidro rubi do tabuleiro (shader RubyGlass), com o líquido e as bolhas se mexendo
            iconMaterial = icon.material == icon.defaultMaterial ? null : icon.material;
            if (kind == Kind.Bomb && TntBox.IsRest(rest) && BombPress.RubyMaterial != null)
            {
                glassMaterial = new Material(BombPress.RubyMaterial) { name = "Vidro rubi (intro)", hideFlags = HideFlags.HideAndDontSave };
                icon.material = glassMaterial;
            }

            var shader = Shader.Find("RoyalAves/StormAura");
            if (shader == null) shader = Resources.Load<Shader>("Shaders/StormAura");
            if (shader != null && shader.isSupported)
            {
                fireMaterial = new Material(shader) { name = "Aura roxa (power-up)", hideFlags = HideFlags.HideAndDontSave };
                fireMaterial.SetColor(RendererColor, Color.white);      // na UI ninguém preenche _RendererColor
                var go = new GameObject("Aura de fogo (power-up)", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)) { hideFlags = HideFlags.HideAndDontSave };
                var rect = (RectTransform)go.transform;
                rect.SetParent(icon.rectTransform.parent, false);
                rect.SetSiblingIndex(icon.rectTransform.GetSiblingIndex());           // logo atrás do ícone
                fire = go.GetComponent<Image>();
                fire.raycastTarget = false;
                fire.material = fireMaterial;
            }

            var arcGo = new GameObject("Raios (power-up)", typeof(RectTransform), typeof(CanvasRenderer), typeof(UIPowerUpArcs)) { hideFlags = HideFlags.HideAndDontSave };
            var arcRect = (RectTransform)arcGo.transform;
            arcRect.SetParent(icon.rectTransform, false);                         // filho: desenha por cima e acompanha o ícone
            arcRect.anchorMin = Vector2.zero; arcRect.anchorMax = Vector2.one; arcRect.offsetMin = arcRect.offsetMax = Vector2.zero;
            arcs = arcGo.GetComponent<UIPowerUpArcs>();
            arcs.material = additive; arcs.raycastTarget = false;
            Colors(kind, out arcs.core, out arcs.glow);
            arcs.shape = kind;
            arcs.across = lineAcross;
        }

        /// Desfaz o que a vitrine criou. O sprite do ícone não volta: quem chama (Fill) já pôs o sprite novo.
        public void Teardown()
        {
            if (fire != null) Kill(fire.gameObject);
            if (arcs != null) Kill(arcs.gameObject);
            if (fireMaterial != null) Kill(fireMaterial);
            if (glassMaterial != null) { if (icon != null && icon.material == glassMaterial) icon.material = iconMaterial; Kill(glassMaterial); }
            if (icon != null) { icon.rectTransform.anchoredPosition = basePosition; icon.rectTransform.sizeDelta = baseSize; }
            fire = null; arcs = null; fireMaterial = null; glassMaterial = null; orbFrames = null; lineSpin = false;
        }

        /// Fora do Play o apagar fica para depois: chamado no meio de uma desativação, o DestroyImmediate dá erro.
        internal static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) { Destroy(o); return; }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => { if (o != null) DestroyImmediate(o); };
#else
            DestroyImmediate(o);
#endif
        }

        void OnDestroy()
        {
            if (icon != null && rest != null && icon.sprite != rest && (orbFrames != null || lineSpin)) icon.sprite = rest;
            Teardown();
        }

        /// Pose no instante t (s desde que a tela abriu). O pop de escala do ícone fica com a tela.
        public void Evaluate(float t)
        {
            if (icon == null) return;
            var rect = icon.rectTransform;
            var appear = Mathf.Clamp01((t - 0.15f) / 0.5f);
            var spinning = lineSpin || orbFrames != null;

            // giro original (line cleaner, light ball) em ciclos com descanso; foguete e bomba só flutuam devagar
            var clock = Mathf.Max(0f, t - 0.2f);
            if (lineSpin)
            {
                var spin = (CrimsonLine.Duration / Mathf.Max(0.05f, LineSpinSpeed));
                var c = Mathf.Repeat(clock, spin + SpinRest);
                icon.sprite = c < spin ? CrimsonLine.Frame(lineAcross, c * LineSpinSpeed) : rest;
            }
            if (orbFrames != null)
            {
                var c = Mathf.Repeat(clock, OrbSpinSeconds + SpinRest);
                var on = c < OrbSpinSeconds;
                icon.sprite = on ? LightBallSpin.Frame(orbFrames, c * OrbTurnsPerSecond) : rest;
                rect.sizeDelta = on ? baseSize * orbGrow : baseSize;
            }
            if (glassMaterial != null) glassMaterial.SetFloat(GlassSeconds, t);      // relógio do líquido (o preview volta no tempo)
            var bob = spinning ? Bob * 0.5f : Bob;
            rect.anchoredPosition = basePosition + Vector2.up * bob * Mathf.Sin(t * BobSpeed * Mathf.PI * 2f) * appear;

            if (fire != null)
            {
                var fr = fire.rectTransform;
                fr.anchorMin = rect.anchorMin; fr.anchorMax = rect.anchorMax; fr.pivot = new Vector2(0.5f, 0.5f);
                var side = Mathf.Max(baseSize.x, baseSize.y) * FireSize;
                var beat = 0.5f + 0.5f * Mathf.Sin(t * 5.2f);
                var wide = side * (1f + 0.06f * beat);
                var centre = rect.anchoredPosition + (new Vector2(0.5f, 0.5f) - rect.pivot) * baseSize;
                fr.anchoredPosition = centre + Vector2.up * (wide * FireRise);
                fr.sizeDelta = new Vector2(wide, wide);
                fr.localScale = rect.localScale;
                fr.localRotation = Quaternion.identity;
                fireMaterial.SetFloat(FireT, t);
                fireMaterial.SetFloat(FirePowerId, FirePower * (0.85f + 0.3f * beat));
                fireMaterial.SetColor(FireDeepId, FireDeep); fireMaterial.SetColor(FireMidId, FireMid); fireMaterial.SetColor(FireHotId, FireHot);
                fire.color = new Color(1f, 1f, 1f, Mathf.Clamp01(FireAlpha * appear));
            }
            if (arcs != null) arcs.Step(t, appear);
        }
    }
}
