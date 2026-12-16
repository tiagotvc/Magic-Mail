// Compras com dinheiro real (Unity IAP / Google Play / App Store) dos produtos do ShopCatalog.
// Usa o mesmo StoreController que o motor cria (UnityInAppsIntegration), para não haver duas lojas disputando as compras:
// o motor confirma o pedido e este componente entrega o que foi comprado.
using System;
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Save;
using SweetSugar.Scripts.Core;
using UnityEngine;
#if UNITY_INAPPS
using SweetSugar.Scripts;
using UnityEngine.Purchasing;
#endif

namespace RoyalAves.Meta
{
    public interface IShopStore
    {
        /// Preço já formatado pela loja, ou null se ela ainda não respondeu.
        string PriceOf(string productId);
        /// False se a loja não está disponível para esse produto.
        bool Buy(string productId);
    }

    public static class ShopDelivery
    {
        const string DoneKey = "royal-shop-transactions"; // últimas compras entregues, para não entregar duas vezes
        const int Kept = 40;

        const string OwnedKey = "royal-shop-owned"; // produtos de compra única já entregues

        public static event Action<ShopCatalog.Product> Delivered;

        public static bool Owned(string productId) =>
            PlayerPrefs.GetString(OwnedKey, "").Split('\n').Contains(productId);

        public static void Deliver(string productId, string transactionId)
        {
            var catalog = ShopCatalog.Load();
            var product = catalog != null ? catalog.Find(productId) : null;
            if (product == null || InitScript.Instance == null) return;
            if (product.oneTime && Owned(productId)) return; // a loja pode devolver a mesma compra ao restaurar
            var done = PlayerPrefs.GetString(DoneKey, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            if (!string.IsNullOrEmpty(transactionId))
            {
                if (done.Contains(transactionId)) return;
                done.Add(transactionId);
                if (done.Count > Kept) done.RemoveRange(0, done.Count - Kept);
                PlayerPrefs.SetString(DoneKey, string.Join("\n", done));
            }
            if (productId == CoinBankState.ProductId) CoinBankState.Redeem();   // Coin Bank: as moedas são as que estão no cofre
            if (product.coins > 0) InitScript.Instance.AddGems(product.coins);
            foreach (var grant in product.powerUps) InitScript.Instance.BuyBoost(grant.type, 0, grant.count);
            InfiniteBoosters.Add(product.infiniteBoosterMinutes);
            InfiniteLives.Add(product.infiniteLivesMinutes);
            if (product.oneTime) PlayerPrefs.SetString(OwnedKey, PlayerPrefs.GetString(OwnedKey, "") + productId + "\n");
            PlayerPrefs.Save();
            Delivered?.Invoke(product);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Delivered = null;
            SaveGame.RegisterKeys(DoneKey, OwnedKey);
        }
    }

    public sealed class RoyalShop : MonoBehaviour, IShopStore
    {
        public static IShopStore Store { get; private set; }

#if UNITY_INAPPS
        StoreController controller;
        float requestAt;
        bool requested;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var host = new GameObject("RoyalShop");
            DontDestroyOnLoad(host);
            Store = host.AddComponent<RoyalShop>();
        }

#if UNITY_INAPPS
        void Update()
        {
            var engine = UnityInAppsIntegration.THIS;
            var current = engine != null ? engine.m_StoreController : null;
            if (current == null) return;
            if (current != controller)
            {
                controller = current;
                controller.OnPurchasePending += OnPending;
                controller.OnProductsFetched += OnFirstFetch;
                controller.OnProductsFetchFailed += OnFirstFetchFailed;
                requested = false;
                requestAt = Time.unscaledTime + 6f; // se o motor não responder, pede mesmo assim
            }
            if (!requested && Time.unscaledTime >= requestAt) Request();
        }

        void OnFirstFetch(List<Product> products) { if (!requested) requestAt = 0f; }
        void OnFirstFetchFailed(ProductFetchFailed failure) { if (!requested) requestAt = 0f; }

        void Request()
        {
            requested = true;
            var catalog = ShopCatalog.Load();
            if (catalog == null) return;
            controller.FetchProducts(catalog.products.Select(p => new ProductDefinition(p.id, p.oneTime ? ProductType.NonConsumable : ProductType.Consumable)).ToList());
        }

        void OnPending(PendingOrder order)
        {
            var item = order.CartOrdered.Items().FirstOrDefault();
            if (item != null) ShopDelivery.Deliver(item.Product.definition.id, order.Info.TransactionID);
        }

        public string PriceOf(string productId)
        {
            var product = controller?.GetProductById(productId);
            var price = product?.metadata?.localizedPriceString;
            return string.IsNullOrEmpty(price) || !product.availableToPurchase ? null : price;
        }

        public bool Buy(string productId)
        {
            if (ShopDelivery.Owned(productId)) return false;
            var product = controller?.GetProductById(productId);
            if (product == null || !product.availableToPurchase) return false;
            InitScript.waitedPurchaseGems = 0; // sobra de uma compra antiga do motor não pode somar nesta
            controller.PurchaseProduct(product);
            return true;
        }
#else
        public string PriceOf(string productId) => null;
        public bool Buy(string productId) => false;
#endif
    }
}
