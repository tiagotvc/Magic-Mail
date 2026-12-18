// Em que fase cada peça especial é apresentada ("Novo item desbloqueado!"). Antes dessa fase ela não aparece no jogo: nem
// nas combinações, nem nos modificadores do pré-jogo, nem no bônus de fim de fase.
// A fase vem do catálogo de introduções (Resources/ElementIntros/ElementIntroCatalog): mudar a fase lá muda a regra aqui.
// Vale a fase que está sendo jogada. Peça sem entrada no catálogo, ou com a fase 0 (desligada), é sempre liberada.
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI.Boost;
using SweetSugar.Scripts.Items;

namespace RoyalAves.Meta
{
    public static class PowerUpUnlocks
    {
        /// Fase em que a peça é apresentada (0 = sempre liberada).
        public static int LevelOf(ItemsTypes type)
        {
            var resource = ResourceOf(type);
            if (resource == null) return 0;
            var catalog = ElementIntroCatalog.Instance;
            if (catalog != null)
            {
                foreach (var entry in catalog.entries)
                    if (entry != null && entry.iconResource == resource) return entry.level;
                return 0;
            }
            foreach (var entry in CampaignElementIntroductions.Entries)
                if (entry.resource == resource) return entry.level;
            return 0;
        }

        public static int LevelOf(BoostType type) => LevelOf(PieceOf(type));

        /// A peça já pode aparecer na fase que está aberta agora?
        public static bool IsUnlocked(ItemsTypes type)
        {
#if UNITY_EDITOR
            // tabuleiro de teste do editor: todas as peças liberadas
            if (RoyalAves.Gameplay.Playground.IsActive && RoyalAves.Gameplay.Playground.IsTestLevel) return true;
#endif
            return LevelManager.THIS == null || LevelManager.THIS.currentLevel >= LevelOf(type);
        }

        public static bool IsUnlocked(BoostType type) => IsUnlocked(PieceOf(type));

        /// O modificador pode ser usado na fase pedida? (pré-jogo e recompensas, antes de a fase abrir)
        public static bool IsUnlocked(BoostType type, int level) => level >= LevelOf(type);

        // Foguete deitado, em pé e o Cross-X são a mesma apresentação.
        static string ResourceOf(ItemsTypes type)
        {
            switch (type)
            {
                case ItemsTypes.HORIZONTAL_STRIPED:
                case ItemsTypes.VERTICAL_STRIPED:
                case ItemsTypes.CROSS_X: return "Items/HORIZONTAL_STRIPED";
                case ItemsTypes.PACKAGE: return "Items/PACKAGE";
                case ItemsTypes.MARMALADE: return "Items/MARMALADE";
                case ItemsTypes.MULTICOLOR: return "Items/MULTICOLOR";
                default: return null;
            }
        }

        static ItemsTypes PieceOf(BoostType type)
        {
            switch (type)
            {
                case BoostType.Stripes: return ItemsTypes.HORIZONTAL_STRIPED;
                case BoostType.Packages: return ItemsTypes.PACKAGE;
                case BoostType.Marmalade: return ItemsTypes.MARMALADE;
                case BoostType.MulticolorCandy: return ItemsTypes.MULTICOLOR;
                default: return ItemsTypes.NONE;
            }
        }
    }
}
