// Power-up trancado na barra da fase: mostra o cadeado até o jogador chegar à fase de desbloqueio.
// Fica num filho do botão do power-up que cobre o botão inteiro: enquanto trancado, esse filho recebe o toque (o
// BoostIcon do motor, que está embaixo, não é acionado) e abre o balão que explica quando o power-up desbloqueia.
// Destrancado, o filho some e o botão volta a funcionar normalmente. Não mexe em saldo nem na ativação do power-up.
using RoyalAves.Meta;
using SweetSugar.Scripts.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Power-up trancado")]
    public sealed class BoosterLock : MonoBehaviour
    {
        [Tooltip("Fase a partir da qual este power-up fica liberado (1 = sempre liberado).")]
        [SerializeField] private int unlockLevel = 1;
        [Tooltip("Nome do power-up no balão, em português.")]
        [SerializeField] private string namePt = "";
        [Tooltip("Nome do power-up no balão, em inglês.")]
        [SerializeField] private string nameEn = "";
        [Tooltip("O que aparece enquanto está trancado: o cadeado e a área que recebe o toque.")]
        [SerializeField] private GameObject lockedView;
        [Tooltip("O que some enquanto está trancado (a bolinha da quantidade).")]
        [SerializeField] private GameObject hideWhenLocked;
        [Tooltip("Balão que explica o desbloqueio.")]
        [SerializeField] private BoosterLockPopup popup;

        bool? shown;

        public int UnlockLevel => unlockLevel;

        /// Fase mais alta a que o jogador já chegou (a próxima da campanha ou a que está jogando agora).
        public static int ReachedLevel
        {
            get
            {
                var reached = MetaProgress.NextLevel;
                if (LevelManager.THIS != null) reached = Mathf.Max(reached, LevelManager.THIS.currentLevel);
                return reached;
            }
        }

        public bool Locked => ReachedLevel < unlockLevel;

        void OnEnable() { shown = null; Refresh(); }

        void Update() { Refresh(); }

        void Refresh()
        {
            var locked = Locked;
            if (shown == locked) return;
            shown = locked;
            if (lockedView != null) lockedView.SetActive(locked);
            if (hideWhenLocked != null) hideWhenLocked.SetActive(!locked);
        }

        /// Chamado pelo botão transparente do cadeado.
        public void ShowReason()
        {
            if (popup == null || !Locked) return;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var title = pt ? namePt : nameEn;
            var text = pt ? "Desbloqueia na fase " + unlockLevel : "Unlocks at level " + unlockLevel;
            popup.Show(string.IsNullOrEmpty(title) ? text : title + "\n" + text);
        }
    }
}
