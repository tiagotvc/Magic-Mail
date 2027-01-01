// Garante que a fase tenha as peças que abrem os caixotes coloridos e os armários de poções dela. Mantém a quantidade de
// peças diferentes da fase (a dificuldade): troca uma peça que nenhum bloqueador pede pela que falta. Só aumenta a
// quantidade quando as cores pedidas não cabem (cinco cores de caixote = as cinco peças básicas).
// Roda sozinho ao salvar uma fase no Editor de fases e, para a campanha toda, pelo menu.
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Level;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class ColorBlockerPalette
    {
        static readonly string[] Names = { "caldeirão", "moeda", "diamante rosa", "escudo", "poção verde", "pena", "tinta" };

        static SortedColors Needed(LevelData data)
        {
            var needed = new SortedColors();
            foreach (var block in data.fields.SelectMany(f => f.levelSquares).Where(c => c != null).SelectMany(c => c.blocks))
                for (var kind = 0; kind < PotionShelfLayer.PieceColor.Length; kind++)
                    if (block.squareType == ColorCrateLayer.TypeOf(kind) || block.squareType == PotionShelfLayer.TypeOf(kind)) needed.Add(PotionShelfLayer.PieceColor[kind]);
            return needed;
        }

        sealed class SortedColors : HashSet<int> { }

        /// Corrige a fase em memória. Devolve o que mudou, ou nulo se já estava certa.
        public static string Ensure(LevelData data)
        {
            var needed = Needed(data);
            var colors = data.GetPieceColors().ToList();
            var missing = needed.Where(c => !colors.Contains(c)).OrderBy(c => c).ToList();
            if (missing.Count == 0) return null;
            var notes = new List<string>();
            foreach (var color in missing)
            {
                // não tira uma peça pintada no tabuleiro
                var painted = new HashSet<int>(data.fields.SelectMany(f => f.levelSquares).Where(c => c != null && c.item != null && c.item.Item != null).Select(c => c.item.Color));
                var spare = colors.Where(c => !needed.Contains(c) && !painted.Contains(c)).DefaultIfEmpty(-1).Max();
                if (spare >= 0) { colors[colors.IndexOf(spare)] = color; notes.Add(Names[spare] + " deu lugar a " + Names[color]); }
                else { colors.Add(color); notes.Add("entrou " + Names[color]); }
            }
            colors.Sort();
            data.pieceColors = colors;
            data.colorLimit = colors.Count;
            return "Peças: " + string.Join(", ", notes) + ".";
        }

        [MenuItem("Royal Magic/Fases/Conferir peças dos caixotes coloridos")]
        public static void FixCampaign()
        {
            var changed = 0;
            foreach (var path in AssetDatabase.FindAssets("t:LevelContainer", new[] { "Assets/SweetSugar/Resources/Levels" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var container = AssetDatabase.LoadAssetAtPath<LevelContainer>(path);
                if (container == null || container.levelData == null) continue;
                var note = Ensure(container.levelData);
                if (note == null) continue;
                changed++;
                EditorUtility.SetDirty(container);
                AssetDatabase.SaveAssetIfDirty(container);
                Debug.Log("[Caixotes coloridos] " + System.IO.Path.GetFileNameWithoutExtension(path) + ": " + note, container);
            }
            Debug.Log("[Caixotes coloridos] Fases ajustadas: " + changed);
        }
    }
}
