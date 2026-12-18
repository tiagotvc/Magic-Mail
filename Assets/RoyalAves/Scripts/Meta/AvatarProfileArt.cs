using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class AvatarProfileArt : ScriptableObject
    {
        public Sprite profileCard, guildField, levelFlag;
        public Sprite statsCard, statsRibbon, statField, firstTryIcon;
        public Sprite editBase, nameBase, dialogRibbon, roundBorder, closeFace;
        public Sprite editFace, editIcon, saveBorder, saveFace, nameField;
        public Sprite[] tabs, activeTabs, portraits, frames;
        public Sprite optionFrame, selectedFrame;
        [Tooltip("Abas da modal v2: a selecionada tem a ponta redonda à esquerda, a outra à direita.")]
        public Sprite tabSelected, tabIdle;
        [Tooltip("Abas em 3 partes (Avatar | Nome | Moldura): a lateral tem a ponta redonda à esquerda (a da direita é espelhada). " +
                 "\"Pressed\" é a aba escolhida.")]
        public Sprite tabSide, tabSidePressed, tabMiddle, tabMiddlePressed;
        [Tooltip("Fundo de cada estilo na aba Nome (fatiado em 9).")]
        public Sprite nameOptionFrame;
        [SerializeField] Texture2D guildFlag, totalIcon, weeklyIcon, closeIcon, check;

        Sprite guildSprite, totalSprite, weeklySprite, closeSprite, checkSprite;

        public Sprite GuildFlag => FullSprite(guildFlag, ref guildSprite);
        public Sprite TotalIcon => FullSprite(totalIcon, ref totalSprite);
        public Sprite WeeklyIcon => FullSprite(weeklyIcon, ref weeklySprite);
        public Sprite CloseIcon => FullSprite(closeIcon, ref closeSprite);
        public Sprite Check => FullSprite(check, ref checkSprite);

        // These PNGs were imported as several slices. Compose the full texture for this UI.
        static Sprite FullSprite(Texture2D texture, ref Sprite sprite)
        {
            if (sprite == null && texture != null)
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f,
                    100f, 0, SpriteMeshType.FullRect);
            return sprite;
        }
    }
}
