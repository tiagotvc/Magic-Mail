// Bomba TNT: barril de madeira com cintas roxas e pavio de corda (render do modelo em Tools/models3d/TNT-Barrel).
// O sprite parado mantém o nome e o GUID compartilhados pela UI e pelo Animator (Art/Specials/dinamite-idle.png).
// Chegada: o barril dá voltas rápidas no próprio eixo e para de frente (folha Resources/Boosters/TntBarrel/spin,
// 24 quadros de 384 px em 6 colunas, quadro 0 em cima à esquerda). Parado: faíscas na ponta do pavio (TntFuseFlame).
// Só visual: não decide nada do jogo.
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class TntBox
    {
        const string RestName = "dinamite-idle";
        const string SpinPath = "Boosters/TntBarrel/spin";
        const string FrameName = "tnt-giro-";
        const int Columns = 6, Count = 24, Cell = 384;

        /// A arte é o barril de madeira (sem o vidro rubi, sem os raios e sem o relógio da bomba antiga).
        public static bool Barrel = true;
        /// Só para a janela de preview, que iguala o tamanho dos ícones: quanto o quadro do barril é maior que o de um
        /// ícone comum, para ele aparecer lá na mesma proporção do jogo (onde o tamanho vem da importação da imagem).
        public static float PreviewScale = 1.17f;

        /// Ponta do pavio no desenho (0-1, a partir do canto de baixo à esquerda) e inclinação das faíscas em graus
        /// (0 = para cima, negativo = para a direita).
        public static Vector2 FuseTip = new Vector2(0.617f, 0.52f);
        public static float FuseLean = -40f;
        /// Centro do mostrador do relógio no desenho (0-1) e raio da parte clara (só a bomba antiga usa).
        public static Vector2 DialCentre = new Vector2(0.498f, 0.439f);
        public static float DialRadius = 0.134f;

        /// Tempo mínimo da chegada, em segundos, e quantas voltas o barril dá nesse tempo (freando até parar de frente).
        public static float ArrivalSeconds = 0.55f;
        public static float ArrivalTurns = 2f;
        /// Quanto o giro freia no fim (0 = velocidade constante, 1 = para suave; acima de ~0,6 os últimos quadros engasgam).
        public static float ArrivalBrake = 0.45f;

        static Sprite[] frames;
        static Sprite framesFor;
        static int framesWidth;      // largura da folha quando os quadros foram cortados (muda se ela for reimportada)

        /// O sprite é a arte da bomba? (vale também para cópias do sprite, que mudam de nome)
        public static bool IsRest(Sprite sprite) =>
            sprite != null && (sprite.name.StartsWith(RestName) || (sprite.texture != null && sprite.texture.name == RestName));

        /// O sprite é um quadro do giro de chegada?
        public static bool IsFrame(Sprite sprite) => sprite != null && sprite.name.StartsWith(FrameName);

        /// Quadros do giro, no mesmo tamanho e pivô do desenho parado. Null se a arte não for o barril ou a folha faltar.
        public static Sprite[] FramesFor(SpriteRenderer view)
        {
            if (!Barrel || view == null) return null;
            var rest = view.sprite;
            if (IsFrame(rest)) return frames != null && frames.Length > 0 && frames[0] != null ? frames : null;
            if (!IsRest(rest)) return null;
            var sheet = Resources.Load<Texture2D>(SpinPath);
            if (sheet == null) return null;
            if (frames != null && framesFor == rest && framesWidth == sheet.width && frames.Length > 0 && frames[0] != null) return frames;
            var cell = sheet.width / Columns;      // acompanha a folha se ela for importada menor
            var rows = Mathf.Max(1, sheet.height / Mathf.Max(1, cell));
            var count = Mathf.Min(Count, Columns * rows);
            // cada célula cobre o mesmo quadro do desenho parado: mesmo tamanho no tabuleiro, mesmo pivô
            var pixelsPerUnit = rest.pixelsPerUnit * cell / rest.rect.width;
            var pivot = new Vector2(rest.pivot.x / rest.rect.width, rest.pivot.y / rest.rect.height);
            var made = new Sprite[count];
            for (var i = 0; i < count; i++)
            {
                var rect = new Rect(i % Columns * cell, sheet.height - (i / Columns + 1) * cell, cell, cell);
                made[i] = Sprite.Create(sheet, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                made[i].name = FrameName + i;
                made[i].hideFlags = HideFlags.HideAndDontSave;
            }
            frames = made; framesFor = rest; framesWidth = sheet.width;
            return frames;
        }

        /// Quadro da chegada em u (0-1): voltas rápidas no começo, freando, e para de frente. Null sem a folha.
        public static Sprite ArrivalFrame(float u)
        {
            if (frames == null || frames.Length == 0) return null;
            u = Mathf.Clamp01(u);
            if (u >= 1f) return null;      // no fim vale o desenho parado
            // freia só um pouco: se a velocidade fosse a zero, os últimos quadros ficariam parados na tela e o giro
            // terminaria aos trancos. O arredondamento faz o último quadro ser o de frente, igual ao desenho parado.
            var eased = Mathf.Lerp(u, 1f - (1f - u) * (1f - u), ArrivalBrake);
            var index = Mathf.RoundToInt(eased * Mathf.Round(ArrivalTurns) * frames.Length) % frames.Length;
            return frames[index];
        }
    }
}
