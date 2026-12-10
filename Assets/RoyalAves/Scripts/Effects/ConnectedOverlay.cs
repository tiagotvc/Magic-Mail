// Cobertura conectada: desenha várias casas vizinhas como uma massa só (musgo e o que vier depois).
// Um componente por tabuleiro e por aparência; ele guarda quais casas estão cobertas e monta UMA malha com um
// quadrado por casa. O contorno (cantos de fora arredondados, cantos de dentro, nenhuma borda entre casas coladas)
// é calculado no shader RoyalAves/ConnectedOverlay a partir das 8 vizinhas de cada casa.
//
//   var overlay = ConnectedOverlay.For(field, data);
//   overlay.Add(col, row, cell.transform.position);
//   overlay.Remove(col, row, animate: true);     // some dissolvendo e solta pedaços; as vizinhas se ajustam
//
// Só dá trabalho quando algo muda: várias casas adicionadas ou removidas no mesmo quadro viram uma única remontagem.
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Cobertura conectada")]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ConnectedOverlay : MonoBehaviour
    {
        public const string ShaderName = "RoyalAves/ConnectedOverlay";
        // Bits das vizinhas, iguais aos do shader.
        const int N = 1, E = 2, S = 4, W = 8, NE = 16, SE = 32, SW = 64, NW = 128;

        struct Ghost
        {
            public Vector2Int cell;
            public Vector3 center;
            public int mask;
            public float age;
        }

        sealed class Piece
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector3 velocity;
            public float spin, age, life, scale;
        }

        ConnectedOverlayData data;
        FieldBoard field;
        Mesh mesh;
        Material material;
        bool dirty;

        readonly Dictionary<Vector2Int, Vector3> cells = new Dictionary<Vector2Int, Vector3>();
        readonly List<Ghost> ghosts = new List<Ghost>();
        // Casas que acabaram de nascer: quanto já apareceram (0 a 1).
        readonly Dictionary<Vector2Int, float> growing = new Dictionary<Vector2Int, float>();
        readonly List<Vector2Int> growingKeys = new List<Vector2Int>();
        readonly List<Piece> pieces = new List<Piece>();
        readonly Stack<Piece> idlePieces = new Stack<Piece>();

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector4> uv0 = new List<Vector4>();
        readonly List<Vector4> uv1 = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        public int Count => cells.Count;

        /// A cobertura deste tabuleiro com esta aparência; cria na primeira vez.
        public static ConnectedOverlay For(FieldBoard field, ConnectedOverlayData data)
        {
            if (field == null || data == null) return null;
            foreach (Transform child in field.transform)
            {
                var existing = child.GetComponent<ConnectedOverlay>();
                if (existing != null && existing.data == data) return existing;
            }
            var holder = new GameObject("ConnectedOverlay " + data.name) { layer = field.gameObject.layer };
            holder.transform.SetParent(field.transform, false);
            var overlay = holder.AddComponent<ConnectedOverlay>();
            overlay.Setup(field, data);
            return overlay;
        }

        void Setup(FieldBoard board, ConnectedOverlayData look)
        {
            field = board;
            data = look;
            mesh = new Mesh { name = "ConnectedOverlay" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("Shader " + ShaderName + " não encontrado (Assets/RoyalAves/Resources/Shaders).", this);
                return;
            }
            material = new Material(shader) { name = "ConnectedOverlay " + look.name };
            var meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingLayerName = look.sortingLayer;
            meshRenderer.sortingOrder = look.sortingOrder;
            ApplyLook();
        }

        void ApplyLook()
        {
            if (material == null || data == null) return;
            material.SetTexture("_MainTex", data.texture);
            material.SetColor("_Color", data.tint);
            material.SetFloat("_CellsPerTile", data.cellsPerTile);
            material.SetFloat("_Inset", data.inset);
            material.SetFloat("_Corner", data.cornerRadius);
            material.SetFloat("_Wobble", data.wobble);
            material.SetFloat("_WobbleScale", data.wobbleScale);
            material.SetColor("_RimColor", data.rimColor);
            material.SetFloat("_RimWidth", data.rimWidth);
        }

        public bool Has(int col, int row) => cells.ContainsKey(new Vector2Int(col, row));

        /// Cobre a casa. worldCenter é o centro da casa no mundo. Com animate, a cobertura nasce crescendo.
        public void Add(int col, int row, Vector3 worldCenter, bool animate = false)
        {
            var local = transform.InverseTransformPoint(worldCenter);
            local.z = 0f;
            var key = new Vector2Int(col, row);
            cells[key] = local;
            if (animate && isActiveAndEnabled) growing[key] = 0f;
            dirty = true;
        }

        /// Descobre a casa. Com animate, a cobertura antiga some dissolvendo e solta pedaços.
        public void Remove(int col, int row, bool animate)
        {
            var key = new Vector2Int(col, row);
            if (!cells.TryGetValue(key, out var center)) return;
            // A máscara é lida antes de tirar a casa: o que some tem o formato que ela tinha.
            var mask = animate ? MaskOf(key) : 0;
            cells.Remove(key);
            growing.Remove(key);
            dirty = true;
            if (!animate || !isActiveAndEnabled) return;
            ghosts.Add(new Ghost { cell = key, center = center, mask = mask });
            Burst(center);
        }

        void LateUpdate()
        {
#if UNITY_EDITOR
            ApplyLook(); // ajustar o asset com o jogo rodando já aparece
#endif
            if (ghosts.Count > 0)
            {
                var step = Time.deltaTime / Mathf.Max(0.01f, data.dissolveSeconds);
                for (var i = ghosts.Count - 1; i >= 0; i--)
                {
                    var ghost = ghosts[i];
                    ghost.age += step;
                    if (ghost.age >= 1f) ghosts.RemoveAt(i);
                    else ghosts[i] = ghost;
                }
                dirty = true;
            }
            if (growing.Count > 0)
            {
                var step = Time.deltaTime / Mathf.Max(0.01f, data.growSeconds);
                growingKeys.Clear();
                growingKeys.AddRange(growing.Keys);
                foreach (var key in growingKeys)
                {
                    var shown = growing[key] + step;
                    if (shown >= 1f) growing.Remove(key);
                    else growing[key] = shown;
                }
                dirty = true;
            }
            if (pieces.Count > 0) MovePieces();
            if (dirty) Rebuild();
        }

        int MaskOf(Vector2Int cell)
        {
            // As linhas crescem para baixo no tabuleiro: a casa de cima é row - 1.
            bool n = cells.ContainsKey(new Vector2Int(cell.x, cell.y - 1));
            bool e = cells.ContainsKey(new Vector2Int(cell.x + 1, cell.y));
            bool s = cells.ContainsKey(new Vector2Int(cell.x, cell.y + 1));
            bool w = cells.ContainsKey(new Vector2Int(cell.x - 1, cell.y));
            var mask = (n ? N : 0) | (e ? E : 0) | (s ? S : 0) | (w ? W : 0);
            // A diagonal só conta quando os dois lados dela também estão cobertos.
            if (n && e && cells.ContainsKey(new Vector2Int(cell.x + 1, cell.y - 1))) mask |= NE;
            if (s && e && cells.ContainsKey(new Vector2Int(cell.x + 1, cell.y + 1))) mask |= SE;
            if (s && w && cells.ContainsKey(new Vector2Int(cell.x - 1, cell.y + 1))) mask |= SW;
            if (n && w && cells.ContainsKey(new Vector2Int(cell.x - 1, cell.y - 1))) mask |= NW;
            return mask;
        }

        void Rebuild()
        {
            dirty = false;
            if (mesh == null) return;
            vertices.Clear();
            uv0.Clear();
            uv1.Clear();
            triangles.Clear();
            foreach (var entry in cells)
                Quad(entry.Key, entry.Value, MaskOf(entry.Key), growing.TryGetValue(entry.Key, out var shown) ? shown : 1f);
            foreach (var ghost in ghosts) Quad(ghost.cell, ghost.center, ghost.mask, 1f - ghost.age);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        void Quad(Vector2Int cell, Vector3 center, int mask, float present)
        {
            float halfWidth = field.squareWidth * 0.5f, halfHeight = field.squareHeight * 0.5f;
            var first = vertices.Count;
            for (var corner = 0; corner < 4; corner++)
            {
                float x = corner == 0 || corner == 3 ? -0.5f : 0.5f;
                float y = corner < 2 ? -0.5f : 0.5f;
                vertices.Add(center + new Vector3(x * 2f * halfWidth, y * 2f * halfHeight, 0f));
                // Posição no tabuleiro em casas (y para cima), para a textura não reiniciar a cada casa.
                uv0.Add(new Vector4(cell.x + x, -cell.y + y, x, y));
                uv1.Add(new Vector4(mask, present, 0f, 0f));
            }
            triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 1);
            triangles.Add(first); triangles.Add(first + 3); triangles.Add(first + 2);
        }

        // ---- Pedaços que voam quando uma casa é removida ----

        void Burst(Vector3 center)
        {
            if (data.debris == null || data.debris.Length == 0 || data.debrisMax <= 0) return;
            var count = Random.Range(Mathf.Min(data.debrisMin, data.debrisMax), data.debrisMax + 1);
            var cellSize = field.squareWidth;
            for (var i = 0; i < count; i++)
            {
                var sprite = data.debris[Random.Range(0, data.debris.Length)];
                if (sprite == null) continue;
                var piece = idlePieces.Count > 0 ? idlePieces.Pop() : NewPiece();
                piece.renderer.sprite = sprite;
                piece.renderer.color = Color.white;
                piece.renderer.flipX = Random.value < 0.5f;
                var angle = Random.Range(0f, Mathf.PI * 2f);
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                piece.transform.localPosition = center + direction * (cellSize * Random.Range(0.05f, 0.25f)) + new Vector3(0f, 0f, -0.01f);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f));
                piece.velocity = direction * (cellSize * Random.Range(1.2f, 2.6f)) + Vector3.up * (cellSize * 1.2f);
                piece.spin = Random.Range(-220f, 220f);
                piece.scale = cellSize * data.debrisSize * Random.Range(0.7f, 1.15f) / Mathf.Max(0.01f, sprite.bounds.size.x);
                piece.life = data.debrisSeconds * Random.Range(0.8f, 1.15f);
                piece.age = 0f;
                piece.transform.localScale = Vector3.one * piece.scale;
                piece.transform.gameObject.SetActive(true);
                pieces.Add(piece);
            }
        }

        Piece NewPiece()
        {
            var holder = new GameObject("Debris") { layer = gameObject.layer };
            holder.transform.SetParent(transform, false);
            var spriteRenderer = holder.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingLayerName = data.sortingLayer;
            spriteRenderer.sortingOrder = data.sortingOrder + 1;
            return new Piece { transform = holder.transform, renderer = spriteRenderer };
        }

        void MovePieces()
        {
            var delta = Time.deltaTime;
            var gravity = field.squareWidth * 7f;
            for (var i = pieces.Count - 1; i >= 0; i--)
            {
                var piece = pieces[i];
                piece.age += delta;
                var k = piece.age / piece.life;
                if (k >= 1f)
                {
                    piece.transform.gameObject.SetActive(false);
                    idlePieces.Push(piece);
                    pieces.RemoveAt(i);
                    continue;
                }
                piece.velocity += Vector3.down * (gravity * delta);
                piece.transform.localPosition += piece.velocity * delta;
                piece.transform.Rotate(0f, 0f, piece.spin * delta);
                // Encolhe até zero e apaga no fim.
                piece.transform.localScale = Vector3.one * (piece.scale * (1f - k * k));
                piece.renderer.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((k - 0.5f) * 2f));
            }
        }

        void OnDisable()
        {
            // Nada fica voando nem sumindo pela metade se o tabuleiro for desligado.
            ghosts.Clear();
            growing.Clear();
            foreach (var piece in pieces)
            {
                if (piece.transform != null) piece.transform.gameObject.SetActive(false);
                idlePieces.Push(piece);
            }
            pieces.Clear();
            dirty = true;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
