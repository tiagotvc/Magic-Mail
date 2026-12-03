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
        public static AudioClip PieceSwap => Pick(Asset != null ? Asset.pieceSwap : null, "Audio/PieceSwap");
        // as peças agora são joias: se existir Resources/Audio/JewelBreak, ele é o som de quebra
        static AudioClip jewelBreak; static bool jewelBreakLooked;
        public static AudioClip MatchBreak
        {
            get
            {
                if (!jewelBreakLooked) { jewelBreak = Resources.Load<AudioClip>("Audio/JewelBreak"); jewelBreakLooked = true; }
                return jewelBreak != null ? jewelBreak : Pick(Asset != null ? Asset.matchBreak : null, "Audio/MatchBreak");
            }
        }
        public static AudioClip TalismanCast => Pick(Asset != null ? Asset.talismanCast : null, "Audio/ColorBombCast");
        public static AudioClip TalismanVolley => Pick(Asset != null ? Asset.talismanVolley : null, "Audio/ColorBombVolley");
        public static AudioClip BombClick => Pick(Asset != null ? Asset.bombClick : null, "Audio/BombClick");
    }
}
