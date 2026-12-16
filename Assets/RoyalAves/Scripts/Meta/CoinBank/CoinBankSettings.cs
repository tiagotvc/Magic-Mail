// Configuração do Coin Bank (cofrinho de moedas). O asset fica em Resources/CoinBank/CoinBankSettings e é criado
// pelo CoinBankBuilder (menu Royal Magic > Coin Bank > Selecionar configuração).
//
// Como funciona: cada fase vencida põe "coinsPerWin" moedas no cofre, até "capacity". As moedas do cofre não são do
// jogador: para levar, ele compra o Coin Bank (produto "productId" da loja, consumível). Depois da compra o cofre
// volta para "startCoins" e enche de novo; pode comprar quantas vezes quiser. A compra só libera com "minToBuy".
using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class CoinBankSettings : ScriptableObject
    {
        public const string ResourcePath = "CoinBank/CoinBankSettings";

        [Header("Regras")]
        [Tooltip("Moedas que entram no cofre a cada fase vencida.")]
        [Min(0)] public int coinsPerWin = 600;
        [Tooltip("Limite do cofre: cheio, não entra mais nada até comprar.")]
        [Min(1)] public int capacity = 36000;
        [Tooltip("Moedas no cofre para liberar a compra.")]
        [Min(0)] public int minToBuy = 12000;
        [Tooltip("Moedas que o cofre já tem no começo do jogo e depois de cada compra.")]
        [Min(0)] public int startCoins = 2000;

        [Header("Loja")]
        [Tooltip("ID do produto no Google Play Console / App Store Connect (consumível). Também vai no RoyalShopCatalog.")]
        public string productId = "coin_bank";
        [Tooltip("Preço mostrado enquanto a loja não responde.")]
        public string fallbackPrice = "R$ 29,90";

        [Header("Ícone na tela inicial (dentro do TopHud)")]
        [Tooltip("Canto de cima à esquerda do ícone, a partir do canto de baixo à esquerda do TopHud.")]
        public Vector2 homeIconOffset = new Vector2(10f, -70f);
        [Min(10)] public float homeIconSize = 250f;
        [Tooltip("Segundos entre uma animação das moedas caindo e a próxima.")]
        [Min(1)] public float idleEvery = 7f;

        [Header("Modal de vitória")]
        [Tooltip("Posição do baú pequeno na janela de vitória (unidades da arte da janela, a partir do centro).")]
        public Vector2 levelEndOffset = new Vector2(-350f, 650f);
        [Min(10)] public float levelEndSize = 230f;

        static CoinBankSettings instance;

        public static CoinBankSettings Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<CoinBankSettings>(ResourcePath);
                if (instance == null) instance = CreateInstance<CoinBankSettings>();
                return instance;
            }
        }
    }
}
