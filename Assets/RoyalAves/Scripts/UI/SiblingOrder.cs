// Define a ordem de desenho dos filhos ao ligar o objeto.
// Serve para telas que são instância de prefab de terceiros (CanvasGlobal do motor): ali a ordem dos filhos não pode
// ser gravada na cena, então ela é aplicada aqui, sem mexer no prefab original.
using UnityEngine;

namespace RoyalAves.UI
{
    [ExecuteAlways] // também no editor, para a tela aparecer na ordem certa ao ser editada à mão
    [AddComponentMenu("Royal Aves/Ordem dos filhos")]
    public sealed class SiblingOrder : MonoBehaviour
    {
        [Tooltip("Filhos deste objeto na ordem de desenho: o primeiro fica atrás de todos.")]
        [SerializeField] private Transform[] ordered = new Transform[0];

        void OnEnable() { Apply(); }

        public void Apply()
        {
            var index = 0;
            foreach (var child in ordered)
            {
                if (child == null || child.parent != transform) continue;
                child.SetSiblingIndex(index++);
            }
        }
    }
}
