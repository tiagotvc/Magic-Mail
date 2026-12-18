// Zoom da câmera do tabuleiro em retrato, como no Royal Kingdom: com 9 colunas o tabuleiro, contando a moldura, ocupa a
// largura da tela inteira com só SidePixels de folga de cada lado. Fases com menos colunas usam a mesma casa (mesmo
// zoom do 9 colunas) e ficam centralizadas. Se o tabuleiro não couber na altura entre o HUD de cima e a barra de
// power-ups de baixo, o zoom passa a ser pela altura. Chamado por OrientationGameCameraHandle.GetCameraParameters.
using RoyalAves.Meta;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public static class BoardFit
    {
        /// Desliga para voltar ao zoom antigo do motor.
        public static bool Enabled = true;
        /// Folga de cada lado do tabuleiro (com a moldura), em pixels da tela.
        public static float SidePixels = 1f;
        /// Colunas de referência: o tamanho da casa é o que faz este número de colunas caber na largura.
        public static int ReferenceColumns = 9;
        /// Folga entre o tabuleiro e o HUD (em cima e embaixo), em fração da altura da tela.
        public static float VerticalGap = 0.012f;

        /// Quanto a moldura passa da borda das casas, em unidades do mundo (BoardBorderRenderer).
        public static float FrameOutset(FieldBoard field)
        {
            var cell = Mathf.Min(field.squareWidth, field.squareHeight);
            var kit = RoyalPostmanGameplayKit.Load();
            if (kit != null && kit.HasBorder) return cell * kit.borderThickness * (kit.borderOffset + 0.5f);
            return cell * 0.28f * 0.198f; // faixas desenhadas (sem o kit): até 0.198 da espessura 0.28 da casa
        }

        /// Meia-altura da câmera (orthographicSize) para o tabuleiro, ou -1 para usar o cálculo antigo.
        public static float PortraitSize(Camera camera, FieldBoard field, RectTransform topPanel, RectTransform bottomPanel)
        {
            if (!Enabled || camera == null || field == null || field.fieldData == null || field.fieldData.scrollLevel) return -1f;
            if (Screen.height <= 0 || camera.aspect <= 0f) return -1f;
            var cells = field.GetFieldRect();   // de centro a centro das casas das pontas
            var frame = FrameOutset(field);
            var boardWidth = Mathf.Max(cells.width + field.squareWidth, ReferenceColumns * field.squareWidth) + 2f * frame;
            var boardHeight = Mathf.Abs(cells.height) + field.squareHeight + 2f * frame;

            // largura: 2*size*aspect = tabuleiro + 2 folgas de SidePixels (1 px = 2*size/Screen.height no mundo)
            var denominator = 2f * camera.aspect - 4f * SidePixels / Screen.height;
            if (denominator <= 0f) return -1f;
            var size = boardWidth / denominator;

            // altura: o tabuleiro cabe no vão entre os painéis do HUD (medido no canvas, não depende do zoom)
            var gap = FreeHeight(topPanel, bottomPanel) - 2f * VerticalGap;
            if (gap > 0.2f) size = Mathf.Max(size, boardHeight / (2f * gap));
            return size;
        }

        /// Fração da altura da tela entre a base do painel de cima e o topo do painel de baixo (0 se não der para medir).
        static float FreeHeight(RectTransform top, RectTransform bottom)
        {
            if (top == null || bottom == null || top == bottom) return 0f;
            // A barra e o avatar passam da base do TopPanel: vale a base mais baixa entre ele e as artes filhas ativas.
            var topBase = ScreenY(top, 0);
            foreach (Transform child in top)
                if (child.gameObject.activeInHierarchy && child is RectTransform rect && child.GetComponent<UnityEngine.UI.Graphic>() != null)
                {
                    var y = ScreenY(rect, 0);
                    if (!float.IsNaN(y) && y < topBase) topBase = y;
                }
            var bottomTop = ScreenY(bottom, 1);
            if (float.IsNaN(topBase) || float.IsNaN(bottomTop)) return 0f;
            return Mathf.Clamp01(topBase - bottomTop);
        }

        // Altura (0 = base da tela, 1 = topo) do canto 0 (baixo) ou 1 (cima) do rect, no canvas raiz dele.
        static float ScreenY(RectTransform rect, int corner)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            if (canvas == null) return float.NaN;
            var root = (RectTransform)canvas.rootCanvas.transform;
            var area = root.rect;
            if (area.height <= 0f) return float.NaN;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var local = root.InverseTransformPoint(corners[corner]);
            return (local.y - area.yMin) / area.height;
        }
    }
}
