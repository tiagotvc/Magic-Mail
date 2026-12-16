// ATUALIZAÇÃO: a arte agora é a ESTRELA multicolorida (modelo Meshy com as costas espelhadas), de frente. Os nomes
// dos arquivos e desta classe continuam os do globo: orb.png é a estrela parada, "twist" são 25 quadros de meia volta
// em torno do eixo vertical (a chegada vai até a meia volta e volta) e "spin" são 24 quadros de uma volta inteira com
// motion blur (a ativação). A energia correndo no miolo colorido é do StarEnergy (shader + máscaras "-mask").
// Texto antigo, do globo:
// Globo de luz (light ball): esfera azul com faixa dourada e dez gemas, render do modelo 3D em
// Tools/models3d/globo-de-luz. A arte parada é Art/Specials/orb.png; as folhas de quadros ficam em
// Royal Postman Art/Resources/Boosters/LightGlobe:
//  - twist: 25 quadros da entrada. A metade de cima gira para a esquerda e a de baixo para a direita, de 0 até meia
//    volta (quadro 24). Quem toca é o PowerUpArrivalMotion: vai até a meia volta, volta e para.
//  - spin: 24 quadros da ativação, já com motion blur: a metade de cima gira para a esquerda e a de baixo para a
//    direita, uma volta cada (a faixa dourada fica parada). Entram em ItemMulticolor.SpinFrames; a velocidade, a luz
//    interna e o esticão ao ser usada são do LightBallSpin. Fora da chegada e da ativação o globo fica parado.
// Só visual: não decide nada do jogo.
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class LightGlobe
    {
        const string StarFolder = "Boosters/LightGlobe/";
        /// Pasta das folhas em uso: a do orbe cósmico quando ele está ligado (CosmicOrb), senão a da estrela.
        static string Folder => CosmicOrb.Active ? CosmicOrb.Folder : StarFolder;
        const string RestName = "orb";
        const int Cell = 384, Columns = 5, TwistCount = 25, SpinCount = 24;
        // A arte parada tem 512 px a 128 px por unidade; os quadros são o mesmo enquadramento em 384 px.
        const float RestPixels = 512f, RestPixelsPerUnit = 128f;

        /// Quanto da chegada a torção leva para ir até a meia volta (o resto é a volta).
        public static float TwistGoFraction = 0.5f;

        static Sprite[] twist, spin;
        static bool loaded;
        static string loadedFolder;

        static Sprite[] Sheet(string folder, string name, int count, float pixelsPerUnit)
        {
            var texture = Resources.Load<Texture2D>(folder + name);
            if (texture == null || texture.width < Cell * Columns || texture.height < Cell * ((count + Columns - 1) / Columns)) return null;
            texture.wrapMode = TextureWrapMode.Clamp;
            var set = new Sprite[count];
            for (var i = 0; i < count; i++)
            {
                // quadro 0 no canto de cima, à esquerda; segue por linhas
                var rect = new Rect(i % Columns * Cell, texture.height - (i / Columns + 1) * Cell, Cell, Cell);
                set[i] = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
                set[i].name = "LightGlobe " + name + " " + i; set[i].hideFlags = HideFlags.HideAndDontSave;
            }
            return set;
        }

        static void Load(Sprite rest)
        {
            var folder = Folder;
            if (loaded && loadedFolder == folder && (twist == null || twist[0] != null)) return;
            loaded = true; loadedFolder = folder;
            // mesmo tamanho da arte parada no tabuleiro, qualquer que seja a escala com que ela foi importada
            var restScale = IsRest(rest) ? rest.pixelsPerUnit / rest.rect.width : RestPixelsPerUnit / RestPixels;
            twist = Sheet(folder, "twist", TwistCount, Cell * restScale);
            spin = Sheet(folder, "spin", SpinCount, Cell * restScale);
            if (twist == null || spin == null) twist = spin = null;
        }

        /// true = as folhas do globo estão no projeto.
        public static bool HasArt { get { Load(null); return twist != null; } }

        /// Quadros do giro rápido (uma volta, com motion blur), ou null sem a arte.
        public static Sprite[] SpinFrames(Sprite rest) { Load(rest); return spin; }

        /// O sprite é a arte parada do globo? (vale também para cópias do sprite, que mudam de nome)
        public static bool IsRest(Sprite sprite) =>
            sprite != null && (sprite.name.StartsWith(RestName) || (sprite.texture != null && sprite.texture.name == RestName));

        public static bool IsFrame(Sprite sprite) =>
            sprite != null && ((twist != null && System.Array.IndexOf(twist, sprite) >= 0) || (spin != null && System.Array.IndexOf(spin, sprite) >= 0));

        /// O desenho é o globo (a arte parada ou um dos quadros)?
        public static bool Uses(SpriteRenderer view)
        {
            if (view == null || view.sprite == null) return false;
            Load(view.sprite);
            return twist != null && (IsRest(view.sprite) || IsFrame(view.sprite));
        }

        static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// Quadro da entrada em "u" (0 = começou, 1 = acabou): torce até a meia volta, volta e para.
        public static Sprite TwistFrame(float u)
        {
            if (twist == null) return null;
            u = Mathf.Clamp01(u);
            var go = Mathf.Clamp(TwistGoFraction, 0.05f, 0.95f);
            var k = u < go ? Smooth(u / go) : 1f - Smooth((u - go) / (1f - go));
            return twist[Mathf.Clamp(Mathf.RoundToInt(k * (TwistCount - 1)), 0, TwistCount - 1)];
        }

        /// Liga os quadros do giro rápido na peça (ItemMulticolor.SpinFrames), se ela ainda não tiver quadros próprios.
        public static void Attach(SweetSugar.Scripts.Items.ItemMulticolor ball)
        {
            if (ball == null) return;
            var own = ball.SpinFrames;
            // quadros ligados no prefab (a estrela antiga): só ficam se o orbe estiver desligado
            if (!CosmicOrb.Active && own != null && own.Length > 0 && own[0] != null && !IsFrame(own[0])) return;
            var view = ball.GetSpriteRenderer();
            var frames = SpinFrames(view != null ? view.sprite : null);
            if (frames != null) ball.SpinFrames = frames;
            if (!CosmicOrb.Uses(view)) StarEnergy.Ensure(view);      // energia correndo no miolo colorido da estrela (o orbe tem os raios dele)
        }
    }
}
