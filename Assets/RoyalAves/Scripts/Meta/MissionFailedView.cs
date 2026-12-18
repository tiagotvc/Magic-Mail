// Peças próprias da modal de missão falha (prefab Resources/UI/MissionFailedModal). A janela é a da fase difícil da modal
// pré-jogo, sem as caveiras: o resto das peças fica no PreGameModalView do mesmo prefab. Quem liga é o MissionFailedModal.
// O prefab é montado por Royal Magic > Modal de missão falha > Montar prefab (MissionFailedModalBuilder).
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class MissionFailedView : MonoBehaviour
    {
        public const string ResourcePath = "UI/MissionFailedModal";

        public PreGameModalView window;
        [Tooltip("Marca do objetivo que não foi alcançado; é copiada por cima de cada ícone.")] public Image missedMark;
        [Tooltip("Marca do objetivo alcançado.")] public Image doneMark;
        [Tooltip("Botão azul: assistir um anúncio e ganhar o modificador da bolinha.")] public Button free;
        public CanvasGroup freeGroup;
        public TMP_Text freeLabel;
        [Tooltip("Bolinha no canto do botão azul, com o modificador da vez.")] public RectTransform badge;
        public Image badgeIcon;
    }
}
