// Bomba Rubi. O sprite mantém o nome e o GUID compartilhados pela UI e pelo Animator.
// Os pontos do relógio e do pavio só existem para compatibilidade com os componentes antigos.
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class TntBox
    {
        const string RestName = "dinamite-idle";

        /// Ponta do pavio no desenho (0-1, a partir do canto de baixo à esquerda) e inclinação das faíscas em graus
        /// (negativo = para a direita, para onde a ponta cortada aponta).
        public static Vector2 FuseTip = new Vector2(0.56f, 0.765f);
        public static float FuseLean = -35f;
        /// Centro do mostrador do relógio no desenho (0-1) e raio da parte clara, em fração da largura do desenho.
        public static Vector2 DialCentre = new Vector2(0.498f, 0.439f);
        public static float DialRadius = 0.134f;

        /// Tempo mínimo da chegada, em segundos. (A bomba não gira mais; vale a chegada comum dos power-ups.)
        public static float ArrivalSeconds = 0f;

        /// O sprite é a arte da bomba? (vale também para cópias do sprite, que mudam de nome)
        public static bool IsRest(Sprite sprite) =>
            sprite != null && (sprite.name.StartsWith(RestName) || (sprite.texture != null && sprite.texture.name == RestName));

        /// Não há mais quadros de giro.
        public static bool IsFrame(Sprite sprite) => false;
        public static Sprite[] FramesFor(SpriteRenderer view) => null;
        public static Sprite ArrivalFrame(float u) => null;
    }
}
