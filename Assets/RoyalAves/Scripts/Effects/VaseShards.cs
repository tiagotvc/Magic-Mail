// Quebra da bússola: a própria arte rachada é recortada em pedaços (o ponteiro inteiro, o vidro em oito cacos e o aro em
// seis pedaços) e cada um voa girando e cai. O ponteiro salta primeiro para cima e despenca. Os pedaços correm no
// tabuleiro (a bússola já foi removida). A janela Royal Magic/Blockers usa os mesmos recortes e o mesmo
// lançamento no preview.
using System.Collections;
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class VaseShards
    {
        /// Recortes em fração da imagem (x para a direita, y para cima). 0: ponteiro; 1 a 8: vidro; 9 a 14: aro.
        public static readonly Vector2[][] Pieces = Cut();
        const int LastGlass = 8;

        // Os cortes do aro em 125 e 311 graus são os das rachaduras da arte. O vidro é cortado em volta do ponteiro.
        static Vector2[][] Cut()
        {
            const float glass = 0.385f, rim = 0.5f;
            Vector2 tip = new Vector2(0.735f, 0.740f), tail = new Vector2(0.280f, 0.278f), left = new Vector2(0.410f, 0.585f), right = new Vector2(0.585f, 0.415f);
            Vector2 At(float degrees, float radius) => new Vector2(0.5f + Mathf.Cos(degrees * Mathf.Deg2Rad) * radius, 0.5f + Mathf.Sin(degrees * Mathf.Deg2Rad) * radius);
            Vector2 G(float degrees) => At(degrees, glass);
            Vector2[] Rim(float from, float to)
            {
                var middle = (from + to) * 0.5f;
                return new[] { At(from, rim), At((from + middle) * 0.5f, rim), At(middle, rim), At((to + middle) * 0.5f, rim), At(to, rim), At(to, glass), At(middle, glass), At(from, glass) };
            }
            return new[]
            {
                new[] { tip, left, tail, right },
                new[] { left, G(125f), G(105f), G(85f) },
                new[] { left, G(85f), G(65f), G(45f), tip },
                new[] { left, G(175f), G(150f), G(125f) },
                new[] { left, tail, G(225f), G(200f), G(175f) },
                new[] { right, tail, G(225f), G(247f), G(268f) },
                new[] { right, G(268f), G(290f), G(311f) },
                new[] { right, G(311f), G(333f), G(355f) },
                new[] { right, G(355f), G(20f), G(45f), tip },
                Rim(125f, 185f), Rim(185f, 245f), Rim(245f, 311f), Rim(311f, 365f), Rim(365f, 425f), Rim(425f, 485f),
            };
        }

        /// Queda (casas por segundo ao quadrado), vida de cada caco (segundos) e quando começa a sumir (fração da vida).
        public static float Gravity = 13f, Life = 0.95f, FadeFrom = 0.7f;
        /// Força do lançamento (1 = padrão).
        public static float Force = 1f;

        public static Vector2 Centre(int index)
        {
            var sum = Vector2.zero;
            foreach (var point in Pieces[index]) sum += point;
            return sum / Pieces[index].Length;
        }

        /// Lançamento do caco: velocidade (casas por segundo, y para cima), giro (graus por segundo) e atraso.
        public static void Throw(int index, out Vector2 speed, out float spin, out float delay)
        {
            var away = Centre(index) - new Vector2(0.5f, 0.46f);
            var turn = Random.value < 0.5f ? -1f : 1f;
            if (index == 0)
            {
                // o ponteiro salta para cima girando rápido e despenca
                speed = new Vector2(Random.Range(0.4f, 1.1f) * turn, Random.Range(4.6f, 5.4f)) * Force;
                spin = Random.Range(620f, 900f) * -turn; delay = 0f;
            }
            else if (index <= LastGlass)
            {
                // vidro: leve, abre rápido
                speed = (away.normalized * Random.Range(2.2f, 3.8f) + new Vector2(0f, Random.Range(1.4f, 2.6f))) * Force;
                spin = Random.Range(240f, 540f) * turn; delay = Random.Range(0f, 0.04f);
            }
            else
            {
                // aro: mais pesado, sai um pouco depois
                speed = (away.normalized * Random.Range(1.4f, 2.4f) + new Vector2(0f, Random.Range(1.0f, 1.8f))) * Force;
                spin = Random.Range(120f, 280f) * turn; delay = Random.Range(0.02f, 0.06f);
            }
        }

        sealed class Shard { public Transform at; public Mesh mesh; public Color32[] colors; public Vector2 speed; public float spin, age; }

        /// Estilhaça o desenho de "source" (com a arte "art"). unit = lado da casa no mundo.
        public static void Burst(FieldBoard field, SpriteRenderer source, Sprite art, float unit)
        {
            if (field == null || source == null || art == null) return;
            var material = new Material(source.sharedMaterial);
            material.mainTexture = art.texture;
            var rect = art.textureRect; var own = source.transform.lossyScale;
            var shards = new List<Shard>();
            for (var i = 0; i < Pieces.Length; i++)
            {
                var outline = Pieces[i]; var middle = Centre(i);
                var holder = new GameObject("Caco da bussola") { layer = source.gameObject.layer };
                holder.transform.SetParent(field.transform, true);
                holder.transform.position = source.transform.TransformPoint(Local(art, middle)) + Vector3.back * 0.05f;
                holder.transform.localScale = Vector3.one;
                var parent = holder.transform.lossyScale;
                holder.transform.localScale = new Vector3(own.x / Mathf.Max(0.0001f, parent.x), own.y / Mathf.Max(0.0001f, parent.y), 1f);
                // leque em volta do meio do caco
                var vertices = new Vector3[outline.Length + 1]; var uv = new Vector2[vertices.Length]; var colors = new Color32[vertices.Length];
                var triangles = new int[outline.Length * 3];
                for (var v = 0; v < vertices.Length; v++)
                {
                    var point = v == 0 ? middle : outline[v - 1];
                    vertices[v] = Local(art, point) - Local(art, middle);
                    uv[v] = new Vector2((rect.x + point.x * rect.width) / art.texture.width, (rect.y + point.y * rect.height) / art.texture.height);
                    colors[v] = new Color32(255, 255, 255, 255);
                }
                for (var edge = 0; edge < outline.Length; edge++)
                {
                    triangles[edge * 3] = 0; triangles[edge * 3 + 1] = edge + 1; triangles[edge * 3 + 2] = (edge + 1) % outline.Length + 1;
                }
                var mesh = new Mesh { name = "Caco", vertices = vertices, uv = uv, triangles = triangles, colors32 = colors };
                mesh.RecalculateBounds();
                holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = holder.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = material;
                drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + (i == 0 ? 4 : i <= LastGlass ? 3 : 2);
                Throw(i, out var speed, out var spin, out var delay);
                shards.Add(new Shard { at = holder.transform, mesh = mesh, colors = colors, speed = speed, spin = spin, age = -delay });
            }
            field.StartCoroutine(Fly(shards, material, unit));
        }

        static Vector3 Local(Sprite sprite, Vector2 point) => new Vector3(
            (point.x * sprite.rect.width - sprite.pivot.x) / sprite.pixelsPerUnit,
            (point.y * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit);

        static IEnumerator Fly(List<Shard> shards, Material material, float unit)
        {
            var alive = shards.Count;
            while (alive > 0)
            {
                var dt = Time.deltaTime; alive = 0;
                foreach (var shard in shards)
                {
                    if (shard.at == null) continue;
                    shard.age += dt;
                    if (shard.age < 0f) { alive++; continue; }
                    if (shard.age >= Life) { Object.Destroy(shard.mesh); Object.Destroy(shard.at.gameObject); shard.at = null; continue; }
                    alive++;
                    shard.speed.y -= Gravity * dt;
                    shard.at.position += (Vector3)(shard.speed * (dt * unit));
                    shard.at.Rotate(0f, 0f, shard.spin * dt);
                    var k = shard.age / Life;
                    var alpha = (byte)(255f * (1f - Mathf.Clamp01((k - FadeFrom) / Mathf.Max(0.01f, 1f - FadeFrom))));
                    for (var v = 0; v < shard.colors.Length; v++) shard.colors[v].a = alpha;
                    shard.mesh.colors32 = shard.colors;
                }
                yield return null;
            }
            if (material != null) Object.Destroy(material);
        }
    }
}
