// Bomba (caixa TNT vermelha com cantoneiras de ferro e pavio de corda; render do modelo 3D). A arte parada é
// Art/Specials/dinamite-idle.png, de frente e vista um pouco de cima (aparece o tampo). A folha Royal Postman Art/Resources/Boosters/TntBox/spin tem 36 quadros de
// uma volta da caixa em pé, começando na pose parada.
//  - chegada no tabuleiro: gira e para na pose parada (PowerUpArrivalMotion);
//  - ativação: gira cada vez mais rápido, com borrão e luz (LightBallSpin), até explodir (ItemDestroyAnimation).
// Só visual: não decide nada do jogo.
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class TntBox
    {
        const string Folder = "Boosters/TntBox/";
        const string RestName = "dinamite-idle";
        const int Cell = 320, Columns = 6, Count = 36;
        // Sem a arte parada à mão, vale o tamanho que o importador dá a ela (396 px de 128 por unidade, a 90% x 0,70).
        const float RestCanvasUnits = 396f * 0.9f * 0.70f / 128f;
        // Os quadros do giro mostram uma área maior que a arte parada (a caixa de quina é mais larga): 2,46 contra 2,16
        // unidades do modelo, com o mesmo centro.
        const float SpinOverRest = 2.46f / 2.16f;

        /// Voltas que a caixa dá ao chegar no tabuleiro (para de frente, na pose parada).
        public static float ArrivalTurns = 1f;
        /// Tempo mínimo da chegada, em segundos (o giro precisa de tempo para ser visto).
        public static float ArrivalSeconds = 1f;
        /// Voltas que ela dá entre o toque e a explosão (acelerando).
        public static float UseTurns = 1f;

        static Sprite[] spin;
        static Sprite rest;
        static bool loaded;

        static void Load(Sprite candidate)
        {
            if (IsRest(candidate)) rest = candidate;
            if (loaded && (spin == null || spin[0] != null)) return;
            loaded = true; spin = null;
            var texture = Resources.Load<Texture2D>(Folder + "spin");
            if (texture == null || texture.width < Cell * Columns || texture.height < Cell * ((Count + Columns - 1) / Columns)) return;
            texture.wrapMode = TextureWrapMode.Clamp;
            // mesmo tamanho da arte parada no tabuleiro
            var units = (rest != null ? rest.rect.width / rest.pixelsPerUnit : RestCanvasUnits) * SpinOverRest;
            // o pivô da arte parada não fica no meio do quadro: o mesmo ponto, no quadro maior do giro
            var pivot = new Vector2(0.5f, 0.5f);
            if (rest != null) pivot += (new Vector2(rest.pivot.x / rest.rect.width, rest.pivot.y / rest.rect.height) - pivot) / SpinOverRest;
            spin = new Sprite[Count];
            for (var i = 0; i < Count; i++)
            {
                // quadro 0 no canto de cima, à esquerda; segue por linhas
                var rect = new Rect(i % Columns * Cell, texture.height - (i / Columns + 1) * Cell, Cell, Cell);
                spin[i] = Sprite.Create(texture, rect, pivot, Cell / units, 0, SpriteMeshType.FullRect);
                spin[i].name = "TntBox " + i; spin[i].hideFlags = HideFlags.HideAndDontSave;
            }
        }

        /// O sprite é a arte parada da caixa TNT? (vale também para cópias do sprite, que mudam de nome)
        public static bool IsRest(Sprite sprite) =>
            sprite != null && (sprite.name.StartsWith(RestName) || (sprite.texture != null && sprite.texture.name == RestName));

        public static bool IsFrame(Sprite sprite) => sprite != null && spin != null && System.Array.IndexOf(spin, sprite) >= 0;

        /// Os quadros do giro se o desenho for a caixa TNT (a arte parada ou um dos quadros); senão null.
        public static Sprite[] FramesFor(SpriteRenderer view)
        {
            if (view == null || view.sprite == null) return null;
            if (!IsRest(view.sprite) && !IsFrame(view.sprite)) return null;
            Load(view.sprite);
            return spin;
        }

        /// Quadro da chegada em "u" (0 = começou, 1 = acabou): gira desacelerando e para na pose parada.
        public static Sprite ArrivalFrame(float u)
        {
            if (spin == null) return null;
            u = Mathf.Clamp01(u);
            var eased = 1f - (1f - u) * (1f - u) * (1f - u);
            var turns = Mathf.Max(1f, Mathf.Round(ArrivalTurns));
            return spin[Mathf.RoundToInt(turns * eased * Count) % Count];
        }

        /// Um passo do giro da ativação: "seconds" desde o toque, de um total de "total" até a explosão.
        public static void StepUse(SpriteRenderer view, float seconds, float total, float dt)
        {
            var frames = FramesFor(view);
            if (frames == null) return;
            var t = Mathf.Clamp01(seconds / Mathf.Max(0.01f, total));
            var phase = UseTurns * t * t;                                   // acelera até explodir
            var speed = 2f * UseTurns * t / Mathf.Max(0.01f, total);        // voltas por segundo agora
            var blur = LightBallSpin.Get(view);
            if (blur != null) blur.Step(frames, phase, speed, seconds, dt);
            else view.sprite = LightBallSpin.Frame(frames, phase);
        }

        /// Fim do giro (explodiu ou foi cancelada): some o borrão e volta a arte parada.
        public static void EndUse(SpriteRenderer view)
        {
            if (view == null) return;
            var blur = view.GetComponent<LightBallSpin>();
            if (blur != null) blur.Hide();
            if (IsFrame(view.sprite) && rest != null) view.sprite = rest;
        }
    }
}
