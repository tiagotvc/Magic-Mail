// As modais novas ficam gravadas dentro das janelas do motor no CanvasGlobal (Royal Aves > Modais > Gravar modais
// novas no CanvasGlobal), para a cena mostrar a modal certa também com o jogo parado. Em jogo, os adaptadores
// (PreGameModal, BoostShopModal, LifeShopModal, LevelClearModal) usam a modal gravada em vez de criar outra;
// este arquivo separa o que é da janela antiga do que é da modal gravada.
using System.Linq;
using UnityEngine;

namespace RoyalAves.Meta
{
    static class BakedModal
    {
        /// A modal nova já gravada como filha direta da janela do motor, ou null.
        public static T In<T>(Component host) where T : Component
        {
            foreach (Transform child in host.transform)
            {
                var view = child.GetComponent<T>();
                if (view != null) return view;
            }
            return null;
        }

        /// Componentes da janela antiga, sem contar os da modal gravada.
        public static T[] Old<T>(Component host, Component baked) where T : Component
        {
            var all = host.GetComponentsInChildren<T>(true);
            return baked == null ? all : all.Where(c => !c.transform.IsChildOf(baked.transform)).ToArray();
        }
    }
}
