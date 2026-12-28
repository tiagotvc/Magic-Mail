// Catálogo de emblemas de equipe: 11 símbolos em 4 cores cada (44 emblemas), cada um já montado com borda, miolo e símbolo.
// A borda depende da liga: Solar dourada, Lunar prateada. A arte vem de dois atlas em Resources/Emblems, gerados pelo
// script Tools/emblems/BuildEmblemAtlas.ps1 (a ordem aqui tem que ser a do script): índice = símbolo * 4 + cor.
//   símbolos: 0 raio, 1 fantasma, 2 sol, 3 lua, 4 losango, 5 espadas, 6 machados, 7 pistolas, 8 caveira, 9 pergaminho, 10 poção
//   cores:    0 amarelo, 1 rosa, 2 azul, 3 vermelho
// O índice é o que fica salvo em Guild.emblem.
using UnityEngine;

namespace RoyalAves.Meta
{
    public static class EmblemCatalog
    {
        public const int Symbols = 11, Colors = 4, Count = Symbols * Colors;
        public const int Columns = 4;

        const int AtlasColumns = 8, CellW = 197, CellH = 196;
        const string SolarPath = "Emblems/emblems-solar", LunarPath = "Emblems/emblems-lunar";

        static Texture2D solarAtlas, lunarAtlas;
        static readonly Sprite[] solarSprites = new Sprite[Count];
        static readonly Sprite[] lunarSprites = new Sprite[Count];
        static Sprite[] solarSheet, lunarSheet;

        public static int Wrap(int index) => ((index % Count) + Count) % Count;

        /// O emblema novo já traz a borda: esconde a moldura antiga da linha e faz a imagem ocupar o lugar dela.
        public static void UseInFrame(UnityEngine.UI.Image emblem, UnityEngine.UI.Image frame, bool hasEmblem)
        {
            if (frame == null || emblem == null || !hasEmblem) return;
            frame.enabled = false;
            var from = frame.rectTransform; var to = emblem.rectTransform;
            if (from.parent != to.parent) return;
            to.anchorMin = from.anchorMin; to.anchorMax = from.anchorMax; to.pivot = from.pivot;
            to.offsetMin = from.offsetMin; to.offsetMax = from.offsetMax;
        }

        /// Emblema pronto (com a borda da liga). Devolve null se o atlas não estiver no projeto.
        public static Sprite Get(int index, bool solar)
        {
            index = Wrap(index);
            var cache = solar ? solarSprites : lunarSprites;
            if (cache[index] != null) return cache[index];
            // Sprites cortados no importador (assets de verdade, que o prefab consegue guardar).
            var sheet = solar ? solarSheet : lunarSheet;
            if (sheet == null)
            {
                sheet = Resources.LoadAll<Sprite>(solar ? SolarPath : LunarPath);
                if (solar) solarSheet = sheet; else lunarSheet = sheet;
            }
            var wanted = (solar ? "emblem-solar-" : "emblem-lunar-") + index;
            foreach (var s in sheet) if (s != null && s.name == wanted) { cache[index] = s; return s; }
            // a lista guardada pode ser de antes de o atlas ser recortado de novo: recarrega uma vez
            sheet = Resources.LoadAll<Sprite>(solar ? SolarPath : LunarPath);
            if (solar) solarSheet = sheet; else lunarSheet = sheet;
            foreach (var s in sheet) if (s != null && s.name == wanted) { cache[index] = s; return s; }
            var atlas = solar ? solarAtlas : lunarAtlas;
            if (atlas == null)
            {
                atlas = Resources.Load<Texture2D>(solar ? SolarPath : LunarPath);
                if (atlas == null) return null;
                atlas.wrapMode = TextureWrapMode.Clamp;
                if (solar) solarAtlas = atlas; else lunarAtlas = atlas;
            }
            var column = index % AtlasColumns;
            var row = index / AtlasColumns;
            var rect = new Rect(column * CellW, atlas.height - (row + 1) * CellH, CellW, CellH);
            var sprite = Sprite.Create(atlas, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = (solar ? "emblem-solar-" : "emblem-lunar-") + index;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            cache[index] = sprite;
            return sprite;
        }
    }
}
