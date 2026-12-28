// Uma linha da lista de equipes (aba Procurar da tela de Teams): emblema, nome, capacidade e o botão "Info da Equipe".
// Equipe da liga Lunar usa a versão prata (card roxo, moldura do emblema, caixinha de capacidade e borda do botão
// prateadas); a liga Solar usa a dourada (card bege). Show() troca as artes conforme a liga.
using System;
using RoyalAves.Guilds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Team Row")]
    public class TeamRow : MonoBehaviour
    {
        [Serializable]
        public class Skin
        {
            public Sprite card;
            public Sprite emblemFrame;
            public Sprite capacityBox;
            public Sprite buttonBorder;
            public Color nameColor = Color.white;
            public Color capacityLabelColor = Color.white;
            public Color capacityColor = Color.white;
        }

        [SerializeField] Image card;
        [SerializeField] Image emblemFrame;
        [SerializeField] Image emblem;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text capacityLabel;
        [SerializeField] Image capacityBox;
        [SerializeField] TMP_Text capacityText;
        [SerializeField] Button infoButton;
        [SerializeField] Image infoBorder;
        [SerializeField] TMP_Text infoText;
        [Tooltip("Liga Lunar: card roxo com prata.")] [SerializeField] Skin silver;
        [Tooltip("Liga Solar: card bege com dourado.")] [SerializeField] Skin gold;

        public Guild Guild { get; private set; }
        public event Action<Guild> InfoRequested;

        void Awake()
        {
            if (infoButton != null) infoButton.onClick.AddListener(() => { if (Guild != null) InfoRequested?.Invoke(Guild); });
        }

        public void Show(Guild guild, bool golden, Sprite emblemSprite, bool pt)
        {
            Guild = guild;
            var skin = golden ? gold : silver;
            if (skin != null)
            {
                if (card != null && skin.card != null) card.sprite = skin.card;
                if (emblemFrame != null && skin.emblemFrame != null) emblemFrame.sprite = skin.emblemFrame;
                if (capacityBox != null && skin.capacityBox != null) capacityBox.sprite = skin.capacityBox;
                if (infoBorder != null && skin.buttonBorder != null) infoBorder.sprite = skin.buttonBorder;
                if (nameText != null) nameText.color = skin.nameColor;
                if (capacityLabel != null) capacityLabel.color = skin.capacityLabelColor;
                if (capacityText != null) capacityText.color = skin.capacityColor;
            }
            if (emblem != null)
            {
                emblem.sprite = emblemSprite;
                emblem.enabled = emblemSprite != null;
                EmblemCatalog.UseInFrame(emblem, emblemFrame, emblemSprite != null);
            }
            if (nameText != null) nameText.text = guild != null ? guild.name : "";
            if (capacityLabel != null) capacityLabel.text = pt ? "Membros" : "Members";
            if (capacityText != null) capacityText.text = guild != null ? $"{guild.members.Count}/{guild.capacity}" : "";
            if (infoText != null) infoText.text = pt ? "Ver Equipe" : "View Team";
        }
    }
}
