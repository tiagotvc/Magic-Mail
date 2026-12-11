// Visual dos portais. A lógica já é do motor (casa de entrada ligada a uma casa de saída: SquareBlocks
// teleportCoordinatesLinked); aqui só se troca a aparência e se enfeita a passagem, sem mexer no SweetSugar:
// - portal roxo no pé da casa onde a peça entra, azul no alto da casa de onde ela sai, com o miolo girando, um brilho
//   que respira, um cone de luz saindo para dentro da casa e faíscas puxadas para dentro (entrada) ou saindo (saída);
//   os dois ficam assentados na moldura dourada, por cima dela;
// - quando uma peça atravessa, uma cópia dela é sugada para o portal roxo, os dois piscam e a saída solta faíscas.
using System.Collections.Generic;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class PortalArt
    {
        /// Largura do portal em relação à casa e distância do centro da casa até ele (para baixo na entrada, para cima na saída).
        public static float Width = 0.98f, Edge = 0.65f;
        /// Cone de luz: comprimento (em casas) e força.
        public static float BeamLength = 0.60f, BeamAlpha = 0.72f;
        /// Largura da luz (em casas) na boca do portal e na ponta: quanto maior a diferença, mais aberto o cone.
        public static float BeamMouth = 0.84f, BeamTip = 1.34f;
        /// Giro do miolo (graus por segundo) e até onde ele vai (fração do raio).
        public static float Spin = 150f, Core = 0.80f;
        public static float SwallowSeconds = 0.17f;
        public static readonly Color EntryColor = new Color(0.78f, 0.32f, 1f), ExitColor = new Color(0.15f, 0.90f, 1f);

        public static Texture2D Texture(bool entry) => Resources.Load<Texture2D>("Blockers/Portal/" + (entry ? "portal-entry" : "portal-exit"));

        static Texture2D beam;
        static float beamShape;

        /// Luz que sai da boca do portal (branca, para tingir): curta, quase da largura do aro, abre para fora e
        /// some logo. v = 0 é o centro do portal (escondido atrás do aro) e v = 1 a ponta da luz.
        public static Texture2D Beam()
        {
            var shape = Mathf.Clamp01(BeamMouth / Mathf.Max(0.01f, BeamTip));
            if (beam != null && Mathf.Approximately(shape, beamShape)) return beam;
            beamShape = shape;
            const int w = 96, h = 96;
            if (beam == null) beam = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
            {
                var v = y / (h - 1f);
                var half = Mathf.Lerp(0.5f * shape, 0.5f, v);
                var along = 1f - Mathf.SmoothStep(0f, 1f, (v - 0.45f) / 0.55f);
                for (var x = 0; x < w; x++)
                {
                    var side = (x / (w - 1f) - 0.5f) / half;                       // -1..1 dentro do cone
                    var across = Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(side)) / 0.28f);
                    pixels[y * w + x] = new Color(1f, 1f, 1f, across * along);
                }
            }
            beam.SetPixels(pixels); beam.Apply();
            return beam;
        }

        /// Cor da luz (clara, puxando para a cor do portal) e do miolo aceso do aro (quase branco).
        public static Color BeamColor(bool entry) => Color.Lerp(entry ? EntryColor : ExitColor, Color.white, 0.32f);
        public static Color MouthColor(bool entry) => Color.Lerp(entry ? EntryColor : ExitColor, Color.white, 0.72f);

        /// Material da luz: clareia o que está atrás sem apagar (Resources/Shaders/PortalLight).
        public static Material LightMaterial() => new Material(Resources.Load<Shader>("Shaders/PortalLight"));

        public const int Segments = 28;
        static readonly float[] Radii = { 0f, 0.34f, 0.60f, 1f };

        /// Disco do miolo girado de "turn" radianos: posições em unidades do raio (-1..1) e o ponto da arte (0..1) de cada
        /// vértice. A borda do disco fica transparente, então a moldura parada da arte aparece em volta.
        public static void Disc(float turn, Vector2[] points, Vector2[] uv, float[] alpha)
        {
            for (var ring = 0; ring < Radii.Length; ring++)
                for (var s = 0; s < Segments; s++)
                {
                    var i = ring * Segments + s;
                    var a = s * Mathf.PI * 2f / Segments;
                    var r = Radii[ring] * Core;
                    points[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    uv[i] = new Vector2(0.5f + Mathf.Cos(a + turn) * r * 0.5f, 0.5f + Mathf.Sin(a + turn) * r * 0.5f);
                    alpha[i] = ring == Radii.Length - 1 ? 0f : ring == Radii.Length - 2 ? 0.85f : 1f;
                }
        }

        public static int VertexCount => Radii.Length * Segments;

        public static int[] Triangles()
        {
            var list = new List<int>();
            for (var ring = 0; ring < Radii.Length - 1; ring++)
                for (var s = 0; s < Segments; s++)
                {
                    int a = ring * Segments + s, b = ring * Segments + (s + 1) % Segments, c = a + Segments, d = b + Segments;
                    list.Add(a); list.Add(c); list.Add(b); list.Add(b); list.Add(c); list.Add(d);
                }
            return list.ToArray();
        }
    }

    /// Um portal na tela.
    public sealed class PortalView : MonoBehaviour
    {
        sealed class Mote { public Transform at; public SpriteRenderer drawn; public float age, life, x, size; }

        bool entry;
        float cell, wide, tall, phase, flash;
        Mesh mesh;
        Material material;
        Vector2[] points, uv;
        float[] alpha;
        Vector3[] vertices;
        Color[] colors;
        SpriteRenderer glow, beam, mouth;
        Material glowLight, beamLight, mouthLight;
        readonly List<Mote> motes = new List<Mote>();

        public static PortalView Create(Transform parent, Vector3 at, float cell, bool entry, int sortingLayer, int order, int layer)
        {
            var texture = PortalArt.Texture(entry);
            if (texture == null) return null;
            var holder = new GameObject(entry ? "Portal de entrada" : "Portal de saída") { layer = layer };
            holder.transform.SetParent(parent, false);
            holder.transform.position = at;
            var scale = parent.lossyScale;
            holder.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(scale.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(scale.y)), 1f);
            var view = holder.AddComponent<PortalView>();
            view.Build(texture, cell, entry, sortingLayer, order);
            return view;
        }

        void Build(Texture2D texture, float cellSize, bool isEntry, int sortingLayer, int order)
        {
            entry = isEntry; cell = cellSize;
            wide = cell * PortalArt.Width; tall = wide * texture.height / texture.width;
            phase = Random.value * 10f;
            var color = entry ? PortalArt.EntryColor : PortalArt.ExitColor;

            glow = Sprite("Brilho", BlockerBits.DustSprite, Color.white, sortingLayer, order);
            glowLight = Lit(glow);
            glow.transform.localScale = new Vector3(wide * 1.35f, tall * 2.2f, 1f);

            beam = Cone(sortingLayer, order);
            beamLight = Lit(beam);

            var art = Sprite("Arte", UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width), Color.white, sortingLayer, order + 1);
            art.transform.localScale = new Vector3(wide, wide, 1f);

            var core = new GameObject("Miolo") { layer = gameObject.layer };
            core.transform.SetParent(transform, false);
            core.transform.localPosition = new Vector3(0f, 0f, -0.001f);
            var count = PortalArt.VertexCount;
            points = new Vector2[count]; uv = new Vector2[count]; alpha = new float[count]; vertices = new Vector3[count]; colors = new Color[count];
            mesh = new Mesh { name = "Miolo do portal" };
            mesh.MarkDynamic();
            Turn(0f);
            mesh.triangles = PortalArt.Triangles();
            core.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = core.AddComponent<MeshRenderer>();
            material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
            drawn.sharedMaterial = material;
            drawn.sortingLayerID = sortingLayer; drawn.sortingOrder = order + 2;

            // a boca do aro acesa, do lado que dá para a casa
            mouth = Sprite("Boca acesa", BlockerBits.DustSprite, Color.white, sortingLayer, order + 3);
            mouthLight = Lit(mouth);
            mouth.transform.localPosition = new Vector3(0f, (entry ? 1f : -1f) * tall * 0.20f, -0.0015f);
            mouth.transform.localScale = new Vector3(wide * 0.92f, tall * 0.85f, 1f);

            for (var i = 0; i < 5; i++)
            {
                var mote = new Mote { drawn = Sprite("Faísca", PotionShatter.GlintSprite, Color.Lerp(color, Color.white, 0.45f), sortingLayer, order + 3) };
                mote.at = mote.drawn.transform;
                Restart(mote);
                mote.age = Random.value * mote.life;
                motes.Add(mote);
            }
        }

        // A luz nasce no centro do portal e aponta para dentro da casa: para cima na entrada, para baixo na saída.
        SpriteRenderer Cone(int sortingLayer, int order)
        {
            var texture = PortalArt.Beam();
            var sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0f), texture.width);
            return Sprite("Luz", sprite, Color.white, sortingLayer, order);
        }

        void Shine(float alpha, float widen, float stretch)
        {
            var color = PortalArt.BeamColor(entry); color.a = Mathf.Clamp01(alpha); beamLight.color = color;
            var length = cell * PortalArt.BeamLength * stretch;                    // o sprite é quadrado: 1 x 1
            beam.transform.localScale = new Vector3(cell * PortalArt.BeamTip * widen, entry ? length : -length, 1f);
        }

        static Material Lit(SpriteRenderer drawn)
        {
            var light = PortalArt.LightMaterial();
            drawn.sharedMaterial = light;
            return light;
        }

        SpriteRenderer Sprite(string label, Sprite sprite, Color color, int sortingLayer, int order)
        {
            var holder = new GameObject(label) { layer = gameObject.layer };
            holder.transform.SetParent(transform, false);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite; drawn.color = color;
            drawn.sortingLayerID = sortingLayer; drawn.sortingOrder = order;
            return drawn;
        }

        void Turn(float turn)
        {
            PortalArt.Disc(turn, points, uv, alpha);
            for (var i = 0; i < points.Length; i++)
            {
                vertices[i] = new Vector3(points[i].x * wide * 0.5f, points[i].y * tall * 0.5f, 0f);
                colors[i] = new Color(1f, 1f, 1f, alpha[i]);
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.colors = colors;
            mesh.RecalculateBounds();
        }

        void Restart(Mote mote)
        {
            mote.age = 0f; mote.life = Random.Range(0.7f, 1.3f);
            mote.x = Random.Range(-0.42f, 0.42f); mote.size = Random.Range(0.08f, 0.17f);
        }

        /// Pisca (uma peça passou).
        public void Flash() => flash = 1f;

        void Update()
        {
            var art = transform.Find("Arte");
            var dt = Time.deltaTime;
            flash = Mathf.Max(0f, flash - dt * 3.5f);
            // entrada gira puxando para um lado, saída para o outro; mais rápido enquanto uma peça passa
            phase += dt * PortalArt.Spin * Mathf.Deg2Rad * (1f + flash * 2.5f) * (entry ? 1f : -1f);
            Turn(phase);
            var breathe = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.2f + (entry ? 0f : 1.6f));
            var color = entry ? PortalArt.EntryColor : PortalArt.ExitColor; color.a = 0.28f + 0.22f * breathe + 0.5f * flash; glowLight.color = color;
            art.localScale = new Vector3(wide * (1f + 0.12f * flash), wide * (1f + 0.12f * flash), 1f);
            var power = PortalArt.BeamAlpha * (0.85f + 0.15f * breathe) + 0.3f * flash;
            Shine(power, 1f + 0.03f * Mathf.Sin(Time.time * 2.1f), 1f + 0.08f * breathe + 0.3f * flash);
            var lit = PortalArt.MouthColor(entry); lit.a = Mathf.Clamp01(power); mouthLight.color = lit;
            foreach (var mote in motes)
            {
                mote.age += dt;
                if (mote.age >= mote.life) Restart(mote);
                var k = mote.age / mote.life;
                // entrada: desce para dentro do portal; saída: sobe de dentro dele
                var height = entry ? (1f - k * k) * 0.60f : -(1f - (1f - k) * (1f - k)) * 0.60f;
                var x = mote.x * wide * (entry ? 1f - 0.7f * k : 0.4f + 0.6f * k);
                mote.at.localPosition = new Vector3(x, height * cell, -0.002f);
                var size = mote.size * cell * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k));
                mote.at.localScale = new Vector3(size, size, 1f);
            }
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (glowLight != null) Destroy(glowLight);
            if (beamLight != null) Destroy(beamLight);
            if (mouthLight != null) Destroy(mouthLight);
        }
    }

    /// Acha os portais do tabuleiro, veste cada um e percebe quando uma peça atravessa.
    sealed class PortalRunner : MonoBehaviour
    {
        sealed class Gate { public Square from, to; public PortalView entry, exit; public readonly List<Renderer> hidden = new List<Renderer>(); }

        readonly List<Gate> gates = new List<Gate>();
        readonly Dictionary<Item, Vector3> last = new Dictionary<Item, Vector3>();
        object field;
        float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var holder = new GameObject("Portais (visual)");
            DontDestroyOnLoad(holder);
            holder.AddComponent<PortalRunner>();
        }

        void Clear()
        {
            foreach (var gate in gates)
            {
                if (gate.entry != null) Destroy(gate.entry.gameObject);
                if (gate.exit != null) Destroy(gate.exit.gameObject);
            }
            gates.Clear(); last.Clear();
        }

        void Scan()
        {
            var board = LevelManager.THIS != null ? LevelManager.THIS.field : null;
            // tabuleiro refeito: as casas antigas somem
            if (board == null || (object)board != field || gates.Exists(g => g.from == null || g.to == null))
            {
                Clear(); field = board;
                if (board == null || board.squaresArray == null) return;
            }
            if (gates.Count > 0 || board.squaresArray == null) return;
            // as peças definem a camada de desenho: o portal fica logo acima delas
            SpriteRenderer sample = null;
            foreach (var square in board.squaresArray)
                if (square != null && square.Item != null) { sample = square.Item.GetComponentInChildren<SpriteRenderer>(); if (sample != null) break; }
            if (sample == null) return;
            // o portal assenta na moldura dourada (camada Default, até a ordem 17): precisa ficar por cima dela
            int sortingLayer = sample.sortingLayerID, order = sample.sortingOrder + 6, frame = SortingLayer.NameToID("Default");
            if (SortingLayer.GetLayerValueFromID(sortingLayer) <= SortingLayer.GetLayerValueFromID(frame))
            {
                if (sortingLayer != frame) { sortingLayer = frame; order = 20; }
                else order = Mathf.Max(order, 20);
            }
            foreach (var square in board.squaresArray)
            {
                // só depois que o motor criou o efeito dele (square.teleport)
                if (square == null || square.teleportDestination == null || square.teleport == null) continue;
                var gate = new Gate { from = square, to = square.teleportDestination };
                var cell = board.squareWidth * Mathf.Abs(board.transform.lossyScale.x);
                var layer = square.gameObject.layer;
                gate.entry = PortalView.Create(board.transform, gate.from.transform.position + Vector3.down * (PortalArt.Edge * cell), cell, true, sortingLayer, order, layer);
                gate.exit = PortalView.Create(board.transform, gate.to.transform.position + Vector3.up * (PortalArt.Edge * cell), cell, false, sortingLayer, order, layer);
                Hide(gate, gate.from); Hide(gate, gate.to);
                gates.Add(gate);
            }
        }

        // O desenho antigo do motor sai de cena (o objeto continua ligado: o motor chama a animação dele).
        static void Hide(Gate gate, Square square)
        {
            if (square.teleport == null) return;
            foreach (var renderer in square.teleport.GetComponentsInChildren<Renderer>(true))
                if (!(renderer is SpriteMask)) gate.hidden.Add(renderer);
        }

        void LateUpdate()
        {
            if (Time.time >= nextScan) { nextScan = Time.time + 0.25f; Scan(); }
            if (gates.Count == 0) return;
            foreach (var gate in gates)
                foreach (var renderer in gate.hidden)
                    if (renderer != null) renderer.enabled = false;
            Watch();
        }

        void Watch()
        {
            var board = LevelManager.THIS != null ? LevelManager.THIS.field : null;
            if (board == null || (object)board != field || board.squaresArray == null) return;
            var cell = board.squareWidth * Mathf.Abs(board.transform.lossyScale.x);
            foreach (var square in board.squaresArray)
            {
                if (square == null) continue;
                var item = square.Item;
                if (item == null) continue;
                var now = item.transform.position;
                if (last.TryGetValue(item, out var before) && ((Vector2)(now - before)).magnitude > cell * 0.6f)
                    foreach (var gate in gates)
                    {
                        if (gate.from == null || gate.to == null) continue;
                        Vector2 from = gate.from.transform.position, to = gate.to.transform.position;
                        if (Mathf.Abs(before.x - from.x) > cell * 0.35f || Vector2.Distance(before, from) > cell * 1.1f) continue;
                        if (Mathf.Abs(now.x - to.x) > cell * 0.35f || Vector2.Distance(now, to) > cell * 1.5f) continue;
                        if (Vector2.Distance(now, from) < Vector2.Distance(now, to)) continue;
                        Pass(gate, item, before, cell);
                        break;
                    }
                last[item] = now;
            }
        }

        void Pass(Gate gate, Item item, Vector3 from, float cell)
        {
            if (gate.entry != null) gate.entry.Flash();
            if (gate.exit != null) gate.exit.Flash();
            BlockerSounds.Play(BlockerSounds.PortalPass, 0.7f, 0.14f);
            var field_ = LevelManager.THIS.field;
            if (gate.exit != null)
            {
                var bits = new List<BlockerBits.Bit>();
                for (var i = 0; i < 6; i++)
                {
                    var bit = BlockerBits.New(field_, PotionShatter.GlintSprite, Color.Lerp(PortalArt.ExitColor, Color.white, Random.value * 0.6f),
                        gate.exit.transform.position + Vector3.right * (Random.Range(-0.4f, 0.4f) * cell), item.gameObject.layer, 5);
                    bit.speed = new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(-2.2f, -0.4f));
                    bit.life = Random.Range(0.25f, 0.45f); bit.size = Random.Range(0.14f, 0.3f); bit.spin = Random.Range(-200f, 200f);
                    bits.Add(bit);
                }
                BlockerBits.Fly(field_, bits, cell);
            }
            // a cópia da peça sendo sugada
            SpriteRenderer art = null;
            foreach (var renderer in item.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.enabled && renderer.sprite != null && renderer.name != "Sombra" && (art == null || renderer.bounds.size.sqrMagnitude > art.bounds.size.sqrMagnitude)) art = renderer;
            if (art == null || gate.entry == null) return;
            var ghost = new GameObject("Peça sugada") { layer = art.gameObject.layer };
            var drawn = ghost.AddComponent<SpriteRenderer>();
            drawn.sprite = art.sprite; drawn.sharedMaterial = art.sharedMaterial;
            drawn.sortingLayerID = art.sortingLayerID; drawn.sortingOrder = art.sortingOrder + 4;
            ghost.transform.position = gate.from.transform.position;
            ghost.transform.localScale = art.transform.lossyScale;
            ghost.AddComponent<PortalSwallow>().Go(gate.entry.transform.position, drawn);
        }
    }

    /// A peça escorrega para dentro do portal: achata, encolhe, gira um pouco e some.
    public sealed class PortalSwallow : MonoBehaviour
    {
        Vector3 from, to, scale;
        SpriteRenderer drawn;
        float age;

        public void Go(Vector3 target, SpriteRenderer renderer) { from = transform.position; to = target; scale = transform.localScale; drawn = renderer; }

        void Update()
        {
            age += Time.deltaTime;
            var k = age / PortalArt.SwallowSeconds;
            if (k >= 1f || drawn == null) { Destroy(gameObject); return; }
            transform.position = Vector3.Lerp(from, to, k * k);
            transform.localScale = new Vector3(scale.x * (1f - 0.55f * k), scale.y * (1f - 0.9f * k * k), scale.z);
            transform.rotation = Quaternion.Euler(0f, 0f, 35f * k);
            var color = drawn.color; color.a = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f); drawn.color = color;
        }
    }
}
