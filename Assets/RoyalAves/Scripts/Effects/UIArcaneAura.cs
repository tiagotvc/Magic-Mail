// Camada "arcana" (azul mágico) por cima do UIMagicGlow (tela "Novo item desbloqueado!"): deixa o brilho mais mágico.
// Na tela, quem dá o tempo é o ElementIntroScreen.Animate (autoPlay desligado), para o estouro sair junto com a abertura.
// - aura violeta larga em volta do dourado, respirando;
// - círculo mágico com runas (dois anéis girando em sentidos opostos);
// - luzinhas com rastro em órbita inclinada, que passam por trás e pela frente do objeto;
// - pó mágico subindo devagar, balançando;
// - estouro de abertura: clarão, anel de choque e faíscas voando para fora.
// Usa as mesmas imagens e o material aditivo do UIMagicGlow do mesmo objeto. Tudo é gerado em tempo de execução
// (nada salvo no prefab). Evaluate(t) é público para o preview e capturas.
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    [ExecuteAlways]
    [AddComponentMenu("Royal Aves/UI Arcane Aura")]
    [RequireComponent(typeof(UIMagicGlow))]
    public class UIArcaneAura : MonoBehaviour
    {
        [Tooltip("O objeto (ícone) que a órbita contorna; as luzinhas da metade da frente são desenhadas na frente dele.")]
        public RectTransform subject;

        [Header("Cores")]
        public Color auraColor = new Color(0.22f, 0.52f, 1f, 1f);
        public Color runeColor = new Color(0.55f, 0.88f, 1f, 1f);
        public Color[] moteColors = { new Color(0.55f, 0.88f, 1f), new Color(0.3f, 0.55f, 1f), new Color(0.88f, 0.97f, 1f) };

        [Header("Aura violeta")]
        [Range(0f, 1f)] public float auraAlpha = 0.95f;
        public float auraSize = 0.95f;

        [Header("Círculo de runas")]
        [Range(0f, 1f)] public float runeAlpha = 0.8f;
        public float runeSize = 0.66f;
        public float runeSpin = 10f;

        [Header("Órbita")]
        [Min(0)] public int moteCount = 9;
        [Min(0)] public int trail = 6;
        public Vector2 orbit = new Vector2(0.40f, 0.11f);
        public float orbitTilt = -12f;
        public float orbitSpeed = 0.22f;
        public float moteSize = 0.06f;

        [Header("Pó mágico")]
        [Min(0)] public int dustCount = 18;
        public float dustLife = 2.6f;
        public float dustSize = 0.022f;

        [Header("Estouro de abertura")]
        [Min(0)] public int burstSparks = 18;
        public float burstSeconds = 0.9f;

        public bool autoPlay = true;

        UIMagicGlow glow;
        RectTransform back, front;
        Image aura, runesOuter, runesInner, flash, shock;
        Image[] motes = new Image[0], dust = new Image[0], sparks = new Image[0];
        float start;
        bool built;
        static Sprite runeSprite, runeSpriteInner;

        void OnEnable() { start = Time.unscaledTime; Rebuild(); }
        void OnDisable() => Clear();

        void Update()
        {
            if (autoPlay && built && Application.isPlaying) Evaluate(Time.unscaledTime - start);
        }

        public void Rebuild()
        {
            Clear();
            glow = GetComponent<UIMagicGlow>();
            if (glow == null || glow.additive == null) return;
            back = Container("Aura arcana (atrás)", transform, true);
            if (subject != null && subject.parent != null)
            {
                front = Container("Aura arcana (frente)", subject.parent, false);
                front.SetSiblingIndex(subject.GetSiblingIndex() + 1);
                front.anchoredPosition = ((RectTransform)transform).anchoredPosition;
            }
            else front = back;

            aura = Make(back, "Aura violeta", glow.glowSprite);
            runesOuter = Make(back, "Runas (fora)", RuneSprite(false));
            runesInner = Make(back, "Runas (dentro)", RuneSprite(true));
            shock = Make(back, "Anel de choque", glow.ringSprite);
            flash = Make(back, "Clarão", glow.glowSprite);
            dust = new Image[dustCount];
            for (var i = 0; i < dustCount; i++) dust[i] = Make(back, "Pó " + i, glow.sparkleDot);
            motes = new Image[moteCount * (trail + 1)];
            for (var i = 0; i < motes.Length; i++) motes[i] = Make(back, "Luz " + i, glow.sparkleDot);
            sparks = new Image[burstSparks];
            for (var i = 0; i < burstSparks; i++) sparks[i] = Make(front, "Faísca " + i, glow.sparkleStar);
            built = true;
            Evaluate(0f);
        }

        void Clear()
        {
            built = false;
            foreach (var c in new[] { back, front })
                if (c != null) UIPowerUpShowcase.Kill(c.gameObject);
            back = front = null;
            motes = dust = sparks = new Image[0];
        }

        RectTransform Container(string label, Transform parent, bool first)
        {
            var rect = (RectTransform)new GameObject(label, typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave }.transform;
            rect.SetParent(parent, false);
            if (first) rect.SetAsFirstSibling();
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        Image Make(RectTransform parent, string label, Sprite sprite)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)) { hideFlags = HideFlags.HideAndDontSave };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.material = glow.additive; image.raycastTarget = false;
            image.color = new Color(1, 1, 1, 0);
            return image;
        }

        /// Anel fino com traços de runa: marcas curtas a cada 7,5°, losangos a cada 45° (anel de fora) ou pontos (de dentro).
        static Sprite RuneSprite(bool inner)
        {
            if (!inner && runeSprite != null) return runeSprite;
            if (inner && runeSpriteInner != null) return runeSpriteInner;
            const int n = 512;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float Band(float d, float center, float half) => Mathf.Clamp01((half - Mathf.Abs(d - center)) * n * 0.5f + 0.5f);
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var u = (x + 0.5f) / n - 0.5f; var v = (y + 0.5f) / n - 0.5f;
                var d = Mathf.Sqrt(u * u + v * v);
                var ang = Mathf.Atan2(v, u) * Mathf.Rad2Deg; if (ang < 0) ang += 360f;
                float a;
                if (!inner)
                {
                    a = Band(d, 0.47f, 0.004f) + Band(d, 0.43f, 0.0025f);
                    var tick = Mathf.Abs(Mathf.DeltaAngle(ang, Mathf.Round(ang / 15f) * 15f));
                    if (tick < 0.9f && d > 0.432f && d < 0.468f) a += 0.8f;
                    var major = Mathf.Abs(Mathf.DeltaAngle(ang, Mathf.Round(ang / 45f) * 45f)) * Mathf.Deg2Rad * 0.45f;
                    var diamond = major / 0.022f + Mathf.Abs(d - 0.45f) / 0.03f;
                    a += Mathf.Clamp01((1f - diamond) * 6f);
                }
                else
                {
                    a = Band(d, 0.40f, 0.003f) * 0.8f;
                    var dot = Mathf.Abs(Mathf.DeltaAngle(ang + 15f, Mathf.Round((ang + 15f) / 30f) * 30f)) * Mathf.Deg2Rad * 0.36f;
                    var r = Mathf.Sqrt(dot * dot + (d - 0.36f) * (d - 0.36f));
                    a += Mathf.Clamp01((0.012f - r) * n * 0.5f);
                }
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one * 0.5f, 100f);
            s.hideFlags = HideFlags.HideAndDontSave;
            if (inner) runeSpriteInner = s; else runeSprite = s;
            return s;
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                var x = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ 0x9E3779B9u;
                x ^= x >> 13; x *= 0x5bd1e995u; x ^= x >> 15;
                return (x & 0xFFFFFF) / 16777216f;
            }
        }

        static Color A(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        public void Evaluate(float t)
        {
            if (!built) return;
            var rect = ((RectTransform)transform).rect;
            var side = Mathf.Max(1f, Mathf.Min(rect.width, rect.height));
            var intro = Mathf.Clamp01(t / 0.5f);                       // tudo acende junto com o pop do ícone
            intro = 1f - (1f - intro) * (1f - intro);

            var breath = Mathf.Sin(t * 1.3f);
            Size(aura, side * auraSize * (1f + 0.05f * breath));
            aura.color = A(auraColor, auraAlpha * intro * (0.85f + 0.15f * breath));

            var runeIn = Mathf.Clamp01((t - 0.15f) / 0.6f);
            var runeScale = Mathf.Lerp(0.6f, 1f, 1f - Mathf.Pow(1f - runeIn, 3f));
            Size(runesOuter, side * runeSize * runeScale);
            runesOuter.rectTransform.localRotation = Quaternion.Euler(0, 0, t * runeSpin);
            runesOuter.color = A(runeColor, runeAlpha * runeIn * (0.8f + 0.2f * Mathf.Sin(t * 2.1f)));
            Size(runesInner, side * runeSize * runeScale);
            runesInner.rectTransform.localRotation = Quaternion.Euler(0, 0, -t * runeSpin * 1.6f);
            runesInner.color = A(auraColor * 1.3f, runeAlpha * 0.9f * runeIn);

            // estouro de abertura
            var b = Mathf.Clamp01(t / burstSeconds);
            Size(flash, side * Mathf.Lerp(0.2f, 0.9f, 1f - Mathf.Pow(1f - b, 3f)));
            flash.color = A(Color.white, 0.9f * Mathf.Pow(1f - b, 2f) * Mathf.Clamp01(t * 25f));
            Size(shock, side * Mathf.Lerp(0.3f, 1.25f, 1f - Mathf.Pow(1f - b, 2f)));
            shock.color = A(runeColor, 0.8f * (1f - b) * Mathf.Clamp01(t * 25f));
            for (var i = 0; i < sparks.Length; i++)
            {
                var ang = (i / (float)sparks.Length + Hash(i, 1) * 0.04f) * Mathf.PI * 2f;
                var reach = side * Mathf.Lerp(0.32f, 0.6f, Hash(i, 2));
                var u = Mathf.Clamp01(t / (burstSeconds * Mathf.Lerp(0.7f, 1.1f, Hash(i, 3))));
                var d = reach * (1f - Mathf.Pow(1f - u, 3f));
                sparks[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * d + Vector2.down * side * 0.08f * u * u;
                sparks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, u * 180f);
                Size(sparks[i], side * Mathf.Lerp(0.07f, 0.02f, u));
                sparks[i].color = A(moteColors.Length > 0 ? moteColors[i % moteColors.Length] : Color.white, (1f - u) * Mathf.Clamp01(t * 25f));
            }

            // órbita com rastro, passando por trás e pela frente do objeto
            var tilt = Quaternion.Euler(0, 0, orbitTilt);
            for (var m = 0; m < moteCount; m++)
            {
                var color = moteColors.Length > 0 ? moteColors[m % moteColors.Length] : Color.white;
                var baseAngle = m / (float)Mathf.Max(1, moteCount) * Mathf.PI * 2f;
                var wobble = 1f + 0.12f * Mathf.Sin(t * 1.7f + m * 2.3f);
                for (var k = 0; k <= trail; k++)
                {
                    var img = motes[m * (trail + 1) + k];
                    var a = baseAngle + (t * orbitSpeed * Mathf.PI * 2f) - k * 0.07f;
                    var p = new Vector2(Mathf.Cos(a) * orbit.x * wobble, Mathf.Sin(a) * orbit.y * wobble) * side;
                    p = tilt * p;
                    var depth = -Mathf.Sin(a);                       // 1 = mais perto (embaixo da elipse)
                    var parent = depth > 0f ? front : back;
                    if (img.rectTransform.parent != parent) img.rectTransform.SetParent(parent, false);
                    img.rectTransform.anchoredPosition = p;
                    var fade = 1f - k / (float)(trail + 1);
                    Size(img, side * moteSize * Mathf.Lerp(0.7f, 1.2f, depth * 0.5f + 0.5f) * Mathf.Lerp(0.35f, 1f, fade) * (k == 0 ? 1.5f : 1f));
                    img.color = A(k == 0 ? Color.Lerp(color, Color.white, 0.5f) : color, intro * fade * fade * (k == 0 ? 1f : 0.7f) * Mathf.Lerp(0.55f, 1f, depth * 0.5f + 0.5f));
                }
            }

            // pó mágico subindo
            for (var i = 0; i < dust.Length; i++)
            {
                var phase = t / dustLife + Hash(i, 20);
                var cycle = Mathf.FloorToInt(phase); var f = phase - cycle; var seed = i * 97 + cycle;
                var x = (Hash(seed, 21) - 0.5f) * side * 0.8f + Mathf.Sin((f * 3f + Hash(seed, 22)) * Mathf.PI * 2f) * side * 0.02f;
                var y = Mathf.Lerp(-0.35f, 0.45f, f) * side;
                dust[i].rectTransform.anchoredPosition = new Vector2(x, y);
                Size(dust[i], side * dustSize * (0.6f + 0.8f * Hash(seed, 23)));
                var c = moteColors.Length > 0 ? moteColors[(i + cycle) % moteColors.Length] : Color.white;
                dust[i].color = A(c, intro * 0.85f * Mathf.Sin(Mathf.PI * f));
            }
        }

        static void Size(Image image, float s) => image.rectTransform.sizeDelta = new Vector2(s, s);
    }
}
