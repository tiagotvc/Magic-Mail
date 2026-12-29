// Render de teste da união de duas light balls fora do jogo: monta uma cena de preview com as duas bolas e um
// tabuleiro de mentira, toca o roteiro (DoubleBallPlan + LightBallDuo) passo a passo e grava imagens de momentos
// escolhidos; no fim grava também os riscos de energia da bola sozinha (LightBallLaserV2 + EnergyGather).
// As imagens vão para Tools/royal-postman/production/review/light-ball-dupla. Não mexe em cena, prefab nem asset.
using System.Collections.Generic;
using System.IO;
using RoyalAves.Effects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoyalAves.EditorTools
{
    public static class LightBallDuoRenderTest
    {
        const string Folder = "Tools/royal-postman/production/review/light-ball-dupla";
        const string PlayerPrefab = "Assets/Royal Postman Art/Resources/Effects/PowerUps/PowerUpVfx.prefab";
        const int Size = 900;

        static Scene scene;
        static Material plain;
        static Sprite square;

        [MenuItem("Royal Magic/VFX/Light Ball: render de teste da união de duas")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            Random.InitState(7);
            scene = EditorSceneManager.NewPreviewScene();
            var made = new List<Object>();
            try
            {
                plain = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
                var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color[16];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                texture.SetPixels(pixels); texture.Apply();
                square = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
                square.hideFlags = HideFlags.HideAndDontSave;
                made.Add(plain); made.Add(texture); made.Add(square);

                var cameraObject = Make("Câmera", null);
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 3.6f;
                camera.transform.position = new Vector3(0f, 0f, -20f);
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.74f, 0.72f, 0.92f);
                camera.scene = scene;

                Duo(camera);
                Single(camera);
                LightBallLaserV2.StopStraySounds();
                Debug.Log("Light ball dupla: render de teste gravado em " + Folder);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            }
        }

        static GameObject Make(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            else SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        static SpriteRenderer Piece(string name, Transform parent, Vector2 at, Color color, float side, int order)
        {
            var go = Make(name, parent);
            go.transform.localPosition = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square; sr.sharedMaterial = plain; sr.color = color; sr.sortingOrder = order;
            go.transform.localScale = Vector3.one * (side / Mathf.Max(0.001f, square.bounds.size.x));
            return sr;
        }

        static SpriteRenderer Ball(Transform parent, Vector2 at)
        {
            var go = Make("Light ball", parent);
            go.transform.localPosition = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CosmicOrb.Rest(0.92f); sr.sharedMaterial = plain; sr.sortingOrder = 6;
            return sr;
        }

        static readonly Color[] Palette =
        {
            new Color(0.2f, 0.45f, 0.95f), new Color(0.9f, 0.2f, 0.2f), new Color(0.3f, 0.8f, 0.25f), new Color(1f, 0.78f, 0.1f), new Color(0.6f, 0.3f, 0.85f),
        };

        static void Duo(Camera camera)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<PowerUpVfxPlayer>(PlayerPrefab);
            if (prefab == null) { Debug.LogError("Light ball dupla: prefab do player não encontrado em " + PlayerPrefab); return; }
            var board = Make("Tabuleiro (união)", null);
            var player = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(player.gameObject, scene);
            player.manual = true; player.viewCamera = camera;

            var ballA = Ball(board.transform, new Vector2(-0.5f, 0f));
            var ballB = Ball(board.transform, new Vector2(0.5f, 0f));
            if (ballA.sprite == null) { Debug.LogError("Light ball dupla: sem a arte parada da bola."); return; }
            foreach (var ball in new[] { ballA, ballB }) { ball.sortingLayerName = player.sortingLayer; ball.sortingOrder = player.sortingBase - 1; }
            var cells = new List<Vector3>(); var colors = new List<Color>(); var pieces = new List<SpriteRenderer>();
            for (var x = -3; x <= 3; x++)
                for (var y = -3; y <= 3; y++)
                {
                    var at = new Vector2(x + 0.5f * 0f, y);
                    if (y == 0 && (x == 0 || x == -1 || x == 1)) continue;      // lugar das duas bolas
                    var color = Palette[Mathf.Abs(x * 3 + y * 5) % Palette.Length];
                    pieces.Add(Piece("Peça", board.transform, at, color, 0.8f, 2));
                    cells.Add(at); colors.Add(color);
                }
            var plan = player.PlayDoubleLightBall(ballA.transform, ballB.transform, cells, colors, 1f);
            if (plan == null) { Debug.LogError("Light ball dupla: PlayDoubleLightBall devolveu null."); return; }
            var unitA = ballA.transform.localScale;
            float t1 = LightBallDuo.Turn1Seconds, t2 = LightBallDuo.Turn2Seconds, explode = plan.ExplodeAt;
            var shots = new[] { 0.10f, t1 * 0.4f, t1 * 0.9f, t1 + t2 * 0.2f, t1 + t2 * 0.45f, t1 + t2 * 0.7f, t1 + t2 * 0.98f, explode - 0.03f, explode + 0.03f, explode + 0.12f, explode + 0.22f, explode + 0.38f };
            var names = new[] { "01_saida", "02_giro-a", "03_giro-fim", "04_raios-a", "05_raios-b", "06_raios-c", "07_raios-fim", "08_puxao", "09_explosao-a", "10_explosao-b", "11_explosao-c", "12_explosao-d" };
            float t = 0f, dt = 1f / 60f; var shot = 0;
            while (shot < shots.Length && t < plan.Total + 0.5f)
            {
                if (t < explode)
                {
                    plan.Pose(t, out var a, out var b, out var scaleA, out var scaleB, out var aInFront);
                    ballA.transform.position = a; ballB.transform.position = b;
                    ballA.transform.localScale = unitA * scaleA; ballB.transform.localScale = unitA * scaleB;
                    ballA.sortingOrder = aInFront ? plan.FrontOrder : plan.BackOrder;
                    ballB.sortingOrder = aInFront ? plan.BackOrder : plan.FrontOrder;
                }
                else
                {
                    ballA.enabled = false; ballB.enabled = false;
                    for (var i = 0; i < pieces.Count; i++) if (t >= explode + plan.HitTime(cells[i])) pieces[i].enabled = false;
                }
                player.Tick(dt);
                if (t >= shots[shot]) { Capture(camera, "uniao_" + names[shot]); shot++; }
                t += dt;
            }
            Object.DestroyImmediate(player.gameObject);
            Object.DestroyImmediate(board);
        }

        // A bola sozinha: dois instantes da carga com os riscos de energia.
        // (Os sons que a prévia cria são parados no fim por LightBallLaserV2.StopStraySounds.)
        static void Single(Camera camera)
        {
            var board = Make("Tabuleiro (sozinha)", null);
            var item = Make("Light ball (peça)", board.transform);
            var ball = Ball(item.transform, Vector2.zero);
            if (ball.sprite == null || !LightBallLaserV2.Wants(ball)) { Debug.LogError("Light ball dupla: a bola sozinha não aceita o LightBallLaserV2."); return; }
            var cast = LightBallLaserV2.Begin(ball, 1f, true);
            var shots = new[] { 0.14f, 0.30f, 0.60f };
            float t = 0f, dt = 1f / 60f; var shot = 0;
            while (shot < shots.Length && t < 2f)
            {
                cast.ManualStep(dt);
                if (t >= shots[shot]) { Capture(camera, "sozinha_riscos_" + (shot + 1)); shot++; }
                t += dt;
            }
            Object.DestroyImmediate(board);
        }

        static void Capture(Camera camera, string name)
        {
            var target = new RenderTexture(Size, Size, 24);
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target; camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.Combine(Folder, name + ".png"), texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous; camera.targetTexture = null;
                target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(texture);
            }
        }
    }
}
