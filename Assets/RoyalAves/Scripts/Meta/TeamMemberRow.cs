// Uma linha de membro na ficha da equipe (TeamInfoScreen): medalha com a posição, avatar, nível, nome, "Líder" e as
// ajudas (vidas doadas). O pattern de coroas é uma imagem separada do card porque no futuro o jogador vai poder trocar
// por outro (até um gif animado). As cores e artes vêm da liga (TeamInfoScreen.Skin): Lunar roxa, Solar dourada.
using RoyalAves.Guilds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Team Member Row")]
    public class TeamMemberRow : MonoBehaviour
    {
        [SerializeField] Image card;
        [SerializeField] Image pattern;
        [SerializeField] Image left;
        [SerializeField] Image medal;
        [SerializeField] TMP_Text rankText;
        [SerializeField] Image avatarBox;
        [SerializeField] Image avatar;
        [SerializeField] TMP_Text levelLabel;
        [SerializeField] TMP_Text levelValue;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text leaderText;
        [SerializeField] Image helpsBox;
        [SerializeField] TMP_Text helpsLabel;
        [SerializeField] TMP_Text helpsValue;
        [SerializeField] Sprite medalGold;
        [SerializeField] Sprite medalSilver;
        [SerializeField] Sprite medalBronze;

        public GuildMember Member { get; private set; }

        public void Show(GuildMember member, int rank, TeamInfoScreen.Skin skin, Sprite portrait, bool pt)
        {
            Member = member;
            if (skin != null)
            {
                Sprite(card, skin.memberCard);
                Sprite(pattern, skin.pattern);
                Sprite(left, skin.memberLeft);
                Sprite(avatarBox, skin.avatarBox);
                Sprite(helpsBox, skin.helpsBox);
                Style(levelLabel, skin.levelLabel, skin.darkShadowMaterial);
                Style(levelValue, Color.white, skin.memberShadowMaterial);
                Style(nameText, skin.memberName, null);
                Style(leaderText, skin.leader, null);
                Style(helpsLabel, Color.white, skin.memberShadowMaterial);
                Style(helpsValue, skin.helpsValue, skin.darkShadowMaterial);
                Style(rankText, Color.white, skin.darkShadowMaterial);
            }
            if (medal != null)
            {
                medal.gameObject.SetActive(rank <= 3);      // só os três primeiros têm medalha
                var sprite = rank <= 1 ? medalGold : rank == 2 ? medalSilver : medalBronze;
                if (sprite != null) medal.sprite = sprite;
            }
            if (rankText != null) rankText.text = rank.ToString();
            var frame = Frame(member != null ? member.frame : 0);      // moldura escolhida no perfil
            if (avatarBox != null && frame != null) avatarBox.sprite = frame;
            if (avatar != null)
            {
                avatar.sprite = portrait;
                avatar.enabled = portrait != null;
            }
            if (levelLabel != null) levelLabel.text = pt ? "Nível" : "Level";
            if (levelValue != null) levelValue.text = member != null ? member.level.ToString() : "";
            if (nameText != null) nameText.text = member != null ? member.name : "";
            if (leaderText != null)
            {
                var role = member != null ? member.role : GuildRole.Member;
                leaderText.text = role == GuildRole.Leader ? (pt ? "Líder" : "Leader") : role == GuildRole.CoLeader ? (pt ? "Vice-líder" : "Co-leader") : "";
            }
            if (helpsLabel != null) helpsLabel.text = pt ? "Ajudas" : "Helps";
            if (helpsValue != null) helpsValue.text = member != null ? member.totalHelps.ToString() : "";
        }

        static bool artLooked; static AvatarProfileArt art;

        static Sprite Frame(int index)
        {
            if (!artLooked) { artLooked = true; art = Resources.Load<AvatarProfileArt>("UI/AvatarProfileArt"); }
            if (art == null || art.frames == null || art.frames.Length == 0) return null;
            return art.frames[index >= 0 && index < art.frames.Length ? index : 0];
        }

        static void Sprite(Image image, Sprite sprite) { if (image != null && sprite != null) image.sprite = sprite; }

        static void Style(TMP_Text text, Color color, Material material)
        {
            if (text == null) return;
            text.color = color;
            if (material != null) text.fontSharedMaterial = material;
        }
    }
}
