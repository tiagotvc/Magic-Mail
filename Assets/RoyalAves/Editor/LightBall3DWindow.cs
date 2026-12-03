// Light Ball em 3D: preview do modelo (Boosters/Light ball/*.ply) com o shader RoyalAves/LightBall3D e geração dos
// quadros 2D que o jogo usa no tabuleiro (Resources/Boosters/LightBall/frame_NN.png + Art/Specials/orb.png).
// Fluxo: escolher o ângulo da câmera, a frente e a luz olhando o modelo girar; "Gerar quadros 2D" renderiza uma
// volta inteira com fundo transparente, no mesmo enquadramento que o ArcaneStone espera. Os quadros antigos vão para
// Backups/LightBall-quadros-<data>/ antes de serem trocados.
// O modelo é lido direto do .ply (malha com normal e cor por vértice); nada é importado como asset.
using System;
using System.Globalization;
using System.IO;
using System.Text;
using RoyalAves.Effects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RoyalAves.EditorTools
{
    public sealed class LightBall3DWindow : EditorWindow
    {
        const string ModelFolder = "Assets/Royal Postman Art/Boosters/Light ball";
        const string ShaderPath = "Assets/Royal Postman Art/VFX/Materials/LightBall3D.shader";
        const string FramesFolder = "Assets/Royal Postman Art/Resources/Boosters/LightBall";
        const string RestPath = "Assets/RoyalAves/Art/Specials/orb.png";
        const string PrefsKey = "RoyalAves.LightBall3D.Settings";
        // O mesmo enquadramento que o ArcaneStone usa: raio da bola em fração do quadro (quadros do giro e arte parada).
        const float FrameRadius = 0.4635f, RestRadius = 0.4853f;
        const int RestSize = 512;

        [Serializable]
        sealed class Settings
        {
            public Vector3 modelEuler = Vector3.zero;
            public float cameraPitch = 0f, cameraRoll = 0f, frontYaw = 0f;
            public bool clockwise = false;
            public Vector3 lightDir = new Vector3(-0.45f, 0.65f, -0.6f);
            public float ambient = 0.55f, diffuse = 0.6f, wrap = 0.5f, spec = 0.25f, gloss = 24f, rim = 0.25f, selfLit = 0.85f;
            public Color rimColor = new Color(0.85f, 0.55f, 1f);
            public float coreEmission = 1f, crackEmission = 1f, saturation = 1f;
            public int frames = 48, frameSize = 384, supersample = 4;
            public float playTurns = 0.25f;
            public bool pulse = true;
            public float spinTurns = 6.5f, energyTurns = 3.2f, bands = 2f, blur = 1f, lines = 0.45f, glow = 1f;
        }

        Settings s = new Settings();
        Mesh mesh;
        Material material;
        Texture2D noise, checker;
        RenderTexture preview;
        string modelPath, status = "";
        Vector2 scroll;
        bool playing = true, activating;
        float yaw, charge, energySpin, activeAge;
        double lastTime;

        [MenuItem("Royal Aves/VFX/Light Ball 3D (preview e quadros 2D)")]
        static void Open()
        {
            var window = GetWindow<LightBall3DWindow>("Light Ball 3D");
            window.minSize = new Vector2(820, 560);
        }

        void OnEnable()
        {
            var saved = EditorPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(saved)) { try { JsonUtility.FromJsonOverwrite(saved, s); } catch (Exception) { } }
            lastTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += Step;
        }

        void OnDisable()
        {
            EditorApplication.update -= Step;
            EditorPrefs.SetString(PrefsKey, JsonUtility.ToJson(s));
            if (mesh != null) DestroyImmediate(mesh);
            if (material != null) DestroyImmediate(material);
            if (noise != null) DestroyImmediate(noise);
            if (checker != null) DestroyImmediate(checker);
            if (preview != null) { preview.Release(); DestroyImmediate(preview); }
            foreach (var target in blurTargets) if (target != null) { target.Release(); DestroyImmediate(target); }
            if (glow != null) DestroyImmediate(glow);
        }

        void Step()
        {
            var now = EditorApplication.timeSinceStartup;
            var dt = Mathf.Min(0.1f, (float)(now - lastTime)); lastTime = now;
            if (activating)
            {
                activeAge += dt;
                var u = Mathf.Clamp01(activeAge / 0.55f);
                charge = u * u * (3f - 2f * u);
                yaw += dt * 360f * s.spinTurns * Mathf.Clamp01(activeAge / 0.3f);
                energySpin += dt * s.energyTurns * Mathf.Lerp(0.25f, 1f, charge);
            }
            else
            {
                charge = Mathf.MoveTowards(charge, 0f, dt * 5f);
                if (playing) yaw += dt * 360f * s.playTurns;
            }
            yaw = Mathf.Repeat(yaw, 360f);
            if (energySpin > 64f) energySpin -= 64f;
            if (playing || activating || charge > 0f || s.pulse) Repaint();
        }

        // ------------------------------------------------------------------------------------------ MODELO

        static string FindModel()
        {
            if (!Directory.Exists(ModelFolder)) return null;
            var files = Directory.GetFiles(ModelFolder, "*.ply");
            return files.Length > 0 ? files[0].Replace('\\', '/') : null;
        }

        /// Lê um .ply binário (little endian) com x y z, normal e cor por vértice, e faces em lista. Devolve a malha
        /// centrada na origem e com raio 1 (o ponto mais distante do centro fica a 1 unidade).
        static Mesh LoadPly(string path, out string problem)
        {
            problem = null;
            var bytes = File.ReadAllBytes(path);
            var marker = Encoding.ASCII.GetBytes("end_header");
            var end = -1;
            for (var i = 0; i < Mathf.Min(bytes.Length - marker.Length, 8192); i++)
            {
                var match = true;
                for (var k = 0; k < marker.Length && match; k++) match = bytes[i + k] == marker[k];
                if (match) { end = i + marker.Length; break; }
            }
            if (end < 0) { problem = "cabeçalho do .ply não encontrado"; return null; }
            while (end < bytes.Length && bytes[end] != (byte)'\n') end++;
            end++;
            var header = Encoding.ASCII.GetString(bytes, 0, end).Split('\n');
            if (Array.FindIndex(header, l => l.StartsWith("format binary_little_endian")) < 0) { problem = "o .ply precisa ser binário little endian"; return null; }

            int vertexCount = 0, faceCount = 0, stride = 0; var inVertex = false;
            int ox = -1, onx = -1, ored = -1;
            foreach (var raw in header)
            {
                var line = raw.Trim();
                if (line.StartsWith("element vertex")) { vertexCount = int.Parse(line.Substring(15), CultureInfo.InvariantCulture); inVertex = true; continue; }
                if (line.StartsWith("element face")) { faceCount = int.Parse(line.Substring(13), CultureInfo.InvariantCulture); inVertex = false; continue; }
                if (!inVertex || !line.StartsWith("property")) continue;
                var parts = line.Split(' ');
                if (parts.Length < 3) continue;
                var name = parts[2];
                if (name == "x") ox = stride; else if (name == "nx") onx = stride; else if (name == "red") ored = stride;
                switch (parts[1])
                {
                    case "float": case "float32": case "int": case "uint": stride += 4; break;
                    case "double": stride += 8; break;
                    case "short": case "ushort": stride += 2; break;
                    default: stride += 1; break;
                }
            }
            if (vertexCount <= 0 || ox < 0) { problem = "o .ply não tem vértices com x, y, z"; return null; }

            var vertices = new Vector3[vertexCount]; var normals = new Vector3[vertexCount]; var colors = new Color32[vertexCount];
            Vector3 min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue;
            for (var i = 0; i < vertexCount; i++)
            {
                var at = end + i * stride;
                var v = new Vector3(BitConverter.ToSingle(bytes, at + ox), BitConverter.ToSingle(bytes, at + ox + 4), BitConverter.ToSingle(bytes, at + ox + 8));
                vertices[i] = v; min = Vector3.Min(min, v); max = Vector3.Max(max, v);
                if (onx >= 0) normals[i] = new Vector3(BitConverter.ToSingle(bytes, at + onx), BitConverter.ToSingle(bytes, at + onx + 4), BitConverter.ToSingle(bytes, at + onx + 8));
                colors[i] = ored >= 0 ? new Color32(bytes[at + ored], bytes[at + ored + 1], bytes[at + ored + 2], 255) : new Color32(255, 255, 255, 255);
            }
            var center = (min + max) * 0.5f; var far = 0f;
            for (var i = 0; i < vertexCount; i++) { vertices[i] -= center; far = Mathf.Max(far, vertices[i].sqrMagnitude); }
            var scale = 1f / Mathf.Max(1e-6f, Mathf.Sqrt(far));
            for (var i = 0; i < vertexCount; i++) vertices[i] *= scale;

            var triangles = new System.Collections.Generic.List<int>(faceCount * 3);
            var cursor = end + vertexCount * stride;
            for (var f = 0; f < faceCount && cursor < bytes.Length; f++)
            {
                int corners = bytes[cursor]; cursor++;
                if (cursor + corners * 4 > bytes.Length) break;
                var first = BitConverter.ToInt32(bytes, cursor);
                for (var k = 1; k < corners - 1; k++)
                {
                    triangles.Add(first); triangles.Add(BitConverter.ToInt32(bytes, cursor + k * 4)); triangles.Add(BitConverter.ToInt32(bytes, cursor + (k + 1) * 4));
                }
                cursor += corners * 4;
            }

            var result = new Mesh { name = "LightBall3D", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            result.vertices = vertices; result.colors32 = colors;
            result.triangles = triangles.ToArray();
            if (onx >= 0) result.normals = normals; else result.RecalculateNormals();
            result.RecalculateBounds();
            return result;
        }

        bool Prepare()
        {
            if (mesh == null)
            {
                modelPath = FindModel();
                if (modelPath == null) { status = "Nenhum .ply em " + ModelFolder; return false; }
                mesh = LoadPly(modelPath, out var problem);
                if (mesh == null) { status = "Não consegui ler o modelo: " + problem; return false; }
                status = Path.GetFileName(modelPath) + ": " + mesh.vertexCount.ToString("N0") + " vértices, " + (mesh.triangles.Length / 3).ToString("N0") + " triângulos";
            }
            if (material == null)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath) ?? Shader.Find("RoyalAves/LightBall3D");
                if (shader == null) { status = "Shader RoyalAves/LightBall3D não encontrado (" + ShaderPath + ")"; return false; }
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (noise == null) noise = MakeNoise();
            return true;
        }

        static float Lattice(int x, int y, int seed)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static float Value(float x, float y, int period, int seed)
        {
            var xi = Mathf.FloorToInt(x); var yi = Mathf.FloorToInt(y);
            var fx = x - xi; var fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int W(int v) => ((v % period) + period) % period;
            return Mathf.Lerp(Mathf.Lerp(Lattice(W(xi), W(yi), seed), Lattice(W(xi + 1), W(yi), seed), fx),
                Mathf.Lerp(Lattice(W(xi), W(yi + 1), seed), Lattice(W(xi + 1), W(yi + 1), seed), fx), fy);
        }

        static Texture2D MakeNoise()
        {
            const int n = 128;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var u = x / (float)n; var v = y / (float)n;
                    pixels[y * n + x] = new Color(0.65f * Value(u * 8f, v * 8f, 8, 11) + 0.35f * Value(u * 16f, v * 16f, 16, 12),
                        0.65f * Value(u * 8f, v * 8f, 8, 21) + 0.35f * Value(u * 16f, v * 16f, 16, 22), 0f, 1f);
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        // ------------------------------------------------------------------------------------------ DESENHO

        Quaternion Tilt => Quaternion.Euler(0f, 0f, s.cameraRoll) * Quaternion.Euler(-s.cameraPitch, 0f, 0f);

        /// Desenha o modelo em "target". radius = raio da bola em fração do quadro. effects = pulso e energia (só no preview).
        void Draw(RenderTexture target, float radius, float yawDegrees, bool effects)
        {
            var tilt = Tilt;
            var turn = Quaternion.Euler(0f, (s.clockwise ? 1f : -1f) * (yawDegrees + s.frontYaw), 0f);
            var model = Matrix4x4.Rotate(tilt * turn * Quaternion.Euler(s.modelEuler));
            var axis = tilt * Vector3.up; var right = tilt * Vector3.right; var front = tilt * Vector3.back;

            material.SetTexture("_NoiseTex", noise);
            material.SetVector("_LightDir", s.lightDir.sqrMagnitude > 1e-6f ? (Vector4)s.lightDir.normalized : new Vector4(0f, 0f, -1f, 0f));
            material.SetFloat("_Ambient", s.ambient); material.SetFloat("_Diffuse", s.diffuse); material.SetFloat("_Wrap", s.wrap);
            material.SetFloat("_Spec", s.spec); material.SetFloat("_Gloss", s.gloss); material.SetFloat("_Rim", s.rim); material.SetColor("_RimColor", s.rimColor);
            material.SetFloat("_SelfLit", s.selfLit); material.SetFloat("_CoreEmission", s.coreEmission); material.SetFloat("_CrackEmission", s.crackEmission);
            material.SetFloat("_Saturation", s.saturation);
            material.SetFloat("_PulseAmplitude", effects && s.pulse ? 0.22f : 0f); material.SetFloat("_PulseSpeed", 2.6f);
            material.SetFloat("_Clock", effects ? (float)(EditorApplication.timeSinceStartup % 3600.0) : 0f);
            material.SetFloat("_Charge", effects ? charge : 0f); material.SetFloat("_Spin", energySpin);
            material.SetFloat("_Bands", s.bands); material.SetFloat("_Lines", s.lines); material.SetFloat("_Glow", s.glow);
            material.SetVector("_Axis", axis); material.SetVector("_AxisRight", right); material.SetVector("_AxisFront", front);

            var half = 0.5f / Mathf.Max(0.05f, radius);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
            GL.PushMatrix();
            GL.LoadProjectionMatrix(Matrix4x4.Ortho(-half, half, -half, half, 0.1f, 20f));
            // câmera em (0, 0, -10) olhando para +Z
            GL.modelview = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.Translate(new Vector3(0f, 0f, 10f));
            material.SetPass(0);
            Graphics.DrawMeshNow(mesh, model);
            GL.PopMatrix();
            RenderTexture.active = previous;
        }

        /// Renderiza um quadro grande e reduz na CPU pesando pela transparência, para a borda sair suave e sem franja escura.
        Texture2D RenderFrame(int size, float radius, float yawDegrees)
        {
            var factor = Mathf.Clamp(s.supersample, 1, 6);
            var big = size * factor;
            var target = RenderTexture.GetTemporary(big, big, 24, RenderTextureFormat.ARGB32);
            Draw(target, radius, yawDegrees, false);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(big, big, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, big, big), 0, 0);
            read.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            var source = read.GetPixels32();
            DestroyImmediate(read);

            var pixels = new Color32[size * size];
            var samples = factor * factor;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (var dy = 0; dy < factor; dy++)
                    {
                        var row = (y * factor + dy) * big + x * factor;
                        for (var dx = 0; dx < factor; dx++)
                        {
                            var c = source[row + dx];
                            r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                        }
                    }
                    pixels[y * size + x] = a == 0 ? new Color32(0, 0, 0, 0) : new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / samples));
                }
            var result = new Texture2D(size, size, TextureFormat.RGBA32, false);
            result.SetPixels32(pixels);
            result.Apply();
            return result;
        }

        // ------------------------------------------------------------------------------------------ QUADROS 2D

        static string Absolute(string assetPath) => Path.Combine(Directory.GetCurrentDirectory(), assetPath).Replace('\\', '/');

        void Bake()
        {
            var count = Mathf.Clamp(s.frames, 8, 96);
            var size = Mathf.Clamp(s.frameSize, 128, 1024);
            if (!EditorUtility.DisplayDialog("Gerar quadros 2D",
                "Vou renderizar " + count + " quadros de " + size + " px e a arte parada (orb.png), trocando os que o jogo usa hoje.\n\nOs arquivos atuais vão antes para Backups/LightBall-quadros-<data>/.",
                "Gerar", "Cancelar")) return;

            var backup = Path.Combine(Directory.GetCurrentDirectory(), "Backups", "LightBall-quadros-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(backup);
            var folder = Absolute(FramesFolder);
            Directory.CreateDirectory(folder);
            foreach (var file in Directory.GetFiles(folder, "frame_*.png")) File.Copy(file, Path.Combine(backup, Path.GetFileName(file)), true);
            var rest = Absolute(RestPath);
            if (File.Exists(rest)) File.Copy(rest, Path.Combine(backup, "orb.png"), true);

            try
            {
                for (var i = 0; i < count; i++)
                {
                    EditorUtility.DisplayProgressBar("Light Ball 3D", "Quadro " + (i + 1) + " de " + count, i / (float)count);
                    var frame = RenderFrame(size, FrameRadius, i * 360f / count);
                    File.WriteAllBytes(Path.Combine(folder, "frame_" + i.ToString("00") + ".png"), frame.EncodeToPNG());
                    DestroyImmediate(frame);
                }
                // sobras de uma volta com mais quadros
                for (var i = count; i < 100; i++)
                {
                    var extra = Path.Combine(folder, "frame_" + i.ToString("00") + ".png");
                    if (!File.Exists(extra)) break;
                    AssetDatabase.DeleteAsset(FramesFolder + "/frame_" + i.ToString("00") + ".png");
                }
                EditorUtility.DisplayProgressBar("Light Ball 3D", "Arte parada", 1f);
                var still = RenderFrame(RestSize, RestRadius, 0f);
                File.WriteAllBytes(rest, still.EncodeToPNG());
                DestroyImmediate(still);
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.Refresh();
            status = count + " quadros gerados em " + FramesFolder + " (backup em " + backup.Replace('\\', '/') + ")";
            Debug.Log("[Light Ball 3D] " + status);
        }

        // ------------------------------------------------------------------------------------------ JANELA

        Texture2D Checker()
        {
            if (checker != null) return checker;
            checker = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var a = new Color32(74, 60, 128, 255); var b = new Color32(62, 49, 112, 255);
            checker.SetPixels32(new[] { a, b, b, a });
            checker.Apply();
            return checker;
        }

        const int BlurPasses = 7;
        readonly RenderTexture[] blurTargets = new RenderTexture[BlurPasses];
        Texture2D glow;

        RenderTexture BlurTarget(int index, int pixels)
        {
            var target = blurTargets[index];
            if (target != null && target.width == pixels) return target;
            if (target != null) { target.Release(); DestroyImmediate(target); }
            target = new RenderTexture(pixels, pixels, 24, RenderTextureFormat.ARGB32) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            blurTargets[index] = target;
            return target;
        }

        Texture2D Glow()
        {
            if (glow != null) return glow;
            const int n = 64;
            glow = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var dx = (x + 0.5f) / n * 2f - 1f; var dy = (y + 0.5f) / n * 2f - 1f;
                    var d2 = dx * dx + dy * dy;
                    pixels[y * n + x] = new Color(1f, 1f, 1f, d2 >= 1f ? 0f : Mathf.Exp(-d2 * 3f) * (1f - d2));
                }
            glow.SetPixels(pixels);
            glow.Apply();
            return glow;
        }

        static Rect Clip(Rect rect, Rect bounds) => Rect.MinMaxRect(Mathf.Max(rect.xMin, bounds.xMin), Mathf.Max(rect.yMin, bounds.yMin), Mathf.Min(rect.xMax, bounds.xMax), Mathf.Min(rect.yMax, bounds.yMax));

        /// Raios cartoon saindo da bola enquanto ela está ativada (no jogo eles vão até cada peça da cor; aqui é só a amostra).
        void DrawBolts(Rect area)
        {
            var tick = Mathf.FloorToInt((float)(EditorApplication.timeSinceStartup * 14.0));
            var center = area.center;
            var tints = new[] { new Color(1f, 0.95f, 0.6f), new Color(1f, 0.6f, 1f), new Color(0.7f, 0.9f, 1f), Color.white };
            for (var b = 0; b < 4; b++)
            {
                var angle = (b * 97f + 35f + 14f * Mathf.Sin(tick * 0.13f + b)) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
                var normal = new Vector2(-direction.y, direction.x);
                var from = center + direction * (area.width * FrameRadius * 0.55f);
                var length = area.width * 0.3f;
                var points = new Vector3[9];
                for (var k = 0; k < points.Length; k++)
                {
                    var u = k / (float)(points.Length - 1);
                    var jag = k == 0 || k == points.Length - 1 ? 0f : (Lattice(tick, b * 31 + k, 7) - 0.5f) * area.width * 0.06f;
                    var at = from + direction * (length * u) + normal * jag;
                    at.x = Mathf.Clamp(at.x, area.xMin, area.xMax); at.y = Mathf.Clamp(at.y, area.yMin, area.yMax);
                    points[k] = at;
                }
                var tint = tints[b]; tint.a = 0.35f;
                Handles.color = tint; Handles.DrawAAPolyLine(12f, points);
                tint.a = 0.6f; Handles.color = tint; Handles.DrawAAPolyLine(6f, points);
                Handles.color = Color.white; Handles.DrawAAPolyLine(2.5f, points);
            }
            Handles.color = Color.white;
        }

        void OnGUI()
        {
            var ready = Prepare();
            const float panel = 330f;
            var side = Mathf.Max(200f, Mathf.Min(position.width - panel - 24f, position.height - 40f));
            var area = new Rect(8f, 8f, side, side);

            GUI.DrawTextureWithTexCoords(area, Checker(), new Rect(0f, 0f, 8f, 8f));
            if (ready && Event.current.type == EventType.Repaint)
            {
                var pixels = Mathf.Clamp(Mathf.NextPowerOfTwo((int)(side * 2f)), 512, 2048);
                if (preview == null || preview.width != pixels)
                {
                    if (preview != null) { preview.Release(); DestroyImmediate(preview); }
                    preview = new RenderTexture(pixels, pixels, 24, RenderTextureFormat.ARGB32) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                }
                // brilho atrás da bola durante a ativação
                if (charge > 0.01f)
                {
                    var halo = new Rect(area.center.x - side * 0.62f, area.center.y - side * 0.62f, side * 1.24f, side * 1.24f);
                    GUI.color = new Color(1f, 0.82f, 1f, 0.55f * charge * s.glow);
                    GUI.DrawTexture(Clip(halo, area), Glow(), ScaleMode.StretchToFill, true);
                    GUI.color = Color.white;
                }
                // motion blur do giro: várias poses seguidas, cada uma desenhada com metade, um terço... do peso (dá a média)
                var passes = charge > 0.01f && s.blur > 0f ? BlurPasses : 1;
                var span = 360f * s.spinTurns / 60f * 1.4f * charge * s.blur;
                for (var k = 0; k < passes; k++)
                {
                    var target = k == 0 ? preview : BlurTarget(k, pixels);
                    Draw(target, FrameRadius, yaw - k * span / passes, true);
                    GUI.color = new Color(1f, 1f, 1f, 1f / (k + 1));
                    GUI.DrawTexture(area, target, ScaleMode.StretchToFill, true);
                }
                GUI.color = Color.white;
                if (activating) DrawBolts(area);
                // miniatura no tamanho aproximado de uma casa do tabuleiro
                var small = new Rect(area.x + 8f, area.yMax - 104f, 96f, 96f);
                EditorGUI.DrawRect(small, new Color(0.29f, 0.23f, 0.5f));
                GUI.DrawTexture(small, preview, ScaleMode.StretchToFill, true);
            }
            EditorGUI.LabelField(new Rect(8f, area.yMax + 4f, side, 20f), status, EditorStyles.miniLabel);

            GUILayout.BeginArea(new Rect(area.xMax + 12f, 8f, position.width - area.xMax - 20f, position.height - 16f));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUIUtility.labelWidth = 150f;

            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(playing ? "Parar giro" : "Girar")) playing = !playing;
                if (GUILayout.Button("De frente")) { playing = false; activating = false; yaw = 0f; }
                if (GUILayout.Button(activating ? "Soltar" : "Ativar")) { activating = !activating; activeAge = 0f; }
            }
            s.playTurns = EditorGUILayout.Slider(new GUIContent("Giro do preview", "Voltas por segundo enquanto gira no preview."), s.playTurns, 0.02f, 2f);
            yaw = EditorGUILayout.Slider(new GUIContent("Ângulo atual"), yaw, 0f, 360f);
            s.pulse = EditorGUILayout.Toggle(new GUIContent("Pulso dos núcleos", "Mostra a pulsação da energia (no jogo ela é do shader 2D)."), s.pulse);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Ângulo do asset", EditorStyles.boldLabel);
            s.cameraPitch = EditorGUILayout.Slider(new GUIContent("Câmera de cima", "Graus: positivo mostra mais o topo da bola, negativo mais a base."), s.cameraPitch, -60f, 60f);
            s.cameraRoll = EditorGUILayout.Slider(new GUIContent("Inclinação do eixo", "Graus: deita o eixo do giro para um lado."), s.cameraRoll, -45f, 45f);
            s.frontYaw = EditorGUILayout.Slider(new GUIContent("Frente", "Graus: qual face fica de frente no quadro 0 (a que aparece com a bola parada)."), s.frontYaw, -180f, 180f);
            s.clockwise = EditorGUILayout.Toggle(new GUIContent("Girar ao contrário"), s.clockwise);
            s.modelEuler = EditorGUILayout.Vector3Field(new GUIContent("Orientação do modelo", "Corrige o modelo se ele vier deitado ou de cabeça para baixo."), s.modelEuler);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Luz e acabamento", EditorStyles.boldLabel);
            s.lightDir = EditorGUILayout.Vector3Field(new GUIContent("Direção da luz", "De onde a luz vem. Z negativo = do lado de quem olha."), s.lightDir);
            s.ambient = EditorGUILayout.Slider("Luz ambiente", s.ambient, 0f, 1.5f);
            s.diffuse = EditorGUILayout.Slider("Luz direta", s.diffuse, 0f, 1.5f);
            s.wrap = EditorGUILayout.Slider(new GUIContent("Suavidade da sombra"), s.wrap, 0f, 1f);
            s.spec = EditorGUILayout.Slider("Brilho", s.spec, 0f, 1f);
            s.gloss = EditorGUILayout.Slider("Tamanho do brilho", s.gloss, 2f, 96f);
            s.rim = EditorGUILayout.Slider("Contorno de luz", s.rim, 0f, 1f);
            s.rimColor = EditorGUILayout.ColorField("Cor do contorno", s.rimColor);
            s.selfLit = EditorGUILayout.Slider(new GUIContent("Luz própria", "Quanto núcleos e fissuras ignoram a sombra."), s.selfLit, 0f, 1f);
            s.coreEmission = EditorGUILayout.Slider("Brilho dos núcleos", s.coreEmission, 0.5f, 2f);
            s.crackEmission = EditorGUILayout.Slider("Brilho das fissuras", s.crackEmission, 0.5f, 2f);
            s.saturation = EditorGUILayout.Slider("Saturação dos núcleos", s.saturation, 0.5f, 2f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Ativação (só no preview)", EditorStyles.boldLabel);
            s.spinTurns = EditorGUILayout.Slider("Giro máximo (voltas/s)", s.spinTurns, 0.5f, 12f);
            s.blur = EditorGUILayout.Slider("Motion blur", s.blur, 0f, 2f);
            s.glow = EditorGUILayout.Slider("Brilho", s.glow, 0f, 2f);
            s.lines = EditorGUILayout.Slider("Riscos de giro", s.lines, 0f, 1f);
            s.energyTurns = EditorGUILayout.Slider("Rapidez dos riscos", s.energyTurns, 0f, 8f);
            s.bands = EditorGUILayout.Slider("Densidade dos riscos", s.bands, 0.5f, 6f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Quadros 2D para o tabuleiro", EditorStyles.boldLabel);
            s.frames = EditorGUILayout.IntSlider(new GUIContent("Quadros na volta"), s.frames, 8, 96);
            s.frameSize = EditorGUILayout.IntPopup("Tamanho do quadro", s.frameSize, new[] { "256 px", "384 px", "512 px" }, new[] { 256, 384, 512 });
            s.supersample = EditorGUILayout.IntSlider(new GUIContent("Suavização da borda", "Quantas vezes maior o quadro é renderizado antes de reduzir."), s.supersample, 1, 6);
            EditorGUILayout.HelpBox("Os quadros saem sem pulso e sem energia: no jogo, quem acende os núcleos e cobre a bola de energia é o shader 2D, por cima dos quadros.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!ready))
                if (GUILayout.Button("Gerar quadros 2D", GUILayout.Height(30f))) Bake();
            if (GUILayout.Button("Voltar aos ajustes padrão")) { s = new Settings(); yaw = 0f; }

            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
