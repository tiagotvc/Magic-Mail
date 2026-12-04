// A tela "Daily Bonus" do motor não faz parte da v1. Este componente a mantém fechada sem mexer no motor nem na cena.
// Como o jogador não toca no botão dela, nenhuma moeda é creditada e o contador de dias não avança.
// Para trazer a tela de volta, mude Enabled para true (ou apague este arquivo).
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class DailyBonusOff : MonoBehaviour
    {
        static readonly bool Enabled = false; // a tela de bônus diário existe nesta versão?

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Enabled) return;
            var holder = new GameObject("DailyBonusOff") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(holder);
            holder.AddComponent<DailyBonusOff>();
        }

        // LateUpdate: o motor abre a tela no Start (ou quando a hora do servidor chega), antes do quadro ser desenhado.
        void LateUpdate()
        {
            var game = InitScript.Instance;
            if (game == null) return;
            var menu = game.DailyMenu;
            if (menu != null && menu.activeSelf) menu.SetActive(false);
        }
    }
}
