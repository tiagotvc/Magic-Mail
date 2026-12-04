// Lista do que o jogador ganhou na fase, dentro da modal de vitória: estrelas e moedas, cada item entrando com um
// pulinho, um depois do outro (como a tela de saque de um RPG).
//
// De onde vêm os números:
//   estrelas = as estrelas da fase (LevelManager.stars, de 1 a 3);
//   moedas   = pontos da fase x moedas por ponto (RoyalAvesProgression), a mesma conta de LobbyController.ShowVictory.
// Quando o lobby está na cena, quem credita as moedas é ele. Sem o lobby (que é quando esta modal aparece), ninguém
// creditava: com "creditCoins" ligado, este componente credita, uma vez por vitória.
using RoyalAves.Meta;
using SweetSugar.Scripts.Core;
using TMPro;
using UnityEngine;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Recompensas da vitória")]
    public sealed class VictoryRewards : MonoBehaviour
    {
        [Tooltip("Item das estrelas (ícone + quantidade).")]
        [SerializeField] private RectTransform starsItem;
        [SerializeField] private TMP_Text starsAmount;
        [Tooltip("Item das moedas (ícone + quantidade). Some quando a fase não rende moedas.")]
        [SerializeField] private RectTransform coinsItem;
        [SerializeField] private TMP_Text coinsAmount;
        [Tooltip("Credita as moedas da fase quando o lobby não está na cena (o lobby já credita as dele).")]
        [SerializeField] private bool creditCoins = true;
        [Tooltip("Segundos até o primeiro item aparecer.")]
        [SerializeField] private float firstDelay = 0.7f;
        [Tooltip("Segundos entre um item e o próximo.")]
        [SerializeField] private float stagger = 0.35f;
        [Tooltip("Duração do pulinho de cada item, em segundos.")]
        [SerializeField] private float popSeconds = 0.28f;

        float clock;
        static int creditedLevel = -1, creditedFrame = -1;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            clock = 0f;
            var game = LevelManager.THIS;
            var stars = game != null ? Mathf.Clamp(game.stars, 1, 3) : 3;
            var coins = Coins(game);

            if (starsAmount != null) starsAmount.text = "x" + stars;
            if (coinsAmount != null) coinsAmount.text = "+" + CoinFormat.Short(coins);
            if (coinsItem != null) coinsItem.gameObject.SetActive(coins > 0);
            Credit(game, coins);
            Pose();
        }

        // A mesma conta (e a ordem das multiplicações) de LobbyController.ShowVictory.
        static int Coins(LevelManager game)
        {
            var config = AreaProgressionConfig.Instance;
            if (game == null || config == null) return 0;
            var firstWin = game.currentLevel > MetaProgress.LevelsWon;
            return Mathf.RoundToInt(LevelManager.Score * config.coinsPerPoint * (firstWin ? 1f : config.replayCoinShare));
        }

        void Credit(LevelManager game, int coins)
        {
            if (!creditCoins || coins <= 0 || game == null) return;
            if (LobbyController.Instance != null) return;                 // o lobby credita na tela de vitória dele
            if (game.gameStatus != GameState.Win) return;                 // só numa vitória de verdade, não em prévia
            if (creditedLevel == game.currentLevel && Time.frameCount - creditedFrame < 2) return;
            if (InitScript.Instance == null) return;
            creditedLevel = game.currentLevel;
            creditedFrame = Time.frameCount;
            InitScript.Instance.AddGems(coins);
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            clock += Time.unscaledDeltaTime;
            Pose();
        }

        void Pose()
        {
            Pop(starsItem, 0);
            Pop(coinsItem, 1);
        }

        void Pop(RectTransform item, int order)
        {
            if (item == null) return;
            var k = Mathf.Clamp01((clock - firstDelay - order * stagger) / Mathf.Max(0.01f, popSeconds));
            // cresce passando um pouco do tamanho e assenta
            var scale = k <= 0f ? 0f : 1f + 0.22f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f) - (1f - k) * (1f - k);
            item.localScale = new Vector3(scale, scale, 1f);
        }

        void OnDisable()
        {
            if (starsItem != null) starsItem.localScale = Vector3.one;
            if (coinsItem != null) coinsItem.localScale = Vector3.one;
        }
    }
}
