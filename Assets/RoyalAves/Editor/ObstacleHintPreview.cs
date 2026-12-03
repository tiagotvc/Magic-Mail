// Preview, dentro do editor de fases, da dica animada de obstáculo novo (ObstacleHint): um tabuleiro de exemplo com o
// obstáculo, as peças da jogada acesas, a mão arrastando e a faixa com o texto. Também edita ali mesmo o tipo da dica e
// o texto em português e inglês (gravados no ElementIntroCatalog).
// O tabuleiro é de exemplo: no jogo a dica usa as peças de verdade da fase, que são sorteadas a cada partida.
using RoyalAves.Meta;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class ObstacleHintPreview
    {
        const string HandPath = "Assets/Royal Postman Art/Resources/UI/TutorialHand.png";
        static bool open = true;
        static Texture2D hand;
        static GUIStyle bannerStyle;

        static readonly Color Board = new Color(0.16f, 0.1f, 0.3f), Cell = new Color(0.33f, 0.24f, 0.52f), Dim = new Color(0.03f, 0.02f, 0.1f, 0.62f);
        static readonly Color Red = new Color(0.93f, 0.2f, 0.25f), Green = new Color(0.2f, 0.75f, 0.3f), Blue = new Color(0.2f, 0.5f, 0.95f), Yellow = new Color(1f, 0.78f, 0.15f);

        public static void Draw(ElementIntroCatalog.Entry entry, ElementIntroCatalog catalog)
        {
            if (entry == null) return;
            open = EditorGUILayout.Foldout(open, "Dica animada no tabuleiro (como destruir)", true);
            if (!open) return;

            EditorGUI.BeginChangeCheck();
            var kind = (ElementIntroCatalog.HintKind)EditorGUILayout.EnumPopup(new GUIContent("Tipo da dica",
                "Auto escolhe pelo obstáculo. MatchBeside: combinação ao lado. MatchOver: combinação em cima. Off: sem dica."), entry.hintKind);
            var pt = EditorGUILayout.TextField(new GUIContent("Texto (PT)", "Vazio = texto padrão com o nome do elemento. <hl>palavra</hl> destaca."), entry.hintPt ?? "");
            var en = EditorGUILayout.TextField(new GUIContent("Texto (EN)"), entry.hintEn ?? "");
            if (EditorGUI.EndChangeCheck() && catalog != null)
            {
                Undo.RecordObject(catalog, "Dica de obstáculo");
                entry.hintKind = kind; entry.hintPt = pt; entry.hintEn = en;
                EditorUtility.SetDirty(catalog);
            }

            var resolved = ElementIntroCatalog.ResolveHintKind(entry);
            if (resolved == ElementIntroCatalog.HintKind.Off)
            {
                EditorGUILayout.HelpBox(ElementIntroCatalog.TryGetBlockType(entry, out _)
                    ? "Sem dica: este obstáculo não quebra com combinação comum (ou a dica está desligada)."
                    : "Sem dica: esta introdução não é de um obstáculo do tabuleiro.", MessageType.Info);
                return;
            }

            var rect = GUILayoutUtility.GetRect(300f, 250f, GUILayout.ExpandWidth(false));
            if (Event.current.type == EventType.Repaint) Paint(rect, entry, resolved == ElementIntroCatalog.HintKind.MatchOver);
            EditorGUILayout.LabelField("Exemplo. No jogo a dica usa uma jogada real da fase e some quando o jogador joga.", EditorStyles.miniLabel);
            // anima: pede novo desenho enquanto o editor de fases estiver aberto
            if (EditorWindow.focusedWindow != null) EditorWindow.focusedWindow.Repaint();
        }

        static void Sprite(Rect rect, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            var source = sprite.textureRect; var texture = sprite.texture;
            GUI.DrawTextureWithTexCoords(rect, texture, new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height), true);
        }

        static void Paint(Rect area, ElementIntroCatalog.Entry entry, bool over)
        {
            const int cols = 5, rows = 4; const float size = 44f, gap = 3f;
            EditorGUI.DrawRect(area, Board);
            var icon = entry.iconOverride != null ? entry.iconOverride : CampaignElementIntroductions.Icon(entry.iconResource);
            var origin = new Vector2(area.x + (area.width - cols * (size + gap)) * 0.5f, area.y + 62f);
            Rect At(int col, int row) => new Rect(origin.x + col * (size + gap), origin.y + row * (size + gap), size, size);

            // linha 0 e 1: peças; linhas 2 e 3: obstáculo (ao lado) ou peças sobre o obstáculo (em cima)
            var colors = new[,]
            {
                { Green, Yellow, Blue, Red, Yellow },
                { Blue, Red, Red, Green, Blue },
                { Yellow, Green, Blue, Yellow, Green },
                { Green, Blue, Yellow, Green, Blue },
            };
            var moving = new Vector2Int(3, 0); var target = new Vector2Int(3, 1);
            bool Lit(int c, int r) => (r == 1 && c >= 1 && c <= 3) || (c == 3 && r == 0);
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    var cell = At(c, r);
                    EditorGUI.DrawRect(cell, Cell);
                    var obstacleRow = over ? r == 1 : r >= 2;
                    if (obstacleRow && over) Sprite(cell, icon);
                    if (!obstacleRow || over)
                    {
                        var piece = new Rect(cell.x + 7f, cell.y + 7f, cell.width - 14f, cell.height - 14f);
                        EditorGUI.DrawRect(piece, colors[r, c]);
                    }
                    else Sprite(cell, icon);
                }

            // a peça arrastada desliza até a vizinha; o resto do tabuleiro escurece
            const float period = 1.6f;
            var t = Mathf.Repeat((float)EditorApplication.timeSinceStartup, period) / period;
            var slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.25f) / 0.4f));
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                    if (!Lit(c, r)) EditorGUI.DrawRect(At(c, r), Dim);
                    else EditorGUI.DrawRect(At(c, r), new Color(0.72f, 0.84f, 1f, 0.22f));

            var a = At(moving.x, moving.y); var b = At(target.x, target.y);
            var tip = Vector2.Lerp(a.center, b.center, slide);
            if (hand == null) hand = AssetDatabase.LoadAssetAtPath<Texture2D>(HandPath);
            if (hand != null)
            {
                var leave = Mathf.Clamp01((t - 0.8f) / 0.2f);
                var previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.1f) * (1f - leave));
                const float handSize = 58f;
                // a ponta do dedo fica no alto, à esquerda da imagem
                GUI.DrawTexture(new Rect(tip.x - handSize * 0.22f, tip.y - handSize * 0.08f, handSize, handSize), hand, ScaleMode.ScaleToFit, true);
                GUI.color = previous;
            }

            // faixa com o texto
            var banner = new Rect(area.x + 16f, area.y + 8f, area.width - 32f, 46f);
            EditorGUI.DrawRect(new Rect(banner.x - 3f, banner.y - 3f, banner.width + 6f, banner.height + 6f), new Color(0.12f, 0.33f, 0.72f));
            EditorGUI.DrawRect(banner, new Color(1f, 0.96f, 0.84f));
            if (bannerStyle == null)
                bannerStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true, fontSize = 11 };
            bannerStyle.normal.textColor = new Color(0.1f, 0.2f, 0.5f);
            var text = ElementIntroCatalog.HintText(entry, GameLanguage.Portuguese).Replace("<hl>", "<color=#C2185B>").Replace("</hl>", "</color>");
            GUI.Label(banner, text, bannerStyle);
        }
    }
}
