using RoyalAves.Effects;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    /// Menu Royal Magic/Preview do slime. Mostra a massa de slime (o mesmo shader e a mesma máscara do jogo) num tabuleiro de
    /// mentira, sem precisar dar Play: clicar numa casa destrói ela e solta a onda; passar o mouse por cima solta a onda
    /// menor; os ajustes ao lado são os campos estáticos do SlimeOverlay (valem até a próxima recompilação).
    public sealed class SlimePreviewWindow : EditorWindow
    {
        const int Cols = 9, Rows = 7, MaxWaves = 4, PreviewLayer = 31;
        const float Panel = 250f;

        readonly bool[,] covered = new bool[Cols, Rows];
        readonly Vector4[] waves = new Vector4[MaxWaves];
        readonly float[] waveAge = { -1f, -1f, -1f, -1f };
        readonly float[] waveGain = new float[MaxWaves];
        GameObject holder, cameraHolder;
        Camera view;
        Mesh mesh;
        Material material;
        Texture2D mask;
        RenderTexture target;
        bool dirty = true, paint;
        double lastTime;
        Vector2Int hoverCell = new Vector2Int(int.MinValue, 0); double hoverAt; Vector2 hoverFrom;
        float speed = 1f;

        [MenuItem("Royal Magic/Preview do slime")]
        static void Open() => GetWindow<SlimePreviewWindow>("Preview do slime").minSize = new Vector2(760f, 460f);

        void OnEnable()
        {
            Fill();
            lastTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            wantsMouseMove = true;
        }

        void OnDisable()
        {
            EditorApplication.update -= Tick;
            if (holder != null) DestroyImmediate(holder);
            if (cameraHolder != null) DestroyImmediate(cameraHolder);
            if (mesh != null) DestroyImmediate(mesh);
            if (material != null) DestroyImmediate(material);
            if (mask != null) DestroyImmediate(mask);
            if (target != null) { target.Release(); DestroyImmediate(target); }
        }

        void Fill()
        {
            for (var x = 0; x < Cols; x++)
                for (var y = 0; y < Rows; y++) covered[x, y] = true;
            dirty = true;
        }

        // ---- cena escondida: um retângulo com o material do slime e uma câmera só para ele

        bool Ensure()
        {
            if (material == null) material = SlimeOverlay.NewMaterial();
            if (material == null) return false;
            if (mesh == null)
            {
                // a grade tem uma casa de folga em volta, como no jogo
                mesh = new Mesh { name = "Slime (preview)", hideFlags = HideFlags.HideAndDontSave };
                mesh.vertices = new[] { new Vector3(0, 0), new Vector3(Cols + 2, 0), new Vector3(Cols + 2, Rows + 2), new Vector3(0, Rows + 2) };
                mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            }
            if (holder == null)
            {
                holder = new GameObject("Slime (preview)") { hideFlags = HideFlags.HideAndDontSave, layer = PreviewLayer };
                holder.transform.position = new Vector3(9000f, 9000f, 0f);
                holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                holder.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            if (view == null)
            {
                cameraHolder = new GameObject("Slime (câmera do preview)") { hideFlags = HideFlags.HideAndDontSave };
                view = cameraHolder.AddComponent<Camera>();
                view.enabled = false; view.orthographic = true; view.cullingMask = 1 << PreviewLayer;
                view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(0.16f, 0.15f, 0.21f, 1f);
                view.orthographicSize = (Rows + 2) * 0.5f;
                view.transform.position = new Vector3(9000f + (Cols + 2) * 0.5f, 9000f + (Rows + 2) * 0.5f, -10f);
            }
            return true;
        }

        void Rebuild()
        {
            dirty = false;
            var occupied = new bool[Cols + 2, Rows + 2];
            for (var x = 0; x < Cols; x++)
                for (var y = 0; y < Rows; y++) occupied[x + 1, y + 1] = covered[x, y];
            mask = SlimeOverlay.BuildMask(occupied, SlimeOverlay.PixelsPerCell, mask, Vector2.zero);
            material.SetTexture("_Mask", mask);
            material.SetVector("_Grid", new Vector4(Cols + 2, Rows + 2, 0f, 0f));
        }

        // ---- ondas (a mesma conta do SlimeOverlay)

        void Wave(Vector2 origin, float gain)
        {
            var slot = 0;
            for (var i = 0; i < MaxWaves; i++)
            {
                if (waveAge[i] < 0f) { slot = i; break; }
                if (waveAge[i] > waveAge[slot]) slot = i;
            }
            waves[slot] = new Vector4(origin.x, origin.y, 0f, 0f);
            waveAge[slot] = 0f; waveGain[slot] = gain;
        }

        void Tick()
        {
            var now = EditorApplication.timeSinceStartup;
            var dt = Mathf.Min(0.05f, (float)(now - lastTime)) * speed; lastTime = now;
            var alive = false;
            var life = Mathf.Max(0.1f, SlimeOverlay.WaveSeconds);
            for (var i = 0; i < MaxWaves; i++)
            {
                if (waveAge[i] < 0f) { waves[i].w = 0f; continue; }
                waveAge[i] += dt;
                var k = waveAge[i] / life;
                if (k >= 1f) { waveAge[i] = -1f; waves[i].w = 0f; paint = true; continue; }
                alive = true;
                waves[i].z = waveAge[i];
                waves[i].w = Mathf.Clamp01(waveAge[i] / 0.06f) * Mathf.Pow(1f - k, 0.8f) * waveGain[i];
            }
            if (alive || dirty || paint) { paint = false; Repaint(); }
        }

        // ---- janela

        void OnGUI()
        {
            var area = new Rect(0f, 0f, Mathf.Max(100f, position.width - Panel), position.height);
            DrawBoard(area);
            GUILayout.BeginArea(new Rect(area.xMax + 8f, 8f, Panel - 16f, position.height - 16f));
            DrawPanel();
            GUILayout.EndArea();
        }

        void DrawBoard(Rect area)
        {
            if (!Ensure()) { EditorGUI.HelpBox(area, "Shader RoyalAves/Slime não encontrado.", MessageType.Error); return; }
            // a imagem ocupa a área mantendo a proporção da grade
            float aspect = (Cols + 2) / (float)(Rows + 2);
            var w = Mathf.Min(area.width, area.height * aspect); var h = w / aspect;
            var image = new Rect(area.x + (area.width - w) * 0.5f, area.y + (area.height - h) * 0.5f, w, h);
            EditorGUI.DrawRect(area, new Color(0.16f, 0.15f, 0.21f, 1f));

            var e = Event.current;
            if (image.Contains(e.mousePosition))
            {
                // posição em casas da grade (com a folga), y para cima
                var grid = new Vector2((e.mousePosition.x - image.x) / image.width * (Cols + 2), (1f - (e.mousePosition.y - image.y) / image.height) * (Rows + 2));
                int col = Mathf.FloorToInt(grid.x) - 1, row = Mathf.FloorToInt(grid.y) - 1;
                var inside = col >= 0 && col < Cols && row >= 0 && row < Rows;
                if (e.type == EventType.MouseDown && inside)
                {
                    if (e.button == 0 && covered[col, row])
                    {
                        covered[col, row] = false; dirty = true;
                        Wave(new Vector2(col + 1.5f, row + 1.5f), 1f);
                    }
                    else if (e.button == 1 || !covered[col, row]) { covered[col, row] = true; dirty = true; }
                    e.Use();
                }
                else if ((e.type == EventType.MouseMove || e.type == EventType.MouseDrag) && SlimeOverlay.HoverWave > 0f)
                {
                    if (inside && covered[col, row])
                    {
                        var cell = new Vector2Int(col, row);
                        var now = EditorApplication.timeSinceStartup;
                        var moved = (grid - hoverFrom).magnitude > 0.2f;
                        if (cell != hoverCell || (moved && now - hoverAt >= Mathf.Max(0.08f, SlimeOverlay.HoverEvery)))
                        {
                            hoverCell = cell; hoverAt = now; hoverFrom = grid;
                            Wave(grid, SlimeOverlay.HoverWave);
                        }
                    }
                    else hoverCell.x = int.MinValue;
                }
            }
            else if (e.type == EventType.MouseMove) hoverCell.x = int.MinValue;

            if (e.type != EventType.Repaint) return;
            if (dirty) Rebuild();
            material.SetVector("_WaveParams", new Vector4(SlimeOverlay.WaveSpeed, SlimeOverlay.WaveLength, SlimeOverlay.WavePush, SlimeOverlay.WaveShine));
            material.SetVectorArray("_Waves", waves);
            int pw = Mathf.Max(64, Mathf.RoundToInt(image.width * EditorGUIUtility.pixelsPerPoint)), ph = Mathf.Max(64, Mathf.RoundToInt(image.height * EditorGUIUtility.pixelsPerPoint));
            if (target == null || target.width != pw || target.height != ph)
            {
                if (target != null) { target.Release(); DestroyImmediate(target); }
                target = new RenderTexture(pw, ph, 24, RenderTextureFormat.ARGB32) { hideFlags = HideFlags.HideAndDontSave, antiAliasing = 1 };
            }
            view.targetTexture = target;
            view.Render();
            view.targetTexture = null;
            GUI.DrawTexture(image, target, ScaleMode.StretchToFill, false);
        }

        void DrawPanel()
        {
            EditorGUILayout.LabelField("Slime", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Clique numa casa: destrói e solta a onda.\nClique numa casa vazia (ou botão direito): cobre de novo.\nPasse o mouse por cima: onda menor.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Cobrir tudo")) Fill();
                if (GUILayout.Button("Onda no meio")) Wave(new Vector2(Cols * 0.5f + 1f, Rows * 0.5f + 1f), 1f);
            }
            speed = EditorGUILayout.Slider("Velocidade do tempo", speed, 0.1f, 1f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Onda ao destruir", EditorStyles.boldLabel);
            SlimeOverlay.WaveSpeed = EditorGUILayout.Slider("Velocidade (casas/s)", SlimeOverlay.WaveSpeed, 1f, 15f);
            SlimeOverlay.WaveLength = EditorGUILayout.Slider("Comprimento (casas)", SlimeOverlay.WaveLength, 0.4f, 4f);
            SlimeOverlay.WavePush = EditorGUILayout.Slider("Empurrão (casa)", SlimeOverlay.WavePush, 0f, 0.25f);
            SlimeOverlay.WaveShine = EditorGUILayout.Slider("Brilho da crista", SlimeOverlay.WaveShine, 0f, 1.5f);
            SlimeOverlay.WaveSeconds = EditorGUILayout.Slider("Duração (s)", SlimeOverlay.WaveSeconds, 0.4f, 4f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Onda ao passar o mouse", EditorStyles.boldLabel);
            SlimeOverlay.HoverWave = EditorGUILayout.Slider("Força (0 = desliga)", SlimeOverlay.HoverWave, 0f, 1f);
            SlimeOverlay.HoverEvery = EditorGUILayout.Slider("Intervalo (s)", SlimeOverlay.HoverEvery, 0.08f, 1f);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Os ajustes valem para o jogo também, mas voltam ao padrão na próxima recompilação. Me passe os valores que ficaram bons para eu gravar no código.", MessageType.Info);
        }
    }
}
