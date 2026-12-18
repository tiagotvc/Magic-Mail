// Liga a modal nova de compra de power-up (prefab Resources/UI/BoostShopModal) à BoostShop do motor. A BoostShop
// continua mandando na regra (preço, compra, vídeo premiado, fechar): aqui só se esconde o desenho antigo e se mostra
// o novo, repassando os toques.
using System;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.GUI.Boost;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class BoostShopModal : MonoBehaviour
    {
        /// Tamanho da figura dentro do quadro escuro, em pixels da arte da janela.
        public static float IconSize = 340f;

        BoostShopModalView view;
        BoostShop shop;
        BoostShopPresenter presenter;
        Graphic[] old = new Graphic[0];
        Button oldClose;

        // Vigia: assim que a BoostShop do motor existe na cena, a modal nova assume o desenho dela.
        sealed class Watcher : MonoBehaviour
        {
            GameObject seen;
            void Update()
            {
                var menus = SweetSugar.Scripts.System.MenuReference.THIS;
                var menu = menus != null ? menus.BoostShop : null;
                if (menu == null || menu == seen) return;
                if (Install(menu)) seen = menu;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            var go = new GameObject("Modal de compra de power-up (vigia)") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        /// true = a modal nova assumiu esta BoostShop (ou já tinha assumido). false = falta o prefab ou a BoostShop.
        public static bool Install(GameObject menu)
        {
            if (menu == null) return false;
            if (menu.GetComponent<BoostShopModal>() != null) return true;
            if (menu.GetComponent<BoostShop>() == null) return false;
            var prefab = Resources.Load<GameObject>(BoostShopModalView.ResourcePath);
            if (prefab == null || prefab.GetComponent<BoostShopModalView>() == null) return false;
            menu.AddComponent<BoostShopModal>().Build(prefab);
            return true;
        }

        void Build(GameObject prefab)
        {
            shop = GetComponent<BoostShop>();
            // É o presenter que recebe da BoostShop o produto aberto (BoostShop.SetBoost -> presenter.Show).
            presenter = GetComponent<BoostShopPresenter>();
            if (presenter == null) presenter = gameObject.AddComponent<BoostShopPresenter>();
            var baked = BakedModal.In<BoostShopModalView>(this);
            oldClose = BakedModal.Old<Button>(this, baked).FirstOrDefault(b => b.name == "Close");
            // O desenho antigo some; os botões e a animação dele continuam vivos por baixo.
            old = BakedModal.Old<Graphic>(this, baked);
            HideOld();

            view = baked != null ? baked : Instantiate(prefab, transform, false).GetComponent<BoostShopModalView>();
            view.name = "BoostShopModal";
            foreach (var child in view.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = gameObject.layer;

            if (view.buy != null) view.buy.onClick.AddListener(() => shop.BuyBoost());
            if (view.watch != null) view.watch.onClick.AddListener(() => shop.WatchAdForBoost());
            UnityEngine.Events.UnityAction closeIt = () => { if (oldClose != null) oldClose.onClick.Invoke(); else gameObject.SetActive(false); };
            if (view.dim != null) view.dim.onClick.AddListener(closeIt);
            if (view.close != null) view.close.onClick.AddListener(closeIt);
            Sync();
        }

        // A BoostShop e o presenter religam algumas imagens antigas a cada abertura (quantidade, tempo do vídeo).
        void HideOld()
        {
            foreach (var graphic in old) if (graphic != null && graphic.enabled) graphic.enabled = false;
        }

        void LateUpdate()
        {
            if (view == null) return;
            HideOld();
            Sync();
        }

        void Sync()
        {
            var product = presenter != null ? presenter.CurrentProduct : null;
            if (product == null) return;
            var type = product.boostType;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var entry = BoostShopCatalog.Find(type);

            if (view.title != null) view.title.text = Name(type, entry, product, pt);
            if (view.description != null) view.description.text = Description(type, entry, pt);
            if (view.icon != null)
            {
                var sprite = IconFor(type, entry, product);
                view.icon.sprite = sprite;
                view.icon.enabled = sprite != null;
                view.icon.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);
            }
            if (view.count != null)
            {
                view.count.gameObject.SetActive(product.count > 1);
                view.count.text = "x" + product.count;
            }
            if (view.price != null) view.price.text = CoinFormat.Short(product.GemPrices);

            var left = BoostAdCooldown.Remaining(type);
            var locked = left > TimeSpan.Zero;
            if (view.watch != null) view.watch.interactable = !locked;
            if (view.watchLabel != null)
                view.watchLabel.text = locked ? $"{(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}" : pt ? "Assistir" : "Watch";
            var tint = locked ? new Color(0.6f, 0.6f, 0.6f, 1f) : Color.white;
            if (view.watchCenter != null) view.watchCenter.color = tint;
            if (view.watchIcon != null) view.watchIcon.color = tint;
        }

        // Os power-ups que têm arte nova trocada em tempo de jogo usam essa arte; os outros, a figura do catálogo ou
        // a do produto da BoostShop.
        static Sprite IconFor(BoostType type, BoostShopCatalog.Entry entry, BoostProduct product)
        {
            if (type == BoostType.Marmalade && FireworkRocket.HasArt) return FireworkRocket.RestSprite;
            if (type == BoostType.MulticolorCandy && CosmicOrb.Active) return CosmicOrb.Icon;
            if (type == BoostType.MulticolorCandy && ColorPotion.HasArt) return ColorPotion.RestSprite;
            if (type == BoostType.Stripes && LineV2Entry.TryGetArt(out var frames, out _) && frames != null && frames.Length > 0) return frames[0];
            // Power-ups da barra: a mesma figura da tela "Novo power-up" (o catálogo e o produto antigos ainda têm arco e canhão).
            var intro = IntroOf(type);
            if (intro != null && intro.icon != null) return intro.icon;
            if (entry != null && entry.icon != null) return entry.icon;
            return product.icon;
        }

        // Apresentação do power-up da barra (Resources/BoosterIntros/BoosterIntroCatalog); null = não é da barra.
        static BoosterIntroCatalog.Entry IntroOf(BoostType type)
        {
            var catalog = BoosterIntroCatalog.Instance;
            return catalog == null ? null : catalog.entries.Find(e => e != null && e.type == type);
        }

        // Nome e descrição: o catálogo (Resources/BoostShop/BoostShopCatalog) prevalece quando estiver preenchido.
        static string Name(BoostType type, BoostShopCatalog.Entry entry, BoostProduct product, bool pt)
        {
            var fromCatalog = entry == null ? null : pt ? entry.displayNamePt : entry.displayNameEn;
            if (!string.IsNullOrEmpty(fromCatalog)) return fromCatalog;
            var intro = IntroOf(type);
            var title = intro == null ? null : pt ? intro.titlePt : intro.titleEn;
            if (!string.IsNullOrEmpty(title)) return title;
            switch (type)
            {
                case BoostType.Marmalade: return pt ? "Foguete" : "Firework";
                case BoostType.Packages: return pt ? "Dinamite" : "Dynamite";
                case BoostType.MulticolorCandy: return pt ? "Poção Multicor" : "Multicolor Potion";
                case BoostType.Stripes: return pt ? "Limpa-linha" : "Line Cleaner";
                case BoostType.Arrow: return pt ? "Machado Rompedor" : "Breaker Axe";
                case BoostType.Hammer: return pt ? "Martelo" : "Hammer";
                case BoostType.Cap: return pt ? "Ferradura Magnética" : "Magnetic Horseshoe";
                case BoostType.Cannon: return pt ? "Cajado de Laser" : "Laser Staff";
                case BoostType.ExtraTime: return pt ? "Tempo Extra" : "Extra Time";
                default: return product.GetName();
            }
        }

        static string Description(BoostType type, BoostShopCatalog.Entry entry, bool pt)
        {
            var fromCatalog = entry == null ? null : pt ? entry.descriptionPt : entry.descriptionEn;
            if (!string.IsNullOrEmpty(fromCatalog)) return fromCatalog;
            var intro = IntroOf(type);
            var text = intro == null ? null : pt ? intro.instructionPt : intro.instructionEn;
            if (!string.IsNullOrEmpty(text)) return text.Replace("<hl>", "").Replace("</hl>", "");
            switch (type)
            {
                case BoostType.Marmalade: return pt ? "Comece o nível com um foguete" : "Start the level with a firework";
                case BoostType.Packages: return pt ? "Comece o nível com uma dinamite" : "Start the level with a dynamite";
                case BoostType.MulticolorCandy: return pt ? "Comece o nível com uma poção multicor" : "Start the level with a multicolor potion";
                case BoostType.Stripes: return pt ? "Comece o nível com um limpa-linha" : "Start the level with a line cleaner";
                case BoostType.ExtraTime: return pt ? "Ganhe mais tempo na fase" : "Get more time in the level";
                default: return pt ? "Use durante a fase" : "Use it during the level";
            }
        }
    }
}
