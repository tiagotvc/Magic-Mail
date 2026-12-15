// Sons do jogo que podem ser trocados à mão: um asset só, em Resources/Settings/GameSounds (menu Royal Aves > Sons do
// jogo). Cada campo vazio cai no arquivo padrão de Resources/Audio, então o jogo nunca fica mudo por falta de escolha.
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Audio
{
    [CreateAssetMenu(menuName = "Royal Aves/Sons do jogo", fileName = "GameSounds")]
    public sealed class GameSounds : ScriptableObject
    {
        [Header("Interface")]
        [Tooltip("Clique de botões e menus.")]
        public AudioClip click;
        [Tooltip("Abertura de janelas (modais).")]
        public AudioClip modalOpen;
        [Tooltip("Moedas ganhas ou compradas.")]
        public AudioClip coins;

        [Header("Vitória")]
        [Tooltip("Fanfarra quando a modal de fase concluída aparece.")]
        public AudioClip victory;
        [Tooltip("Som de cada estrela ganha, na ordem (1ª, 2ª, 3ª).")]
        public AudioClip[] victoryStars = new AudioClip[0];
        [Tooltip("Estouro dos fogos pequenos da modal de vitória.")]
        public AudioClip fireworkPop;

        [Header("Tabuleiro")]
        [Tooltip("Troca de duas peças.")]
        public AudioClip pieceSwap;
        [Tooltip("Quebra de peças num match normal.")]
        public AudioClip matchBreak;

        [Header("Power-ups")]
        [Tooltip("Talismã: som ao ser usado.")]
        public AudioClip talismanCast;
        [Tooltip("Talismã: disparo dos projéteis (estilo rajada).")]
        public AudioClip talismanVolley;
        [Tooltip("Bomba: clique da tampa antes de explodir.")]
        public AudioClip bombClick;
        [Tooltip("Baú dos modificadores: vento da entrada e da saída.")]
        public AudioClip chestWhoosh;

        static GameSounds instance;
        static bool looked;
        static readonly Dictionary<string, AudioClip> fallbacks = new Dictionary<string, AudioClip>();

        static GameSounds Asset
        {
            get
            {
                if (instance == null && !looked) { instance = Resources.Load<GameSounds>("Settings/GameSounds"); looked = Application.isPlaying; }
                return instance;
            }
        }

        static AudioClip Pick(AudioClip chosen, string fallback)
        {
            if (chosen != null) return chosen;
            if (!fallbacks.TryGetValue(fallback, out var clip) || clip == null) fallbacks[fallback] = clip = Resources.Load<AudioClip>(fallback);
            return clip;
        }

        public static AudioClip Click => Pick(Asset != null ? Asset.click : null, "Audio/UiClick");
        public static AudioClip ModalOpen => Pick(Asset != null ? Asset.modalOpen : null, "Audio/UiModalOpen");
        public static AudioClip Coins => Pick(Asset != null ? Asset.coins : null, "Audio/UiCoins");
        public static AudioClip Victory => Pick(Asset != null ? Asset.victory : null, "Audio/Victory/victory_fanfare");
        /// Som da estrela de número "index" (0 a 2).
        public static AudioClip VictoryStar(int index)
        {
            var chosen = Asset != null && Asset.victoryStars != null && index >= 0 && index < Asset.victoryStars.Length ? Asset.victoryStars[index] : null;
            return Pick(chosen, "Audio/Victory/star_" + (Mathf.Clamp(index, 0, 2) + 1));
        }
        public static AudioClip FireworkPop => Pick(Asset != null ? Asset.fireworkPop : null, "Audio/Victory/firework_pop");
        public static AudioClip PieceSwap => Pick(Asset != null ? Asset.pieceSwap : null, "Audio/PieceSwap");
        // As peças deixaram de ser joias: a quebra volta ao som configurado em GameSounds.asset (matchBreak),
        // e não usa mais o Resources/Audio/JewelBreak (som de cristal).
        public static AudioClip MatchBreak => Pick(Asset != null ? Asset.matchBreak : null, "Audio/MatchBreak");
        public static AudioClip TalismanCast => Pick(Asset != null ? Asset.talismanCast : null, "Audio/ColorBombCast");
        public static AudioClip TalismanVolley => Pick(Asset != null ? Asset.talismanVolley : null, "Audio/ColorBombVolley");
        public static AudioClip BombClick => Pick(Asset != null ? Asset.bombClick : null, "Audio/BombClick");
        public static AudioClip ChestWhoosh => Pick(Asset != null ? Asset.chestWhoosh : null, "Audio/ChestWhoosh");
    }
}
