// Render de teste do seeker + seeker (a lanterna grande paira, se divide e saem três pequenas) fora do jogo:
// monta uma cena de preview, toca a sequência passo a passo e grava um mosaico de quadros em
// Tools/royal-postman/production/review/seeker-triplo. Não mexe em cena, prefab nem asset.
using System.Collections.Generic;
using System.IO;
using RoyalAves.Effects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoyalAves.EditorTools
{
    public static class SeekerTripleRenderTest
    {
        const string Folder = "Tools/royal-postman/production/review/seeker-triplo";
        const int Cell = 320, Columns = 5, Rows = 4;

        [MenuItem("Royal Magic/VFX/Seeker: render de teste dos três juntos")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            Random.InitState(11);
            var scene = EditorSceneManager.NewPreviewScene();
            var plain = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            var sheet = new Texture2D(Cell * Columns, Cell * Rows, TextureFormat.RGBA32, false);
            try
            {
                GameObject Make(string name, Transform parent)
                {
                    var go = new GameObject(name);
                    if (parent != null) go.transform.SetParent(parent, false); else SceneManager.MoveGameObjectToScene(go, scene);
                    return go;
                }
                var cameraObject = Make("Câmera", null);
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 3.2f;
                camera.transform.position = new Vector3(0f, 0f, -20f);
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.66f, 0.70f, 0.86f);
                camera.scene = scene;

                var root = Make("Tabuleiro", null).transform;
                var rest = FireworkRocket.RestSprite;
                if (rest == null) { Debug.LogError("Seeker: sem a arte parada."); return; }
                SpriteRenderer Icon(string name, Vector2 at, float size)
                {
                    var go = Make(name, root);
                    go.transform.localPosition = at;
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = rest; sr.sharedMaterial = plain; sr.sortingOrder = 20;
                    go.transform.localScale = Vector3.one * (size / Mathf.Max(0.001f, rest.bounds.size.x));
                    return sr;
                }

                var home = new Vector2(-2f, -1.5f);
                var board = new Rect(-3f, -3f, 6f, 6f);
                var targets = new[] { new Vector2(2f, 2f), new Vector2(2.5f, -1f), new Vector2(-1f, 2.5f) };
                var rockets = new List<FireworkRocket>();
                var main = Icon("Seeker grande", home, 1.2f);
                var big = FireworkRocket.Preview(main, _ => plain);
                rockets.Add(big);
                var splitAt = -1f; var clock = 0f;
                FireworkRocket.LaunchSuper(main.transform, 1f, board, () =>
                {
                    splitAt = clock;
                    for (var i = 0; i < targets.Length; i++)
                    {
                        var small = Icon("Seeker pequeno " + i, home, 1.2f * 0.62f);
                        var flown = FireworkRocket.Preview(small, _ => plain);
                        rockets.Add(flown);
                        FireworkRocket.Return(small.transform, targets[i], Color.white, 0.72f, board, null, i * 0.10f);
                    }
                });

                const float dt = 1f / 60f;
                var shot = 0; var nextShot = 0f; var log = new System.Text.StringBuilder();
                for (var frame = 0; frame < 60 * 6 && shot < Columns * Rows; frame++)
                {
                    foreach (var rocket in rockets.ToArray()) if (rocket != null) rocket.ManualStep(dt);
                    clock += dt;
                    // 6 quadros da grande pairando; depois da divisão, um quadro a cada 0,05 s
                    var due = splitAt < 0f ? clock >= nextShot && shot < 6 : clock >= nextShot;
                    if (!due) continue;
                    nextShot = splitAt < 0f ? clock + 0.2f : clock + 0.05f;
                    Capture(camera, sheet, shot % Columns * Cell, (Rows - 1 - shot / Columns) * Cell);
                    var seen = new List<string>();
                    foreach (var drawn in root.GetComponentsInChildren<SpriteRenderer>(false))
                        if (drawn.enabled && drawn.sprite != null && drawn.sprite.texture != null && drawn.sprite.texture.name.Contains("rest") | drawn.sprite.texture.name.Contains("fly") | drawn.sprite.texture.name.Contains("turn"))
                            seen.Add(drawn.name + "@" + ((Vector2)drawn.transform.position).ToString("0.00") + "x" + drawn.transform.lossyScale.x.ToString("0.00") + " a" + drawn.color.a.ToString("0.0"));
                    log.AppendLine(shot + " t=" + clock.ToString("0.00") + (splitAt >= 0f ? " (+" + (clock - splitAt).ToString("0.00") + ")" : "") + ": " + string.Join(" | ", seen));
                    shot++;
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(Folder, "tres-juntos.png"), sheet.EncodeToPNG());
                File.WriteAllText(Path.Combine(Folder, "tres-juntos.txt"), log.ToString());
                Debug.Log("Seeker: render de teste gravado em " + Folder + " (" + shot + " quadros)");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(plain); Object.DestroyImmediate(sheet);
            }
        }

        static void Capture(Camera camera, Texture2D sheet, int x, int y)
        {
            var target = new RenderTexture(Cell, Cell, 24);
            var texture = new Texture2D(Cell, Cell, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target; camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, Cell, Cell), 0, 0); texture.Apply();
                sheet.SetPixels(x, y, Cell, Cell, texture.GetPixels());
            }
            finally
            {
                RenderTexture.active = previous; camera.targetTexture = null;
                target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(texture);
            }
        }
    }
}
