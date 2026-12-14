// Produtos à venda na loja. O asset é Resources/RoyalShopCatalog.
// O "id" precisa ser igual ao ID do produto no app (consumível) criado no Google Play Console / App Store Connect.
using System;
using System.Collections.Generic;
using SweetSugar.Scripts.GUI.Boost;
using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class ShopCatalog : ScriptableObject
    {
        public const string ResourcePath = "RoyalShopCatalog";

        [Serializable]
        public class Grant
        {
            public BoostType type;
            [Min(1)] public int count = 1;
        }

        [Serializable]
        public class Product
        {
            [Tooltip("ID do produto na loja (consumível).")]
            public string id;
            [Min(0)] public int coins;
            [Tooltip("Preço mostrado enquanto a loja não responde. Depois vale o preço cadastrado na loja.")]
            public string fallbackPrice;
            [Tooltip("Power-ups entregues junto.")]
            public List<Grant> powerUps = new List<Grant>();
            [Tooltip("Minutos de boosters ilimitados (foguete, bomba e bola de luz).")]
            [Min(0)] public int infiniteBoosterMinutes;
            [Tooltip("Minutos de vidas ilimitadas.")]
            [Min(0)] public int infiniteLivesMinutes;
            [Tooltip("Só pode ser comprado uma vez (cadastrar como produto não consumível na loja).")]
            public bool oneTime;
        }

        public List<Product> products = new List<Product>();

        static ShopCatalog loaded;

        public static ShopCatalog Load()
        {
            if (loaded == null) loaded = Resources.Load<ShopCatalog>(ResourcePath);
            return loaded;
        }

        public Product Find(string id) => products.Find(p => p.id == id);
    }
}
