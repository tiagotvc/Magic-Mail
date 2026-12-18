// Tamanho comum das modais na tela: cada janela é escalada por igual (largura e altura juntas, sem deformar) até a
// moldura ocupar WidthFraction da largura da área segura, sem passar de HeightFraction da altura. Cada modal continua
// com o seu próprio tamanho de arte; só a escala vem daqui. Usado por PreGameModalView, BoostShopModalView (compra de
// power-up e de vidas), CoinBankScreen, DailyRewardScreen, RoyalPostmanSettingsFit e ModalFitToScreen.
using UnityEngine;

namespace RoyalAves.UI
{
    public static class ModalFit
    {
        /// Fração da largura da área segura que a moldura da janela ocupa.
        public static float WidthFraction = 0.93f;
        /// Fração máxima da altura da área segura que a janela (com faixa, caveiras etc.) pode ocupar.
        public static float HeightFraction = 0.88f;
        /// Quanto as janelas sobem do centro da área segura, em fração da altura dela (o rodapé fica mais livre).
        public static float Raise = 0.04f;

        /// Centro onde a janela deve ficar: o centro da área segura, um pouco acima (Raise).
        public static Vector2 Centre(Rect area) => area.center + Vector2.up * (area.height * Raise);

        /// Área segura da tela (sem notch e barras do sistema), nas coordenadas locais de "space" e dentro do rect dele.
        /// Com o jogo parado devolve o rect inteiro.
        public static Rect SafeArea(RectTransform space)
        {
            var rect = space.rect;
            if (!Application.isPlaying) return rect;
            var safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f) return rect;
            if (safe.width >= Screen.width - 0.5f && safe.height >= Screen.height - 0.5f) return rect;
            var canvas = space.GetComponentInParent<Canvas>();
            Camera camera = null;
            if (canvas != null)
            {
                var root = canvas.rootCanvas;
                if (root.renderMode != RenderMode.ScreenSpaceOverlay) camera = root.worldCamera;
            }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(space, safe.min, camera, out var min)) return rect;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(space, safe.max, camera, out var max)) return rect;
            var area = Rect.MinMaxRect(Mathf.Max(rect.xMin, min.x), Mathf.Max(rect.yMin, min.y),
                Mathf.Min(rect.xMax, max.x), Mathf.Min(rect.yMax, max.y));
            return area.width > 0f && area.height > 0f ? area : rect;
        }

        /// Escala uniforme para uma janela de "width" (moldura visível) por "height" (altura total) caber em "area".
        public static float Scale(Rect area, float width, float height)
        {
            if (width <= 0f || height <= 0f) return 1f;
            return Mathf.Max(0.01f, Mathf.Min(area.width * WidthFraction / width, area.height * HeightFraction / height));
        }

        /// Largura visível de uma janela: a da filha "Panel" (arte da moldura), se houver, senão a do próprio rect.
        public static float VisibleWidth(RectTransform window)
        {
            var panel = window.Find("Panel") as RectTransform;
            return panel != null ? panel.rect.width * Mathf.Abs(panel.localScale.x) : window.rect.width;
        }
    }
}
