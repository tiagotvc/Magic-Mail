// Light ball no uso (29/12/2026: efeito dourado com o kit Resources/Boosters/ColorBombVfx, ~5 s numa ativação típica):
//  1. carga: a bola gira pelos quadros 3D (as duas metades em sentidos opostos, com borrão), acelerando, clareia um
//     pouco e dá quicadas leves; atrás dela acendem a luz de origem e a corona de pontas, e arcos de luz rodam em volta;
//  2. feixes amarelo-dourados, um de cada vez, da bola até cada peça escolhida: a ponta viaja até a peça, o feixe fica
//     aceso um instante e some; no contato estoura um clarão, saltam algumas centelhas e a peça fica acesa;
//  3. de tempos em tempos sai uma onda circular da bola;
//  4. depois do último feixe, uma pausa curta e todas as peças explodem juntas (quem destrói é o ItemMulticolor), com
//     o pulso final no lugar da bola.
// Os raios de superfície (CosmicOrbLightning) continuam. Quem escolhe as peças, a ordem e o instante de cada disparo é
// o ItemMulticolor (RunLaser), lendo os tempos daqui (Windup, StepFor, Reach, Hold); este componente só desenha.
// Feixes, marcas, clarões e centelhas são reaproveitados entre disparos e entre ativações (nada é criado por quadro).
// Roda no jogo (LateUpdate) e na janela de preview (ManualStep). Só visual: não decide nada do jogo.
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Light Ball Laser V2")]
    public sealed class LightBallLaserV2 : MonoBehaviour
    {
        /// Desligado = o uso antigo (Raios/Rajada do PowerUpVfxPlayer).
        public static bool Enabled = true;

        // ---- Ritmo (lido pelo ItemMulticolor) ----
        /// Carga antes do primeiro feixe (s).
        public static float Windup = 0.28f;
        /// Tempo para disparar todos os feixes (s); o intervalo entre eles sai daqui, entre StepRange.x e StepRange.y.
        /// Com até 16 peças o intervalo é o máximo (0,22 s); com mais peças ele encurta para a ativação não se arrastar.
        public static float FireWindow = 1.5f;
        public static Vector2 StepRange = new Vector2(0.05f, 0.10f);
        /// Tempo máximo da ponta do feixe ir da bola até a peça (s); peças perto chegam antes (mínimo 0,07 s).
        public static float Reach = 0.06f;
        /// Depois de chegar, o feixe fica aceso "Stay" s e some em "Fade" s (a peça continua acesa até o estouro).
        public static float Stay = 0.06f, Fade = 0.16f;
        /// Pausa depois do último feixe, antes da explosão (s).
        public static float Hold = 0.18f;

        // ---- Bola ----
        /// Giro: voltas por segundo no começo e no máximo, e tempo para chegar no máximo.
        public static Vector2 Turns = new Vector2(3f, 11f);
        public static float SpinUp = 0.28f;
        /// Branco por cima da bola: máximo e tempo para chegar nele (baixo, para a bola continuar reconhecível).
        public static float WhiteMax = 0.30f, WhiteRise = 1.1f;
        /// Quicadas: altura (fração da casa), por segundo, e quanto achata ao tocar o chão.
        public static float HopHeight = 0.11f, HopHz = 4f, Squash = 0.12f;
        /// Deformação no giro máximo: quanto alarga e quanto baixa (pouco: a corona é redonda em volta da bola).
        public static float Widen = 0.12f, Flatten = 0.08f;
        /// Quanto a peça tocada pelo feixe acende (branco por cima da arte).
        public static float LitAlpha = 0.38f;

        // ---- Efeitos do kit: tamanhos em fração da casa, tempos em segundos ----
        /// Largura total da faixa do feixe (a parte amarela ocupa só o meio da textura) e flare da ponta.
        public static float BeamWidth = 0.78f, TipSize = 0.70f;
        /// Brilho do feixe e quanto ele cobre o que está atrás (0 = só soma luz e estoura para o branco no tabuleiro claro).
        public static float BeamGain = 1.15f, BeamSolid = 0.55f;
        /// O mesmo para a corona, os arcos, as ondas, os clarões e o pulso final (sem cobertura viravam uma mancha branca).
        public static float GlowGain = 1f, GlowSolid = 0.5f;
        /// Luz de origem atrás da bola, corona de pontas e arcos de luz em volta.
        public static float GlowSize = 1.7f, CoronaSize = 1.95f, OrbitSize = 1.95f;
        public static float GlowAlpha = 0.6f, CoronaAlpha = 1f, OrbitAlpha = 0.6f;
        /// Força dos riscos de energia acumulando em volta da bola (0 = sem eles). O desenho é o de EnergyGather.
        public static float GatherAlpha = 1f;
        public static float CoronaFps = 24f, OrbitFps = 28f;
        /// Onda circular saindo da bola: no primeiro feixe e depois a cada "WaveEvery" feixes (0 = só a primeira).
        public static float WaveSize = 2.0f, WaveSeconds = 0.55f;
        public static int WaveEvery = 8;
        /// Clarão no contato com cada peça e pulso final no lugar da bola.
        public static float FlashSize = 1.6f, FlashSeconds = 0.32f, BurstSize = 2.2f, BurstSeconds = 0.52f;
        /// Brilho pequeno que fica na peça acertada até o estouro.
        public static float MarkSize = 0.5f;
        /// Centelhas por contato, velocidade (casas por segundo, mínimo e máximo), vida (s) e tamanho.
        public static int Sparks = 8;
        public static Vector2 SparkSpeed = new Vector2(1.4f, 3.8f), SparkLife = new Vector2(0.2f, 0.5f);
        public static float SparkSize = 0.26f;

        // ---- Sons (Resources/Audio/LightBallV2) ----
        // 29/12/2026 (pedido do usuário): bola sozinha = zaps por raio (som principal) + a energia carregando baixa ao fundo (recorte do
        // power-charge, tocado numa fonte própria para poder parar na explosão) e a explosão. Os zaps por raio e a
        // carga antiga continua no disco; Zaps = false desliga os zaps. A união de duas (LightBallDuo) não toca zap.
        public static bool Zaps = true;
        public static string ChargeSound = "Audio/LightBallV2/power-charge", DuoChargeSound = "Audio/LightBallV2/power-charge-duo";
        public static string BurstSound = "Audio/Boosters/thor_strike";
        /// Bola sozinha: a energia fica baixa, de fundo (fração do volume dos zaps, que são o som principal).
        public static float ChargeVolume = 0.3f;
        /// O motor (e a janela de preview) tocam este som uma vez no começo, sem poder parar: fica mudo, e a energia
        /// de verdade toca pela fonte própria (StartCharge), que para junto com a explosão.
        public static AudioClip ChargeClip => Silence;
        public static AudioClip ChargeCut => Named(ChargeSound);
        public static AudioClip DuoChargeCut => Named(DuoChargeSound);
        static AudioClip silence;
        public static AudioClip Silence
        {
            get
            {
                if (silence == null) silence = AudioClip.Create("Light ball (silêncio)", 2205, 1, 44100, false);
                return silence;
            }
        }
        static readonly Dictionary<string, AudioClip> named = new Dictionary<string, AudioClip>();
        static AudioClip Named(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (!named.TryGetValue(path, out var clip) || clip == null) named[path] = clip = Resources.Load<AudioClip>(path);
            return clip;
        }

        /// Toca um som numa fonte própria (fora da cena de preview, para o editor também tocar), na saída do mixer do
        /// jogo quando há SoundBase. Quem chamou para com StopSound.
        public static AudioSource StartSound(AudioClip clip, float volume)
        {
            if (clip == null || volume <= 0f) return null;
            var go = new GameObject(SpinName) { hideFlags = HideFlags.HideAndDontSave };
            var source = go.AddComponent<AudioSource>();
            source.clip = clip; source.loop = false; source.playOnAwake = false;
            source.spatialBlend = 0f; source.dopplerLevel = 0f; source.ignoreListenerPause = true; source.bypassReverbZones = true;
            var game = SweetSugar.Scripts.SoundBase.Instance != null ? SweetSugar.Scripts.SoundBase.Instance.GetComponent<AudioSource>() : null;
            if (game != null) source.outputAudioMixerGroup = game.outputAudioMixerGroup;
            source.volume = volume * (Application.isPlaying ? Mathf.Clamp01(ParcelSoundEffects.Volume) : 1f);
            source.Play();
            return source;
        }

        public static void StopSound(AudioSource source)
        {
            if (source == null) return;
            source.Stop(); Kill(source.gameObject);
        }
        /// Um tiro de laser por peça acertada: zap-1 a zap-12 são o mesmo som subindo um pouco de tom; com mais peças
        /// que variantes, fica revezando as quatro últimas. Sem os zap, toca as notas antigas (laser-N).
        const int LaserNotes = 12;
        public static AudioClip LaserClip(int index)
        {
            if (!Zaps) return null;
            var note = Mathf.Max(0, index);
            if (note >= LaserNotes) note = LaserNotes - 4 + (note - LaserNotes) % 4;
            var clip = Clip(3 + note, "zap-" + (note + 1));
            return clip != null ? clip : Clip(3 + LaserNotes + note, "laser-" + (note + 1));
        }
        public static AudioClip BurstClip => Named(BurstSound) != null ? Named(BurstSound) : Clip(1, "burst");
        /// Loop do giro (whoosh de energia): toca enquanto a bola gira, subindo de tom e volume com a velocidade.
        public static AudioClip SpinClip => Clip(2, "spin");
        /// Volume do loop do giro (0 = sem) e tom no começo e no giro máximo.
        // 29/12/2026: 0 = sem o som do giro (antes 0.8); fica só o tiro de laser por peça
        public static float SpinVolume = 0f;
        public static Vector2 SpinPitch = new Vector2(0.6f, 1.45f);
        static readonly AudioClip[] clips = new AudioClip[3 + 2 * LaserNotes];
        static AudioClip Clip(int slot, string name)
        {
            if (clips[slot] == null) clips[slot] = Resources.Load<AudioClip>("Audio/LightBallV2/" + name);
            return clips[slot];
        }

        public static bool Wants(SpriteRenderer view) =>
            Enabled && view != null && CosmicOrb.Uses(view) && LightGlobe.SpinFrames(view.sprite) != null;

        /// Intervalo entre um feixe e o próximo para "count" peças.
        public static float StepFor(int count) => count <= 0 ? 0f : Mathf.Clamp(FireWindow / count, StepRange.x, StepRange.y);

        // ---- Texturas do kit (Resources/Boosters/ColorBombVfx) ----
        static class Kit
        {
            const string Folder = "Boosters/ColorBombVfx/";
            const string ShaderName = "RoyalAves/ColorBombVfx", ShaderResource = "Shaders/ColorBombVfx";
            static bool loaded;
            static Shader shader;
            public static Texture2D beam;
            public static Sprite tip, glow, sparkStar, sparkStreak;
            public static Sprite[] corona, orbit, wave, flash, burst;
            static readonly Dictionary<Texture, Material> light = new Dictionary<Texture, Material>();
            static Material beamMaterial;

            public static void Load()
            {
                if (loaded && (beam != null || shader == null)) return;
                loaded = true;
                shader = Shader.Find(ShaderName);
                if (shader == null) shader = Resources.Load<Shader>(ShaderResource);
                if (shader == null) { Debug.LogWarning("LightBallLaserV2: shader " + ShaderName + " não encontrado; sem os efeitos do kit."); return; }
                beam = Tex("Beam_Combined");
                tip = One("Beam_Tip_Flare");
                glow = One("Source_Glow");
                sparkStar = One("Spark_Star");
                sparkStreak = One("Spark_Streak");
                corona = Sheet("Corona_Spikes_4x3");
                orbit = Sheet("Orbit_Streaks_4x3");
                wave = Sheet("Shockwave_4x3");
                flash = Sheet("Impact_Flash_4x3");
                burst = Sheet("Final_Burst_4x3");
            }

            static Texture2D Tex(string name)
            {
                var texture = Resources.Load<Texture2D>(Folder + name);
                if (texture != null) texture.wrapMode = TextureWrapMode.Clamp;
                return texture;
            }

            static Sprite Make(Texture2D texture, Rect rect, string name)
            {
                // 1 unidade de largura: o tamanho na tela é dado só pela escala
                var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), rect.width, 0, SpriteMeshType.FullRect);
                sprite.name = "ColorBombVfx " + name;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            }

            static Sprite One(string name)
            {
                var texture = Tex(name);
                return texture == null ? null : Make(texture, new Rect(0, 0, texture.width, texture.height), name);
            }

            // Folha 4 x 3, quadro 0 em cima à esquerda, seguindo por linhas. A célula é medida na textura importada
            // (o limite de textura do aparelho pode ter encolhido a folha).
            static Sprite[] Sheet(string name)
            {
                const int columns = 4, rows = 3;
                var texture = Tex(name);
                if (texture == null) return null;
                float w = texture.width / (float)columns, h = texture.height / (float)rows;
                var set = new Sprite[columns * rows];
                for (var i = 0; i < set.Length; i++)
                    set[i] = Make(texture, new Rect(i % columns * w, texture.height - (i / columns + 1) * h, w, h), name + " " + i);
                return set;
            }

            /// Material de luz (soma e cobre um pouco, GlowSolid), um por textura (a janela de preview desenha pela textura do material).
            public static Material Light(Sprite sprite)
            {
                if (sprite == null || shader == null) return null;
                var texture = sprite.texture;
                if (!light.TryGetValue(texture, out var m) || m == null)
                {
                    m = new Material(shader) { name = "ColorBombVfx " + texture.name, hideFlags = HideFlags.HideAndDontSave, mainTexture = texture };
                    light[texture] = m;
                }
                m.SetFloat("_Gain", GlowGain);
                m.SetFloat("_Solid", GlowSolid);
                return m;
            }

            /// Material do feixe: soma luz e cobre um pouco o fundo, para o dourado não estourar no tabuleiro claro.
            public static Material Beam()
            {
                if (beam == null || shader == null) return null;
                if (beamMaterial == null) beamMaterial = new Material(shader) { name = "ColorBombVfx feixe", hideFlags = HideFlags.HideAndDontSave, mainTexture = beam };
                beamMaterial.SetFloat("_Gain", BeamGain);
                beamMaterial.SetFloat("_Solid", BeamSolid);
                return beamMaterial;
            }
        }

        // Faixa do feixe: malha com a textura esticada no comprimento (U) e a largura em V.
        sealed class Strip
        {
            const int Segments = 18;
            readonly GameObject go;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            readonly Vector3[] v = new Vector3[2 * (Segments + 1)];
            readonly Color[] col = new Color[2 * (Segments + 1)];

            public Strip(Transform parent, string name)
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
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
            }

            public bool Alive => go != null;

            public void Setup(Material material, int order, int layer)
            {
                renderer.sharedMaterial = material;
                renderer.sortingLayerID = layer;
                renderer.sortingOrder = order;
            }

            /// De "from" a "to", com meia largura "half". "wave" é a ondulação de lado (presa nas duas pontas) e "phase"
            /// o andamento dela. As pontas somem em "softIn" (na bola) e "softOut" (na peça), em unidades do mundo.
            public void Draw(Vector3 from, Vector3 to, float z, float half, float wave, float phase, Color tint, float softIn, float softOut)
            {
                var along = to - from; along.z = 0f;
                var length = along.magnitude;
                if (length < 1e-3f) { renderer.enabled = false; return; }
                var side = new Vector3(-along.y, along.x, 0f) / length;
                var t = go.transform;
                for (var k = 0; k <= Segments; k++)
                {
                    var q = k / (float)Segments;
                    var p = from + along * q + side * (wave * Mathf.Sin(q * 9f - phase) * Mathf.Sin(q * Mathf.PI)); p.z = z;
                    var inK = Mathf.Clamp01(q * length / softIn);
                    var outK = Mathf.Clamp01((1f - q) * length / softOut);
                    var w = half * (0.45f + 0.55f * inK) * (0.55f + 0.45f * outK);
                    v[2 * k] = t.InverseTransformPoint(p + side * w);
                    v[2 * k + 1] = t.InverseTransformPoint(p - side * w);
                    var c = tint; c.a *= inK * outK;
                    col[2 * k] = c; col[2 * k + 1] = c;
                }
                mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
                renderer.enabled = true;
            }

            public void Hide() { if (renderer != null) renderer.enabled = false; }

            public void Kill()
            {
                if (Application.isPlaying) { Object.Destroy(go); Object.Destroy(mesh); }
                else { Object.DestroyImmediate(go); Object.DestroyImmediate(mesh); }
            }
        }

        // Centelhas: uma malha só com todos os quadradinhos (cada centelha é um quad), simulada aqui mesmo para rodar
        // também na janela de preview. "streak" = alongada na direção em que voa.
        sealed class Cloud
        {
            const int Max = 96;
            readonly GameObject go;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            readonly bool streak;
            readonly Vector3[] pos = new Vector3[Max], vel = new Vector3[Max];
            readonly float[] left = new float[Max], life = new float[Max], size = new float[Max], turn = new float[Max];
            readonly Vector3[] v = new Vector3[Max * 4];
            readonly Color[] col = new Color[Max * 4];
            int next, alive;

            public Cloud(Transform parent, string name, Material material, bool streak)
            {
                this.streak = streak;
                go = new GameObject(name) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(parent, false);
                mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                var uv = new Vector2[Max * 4];
                var tri = new int[Max * 6];
                for (var i = 0; i < Max; i++)
                {
                    uv[4 * i] = new Vector2(0f, 0f); uv[4 * i + 1] = new Vector2(1f, 0f); uv[4 * i + 2] = new Vector2(0f, 1f); uv[4 * i + 3] = new Vector2(1f, 1f);
                    tri[6 * i] = 4 * i; tri[6 * i + 1] = 4 * i + 2; tri[6 * i + 2] = 4 * i + 1;
                    tri[6 * i + 3] = 4 * i + 1; tri[6 * i + 4] = 4 * i + 2; tri[6 * i + 5] = 4 * i + 3;
                }
                mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
            }

            public bool Alive => go != null;

            public void Setup(int order, int layer) { renderer.sortingLayerID = layer; renderer.sortingOrder = order; }

            public void Emit(Vector3 at, Vector3 velocity, float side, float seconds)
            {
                var i = next; next = (next + 1) % Max;
                pos[i] = at; vel[i] = velocity; size[i] = side; life[i] = Mathf.Max(0.05f, seconds); left[i] = life[i];
                turn[i] = Random.Range(0f, Mathf.PI);
                alive = Max;      // volta a varrer a malha inteira
            }

            /// Anda "dt" e redesenha. "drag" freia as centelhas e "fall" puxa para baixo (unidades do mundo por s²).
            public void Step(float dt, float z, float drag, float fall)
            {
                if (alive == 0) { renderer.enabled = false; return; }
                var t = go.transform;
                var any = false;
                var slow = Mathf.Exp(-drag * dt);
                for (var i = 0; i < Max; i++)
                {
                    var b = 4 * i;
                    if (left[i] <= 0f) { v[b] = v[b + 1] = v[b + 2] = v[b + 3] = Vector3.zero; continue; }
                    left[i] -= dt;
                    if (left[i] <= 0f) { v[b] = v[b + 1] = v[b + 2] = v[b + 3] = Vector3.zero; continue; }
                    any = true;
                    vel[i] *= slow; vel[i].y -= fall * dt;
                    pos[i] += vel[i] * dt;
                    var k = left[i] / life[i];                 // 1 nasceu, 0 morreu
                    var s = size[i] * (0.4f + 0.6f * k);
                    Vector3 ax, ay;
                    if (streak)
                    {
                        var dir = vel[i]; dir.z = 0f;
                        dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.right;
                        ax = dir * (s * 0.9f); ay = new Vector3(-dir.y, dir.x, 0f) * (s * 0.32f);
                    }
                    else
                    {
                        float c = Mathf.Cos(turn[i]), n = Mathf.Sin(turn[i]);
                        ax = new Vector3(c, n, 0f) * (s * 0.5f); ay = new Vector3(-n, c, 0f) * (s * 0.5f);
                    }
                    var p = pos[i]; p.z = z;
                    v[b] = t.InverseTransformPoint(p - ax - ay); v[b + 1] = t.InverseTransformPoint(p + ax - ay);
                    v[b + 2] = t.InverseTransformPoint(p - ax + ay); v[b + 3] = t.InverseTransformPoint(p + ax + ay);
                    var tint = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 2.2f));
                    col[b] = col[b + 1] = col[b + 2] = col[b + 3] = tint;
                }
                if (!any) alive = 0;
                mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
                renderer.enabled = any;
            }

            public void Hide()
            {
                for (var i = 0; i < Max; i++) left[i] = 0f;
                alive = 0;
                if (renderer != null) renderer.enabled = false;
            }
        }

        // Marca na peça acertada: fica acesa (cópia branca da arte por cima) com um brilho pequeno até o estouro.
        sealed class Mark
        {
            public bool alive, on;
            public Transform target;
            public Vector3 at;
            public float born;
            public SpriteRenderer piece, lit, glow;
        }

        sealed class Beam
        {
            public bool alive, hit;
            public Transform target;
            public Vector3 end;
            public float born, travel;
            public Strip strip;
            public SpriteRenderer head;
            public Mark mark;
        }

        // Folha de quadros tocada uma vez num ponto (clarão do contato, onda circular).
        sealed class Flash
        {
            public bool alive, follow;
            public SpriteRenderer sr;
            public Sprite[] frames;
            public Vector3 at;
            public float born, seconds, size;
        }

        SpriteRenderer view, white, glow, corona, orbit;
        AudioSource spin, charge;
        Sprite[] frames;
        Sprite rest;
        Vector3 restScale, restPosition;
        Quaternion restRotation;
        int restOrder, shots;
        float cell, age, phase;
        bool manual, running;
        Transform root;
        LightBallFinalPulse burst;
        Cloud streaks, stars;
        SpriteRenderer[] gather, gatherCore;      // riscos de energia acumulando (EnergyGather): contorno azul e miolo branco
        // material próprio dos riscos: o padrão de sprite, que respeita a cor do SpriteRenderer (azul sobre o tabuleiro claro)
        static Material gatherMaterial;
        readonly List<Beam> beams = new List<Beam>();
        readonly List<Mark> marks = new List<Mark>();
        readonly List<Flash> flashes = new List<Flash>();
        System.Func<Sprite, Material> previewMaterial;

        static readonly List<SpriteRenderer> found = new List<SpriteRenderer>();
        static Material whiteMaterial, dotMaterial, fallbackBeam;
        static Texture2D profile;
        static Sprite dot;
        const int LaserOrder = 400;

        /// Começa a carga na bola. "cell" = lado de uma casa em unidades do mundo.
        public static LightBallLaserV2 Begin(SpriteRenderer view, float cell, bool manual = false, System.Func<Sprite, Material> materialFor = null)
        {
            if (view == null) return null;
            var cast = view.GetComponent<LightBallLaserV2>();
            if (cast == null) cast = view.gameObject.AddComponent<LightBallLaserV2>();
            cast.Launch(view, cell, manual, materialFor);
            return cast;
        }

        public bool Running => running;

        void Launch(SpriteRenderer target, float side, bool byHand, System.Func<Sprite, Material> materialFor)
        {
            if (running) Stop(false);
            view = target; cell = Mathf.Max(0.01f, side); manual = byHand; previewMaterial = materialFor;
            frames = LightGlobe.SpinFrames(view.sprite);
            rest = view.sprite;
            restScale = view.transform.localScale;
            restPosition = view.transform.localPosition;
            restRotation = view.transform.localRotation;
            restOrder = view.sortingOrder;
            age = 0f; phase = 0f; shots = 0; running = true;
            MakeShared();
            Kit.Load();
            if (root == null)
            {
                var go = new GameObject("Light ball lasers") { hideFlags = HideFlags.DontSave };
                // irmão da bola (no preview precisa estar na cena da janela); pontos em coordenadas do mundo
                go.transform.SetParent(view.transform.parent != null ? view.transform.parent : view.transform, false);
                root = go.transform;
            }
            root.gameObject.SetActive(true);      // fica desligada entre um uso e outro (Stop)
            view.sortingOrder = LaserOrder + 3;      // a bola fica por cima dos feixes que saem dela
            white = MakeSprite("Branco", LaserOrder + 4, whiteMaterial, view.transform);
            white.transform.localPosition = new Vector3(0f, 0f, -0.001f);
            // luz de origem e corona atrás da bola; arcos de luz por cima dela
            if (glow == null) glow = MakeSprite("Luz de origem", LaserOrder + 1, Kit.glow != null ? Kit.Light(Kit.glow) : dotMaterial, root);
            glow.sprite = Kit.glow != null ? Kit.glow : dot;
            if (corona == null && Kit.corona != null) corona = MakeSprite("Corona", LaserOrder + 2, Kit.Light(Kit.corona[0]), root);
            if (orbit == null && Kit.orbit != null) orbit = MakeSprite("Arcos de luz", LaserOrder + 4, Kit.Light(Kit.orbit[0]), root);
            if ((streaks == null || !streaks.Alive) && Kit.sparkStreak != null) streaks = new Cloud(root, "Centelhas (riscos)", Kit.Light(Kit.sparkStreak), true);
            if ((stars == null || !stars.Alive) && Kit.sparkStar != null) stars = new Cloud(root, "Centelhas (estrelas)", Kit.Light(Kit.sparkStar), false);
            if (streaks != null) streaks.Setup(LaserOrder + 5, view.sortingLayerID);
            if (stars != null) stars.Setup(LaserOrder + 5, view.sortingLayerID);
            StartSpinSound();
            StopSound(charge); charge = StartSound(ChargeCut, ChargeVolume);      // energia carregando: para no Stop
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

        /// Dispara um feixe até a peça. O feixe some sozinho; a peça fica acesa até Finish.
        public void Fire(Transform target)
        {
            if (!running || target == null) return;
            var origin = view.transform.position;
            var beam = TakeBeam();
            beam.alive = true; beam.hit = false;
            beam.target = target; beam.end = target.position; beam.born = age;
            // perto chega antes, longe demora mais, sem passar do tempo que o jogo espera para marcar a peça (Reach)
            var cells = ((Vector2)(beam.end - origin)).magnitude / cell;
            beam.travel = Mathf.Clamp(0.05f + 0.018f * cells, 0.07f, Mathf.Max(0.07f, Reach));
            beam.mark = TakeMark(target);
            shots++;
            if (shots == 1 || (WaveEvery > 0 && shots % WaveEvery == 0)) Play(Kit.wave, origin, WaveSize, WaveSeconds, LaserOrder + 1, true);
            Step(0f);
        }

        Beam TakeBeam()
        {
            Beam beam = null;
            foreach (var b in beams) if (!b.alive && b.strip.Alive && b.head != null) { beam = b; break; }
            if (beam == null)
            {
                beam = new Beam { strip = new Strip(root, "Feixe"), head = MakeSprite("Ponta do feixe", LaserOrder + 3, Kit.tip != null ? Kit.Light(Kit.tip) : dotMaterial, root) };
                beam.head.sprite = Kit.tip != null ? Kit.tip : dot;
                beams.Add(beam);
            }
            var material = Kit.Beam();
            beam.strip.Setup(material != null ? material : fallbackBeam, LaserOrder, view.sortingLayerID);
            return beam;
        }

        Mark TakeMark(Transform target)
        {
            Mark mark = null;
            foreach (var m in marks) if (!m.alive && m.glow != null) { mark = m; break; }
            if (mark == null)
            {
                mark = new Mark { glow = MakeSprite("Toque", LaserOrder + 2, dotMaterial, root) };
                mark.glow.sprite = dot;
                marks.Add(mark);
            }
            mark.alive = true; mark.on = false; mark.target = target; mark.at = target.position;
            // a peça tocada acende (cópia branca da arte dela por cima, pulsando): o desenho de cima da peça
            SpriteRenderer top = null;
            target.GetComponentsInChildren(false, found);
            foreach (var sr in found)
                if (sr.enabled && sr.sprite != null && (top == null || sr.sortingOrder > top.sortingOrder)) top = sr;
            found.Clear();
            mark.piece = top;
            if (top != null)
            {
                if (mark.lit == null) mark.lit = MakeSprite("Peça acesa", top.sortingOrder + 1, whiteMaterial, top.transform);
                else { mark.lit.transform.SetParent(top.transform, false); mark.lit.transform.localScale = Vector3.one; mark.lit.sortingOrder = top.sortingOrder + 1; }
                mark.lit.transform.localPosition = new Vector3(0f, 0f, -0.001f);
                mark.lit.enabled = false;
            }
            return mark;
        }

        // Toca uma folha de quadros uma vez em "at" (tamanho em casas). "follow" = acompanha a bola.
        void Play(Sprite[] sheet, Vector3 at, float size, float seconds, int order, bool follow = false)
        {
            if (sheet == null || sheet.Length == 0 || sheet[0] == null) return;
            Flash flash = null;
            foreach (var f in flashes) if (!f.alive && f.sr != null) { flash = f; break; }
            if (flash == null) { flash = new Flash { sr = MakeSprite("Clarão", order, null, root) }; flashes.Add(flash); }
            flash.alive = true; flash.follow = follow; flash.frames = sheet; flash.at = at; flash.born = age;
            flash.seconds = Mathf.Max(0.05f, seconds); flash.size = size * cell;
            flash.sr.sharedMaterial = Kit.Light(sheet[0]);
            flash.sr.sortingOrder = order;
        }

        // A ponta do feixe chegou na peça: clarão, centelhas e a peça acende.
        void Hit(Beam beam)
        {
            Play(Kit.flash, beam.end, FlashSize, FlashSeconds, LaserOrder + 4);
            if (beam.mark != null) { beam.mark.on = true; beam.mark.born = age; }
            var count = Mathf.Clamp(Sparks, 0, 16);
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f);
                var speed = Random.Range(SparkSpeed.x, SparkSpeed.y) * cell;
                var velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed;
                var seconds = Random.Range(SparkLife.x, SparkLife.y);
                var cloud = i % 3 == 2 && stars != null ? stars : streaks != null ? streaks : stars;
                if (cloud != null) cloud.Emit(beam.end, velocity, SparkSize * cell * Random.Range(0.7f, 1.2f), seconds);
            }
        }

        /// Apaga os feixes e devolve a bola à pose parada (antes da explosão); o pulso final toca no lugar dela.
        public void Finish() => Stop(true);

        void Stop(bool withBurst)
        {
            var was = running;
            running = false;
            var live = view != null && view.gameObject.activeInHierarchy;
            foreach (var beam in beams)
            {
                beam.alive = false; beam.mark = null;
                if (beam.strip.Alive) beam.strip.Hide();
                if (beam.head != null) beam.head.enabled = false;
            }
            foreach (var mark in marks)
            {
                mark.alive = false; mark.on = false; mark.piece = null; mark.target = null;
                if (mark.glow != null) mark.glow.enabled = false;
                // a marca volta para a nossa raiz: a peça vai ser destruída e levaria a cópia junto
                if (mark.lit != null)
                {
                    mark.lit.enabled = false;
                    if (live && root != null) mark.lit.transform.SetParent(root, false);
                    else { Kill(mark.lit); mark.lit = null; }      // no meio de um desligamento o Unity não deixa trocar o pai
                }
            }
            foreach (var flash in flashes) { flash.alive = false; if (flash.sr != null) flash.sr.enabled = false; }
            if (streaks != null && streaks.Alive) streaks.Hide();
            if (stars != null && stars.Alive) stars.Hide();
            if (glow != null) glow.enabled = false;
            if (gather != null) foreach (var streak in gather) if (streak != null) streak.enabled = false;
            if (gatherCore != null) foreach (var streak in gatherCore) if (streak != null) streak.enabled = false;
            if (corona != null) corona.enabled = false;
            if (orbit != null) orbit.enabled = false;
            Kill(white); white = null;
            if (spin != null) { spin.Stop(); Kill(spin.gameObject); spin = null; }
            StopSound(charge); charge = null;
            // A bola volta para o estoque e é reaproveitada: ao renascer, Item.HideSprites(false) religa todo SpriteRenderer de
            // objeto ativo dentro dela, e os restos deste uso acendiam de uma vez (o clarão em cima da bola recém-criada).
            // Com a raiz desligada ele não os alcança.
            if (root != null) { if (live) root.gameObject.SetActive(false); else DropRoot(); }
            if (view != null)
            {
                if (was && withBurst && Kit.burst != null && view.gameObject.activeInHierarchy)
                    burst = LightBallFinalPulse.Play(Kit.burst, Kit.Light(Kit.burst[0]), view.transform.position + new Vector3(0f, 0f, -0.012f), BurstSize * cell, BurstSeconds,
                        view.sortingLayerID, LaserOrder + 6, manual ? (root != null ? root.parent : null) : null, manual);
                if (rest != null) view.sprite = rest;
                view.transform.localScale = restScale;
                view.transform.localPosition = restPosition;
                view.transform.localRotation = restRotation;
                view.sortingOrder = restOrder;
                if (previewMaterial != null) view.sharedMaterial = previewMaterial(view.sprite);
            }
        }

        void OnDisable() { if (running) Stop(false); }

        // Joga fora os desenhos do uso; o próximo Launch monta outros.
        void DropRoot()
        {
            foreach (var beam in beams) if (beam.strip.Alive) beam.strip.Kill();
            foreach (var mark in marks) if (mark.lit != null) Kill(mark.lit);
            beams.Clear(); marks.Clear(); flashes.Clear();
            glow = corona = orbit = null; gather = gatherCore = null; streaks = stars = null;
            if (root != null) Kill(root.gameObject);
            root = null;
        }

        void OnDestroy()
        {
            if (running) Stop(false);
            foreach (var beam in beams) if (beam.strip.Alive) beam.strip.Kill();
            // marcas que ficaram penduradas numa peça (não deveria sobrar nenhuma depois do Stop)
            foreach (var mark in marks) if (mark.lit != null) Kill(mark.lit);
            beams.Clear(); marks.Clear(); flashes.Clear();
            if (root != null) Kill(root.gameObject);
        }

        void LateUpdate() { if (!manual && running) Step(Time.deltaTime); }

        public void ManualStep(float dt)
        {
            if (!manual) return;
            if (running) Step(dt);
            if (burst != null) burst.Step(dt);
        }

        void Step(float dt)
        {
            if (view == null) { running = false; return; }
            age += dt;
            // giro pelos quadros 3D, acelerando
            var k = Mathf.Clamp01(age / Mathf.Max(0.05f, SpinUp));
            var energy = k * k * (3f - 2f * k);
            phase += dt * Mathf.Lerp(Turns.x, Turns.y, energy);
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
            var tremble = 1f + 0.03f * energy * Mathf.Sin(age * 41f);
            view.transform.localScale = Vector3.Scale(restScale, new Vector3((1f + Widen * energy + Squash * ground) * tremble,
                (1f - Flatten * energy - Squash * ground) / tremble, 1f));

            // som do giro: entra junto com a bola, sobe de tom e de volume conforme ela acelera, com a tremida da energia
            if (spin != null)
            {
                spin.pitch = Mathf.Lerp(SpinPitch.x, SpinPitch.y, energy) * (1f + 0.015f * energy * Mathf.Sin(age * 37f));
                spin.volume = SpinVolume * settle * Mathf.Lerp(0.4f, 1f, energy);
            }

            // energizando: a bola clareia um pouco, com um tremor de luz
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
            var z = origin.z - 0.01f;

            // luz de origem, corona de pontas (pulsando) e arcos de luz (indo e vindo) em volta da bola
            Place(glow, origin, GlowSize * cell * (0.94f + 0.06f * Mathf.Sin(age * 53f)), Color.white, GlowAlpha * (0.45f + 0.55f * energy));
            // energia acumulando: riscos claros vindo de fora para dentro o tempo todo (o mesmo desenho da união de duas bolas)
            if (GatherAlpha > 0f && dot != null)
            {
                if (gather == null || gather.Length != EnergyGather.Count || (gather.Length > 0 && gather[0] == null))
                {
                    if (gatherMaterial == null) gatherMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Light ball riscos", hideFlags = HideFlags.HideAndDontSave };
                    gather = new SpriteRenderer[Mathf.Clamp(EnergyGather.Count, 0, 32)];
                    gatherCore = new SpriteRenderer[gather.Length];
                    for (var i = 0; i < gather.Length; i++) { gather[i] = MakeSprite("Risco de energia", LaserOrder + 2, gatherMaterial, root); gather[i].sprite = dot; }
                    for (var i = 0; i < gather.Length; i++) { gatherCore[i] = MakeSprite("Risco de energia (miolo)", LaserOrder + 3, gatherMaterial, root); gatherCore[i].sprite = dot; }
                }
                var scale = root.lossyScale; var across = dot.bounds.size.x;
                var rise = Mathf.Clamp01(age / 0.12f);
                for (var i = 0; i < gather.Length; i++)
                {
                    var streak = gather[i];
                    EnergyGather.Streak(i, age, out var angle, out var distance, out var length, out var alpha);
                    alpha *= GatherAlpha * rise;
                    var core = gatherCore[i];
                    streak.enabled = core.enabled = alpha > 0.004f;
                    if (!streak.enabled) continue;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var at = origin + direction * ((distance + length * 0.5f) * cell); at.z = z;
                    streak.transform.position = at;
                    streak.transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                    streak.transform.localScale = new Vector3(length * cell / across / Mathf.Max(0.001f, Mathf.Abs(scale.x)), EnergyGather.Width * cell / across / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1f);
                    var tint = EnergyGather.Tint; tint.a = Mathf.Clamp01(alpha);
                    streak.color = tint;
                    streak.sortingLayerID = view.sortingLayerID;
                    core.transform.position = at;
                    core.transform.rotation = streak.transform.rotation;
                    var wide = streak.transform.localScale;
                    core.transform.localScale = new Vector3(wide.x * 0.8f, wide.y * EnergyGather.CoreWidth, 1f);
                    var pale = EnergyGather.Core; pale.a = tint.a;
                    core.color = pale;
                    core.sortingLayerID = view.sortingLayerID;
                }
            }
            if (corona != null)
            {
                corona.sprite = Kit.corona[Mathf.FloorToInt(age * CoronaFps) % Kit.corona.Length];
                Place(corona, origin, CoronaSize * cell * (0.95f + 0.05f * Mathf.Sin(age * 9f)), Color.white, CoronaAlpha * energy * (0.8f + 0.2f * Mathf.Sin(age * 13f)));
            }
            if (orbit != null)
            {
                orbit.sprite = Kit.orbit[Mathf.FloorToInt(age * OrbitFps) % Kit.orbit.Length];
                Place(orbit, origin, OrbitSize * cell, Color.white, OrbitAlpha * energy * (0.5f + 0.5f * Mathf.Sin(age * 2.6f)));
            }

            foreach (var beam in beams)
            {
                if (!beam.alive) continue;
                if (beam.target != null && beam.target.gameObject.activeInHierarchy) beam.end = beam.target.position;
                var t = age - beam.born;
                var reach = Mathf.Clamp01(t / beam.travel);
                var tip = Vector3.Lerp(origin, beam.end, 1f - (1f - reach) * (1f - reach));
                if (reach >= 1f && !beam.hit) { beam.hit = true; Hit(beam); }
                var after = t - beam.travel;
                // vida do feixe: acende, fica um instante depois do contato e some
                var life = 1f - Mathf.Clamp01((after - Stay) / Mathf.Max(0.01f, Fade));
                if (life <= 0f)
                {
                    beam.alive = false; beam.mark = null;
                    beam.strip.Hide(); beam.head.enabled = false;
                    continue;
                }
                var pulse = beam.hit ? Mathf.Exp(-after * 9f) : 0f;
                var open = 0.55f + 0.45f * Mathf.Clamp01(t / 0.08f);
                var half = 0.5f * BeamWidth * cell * open * (1f + 0.3f * pulse) * (0.94f + 0.06f * Mathf.Sin(age * 61f + beam.born * 13f));
                beam.strip.Draw(origin, tip, z, half, 0.014f * cell, age * 26f + beam.born * 7f, new Color(1f, 1f, 1f, life), 0.25f * cell, 0.3f * cell);
                // flare na ponta: viaja até a peça e fica como ponto quente enquanto o feixe vive
                Place(beam.head, tip, TipSize * cell * (1f + 0.35f * pulse), Color.white, reach < 1f ? 1f : life);
            }

            foreach (var mark in marks)
            {
                if (!mark.alive) continue;
                if (mark.target != null && mark.target.gameObject.activeInHierarchy) mark.at = mark.target.position;
                if (!mark.on) { if (mark.glow != null) mark.glow.enabled = false; continue; }
                var hit = Mathf.Exp(-(age - mark.born) * 9f);
                var shimmer = 0.88f + 0.12f * Mathf.Sin(age * 61f + mark.born * 13f);
                Place(mark.glow, mark.at, MarkSize * cell * shimmer, new Color(1f, 0.9f, 0.55f), 0.45f);
                if (mark.lit != null && mark.piece != null)
                {
                    mark.lit.sprite = mark.piece.sprite;
                    mark.lit.sharedMaterial = WhiteFor(mark.piece.sprite != null ? mark.piece.sprite.texture : null);
                    mark.lit.sortingLayerID = mark.piece.sortingLayerID;
                    mark.lit.color = new Color(1f, 1f, 1f, LitAlpha * (0.8f + 0.2f * shimmer) + 0.35f * hit);
                    mark.lit.enabled = mark.piece.enabled;
                }
            }

            foreach (var flash in flashes)
            {
                if (!flash.alive) continue;
                var u = (age - flash.born) / flash.seconds;
                if (u >= 1f || flash.sr == null) { flash.alive = false; if (flash.sr != null) flash.sr.enabled = false; continue; }
                flash.sr.sprite = flash.frames[Mathf.Min(flash.frames.Length - 1, Mathf.FloorToInt(u * flash.frames.Length))];
                // a folha já expande e apaga sozinha: o tamanho fica fixo
                Place(flash.sr, flash.follow ? origin : flash.at, flash.size, Color.white, 1f);
            }

            if (streaks != null) streaks.Step(dt, z - 0.002f, 3.5f, 2.2f * cell);
            if (stars != null) stars.Step(dt, z - 0.002f, 3.5f, 1.2f * cell);
        }

        // Põe o sprite em "at" com "size" unidades de lado (qualquer que seja a escala do pai) e a cor dada.
        void Place(SpriteRenderer sr, Vector3 at, float size, Color color, float alpha)
        {
            if (sr == null) return;
            sr.enabled = sr.sprite != null && size > 0.001f && alpha > 0.001f;
            if (!sr.enabled) return;
            at.z = view.transform.position.z - 0.012f;
            sr.transform.position = at;
            var parent = sr.transform.parent != null ? sr.transform.parent.lossyScale : Vector3.one;
            var side = size / Mathf.Max(0.001f, sr.sprite.bounds.size.x);
            sr.transform.localScale = new Vector3(side / Mathf.Max(0.001f, Mathf.Abs(parent.x)), side / Mathf.Max(0.001f, Mathf.Abs(parent.y)), 1f);
            color.a = Mathf.Clamp01(alpha);
            sr.color = color;
            sr.sortingLayerID = view.sortingLayerID;
        }

        SpriteRenderer MakeSprite(string name, int order, Material material, Transform parent)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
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
            if (whiteMaterial != null && dotMaterial != null && fallbackBeam != null) return;
            // por transparência (não soma luz): em fundo claro a cor continua a cor, sem estourar para o branco
            var arc = Shader.Find("RoyalAves/CosmicArcAlpha");
            if (arc == null) arc = Resources.Load<Shader>("Shaders/CosmicArcAlpha");
            if (arc == null) arc = Shader.Find("Sprites/Default");
            if (profile == null)
            {
                // perfil da largura: cheio no meio, caindo macio para as bordas (feixe de reserva, sem o kit)
                const int n = 64;
                profile = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[n];
                for (var i = 0; i < n; i++) { var v = 1f - Mathf.Abs((i + 0.5f) / n * 2f - 1f); px[i] = new Color(1f, 0.86f, 0.25f, Mathf.Pow(Mathf.Clamp01(v), 1.6f)); }
                profile.SetPixels(px); profile.Apply();
            }
            fallbackBeam = new Material(arc) { name = "Light ball laser (reserva)", hideFlags = HideFlags.HideAndDontSave, mainTexture = profile };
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
            // brilho redondo: material com a textura dele
            dotMaterial = new Material(arc) { name = "Light ball glow", hideFlags = HideFlags.HideAndDontSave, mainTexture = dot.texture };
            // silhueta branca chapada da própria bola (o mesmo shader do destaque das peças marcadas)
            var neon = Shader.Find("RoyalAves/NeonSilhouette");
            if (neon == null) neon = Resources.Load<Shader>("Shaders/NeonSilhouette");
            whiteMaterial = new Material(neon != null ? neon : Shader.Find("Sprites/Default")) { name = "Light ball white", hideFlags = HideFlags.HideAndDontSave };
            if (whiteMaterial.HasProperty("_NeonColor")) whiteMaterial.SetColor("_NeonColor", Color.white);
        }
    }

    /// Pulso final da light ball: uma folha de quadros tocada uma vez num objeto próprio, porque a bola (e tudo que é
    /// filho dela) some no mesmo instante em que o pulso começa. Destrói a si mesmo no fim.
    public sealed class LightBallFinalPulse : MonoBehaviour
    {
        SpriteRenderer sr;
        Sprite[] frames;
        float age, seconds;
        bool manual;

        public static LightBallFinalPulse Play(Sprite[] frames, Material material, Vector3 at, float size, float seconds, int layer, int order, Transform parent, bool manual)
        {
            if (frames == null || frames.Length == 0 || frames[0] == null) return null;
            var go = new GameObject("Light ball (pulso final)") { hideFlags = HideFlags.DontSave };
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = at;
            var scale = size / Mathf.Max(0.001f, frames[0].bounds.size.x);
            var lossy = parent != null ? parent.lossyScale : Vector3.one;
            go.transform.localScale = new Vector3(scale / Mathf.Max(0.001f, Mathf.Abs(lossy.x)), scale / Mathf.Max(0.001f, Mathf.Abs(lossy.y)), 1f);
            var fx = go.AddComponent<LightBallFinalPulse>();
            fx.sr = go.AddComponent<SpriteRenderer>();
            if (material != null) fx.sr.sharedMaterial = material;
            fx.sr.sortingLayerID = layer; fx.sr.sortingOrder = order;
            fx.sr.sprite = frames[0];
            fx.frames = frames; fx.seconds = Mathf.Max(0.05f, seconds); fx.manual = manual;
            return fx;
        }

        void Update() { if (!manual) Step(Time.deltaTime); }

        public void Step(float dt)
        {
            age += dt;
            var u = age / seconds;
            if (u >= 1f || sr == null)
            {
                if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
                return;
            }
            sr.sprite = frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(u * frames.Length))];
        }
    }
}
