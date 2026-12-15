// Catálogo das telas "Novo item desbloqueado!": uma entrada por elemento introduzido numa fase. Cada entrada guarda a
// fase em que aparece, a imagem com o nome do elemento (uma por idioma) e o texto do retângulo (português e inglês).
//
// Edite pelo menu Royal Aves > Introdução de elemento > Editor (ou pelo botão no editor de fases). O asset fica em
// Resources/ElementIntros/ElementIntroCatalog.asset; a tela em si é o prefab Resources/UI/ElementIntroScreen.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Meta
{
    [CreateAssetMenu(fileName = "ElementIntroCatalog", menuName = "Royal Aves/Catálogo de introduções de elemento")]
    public sealed class ElementIntroCatalog : ScriptableObject
    {
        public const string ResourcePath = "ElementIntros/ElementIntroCatalog";

        [Serializable]
        public class Entry
        {
            [Tooltip("Identificador legível (ex.: grama, helice).")] public string id;
            [Tooltip("Fase em que a tela aparece (0 = desligada).")] public int level = 1;
            [Tooltip("Prefab em Resources de onde sai o ícone (ex.: Blocks/SugarSquare). Vazio se usar a imagem abaixo.")]
            public string iconResource;
            [Tooltip("Imagem do elemento; se vazia, usa a do prefab acima.")] public Sprite iconOverride;

            [Header("Nome do elemento (imagem por idioma)")]
            public Sprite nameSpritePt;
            public Sprite nameSpriteEn;
            [Tooltip("Mostrado como texto enquanto não houver imagem de nome.")] public string titlePt;
            public string titleEn;

            [Header("Texto do retângulo (use <hl>palavra</hl> para destacar)")]
            [TextArea(2, 4)] public string instructionPt;
            [TextArea(2, 4)] public string instructionEn;

            [Header("Dica animada no tabuleiro (como destruir o obstáculo)")]
            [Tooltip("Auto: escolhe pelo tipo do obstáculo. MatchBeside: combinação ao lado dele. MatchOver: combinação em cima dele. Off: sem dica.")]
            public HintKind hintKind = HintKind.Auto;
            [Tooltip("Texto da faixa da dica. Vazio = texto padrão com o nome do elemento. Use <hl>palavra</hl> para destacar.")]
            [TextArea(2, 3)] public string hintPt;
            [TextArea(2, 3)] public string hintEn;

            public string DisplayName => string.IsNullOrEmpty(titlePt) ? id : titlePt;
        }

        public enum HintKind { Auto, MatchBeside, MatchOver, Off }

        // Obstáculos que ficam por baixo ou em volta da peça: a combinação é feita em cima deles.
        static readonly string[] OverBlocks = { "SugarSquare", "IceBlock", "PostalTape", "JellyBlock" };
        // Obstáculos que combinações comuns não quebram: não há jogada simples para mostrar.
        static readonly string[] PowerUpOnlyBlocks = { "EnchantedStone", "Safe" };

        /// O tipo de bloco da entrada ("Blocks/SolidBlock" → SolidBlock). false = a entrada não é de um obstáculo.
        public static bool TryGetBlockType(Entry entry, out SweetSugar.Scripts.Blocks.SquareTypes type)
        {
            type = SweetSugar.Scripts.Blocks.SquareTypes.NONE;
            if (entry == null || string.IsNullOrEmpty(entry.iconResource) || !entry.iconResource.StartsWith("Blocks/")) return false;
            return Enum.TryParse(entry.iconResource.Substring("Blocks/".Length), out type);
        }

        public static HintKind ResolveHintKind(Entry entry)
        {
            if (entry == null) return HintKind.Off;
            if (entry.hintKind != HintKind.Auto) return entry.hintKind;
            if (!TryGetBlockType(entry, out var type)) return HintKind.Off;          // power-ups e afins: sem dica de jogada
            var name = type.ToString();
            if (Array.IndexOf(PowerUpOnlyBlocks, name) >= 0) return HintKind.Off;
            return Array.IndexOf(OverBlocks, name) >= 0 ? HintKind.MatchOver : HintKind.MatchBeside;
        }

        /// Texto da faixa da dica no idioma pedido: o escrito na entrada ou, se vazio, o padrão com o nome do elemento.
        public static string HintText(Entry entry, GameLanguage language)
        {
            if (entry == null) return "";
            var english = language != GameLanguage.Portuguese;
            var written = english ? entry.hintEn : entry.hintPt;
            if (!string.IsNullOrWhiteSpace(written)) return written;
            var name = (english ? entry.titleEn : entry.titlePt) ?? "";
            if (string.IsNullOrWhiteSpace(name)) name = entry.titlePt ?? entry.id ?? "";
            name = name.Trim().TrimEnd('!').ToUpperInvariant();
            var over = ResolveHintKind(entry) == HintKind.MatchOver;
            if (english) return over ? $"Make a match on top of <hl>{name}</hl> to remove it!" : $"Make a match next to <hl>{name}</hl> to break it!";
            return over ? $"Faça uma combinação em cima: <hl>{name}</hl> some!" : $"Faça uma combinação ao lado para quebrar: <hl>{name}</hl>!";
        }

        public List<Entry> entries = new List<Entry>();

        static ElementIntroCatalog instance;
        public static ElementIntroCatalog Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<ElementIntroCatalog>(ResourcePath);
                return instance;
            }
        }

        public static Entry FindByLevel(int level)
        {
            var catalog = Instance;
            return catalog == null ? null : catalog.entries.Find(e => e != null && e.level == level && level > 0);
        }

        /// A entrada da fase, só se a fase tiver mesmo o elemento. A campanha foi refeita e alguns números do catálogo
        /// ficaram velhos (ex.: gelo na 31, que hoje é de folhagem): sem esta checagem a tela apresentava algo que não está lá.
        public static Entry FindFor(SweetSugar.Scripts.Level.LevelData data)
        {
            if (data == null) return null;
            var entry = FindByLevel(data.levelNum);
            if (entry == null || !TryGetBlockType(entry, out var type)) return entry;     // power-ups e afins: não dependem do tabuleiro
            return Contains(data, type) ? entry : null;
        }

        static bool Contains(SweetSugar.Scripts.Level.LevelData data, SweetSugar.Scripts.Blocks.SquareTypes type)
        {
            if (data.fields == null) return false;
            foreach (var field in data.fields)
            {
                if (field?.levelSquares == null) continue;
                foreach (var square in field.levelSquares)
                {
                    if (square == null) continue;
                    if (square.block == type || square.obstacle == type) return true;
                    if (square.blocks != null) foreach (var layer in square.blocks) if (layer.squareType == type) return true;
                }
            }
            return false;
        }
    }
}
