// Bomba (dinamite com relógio dourado; arte em Art/Specials/dinamite-idle.png). É uma imagem só, de frente: ela não
// gira, nem na chegada nem na ativação. O ponteiro e o miolo do relógio são desenhados por cima (BombClock) e as
// faíscas do pavio por TntFuseFlame.
// A bomba anterior era o render de um modelo 3D com uma folha de 36 quadros de giro (4 MB), carregada na primeira
// ativação; ela foi removida. Os métodos de giro continuam aqui, vazios, porque a ativação (ItemDestroyAnimation) e a
// janela de preview ainda os chamam.
// Só visual: não decide nada do jogo.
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

        /// Ativação da bomba sozinha: ela não gira (o inchar e o estalo são do ItemDestroyAnimation).
        public static void StepUse(SpriteRenderer view, float seconds, float total, float dt) { }

        /// Fim da ativação (explodiu ou foi cancelada): o relógio volta para o meio-dia.
        public static void EndUse(SpriteRenderer view)
        {
            if (view == null) return;
            var clock = view.GetComponentInParent<BombClock>();
            if (clock != null) clock.ResetSweep();
        }
    }
}
