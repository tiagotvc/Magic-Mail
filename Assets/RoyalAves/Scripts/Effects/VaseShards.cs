// Quebra do vaso em cacos grandes: a própria arte do vaso é recortada em pedaços (a boca em duas metades, a barriga em
// seis placas, o pé em dois) e cada caco voa girando e cai. A boca salta primeiro para cima e despenca. Os cacos
// correm no tabuleiro (o vaso já foi removido). A janela Royal Magic/Blockers usa os mesmos recortes e o mesmo
// lançamento no preview.
using System.Collections;
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class VaseShards
    {
        /// Recortes em fração da imagem (x para a direita, y para cima). 0 e 1: boca; 2 a 7: barriga; 8 e 9: pé.
        public static readonly Vector2[][] Pieces =
        {
            new[] { new Vector2(0.12f, 1.00f), new Vector2(0.40f, 1.00f), new Vector2(0.37f, 0.62f), new Vector2(0.12f, 0.64f) },
            new[] { new Vector2(0.40f, 1.00f), new Vector2(0.88f, 1.00f), new Vector2(0.88f, 0.64f), new Vector2(0.37f, 0.62f) },
            new[] { new Vector2(0.00f, 0.64f), new Vector2(0.37f, 0.62f), new Vector2(0.30f, 0.40f), new Vector2(0.00f, 0.36f) },
            new[] { new Vector2(0.37f, 0.62f), new Vector2(0.66f, 0.63f), new Vector2(0.70f, 0.42f), new Vector2(0.30f, 0.40f) },
            new[] { new Vector2(0.66f, 0.63f), new Vector2(1.00f, 0.64f), new Vector2(1.00f, 0.38f), new Vector2(0.70f, 0.42f) },
            new[] { new Vector2(0.00f, 0.36f), new Vector2(0.30f, 0.40f), new Vector2(0.38f, 0.13f), new Vector2(0.00f, 0.12f) },
            new[] { new Vector2(0.30f, 0.40f), new Vector2(0.70f, 0.42f), new Vector2(0.64f, 0.14f), new Vector2(0.38f, 0.13f) },
            new[] { new Vector2(0.70f, 0.42f), new Vector2(1.00f, 0.38f), new Vector2(1.00f, 0.12f), new Vector2(0.64f, 0.14f) },
            new[] { new Vector2(0.10f, 0.13f), new Vector2(0.50f, 0.135f), new Vector2(0.50f, 0.00f), new Vector2(0.10f, 0.00f) },
            new[] { new Vector2(0.50f, 0.135f), new Vector2(0.90f, 0.13f), new Vector2(0.90f, 0.00f), new Vector2(0.50f, 0.00f) },
        };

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
            var away = Centre(index) - new Vector2(0.5f, 0.40f);
            var turn = Random.value < 0.5f ? -1f : 1f;
            if (index < 2)
            {
                // a boca salta para cima, abre para os lados e despenca
                speed = new Vector2(Mathf.Sign(away.x) * Random.Range(0.7f, 1.5f), Random.Range(4.4f, 5.4f)) * Force;
                spin = Random.Range(140f, 300f) * -Mathf.Sign(away.x); delay = 0f;
            }
            else if (index < 8)
            {
                speed = (away.normalized * Random.Range(1.9f, 3.4f) + new Vector2(0f, Random.Range(1.4f, 2.4f))) * Force;
                spin = Random.Range(200f, 480f) * turn; delay = Random.Range(0.02f, 0.07f);
            }
            else
            {
                speed = new Vector2(Mathf.Sign(away.x) * Random.Range(1.0f, 1.8f), Random.Range(0.9f, 1.6f)) * Force;
                spin = Random.Range(90f, 220f) * turn; delay = Random.Range(0.04f, 0.08f);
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
                var holder = new GameObject("Caco do vaso") { layer = source.gameObject.layer };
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
                drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + (i < 2 ? 3 : 2);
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
