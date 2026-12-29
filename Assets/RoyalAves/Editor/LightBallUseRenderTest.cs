// Render de teste da light ball fora do jogo: monta uma cena de preview com a bola e algumas peças de mentira, toca
// a ativação (LightBallLaserV2) passo a passo e grava imagens de momentos escolhidos; depois grava os raios de
// superfície da bola parada (CosmicOrbLightning) e os quadros da torção da chegada (LightGlobe.ArrivalFrame).
// As imagens vão para Tools/royal-postman/production/review/light-ball-uso. Não mexe em cena, prefab nem asset.
// Também roda sem abrir o editor: -batchmode -executeMethod RoyalAves.EditorTools.LightBallUseRenderTest.Run
using System.Collections.Generic;
using System.IO;
using RoyalAves.Effects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoyalAves.EditorTools
{
    public static class LightBallUseRenderTest
    {
        const string Folder = "Tools/royal-postman/production/review/light-ball-uso";
        const int Size = 900;

        static Scene scene;
        static Material plain;
        static Sprite square;

        [MenuItem("Royal Magic/VFX/Light Ball: render de teste do uso")]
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

                Use(camera);
                Idle(camera);
                Twist(camera);
                Debug.Log("Light ball: render de teste gravado em " + Folder);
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

        static SpriteRenderer Piece(string name, Transform parent, Vector2 at, Sprite sprite, Color color, float side, int order)
        {
            var go = Make(name, parent);
            go.transform.localPosition = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sharedMaterial = plain; sr.color = color; sr.sortingOrder = order;
            go.transform.localScale = Vector3.one * (side / Mathf.Max(0.001f, sprite.bounds.size.x));
            return sr;
        }

        static SpriteRenderer Ball(Transform parent, Vector2 at)
        {
            var item = Make("Light ball (peça)", parent);
            item.transform.localPosition = at;
            var go = Make("Desenho", item.transform);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CosmicOrb.Rest(0.92f); sr.sharedMaterial = plain; sr.sortingOrder = 6;
            return sr;
        }

        // A ativação inteira: carga, um feixe por peça, pausa e fim; imagens em momentos escolhidos.
        static void Use(Camera camera)
        {
            var board = Make("Tabuleiro (uso)", null);
            var ball = Ball(board.transform, new Vector2(-1.5f, -1.5f));
            if (ball.sprite == null) { Debug.LogError("Light ball: sem a arte parada (Resources/Boosters/CosmicOrb/orb)."); return; }
            if (!LightBallLaserV2.Wants(ball)) { Debug.LogError("Light ball: LightBallLaserV2.Wants devolveu false (faltam os quadros do giro?)."); return; }
            var spots = new[]
            {
                new Vector2(2f, 2f), new Vector2(-2f, 1.5f), new Vector2(0.5f, 2.5f), new Vector2(2.5f, -0.5f), new Vector2(-2.5f, 0f),
                new Vector2(1.5f, 0.5f), new Vector2(-0.5f, 1f), new Vector2(2.5f, -2f), new Vector2(0.5f, -2.5f), new Vector2(-2.5f, 2.5f),
            };
            var targets = new List<SpriteRenderer>();
            for (var i = 0; i < spots.Length; i++) targets.Add(Piece("Peça " + i, board.transform, spots[i], square, new Color(0.2f, 0.45f, 0.95f), 0.8f, 2));

            var cast = LightBallLaserV2.Begin(ball, 1f, true);
            var arcs = CosmicOrbLightning.Attach(ball);
            var step = LightBallLaserV2.StepFor(targets.Count);
            var end = LightBallLaserV2.Windup + step * targets.Count + LightBallLaserV2.Hold;
            var shots = new[] { 0.30f, LightBallLaserV2.Windup + 0.06f, LightBallLaserV2.Windup + 0.16f, LightBallLaserV2.Windup + step * 3f + 0.12f,
                LightBallLaserV2.Windup + step * 7f + 0.05f, end - 0.05f, end + 0.10f, end + 0.30f };
            var names = new[] { "1_carga", "2_feixe-viajando", "3_primeiro-contato", "4_varios-feixes", "5_meio", "6_antes-do-fim", "7_pulso-final", "8_pulso-final-b" };
            float t = 0f, dt = 1f / 60f;
            int next = 0, shot = 0;
            var finished = false;
            while (shot < shots.Length && t < end + 2f)
            {
                while (!finished && next < targets.Count && t >= LightBallLaserV2.Windup + step * next) cast.Fire(targets[next++].transform);
                if (!finished && t >= end)
                {
                    cast.Finish(); finished = true;
                    ball.enabled = false;      // no jogo a bola explode aqui
                    foreach (var target in targets) target.enabled = false;
                }
                cast.ManualStep(dt);
                if (!finished) arcs.ManualStep(t, cast.Running);
                if (t >= shots[shot]) { Capture(camera, "uso_" + names[shot]); shot++; }
                t += dt;
            }
            Object.DestroyImmediate(board);
        }

        // A bola parada: anda o relógio até passar uma leva de raios e grava dois instantes dela.
        static void Idle(Camera camera)
        {
            var board = Make("Tabuleiro (parada)", null);
            var ball = Ball(board.transform, Vector2.zero);
            ball.transform.parent.localScale = Vector3.one * 4f;
            var arcs = CosmicOrbLightning.Attach(ball);
            var saved = 0;
            var lines = new List<LineRenderer>();
            for (var t = 0f; t < 14f && saved < 2; t += 1f / 60f)
            {
                arcs.ManualStep(t, false);
                ball.GetComponentsInChildren(false, lines);
                var lit = 0;
                foreach (var line in lines) if (line.enabled) lit++;
                if (lit >= 2) { Capture(camera, "parada_raios_" + (saved + 1) + "_t" + t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); saved++; t += 0.08f; }
            }
            if (saved == 0) Debug.LogWarning("Light ball: nenhum raio de superfície apareceu em 14 s.");
            Object.DestroyImmediate(board);
        }

        // A chegada: cinco instantes da torção lado a lado (0, 1/4, 1/2 = meia volta, 3/4, fim).
        static void Twist(Camera camera)
        {
            var board = Make("Tabuleiro (chegada)", null);
            var first = Ball(board.transform, new Vector2(-2.8f, 0f));
            if (!LightGlobe.Uses(first)) { Debug.LogError("Light ball: LightGlobe.Uses devolveu false (faltam as folhas twist/spin?)."); return; }
            first.transform.parent.localScale = Vector3.one * 1.45f;
            for (var i = 0; i < 5; i++)
            {
                var view = i == 0 ? first : Ball(board.transform, new Vector2(-2.8f + 1.4f * i, 0f));
                view.transform.parent.localScale = Vector3.one * 1.45f;
                var frame = LightGlobe.ArrivalFrame(i / 4f);
                if (frame != null) view.sprite = frame;
            }
            Capture(camera, "chegada_torcao");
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
