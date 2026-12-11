// Tela da loja (aba Shop do menu inicial). A arte e as posições ficam no prefab Resources/UI/ShopScreen;
// aqui só entram os textos por idioma, os preços e o toque nos botões de compra.
using System;
using SweetSugar.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Tela da loja")]
    public sealed class ShopScreen : MonoBehaviour
    {
        [Serializable]
        public class Offer
        {
            [Tooltip("ID do produto no catálogo (Resources/RoyalShopCatalog).")]
            public string productId;
            public Button buy;
            public TMP_Text price;
            [Tooltip("Opcional: quantidade de moedas do produto.")]
            public TMP_Text coins;
        }

        [SerializeField] private Offer[] offers = new Offer[0];
        [SerializeField] private RectTransform header;
        [SerializeField] private ScrollRect scroll;

        [Header("Textos")]
        [SerializeField] private TMP_Text offerRibbon;
        [SerializeField] private TMP_Text offerName;
        [SerializeField] private TMP_Text coinsRibbon;
        [Tooltip("Aviso mostrado quando a loja do aparelho não responde.")]
        [SerializeField] private CanvasGroup unavailable;
        [SerializeField] private TMP_Text unavailableText;

        float refreshAt;
        float hideNoticeAt;

        void Awake()
        {
            foreach (var offer in offers)
            {
                var id = offer.productId;
                if (offer.buy != null) offer.buy.onClick.AddListener(() => Buy(id));
            }
        }

        void OnEnable()
        {
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            hideNoticeAt = 0f;
            Refresh();
        }

        void Update()
        {
            if (unavailable != null) unavailable.alpha = Mathf.Clamp01((hideNoticeAt - Time.unscaledTime) / 0.3f);
            if (Time.unscaledTime >= refreshAt) Refresh();
        }

        void LateUpdate()
        {
            if (header == null || scroll == null || scroll.viewport == null) return;

            var viewport = scroll.viewport;
            var parent = (RectTransform)viewport.parent;
            var headerBottom = parent.InverseTransformPoint(header.TransformPoint(new Vector3(0f, header.rect.yMin))).y;
            var offset = viewport.offsetMax;
            var topAnchor = Mathf.Lerp(parent.rect.yMin, parent.rect.yMax, viewport.anchorMax.y);
            if (!Mathf.Approximately(offset.y, headerBottom - topAnchor))
                viewport.offsetMax = new Vector2(offset.x, headerBottom - topAnchor);
        }

        void Refresh()
        {
            refreshAt = Time.unscaledTime + 0.5f;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            if (offerRibbon != null) offerRibbon.text = pt ? "Super Oferta" : "Super Offer";
            if (offerName != null) offerName.text = pt ? "Oferta Especial" : "Special Offer";
            if (coinsRibbon != null) coinsRibbon.text = pt ? "Moedas" : "Coins";
            if (unavailableText != null) unavailableText.text = pt ? "Loja indisponível no momento" : "Store unavailable right now";

            var catalog = ShopCatalog.Load();
            if (catalog == null) return;
            foreach (var offer in offers)
            {
                var product = catalog.Find(offer.productId);
                if (product == null) continue;
                if (offer.price != null) offer.price.text = RoyalShop.Store?.PriceOf(product.id) ?? product.fallbackPrice;
                if (offer.coins != null) offer.coins.text = Amount(product.coins);
            }
        }

        /// 12000 -> "12 000", como no mock.
        public static string Amount(int value) =>
            value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');

        void Buy(string productId)
        {
            if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
            if (RoyalShop.Store != null && RoyalShop.Store.Buy(productId)) return;
            hideNoticeAt = Time.unscaledTime + 2.2f;
        }
    }
}
