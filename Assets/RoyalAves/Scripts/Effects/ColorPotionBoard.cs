// A Poção Multicor no tabuleiro. A peça multicor do motor (ItemMulticolor) passa a ser desenhada como a poção
// (ColorPotion: líquido vivo, bolhas e faíscas), e o uso dela segue a coreografia da janela de preview:
// ferve -> a rolha salta e o frasco some num clarão -> sai um projétil para cada peça, na cor dela.
// Nada aqui muda a regra: quais peças são destruídas e quando continua sendo decisão do ItemMulticolor. A ligação é
// feita pelos ganchos que o jogo já chamava: ArcaneStone.Attach (peça criada) e PowerUpVfx.PlayLightBallCharge /
// PlayLightBallBeam / DetonateLightBall (uso).
// Não portado ainda: a junção de duas poções usa a sequência antiga dos dois globos (com a arte da poção).
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class ColorPotionBoard
    {
        /// Desligar volta a peça multicor para a arte antiga (vale para as peças criadas depois).
        public static bool Enabled = true;
        /// Tamanho da poção em relação à arte que ela substitui (lado maior). Igual ao da janela de preview.
        public static float Size = 1.16f;
        /// Sem o modo "rajada": tempo da fervura e do voo de cada projétil, em segundos.
        public static float ChargeSeconds = 0.28f, FlySeconds = 0.36f;

        /// Troca a arte da peça pela poção e liga o líquido vivo. false = sem a arte da poção (a peça fica como era).
        public static bool Apply(ItemMulticolor ball)
        {
            if (!Enabled || ball == null || !ColorPotion.HasArt) return false;
            var view = ball.GetSpriteRenderer();
            if (view == null) view = ball.GetComponentInChildren<SpriteRenderer>(true);
            if (view == null) return false;
            if (!ColorPotion.IsRest(view.sprite))
            {
                var rest = ColorPotion.RestSprite;
                var old = view.sprite;
                var oldSide = old != null ? Mathf.Max(old.bounds.size.x, old.bounds.size.y) : 1f;
                var tall = Mathf.Max(1f, rest.bounds.size.y / Mathf.Max(0.0001f, rest.bounds.size.x));
                var art = ColorPotion.BoardSprite(oldSide * Size / tall);
                if (art == null) return false;
                view.sprite = art;
            }
            view.enabled = true;          // peça reaproveitada: o frasco tinha sumido no estouro
            ball.SpinFrames = null;       // sem os quadros de giro da arte antiga
            ColorPotion.Attach(view);
            return true;
        }

        /// A peça (ou o desenho dela) está sendo mostrada como poção?
        public static bool On(Component item) => Potion(item) != null;

        static ColorPotion Potion(Component item)
        {
            if (item == null) return null;
            var potion = item.GetComponentInChildren<ColorPotion>(true);
            if (potion == null) return null;
            var view = potion.GetComponent<SpriteRenderer>();
            return view != null && ColorPotion.IsRest(view.sprite) ? potion : null;
        }

        /// Uso, 1: começa a ferver. false = não é poção (o jogo segue com a carga do globo).
        public static bool Charge(Transform owner)
        {
            var potion = Potion(owner);
            if (potion == null) return false;
            var seconds = PowerUpVfx.LightBallVolley ? PowerUpVfx.LightBallVolleyWindup : ChargeSeconds;
            ColorPotion.Charge(potion.transform, Mathf.Max(0.12f, seconds));
            return true;
        }

        /// Uso, 2: um projétil até a peça, na cor dela. No primeiro, a rolha salta e o frasco some.
        public static bool Shoot(Transform owner, Transform target, Color color)
        {
            var potion = Potion(owner);
            if (potion == null || target == null) return false;
            var view = potion.GetComponent<SpriteRenderer>();
            var cell = PowerUpVfx.Cell;
            if (view != null && view.enabled) ColorPotion.Burst(potion.transform, color, cell);
            var fly = PowerUpVfx.LightBallVolley ? PowerUpVfx.LightBallVolleySeconds : FlySeconds;
            ColorPotion.Shoot(potion.transform, target.position, color, 0f, Mathf.Max(0.08f, fly), cell);
            return true;
        }

        /// Uso, 3: a explosão do globo não vale para a poção (o frasco já estourou no disparo).
        public static bool Detonate(Transform owner) => Potion(owner) != null;
    }
}
