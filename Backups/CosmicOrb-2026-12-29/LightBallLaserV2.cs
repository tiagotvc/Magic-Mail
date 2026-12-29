// Light ball (orbe cósmico) no uso, no padrão de mercado (~3 s no total):
//  1. carga: a bola gira pelos quadros 3D (eixo vertical, com motion blur), acelerando, fica cada vez mais branca
//     (energizando) e dá quicadas leves;
//  2. lasers roxos, um de cada vez, da bola até cada peça escolhida; cada laser fica ligado na peça até o fim;
//  3. depois do último, uma pausa curta e todas as peças explodem juntas (quem destrói é o ItemMulticolor).
// Os raios de Tesla na bola (CosmicOrbLightning) continuam; não há estrelinhas, fitas nem anéis.
// Roda no jogo (LateUpdate) e na janela de preview (ManualStep). Só visual: não decide nada do jogo.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Light Ball Laser V2")]
    public sealed class LightBallLaserV2 : MonoBehaviour
    {
        /// Desligado = o uso antigo (Raios/Rajada do PowerUpVfxPlayer).
        public static bool Enabled = true;

        [Header("Ritmo")]
        /// Carga antes do primeiro laser (s).
        public static float Windup = 0.28f;
        /// Tempo para disparar todos os lasers (s); o intervalo entre eles sai daqui, entre StepRange.x e StepRange.y.
        public static float FireWindow = 1.0f;
        public static Vector2 StepRange = new Vector2(0.035f, 0.09f);
        /// Tempo do laser ir da bola até a peça (s).
        public static float Reach = 0.05f;
        /// Depois de chegar, o laser fica aceso "Stay" s e some em "Fade" s (a peça continua acesa até o estouro).
        public static float Stay = 0.1f, Fade = 0.2f;
        /// Pausa depois do último laser, antes da explosão (s).
        public static float Hold = 0.18f;

        /// Giro: voltas por segundo no começo e no máximo, e tempo para chegar no máximo.
        public static Vector2 Turns = new Vector2(3f, 11f);
        public static float SpinUp = 0.35f;
        /// Branco por cima da bola: máximo e tempo para chegar nele.
        public static float WhiteMax = 0.55f, WhiteRise = 1.1f;
        /// Quicadas: altura (fração da casa), por segundo, e quanto achata ao tocar o chão.
        public static float HopHeight = 0.11f, HopHz = 4f, Squash = 0.12f;
        /// Deformação da energia no giro máximo (como um disco): quanto alarga e quanto baixa.
        public static float Widen = 0.45f, Flatten = 0.33f;
        /// Brilho de energia atrás da bola no máximo (fração da casa).
        public static float AuraSize = 1.9f;
        /// Quanto a peça tocada pelo laser acende (branco por cima da arte).
        public static float LitAlpha = 0.38f;

        /// Laser no estilo da coluna do Cajado Arcano: halo laranja-dourado, corpo amarelo ondulando e miolo branco.
        /// Largura total em fração da casa.
        public static Color Outer = new Color(1f, 0.62f, 0.12f), Mid = new Color(1f, 0.88f, 0.2f), Core = new Color(1f, 1f, 0.92f);
        public static Color Glow = new Color(1f, 0.8f, 0.25f);
        public static float Width = 0.5f;
        /// Força de cada camada (laser grosso e bem aceso).
        public static float OuterAlpha = 0.4f, MidAlpha = 0.95f, CoreAlpha = 1f;
        /// Brilho no ponto onde o laser toca a peça e na saída da bola (fração da casa).
        public static float ImpactSize = 0.5f, MuzzleSize = 0.9f;
        /// Clarão na peça no instante em que o laser chega (fração da casa).
        public static float FlareSize = 1.15f;
        /// Estrela de luz (quatro pontas) que estoura na peça quando o laser acerta, e a cabeça de luz que corre até ela.
        public static float StarSize = 1.5f, HeadSize = 0.6f;

        /// Sons (Resources/Audio/LightBallV2): energizar, uma nota de cristal por peça acertada, o estouro final e o giro.
        public static AudioClip ChargeClip => Clip(0, "charge");
        /// laser-1 a laser-12 sobem a escala; com mais peças que notas, fica revezando as quatro últimas.
        const int LaserNotes = 12;
        public static AudioClip LaserClip(int index)
        {
            var note = Mathf.Max(0, index);
            if (note >= LaserNotes) note = LaserNotes - 4 + (note - LaserNotes) % 4;
            return Clip(3 + note, "laser-" + (note + 1));
        }
        public static AudioClip BurstClip => Clip(1, "burst");
        /// Loop do giro (whoosh de energia): toca enquanto a bola gira, subindo de tom e volume com a velocidade.
        public static AudioClip SpinClip => Clip(2, "spin");
        /// Volume do loop do giro (0 = sem) e tom no começo e no giro máximo.
        public static float SpinVolume = 0.8f;
        public static Vector2 SpinPitch = new Vector2(0.6f, 1.45f);
        static readonly AudioClip[] clips = new AudioClip[3 + LaserNotes];
        static AudioClip Clip(int slot, string name)
        {
            if (clips[slot] == null) clips[slot] = Resources.Load<AudioClip>("Audio/LightBallV2/" + name);
            return clips[slot];
        }

        public static bool Wants(SpriteRenderer view) =>
            Enabled && view != null && CosmicOrb.Uses(view) && LightGlobe.SpinFrames(view.sprite) != null;

        /// Intervalo entre um laser e o próximo para "count" peças.
        public static float StepFor(int count) => count <= 0 ? 0f : Mathf.Clamp(FireWindow / count, StepRange.x, StepRange.y);

        sealed class Beam
        {
            public Transform target;
            public Vector3 end;
            public float born;
            public Strip outer, mid, core;
            public SpriteRenderer impact, lit, star, head;
            public SpriteRenderer piece;
        }

        SpriteRenderer view, white, muzzle;
        AudioSource spin;
        Sprite[] frames;
        Sprite rest;
        Vector3 restScale, restPosition;
        Quaternion restRotation;
        int restOrder;
        float cell, age, phase;
        bool manual, running;
        Transform root;
        readonly List<Beam> beams = new List<Beam>();
        Func<Sprite, Material> previewMaterial;

        // Faixa de luz (malha com cor por vértice, somada): o mesmo desenho das fitas da coluna do cajado.
        sealed class Strip
        {
            const int Segments = 18;
            readonly GameObject go;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            readonly Vector3[] v = new Vector3[2 * (Segments + 1)];
            readonly Color[] col = new Color[2 * (Segments + 1)];

            public Strip(Transform parent, string name, int order, int layer, Material material = null)
            {
                go = new GameObject(name) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(parent, false);
                mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                var uv = new Vector2[v.Length];
                var tri = new int[Segments * 6];
                for (var k = 0; k <= Segments; k++) { uv[2 * k] = new Vector2(k / (float)Segments, 0f); uv[2 * k + 1] = new Vector2(k / (float)Segments, 1f); }
                for (var k = 0; k < Segments; k++)
                {
                    var i = 2 * k;
                    tri[6 * k] = i; tri[6 * k + 1] = i + 2; tri[6 * k + 2] = i + 1;
                    tri[6 * k + 3] = i + 1; tri[6 * k + 4] = i + 2; tri[6 * k + 5] = i + 3;
                }
                mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material != null ? material : beamMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sortingLayerID = layer;
                renderer.sortingOrder = order;
                renderer.enabled = false;
            }

            /// De "from" a "to": "wave(q)" desloca de lado, "half(q)" é a meia largura e "tint(q)" a cor (q: 0 na bola, 1 na peça).
            public void Draw(Vector3 from, Vector3 to, float z, Func<float, float> wave, Func<float, float> half, Func<float, Color> tint)
            {
                var along = to - from; along.z = 0f;
                if (along.sqrMagnitude < 1e-6f) { renderer.enabled = false; return; }
                var side = new Vector3(-along.y, along.x, 0f).normalized;
                var t = go.transform;
                for (var k = 0; k <= Segments; k++)
                {
                    var q = k / (float)Segments;
                    var p = from + along * q + side * wave(q); p.z = z;
                    var w = half(q);
                    v[2 * k] = t.InverseTransformPoint(p + side * w);
                    v[2 * k + 1] = t.InverseTransformPoint(p - side * w);
                    var c = tint(q); col[2 * k] = c; col[2 * k + 1] = c;
                }
                mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
                renderer.enabled = true;
            }

            public void Hide() { renderer.enabled = false; }

            public void Kill()
            {
                if (Application.isPlaying) { UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(mesh); }
                else { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(mesh); }
            }
        }

        static Material beamMaterial, whiteMaterial, dotMaterial, coreMaterial, starMaterial, glowAddMaterial;
        static Sprite starSprite;
        static Texture2D profile;
        static Sprite dot;
        const int LaserOrder = 400;

        /// Começa a carga na bola. "cell" = lado de uma casa em unidades do mundo.
        public static LightBallLaserV2 Begin(SpriteRenderer view, float cell, bool manual = false, Func<Sprite, Material> materialFor = null)
        {
            if (view == null) return null;
            var cast = view.GetComponent<LightBallLaserV2>();
            if (cast == null) cast = view.gameObject.AddComponent<LightBallLaserV2>();
            cast.Launch(view, cell, manual, materialFor);
            return cast;
        }

        public bool Running => running;

        void Launch(SpriteRenderer target, float side, bool byHand, Func<Sprite, Material> materialFor)
        {
            if (running) Finish();
            view = target; cell = Mathf.Max(0.01f, side); manual = byHand; previewMaterial = materialFor;
            frames = LightGlobe.SpinFrames(view.sprite);
            rest = view.sprite;
            restScale = view.transform.localScale;
            restPosition = view.transform.localPosition;
            restRotation = view.transform.localRotation;
            restOrder = view.sortingOrder;
            age = 0f; phase = 0f; running = true;
            MakeShared();
            if (root == null)
            {
                var go = new GameObject("Light ball lasers") { hideFlags = HideFlags.DontSave };
                // irmão da bola (no preview precisa estar na cena da janela); pontos em coordenadas do mundo
                go.transform.SetParent(view.transform.parent != null ? view.transform.parent : view.transform, false);
                root = go.transform;
            }
            view.sortingOrder = LaserOrder + 3;      // a bola fica por cima dos lasers que saem dela
            white = MakeSprite("Branco", LaserOrder + 4, whiteMaterial, view.transform);
            white.transform.localPosition = new Vector3(0f, 0f, -0.001f);
            muzzle = MakeSprite("Saída", LaserOrder + 2, dotMaterial, root);
            muzzle.sprite = dot;
            StartSpinSound();
            Step(0f);
        }

        const string SpinName = "Light ball (som do giro)";

#if UNITY_EDITOR
        // Recompilar (ou fechar a prévia) no meio do giro perdia a referência e o som ficava em loop para sempre no editor.
        [UnityEditor.InitializeOnLoadMethod]
        static void WatchEditor()
        {
            StopStraySounds();
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += StopStraySounds;
            UnityEditor.EditorApplication.playModeStateChanged += _ => StopStraySounds();
        }

        public static void StopStraySounds()
        {
            foreach (var source in Resources.FindObjectsOfTypeAll<AudioSource>())
                if (source != null && source.name == SpinName) { source.Stop(); DestroyImmediate(source.gameObject); }
        }
#endif

        // Loop do giro num objeto próprio (fora da cena de preview, para o editor também tocar), na mesma saída do
        // mixer dos outros sons do jogo quando há SoundBase, para respeitar o liga/desliga de som.
        void StartSpinSound()
        {
            var clip = SpinClip;
            if (clip == null || SpinVolume <= 0f) return;
            var go = new GameObject(SpinName) { hideFlags = HideFlags.HideAndDontSave };
            spin = go.AddComponent<AudioSource>();
            spin.clip = clip; spin.loop = true; spin.playOnAwake = false;
            spin.spatialBlend = 0f; spin.dopplerLevel = 0f; spin.ignoreListenerPause = true; spin.bypassReverbZones = true;
            var game = SweetSugar.Scripts.SoundBase.Instance != null ? SweetSugar.Scripts.SoundBase.Instance.GetComponent<AudioSource>() : null;
            if (game != null) spin.outputAudioMixerGroup = game.outputAudioMixerGroup;
            spin.volume = 0f; spin.pitch = SpinPitch.x;
            spin.Play();
        }

        /// Dispara um laser até a peça (ele fica ligado até Finish).
        public void Fire(Transform target)
        {
            if (!running || target == null) return;
            var beam = new Beam { target = target, end = target.position, born = age };
            beam.outer = new Strip(root, "Laser (halo)", LaserOrder, view.sortingLayerID);
            beam.mid = new Strip(root, "Laser (corpo)", LaserOrder + 1, view.sortingLayerID);
            beam.core = new Strip(root, "Laser (miolo)", LaserOrder + 1, view.sortingLayerID, coreMaterial);
            beam.impact = MakeSprite("Toque", LaserOrder + 2, dotMaterial, root);
            beam.impact.sprite = dot;
            beam.star = MakeSprite("Estrela do acerto", LaserOrder + 3, starMaterial, root);
            beam.star.sprite = starSprite;
            beam.head = MakeSprite("Cabeça do laser", LaserOrder + 3, glowAddMaterial, root);
            beam.head.sprite = dot;
            // a peça tocada acende (cópia branca da arte dela por cima, pulsando)
            SpriteRenderer top = null;
            foreach (var sr in target.GetComponentsInChildren<SpriteRenderer>())
                if (sr.enabled && sr.sprite != null && (top == null || sr.sortingOrder > top.sortingOrder)) top = sr;
            if (top != null)
            {
                beam.piece = top;
                beam.lit = MakeSprite("Peça acesa", top.sortingOrder + 1, whiteMaterial, top.transform);
                beam.lit.transform.localPosition = new Vector3(0f, 0f, -0.001f);
            }
            beams.Add(beam);
            Step(0f);
        }

        /// Apaga os lasers e devolve a bola à pose parada (antes da explosão).
        public void Finish()
        {
            running = false;
            foreach (var beam in beams)
            {
                beam.outer.Kill(); beam.mid.Kill(); beam.core.Kill(); Kill(beam.impact); Kill(beam.lit); Kill(beam.star); Kill(beam.head);
            }
            beams.Clear();
            Kill(white); white = null;
            Kill(muzzle); muzzle = null;
            if (spin != null) { spin.Stop(); Kill(spin.gameObject); spin = null; }
            if (view != null)
            {
                if (rest != null) view.sprite = rest;
                view.transform.localScale = restScale;
                view.transform.localPosition = restPosition;
                view.transform.localRotation = restRotation;
                view.sortingOrder = restOrder;
                if (previewMaterial != null) view.sharedMaterial = previewMaterial(view.sprite);
            }
        }

        void OnDisable() { if (running) Finish(); }

        void OnDestroy()
        {
            if (running) Finish();
            if (root != null) Kill(root.gameObject);
        }

        void LateUpdate() { if (!manual && running) Step(Time.deltaTime); }

        public void ManualStep(float dt) { if (manual && running) Step(dt); }

        void Step(float dt)
        {
            if (view == null) { running = false; return; }
            age += dt;
            // giro pelos quadros 3D, acelerando
            var k = Mathf.Clamp01(age / Mathf.Max(0.05f, SpinUp));
            var turns = Mathf.Lerp(Turns.x, Turns.y, k * k * (3f - 2f * k));
            phase += dt * turns;
            if (frames != null && frames.Length > 0)
            {
                view.sprite = frames[Mathf.FloorToInt(phase * frames.Length) % frames.Length];
                if (previewMaterial != null) view.sharedMaterial = previewMaterial(view.sprite);
            }
            view.transform.localRotation = restRotation;      // nunca gira no plano

            // quicadas leves: sobe e desce, achata um pouco no chão
            var hop = Mathf.Abs(Mathf.Sin(age * Mathf.PI * HopHz));
            var settle = Mathf.SmoothStep(0f, 1f, age / 0.25f);
            var parentY = view.transform.parent != null ? Mathf.Abs(view.transform.parent.lossyScale.y) : 1f;
            view.transform.localPosition = restPosition + Vector3.up * (HopHeight * cell * hop * settle / Mathf.Max(0.001f, parentY));
            var ground = Mathf.Pow(1f - hop, 6f) * settle;
            // cheia de energia: quanto mais rápido gira, mais vira um disco (larga e baixa), tremendo um pouco
            var energy = k * k * (3f - 2f * k);
            var tremble = 1f + 0.03f * energy * Mathf.Sin(age * 41f);
            view.transform.localScale = Vector3.Scale(restScale, new Vector3((1f + Widen * energy + Squash * ground) * tremble,
                (1f - Flatten * energy - Squash * ground) / tremble, 1f));

            // som do giro: entra junto com a bola, sobe de tom e de volume conforme ela acelera, com a tremida da energia
            if (spin != null)
            {
                spin.pitch = Mathf.Lerp(SpinPitch.x, SpinPitch.y, energy) * (1f + 0.015f * energy * Mathf.Sin(age * 37f));
                spin.volume = SpinVolume * settle * Mathf.Lerp(0.4f, 1f, energy);
            }

            // energizando: a bola vai ficando branca, com um tremor de luz
            var w = WhiteMax * Mathf.SmoothStep(0f, 1f, age / Mathf.Max(0.05f, WhiteRise)) * (0.9f + 0.1f * Mathf.Sin(age * 47f));
            if (white != null)
            {
                white.sprite = view.sprite;
                white.sharedMaterial = WhiteFor(view.sprite != null ? view.sprite.texture : null);
                white.enabled = view.enabled && w > 0.01f;
                white.color = new Color(1f, 1f, 1f, Mathf.Clamp01(w));
                white.sortingLayerID = view.sortingLayerID;
            }

            var origin = view.transform.position;
            var any = false;
            foreach (var beam in beams)
            {
                if (beam.target != null && beam.target.gameObject.activeInHierarchy) beam.end = beam.target.position;
                var t = age - beam.born;
                var reach = Mathf.Clamp01(t / Mathf.Max(0.01f, Reach));
                var tip = Vector3.Lerp(origin, beam.end, 1f - (1f - reach) * (1f - reach));
                // clarão quando acaba de chegar, depois fica firme com uma vibração de energia
                var hit = reach >= 1f ? Mathf.Exp(-(t - Reach) * 9f) : 0f;
                // vida do laser: acende, fica um instante e some
                var life = 1f - Mathf.Clamp01((t - Reach - Stay) / Mathf.Max(0.01f, Fade));
                var shimmer = 0.88f + 0.12f * Mathf.Sin(age * 61f + beam.born * 13f);
                // abre num estalo ao chegar e pulsa enquanto vive (como a coluna do cajado)
                var open = 0.45f + 0.55f * Mathf.Clamp01(t / 0.12f);
                var half = 0.5f * Width * cell * open * (1f + 0.35f * hit);
                var length = Mathf.Max(0.001f, (tip - origin).magnitude);
                var pulse = Mathf.Sin(age * Mathf.PI * 2f * 9f + beam.born * 7f);
                var a = age; var c = cell;
                // nasce fino na bola, engorda e fecha em ponta na peça
                Func<float, float> shape = q => Mathf.Min(1f, 0.3f + q * length / (0.35f * c)) * Mathf.Min(1f, 0.35f + (1f - q) * length / (0.35f * c));
                Func<float, float> wave = q => 0.004f * c * Mathf.Sin(q * 14f - a * 30f);      // reto, só um tremor de energia
                var z = view.transform.position.z - 0.01f;
                beam.outer.Draw(origin, tip, z, wave, q => half * 2.6f * shape(q) * (1f + 0.12f * Mathf.Sin(q * 18f - a * 22f)), q => A(Outer, OuterAlpha * life));
                beam.mid.Draw(origin, tip, z, wave, q => half * 0.8f * shape(q) * (1f + 0.1f * Mathf.Sin(q * 26f - a * 34f)),
                    q => A(Color.Lerp(Mid, Outer, 0.5f + 0.5f * Mathf.Sin(q * 9f - a * 12f)), MidAlpha * life));
                beam.core.Draw(origin, tip, z, wave, q => half * 0.42f * shape(q) * (0.85f + 0.3f * pulse), q => A(Core, CoreAlpha * life));
                if (life <= 0f) { beam.outer.Hide(); beam.mid.Hide(); beam.core.Hide(); }
                // clarão branco quando chega, que baixa para um brilho pequeno enquanto a peça espera o estouro
                var impact = reach >= 1f ? cell * Mathf.Lerp(ImpactSize, FlareSize, hit) * shimmer : 0f;
                Place(beam.impact, beam.end, impact, Color.Lerp(new Color(1f, 0.9f, 0.55f), Color.white, hit), reach >= 1f ? 0.45f + 0.55f * hit : 0f);
                // cabeça de luz correndo até a peça e estrela de quatro pontas no acerto, girando um pouco
                Place(beam.head, tip, HeadSize * cell, new Color(1f, 0.95f, 0.7f), reach < 1f ? 0.9f : 0f);
                var starT = reach >= 1f ? (t - Reach) / 0.22f : -1f;
                var starK = starT >= 0f && starT < 1f ? Mathf.Sin(Mathf.PI * Mathf.Pow(starT, 0.5f)) : 0f;
                Place(beam.star, beam.end, StarSize * cell * (0.5f + 0.5f * starK), new Color(1f, 0.92f, 0.6f), starK);
                if (beam.star != null && beam.star.enabled) beam.star.transform.rotation = Quaternion.Euler(0f, 0f, 20f + 40f * starT);
                if (beam.lit != null && beam.piece != null)
                {
                    beam.lit.sprite = beam.piece.sprite;
                    beam.lit.sharedMaterial = WhiteFor(beam.piece.sprite != null ? beam.piece.sprite.texture : null);
                    beam.lit.sortingLayerID = beam.piece.sortingLayerID;
                    beam.lit.color = new Color(1f, 1f, 1f, reach >= 1f ? LitAlpha * (0.8f + 0.2f * shimmer) + 0.35f * hit : 0f);
                    beam.lit.enabled = beam.piece.enabled && reach >= 1f;
                }
                any = true;
            }
            // aura de energia atrás da bola, crescendo com o giro
            Place(muzzle, origin, Mathf.Lerp(MuzzleSize, AuraSize, energy) * cell * (0.92f + 0.08f * Mathf.Sin(age * 53f)),
                Color.Lerp(new Color(1f, 0.85f, 0.45f), Color.white, 0.4f + 0.4f * energy), 0.35f + 0.55f * energy);
        }

        static Color A(Color c, float alpha) { c.a = alpha; return c; }

        void Place(SpriteRenderer sr, Vector3 at, float size, Color color, float alpha)
        {
            if (sr == null) return;
            sr.enabled = size > 0.001f && alpha > 0.001f;
            if (!sr.enabled) return;
            at.z = view.transform.position.z - 0.012f;
            sr.transform.position = at;
            var parent = sr.transform.parent != null ? sr.transform.parent.lossyScale : Vector3.one;
            var side = size / Mathf.Max(0.001f, dot.bounds.size.x);
            sr.transform.localScale = new Vector3(side / Mathf.Max(0.001f, Mathf.Abs(parent.x)), side / Mathf.Max(0.001f, Mathf.Abs(parent.y)), 1f);
            color.a = alpha;
            sr.color = color;
            sr.sortingLayerID = view.sortingLayerID;
        }

        SpriteRenderer MakeSprite(string name, int order, Material material, Transform parent)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = material;
            sr.sortingLayerID = view.sortingLayerID;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        // um material por textura: a janela de preview junta sprites do mesmo material e desenha com a textura do primeiro
        static readonly Dictionary<Texture, Material> whiteByTexture = new Dictionary<Texture, Material>();
        static Material WhiteFor(Texture texture)
        {
            if (texture == null) return whiteMaterial;
            if (whiteByTexture.TryGetValue(texture, out var m) && m != null) return m;
            m = new Material(whiteMaterial) { hideFlags = HideFlags.HideAndDontSave, mainTexture = texture };
            whiteByTexture[texture] = m;
            return m;
        }

        static void Kill(Component c) { if (c != null) Kill(c.gameObject); }
        static void Kill(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }

        static void MakeShared()
        {
            if (beamMaterial != null && whiteMaterial != null && dotMaterial != null && coreMaterial != null && starMaterial != null) return;
            // por transparência (não soma luz): em fundo claro o roxo continua roxo, sem estourar para o branco
            var arc = Shader.Find("RoyalAves/CosmicArcAlpha");
            if (arc == null) arc = Resources.Load<Shader>("Shaders/CosmicArcAlpha");
            if (arc == null) arc = Shader.Find("Sprites/Default");
            if (profile == null)
            {
                // perfil da largura: cheio no meio, caindo macio para as bordas
                const int n = 64;
                profile = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[n];
                for (var i = 0; i < n; i++) { var v = 1f - Mathf.Abs((i + 0.5f) / n * 2f - 1f); px[i] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(v), 1.6f)); }
                profile.SetPixels(px); profile.Apply();
            }
            beamMaterial = new Material(arc) { name = "Light ball laser", hideFlags = HideFlags.HideAndDontSave, mainTexture = profile };
            if (dot == null)
            {
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[s * s];
                for (var y = 0; y < s; y++)
                    for (var x = 0; x < s; x++)
                    {
                        var d = new Vector2(x + 0.5f - s * 0.5f, y + 0.5f - s * 0.5f).magnitude / (s * 0.5f);
                        px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f));
                    }
                tex.SetPixels(px); tex.Apply();
                dot = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
                dot.hideFlags = HideFlags.HideAndDontSave;
            }
            // miolo do laser somando luz (brilha mesmo em fundo claro; é fino, então não estoura o resto)
            var add = Shader.Find("RoyalAves/CosmicArc");
            if (add == null) add = Resources.Load<Shader>("Shaders/CosmicArc");
            coreMaterial = new Material(add != null ? add : arc) { name = "Light ball laser core", hideFlags = HideFlags.HideAndDontSave, mainTexture = profile };
            // estrela de quatro pontas (raios finos em cruz + miolo), somando luz
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[s * s];
                for (var y = 0; y < s; y++)
                    for (var x = 0; x < s; x++)
                    {
                        float dx = Mathf.Abs((x + 0.5f) / s * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / s * 2f - 1f);
                        var r = Mathf.Sqrt(dx * dx + dy * dy);
                        var rays = Mathf.Pow(Mathf.Clamp01(1f - dx), 3f) * Mathf.Exp(-dy * dy * 900f) + Mathf.Pow(Mathf.Clamp01(1f - dy), 3f) * Mathf.Exp(-dx * dx * 900f);
                        var core = Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 2f);
                        px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(rays + core));
                    }
                tex.SetPixels(px); tex.Apply();
                starSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
                starSprite.hideFlags = HideFlags.HideAndDontSave;
                starMaterial = new Material(add != null ? add : arc) { name = "Light ball star", hideFlags = HideFlags.HideAndDontSave, mainTexture = tex };
            }
            // brilho redondo: material com a textura dele (o perfil do laser é outra textura)
            dotMaterial = new Material(arc) { name = "Light ball glow", hideFlags = HideFlags.HideAndDontSave, mainTexture = dot.texture };
            glowAddMaterial = new Material(add != null ? add : arc) { name = "Light ball head", hideFlags = HideFlags.HideAndDontSave, mainTexture = dot.texture };
            // silhueta branca chapada da própria bola (o mesmo shader do destaque das peças marcadas)
            var neon = Shader.Find("RoyalAves/NeonSilhouette");
            if (neon == null) neon = Resources.Load<Shader>("Shaders/NeonSilhouette");
            whiteMaterial = new Material(neon != null ? neon : Shader.Find("Sprites/Default")) { name = "Light ball white", hideFlags = HideFlags.HideAndDontSave };
            if (whiteMaterial.HasProperty("_NeonColor")) whiteMaterial.SetColor("_NeonColor", Color.white);
        }
    }
}
