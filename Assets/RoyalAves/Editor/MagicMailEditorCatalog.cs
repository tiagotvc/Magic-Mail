using System.Linq;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    // Authoring choices only. Never delete/reindex serialized engine enums or target records.
    // Mecânicas aposentadas (escaninho, franqueadora, bolsa do carteiro, pedra rúnica, poções 2x2, sinalizador, tinteiro,
    // gelo e fita) saíram das listas de escolha; fases antigas que as usam continuam como estão.
    public static class MagicMailEditorCatalog
    {
        public static readonly SquareTypes[] Blocks={SquareTypes.EmptySquare,SquareTypes.SolidBlock,
            SquareTypes.SugarSquare,RoyalAves.Gameplay.RuneLayer.BlockType,RoyalAves.Gameplay.FoliageLayer.BlockType,RoyalAves.Gameplay.MossLayer.BlockType,RoyalAves.Gameplay.BushLayer.BlockType,RoyalAves.Gameplay.BambooLayer.BlockType,RoyalAves.Gameplay.VaseLayer.BlockType,RoyalAves.Gameplay.HiveLayer.BlockType,RoyalAves.Gameplay.PotionShelfLayer.TypeOf(0),RoyalAves.Gameplay.PotionShelfLayer.TypeOf(1),RoyalAves.Gameplay.PotionShelfLayer.TypeOf(2),RoyalAves.Gameplay.PotionShelfLayer.TypeOf(3),RoyalAves.Gameplay.PotionShelfLayer.TypeOf(4),RoyalAves.Gameplay.ColorCrateLayer.TypeOf(0),RoyalAves.Gameplay.ColorCrateLayer.TypeOf(1),RoyalAves.Gameplay.ColorCrateLayer.TypeOf(2),RoyalAves.Gameplay.ColorCrateLayer.TypeOf(3),RoyalAves.Gameplay.ColorCrateLayer.TypeOf(4)};
        public static readonly Spawners[] Generators={Spawners.None,Spawners.HORIZONTAL_STRIPED,
            Spawners.VERTICAL_STRIPED,Spawners.MARMALADE,Spawners.MULTICOLOR};
        static readonly string[] Targets={"CollectItems","SugarSquare","SolidBlock","Stars",
            "FlyingLetters","Foliage","Moss","Vases","Bushes","Bamboo","Bees","Potions","ColorCrates","Runes"};
        public static bool IsBlock(SquareTypes type)=>Blocks.Contains(type);
        public static bool IsTarget(string name)=>Targets.Contains(name);
        public static string ItemResource(ItemsTypes type)
        {
            switch(type)
            {
                case ItemsTypes.NONE:return "Item";
                case ItemsTypes.HORIZONTAL_STRIPED:return "HORIZONTAL_STRIPED";
                case ItemsTypes.VERTICAL_STRIPED:return "VERTICAL_STRIPED";
                case ItemsTypes.PACKAGE:return "PACKAGE";
                case ItemsTypes.MARMALADE:return "MARMALADE";
                case ItemsTypes.MULTICOLOR:return "MULTICOLOR";
                case ItemsTypes.FLYING_LETTER:return "FLYING_LETTER";
                default:return null;
            }
        }
        public static bool IsItem(ItemsTypes type)=>ItemResource(type)!=null;
        public static bool IsItemPrefab(GameObject prefab,ItemsTypes type)=>ItemResource(type)!=null &&
            prefab!=null && prefab==Resources.Load<GameObject>("Items/"+ItemResource(type));
        public static string ItemLabel(ItemsTypes type)
        {
            switch(type)
            {
                case ItemsTypes.NONE:return "Peça normal";
                case ItemsTypes.HORIZONTAL_STRIPED:return "Foguete horizontal";
                case ItemsTypes.VERTICAL_STRIPED:return "Foguete vertical";
                case ItemsTypes.PACKAGE:return "Dinamite";
                case ItemsTypes.MARMALADE:return "Fogos de artifício";
                case ItemsTypes.MULTICOLOR:return "Poção de cores";
                case ItemsTypes.FLYING_LETTER:return "Ovo mágico";
                default:return type+" (legado)";
            }
        }
        public static string BlockLabel(SquareTypes type)
        {
            switch(type)
            {
                case SquareTypes.EmptySquare:return "Chão normal";
                case SquareTypes.SolidBlock:return "Caixa de madeira";
                case SquareTypes.SugarSquare:return "Grama";
                case RoyalAves.Gameplay.FoliageLayer.BlockType:return "Folhagem (esconde a peça, dá para combinar por trás, 1 golpe)";
                case RoyalAves.Gameplay.MossLayer.BlockType:return "Slime mágico (cobre a peça)";
                case RoyalAves.Gameplay.BushLayer.BlockType:return "Arbusto (2×2, 5 golpes, espalha grama)";
                case RoyalAves.Gameplay.RuneLayer.BlockType:return "Runa (só power-up quebra)";
                case RoyalAves.Gameplay.VaseLayer.BlockType:return "Vaso (2 golpes: racha e quebra)";
                case (SquareTypes)33:return "Caixote vermelho (até 4 camadas, só pela cor ou power-up)";
                case (SquareTypes)34:return "Caixote amarelo (cor)";
                case (SquareTypes)35:return "Caixote verde (cor)";
                case (SquareTypes)36:return "Caixote azul (cor)";
                case (SquareTypes)37:return "Caixote roxo (cor)";
                case (SquareTypes)28:return "Armário de poções vermelhas (2×2, 3 camadas, só pela cor ou power-up)";
                case (SquareTypes)29:return "Armário de poções amarelas (2×2)";
                case (SquareTypes)30:return "Armário de poções verdes (2×2)";
                case (SquareTypes)31:return "Armário de poções azuis (2×2)";
                case (SquareTypes)32:return "Armário de poções roxas (2×2)";
                case RoyalAves.Gameplay.HiveLayer.BlockType:return "Colmeia (gerador: cada golpe solta uma abelha, não sai)";
                case RoyalAves.Gameplay.BambooLayer.BlockType:return "Bambu (coluna: fileira de casas, a da direita é a máquina)";
                case SquareTypes.MailCubby:return "Escaninho (2×2)";
                case SquareTypes.FrankingMachine:return "Franqueadora";
                case SquareTypes.RoutePotions:return "Po\u00e7\u00f5es (2\u00d72)";
                case SquareTypes.BagOpenings:return "Bolsa do carteiro";
                case SquareTypes.SortingSignals:return "Sinalizador de triagem";
                case SquareTypes.PostalTape:return "Fita postal";
                case SquareTypes.IceBlock:return "Gelo";
                case SquareTypes.EnchantedStone:return "Pedra rúnica";
                case SquareTypes.Inkwell:return "Tinteiro";
                case SquareTypes.Safe:return "Cofre (2×2)";
                default:return type+" (legado)";
            }
        }
        // Keep a loaded legacy value as its own option; opening a level must not convert it.
        public static int[] TargetChoices(TargetEditorScriptable config,int current=-1)=>
            Enumerable.Range(0,config.targets.Count).Where(i=>i==current || IsTarget(config.targets[i].name)).ToArray();
        public static Spawners DrawGenerator(Spawners current)
        {
            var choices=Generators.Contains(current)?Generators:Generators.Concat(new[]{current}).ToArray();
            string Label(Spawners value)=>value==Spawners.None?"Nenhum":value==Spawners.HORIZONTAL_STRIPED?"Foguete horizontal":
                value==Spawners.VERTICAL_STRIPED?"Foguete vertical":value==Spawners.MARMALADE?"Fogos de artifício":
                value==Spawners.MULTICOLOR?"Poção de cores":value+" (legado)";
            return (Spawners)EditorGUILayout.IntPopup((int)current,choices.Select(Label).ToArray(),choices.Select(v=>(int)v).ToArray(),GUILayout.Width(250));
        }
        public static bool HasLegacyTimer(LevelData data)=>data.fields.Any(f=>f.levelSquares.Any(b=>b.item?.ItemType==ItemsTypes.TimeBomb ||
            b.spawners.Any(s=>s.SpawnersType==Spawners.TimeBomb || s.SpawnersType_2==Spawners.TimeBomb)));
        public static bool HasLegacyIngredients(LevelData data)=>data.SpawnerExits || data.generateIngredientOnlyFromSpawner ||
            data.fields.Any(f=>f.levelSquares.Any(b=>b.item?.ItemType==ItemsTypes.INGREDIENT ||
                b.spawners.Any(s=>s.SpawnersType==Spawners.Ingredient || s.SpawnersType_2==Spawners.Ingredient)));
    }
}
