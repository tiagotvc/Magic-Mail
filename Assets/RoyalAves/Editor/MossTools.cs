// Musgo: monta a aparência (Resources/Effects/MossOverlay), o prefab do bloco (Resources/Blocks/23), registra o
// objetivo "Moss" no fim da lista de objetivos (sem mexer nos índices dos que já existem) e cria o tabuleiro de teste,
// jogado pelo Playground (não entra na campanha nem na contagem de fases).
// Pode rodar de novo: a aparência já ajustada à mão é mantida, só os campos vazios são preenchidos.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    [InitializeOnLoad]
    public static class MossTools
    {
        const string Menu = "Royal Aves/Elementos/Musgo/";
        const string Art = "Assets/RoyalAves/Art/Obstacles/Moss/";
        public const string LookPath = "Assets/RoyalAves/Resources/Effects/MossOverlay.asset";
        // O motor carrega o bloco por Resources "Blocks/<nome do tipo>"; o tipo do musgo ainda não tem nome (ver MossLayer.BlockType).
        public const string PrefabPath = "Assets/RoyalAves/Resources/Blocks/23.prefab";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/MossTestLayout.asset";
        // Fase 8x8 de onde vêm cores, fundo e pontuação do teste.
        const int TemplateLevel = 23;
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";

        // M = musgo, . = peça. Três soltos em diagonal (não podem se ligar), um bloco 2x2 e um bloco grande com buracos.
        static readonly string[] TestLayout =
        {
            "........",
            "M.M...MM",
            ".M....MM",
            "........",
            "MMMMMMMM",
            "MMM..MMM",
            "MMMMMMMM",
            "MM.MMMMM",
        };

        static MossTools()
        {
            // O teste troca o tabuleiro do Playground só enquanto roda; ao sair do Play volta o da janela.
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseString(Playground.OverrideLayoutKey);
                SessionState.EraseString(MossGrowth.EditorOverrideKey);
            };
        }

        [MenuItem(Menu + "Preparar musgo (prefab, objetivo e fase de teste)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare o musgo fora do Play Mode.");
            var icon = LoadSprite("moss-objective.png");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "moss-texture.png");
            var debris = new[] { LoadSprite("moss-debris-1.png"), LoadSprite("moss-debris-2.png"), LoadSprite("moss-debris-3.png") };
            if (icon == null || texture == null || debris.Any(d => d == null))
                throw new InvalidOperationException("Imagens do musgo ausentes em " + Art);

            var look = BuildLook(texture, debris);
            var prefab = BuildPrefab(icon, look);
            RegisterTarget(prefab, icon);
            BuildTestLayout();
            BuildGrowthConfig();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Musgo] Pronto: aparência em {LookPath}, prefab em {PrefabPath}, objetivo \"Moss\" e tabuleiro de teste em {TestLayoutPath}. " +
                      "Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        static Sprite LoadSprite(string file)
        {
            AssetDatabase.ImportAsset(Art + file, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Sprite>(Art + file);
        }

        static ConnectedOverlayData BuildLook(Texture2D texture, Sprite[] debris)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LookPath));
            var look = AssetDatabase.LoadAssetAtPath<ConnectedOverlayData>(LookPath);
            if (look == null)
            {
                look = ScriptableObject.CreateInstance<ConnectedOverlayData>();
                AssetDatabase.CreateAsset(look, LookPath);
            }
            if (look.texture == null) look.texture = texture;
            if (look.debris == null || look.debris.Length == 0) look.debris = debris;
            EditorUtility.SetDirty(look);
            return look;
        }

        static GameObject BuildPrefab(Sprite icon, ConnectedOverlayData look)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = new GameObject(Path.GetFileNameWithoutExtension(PrefabPath)) { layer = 10 };
            try
            {
                // O sprite não é desenhado no jogo (MossLayer desliga): serve para o objetivo e para o editor de fases.
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = icon;
                renderer.sortingOrder = look.sortingOrder;
                var square = root.AddComponent<Square>();
                square.type = MossLayer.BlockType;
                square.canMoveIn = false;
                square.canMoveOut = false;
                square.aboveItem = false;
                // O motor não remove esta camada sozinho: quem remove é o MossLayer (ver o comentário lá).
                square.cannotBeDestroy = true;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                root.AddComponent<BindLayer>().order = 7;
                root.AddComponent<MossLayer>().OverlayData = look;
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void RegisterTarget(GameObject prefab, Sprite icon)
        {
            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            var target = config.targets.FirstOrDefault(t => t.name == "Moss");
            if (target == null)
            {
                // Sempre no fim: as fases guardam o objetivo pelo índice.
                target = new TargetContainer { name = "Moss", localization =
                    JsonUtility.FromJson<LocalizationIndexFolder>(JsonUtility.ToJson(config.targets.First(t => t.name == "SolidBlock").localization)) };
                config.targets.Add(target);
            }
            target.collectAction = CollectingTypes.Destroy;
            target.localization.description.index = -1;
            target.localization.description.text = "Remova o musgo";
            target.localization.failed.index = -1;
            target.localization.failed.text = "Ainda há musgo";
            target.setCount = SetCount.FromLevel;
            target.prefabs = new List<GameObject> { prefab };
            var list = new SpriteList();
            list.Add(new SpriteObject { icon = icon, uiSprite = true });
            target.defaultSprites = new SprArrays();
            target.defaultSprites.Add(new SprArray { sprites = list });
            EditorUtility.SetDirty(config);
        }


        // Tabuleiro de teste: mesmo formato do tabuleiro da janela do Playground, num asset separado (o da janela não é tocado).
        static void BuildTestLayout()
        {
            var source = LoadingManager.LoadlLevel(TemplateLevel, "Levels/Level_");
            if (source == null) throw new InvalidOperationException("Fase modelo ausente: " + TemplateLevel);
            var data = Playground.Clone(source);
            data.fields = data.fields.Take(1).ToList();
            data.currentSublevelIndex = data.selectedTutorial = 0;
            var field = data.fields[0];
            int rows = TestLayout.Length, cols = TestLayout[0].Length;
            if (field.maxRows != rows || field.maxCols != cols)
                throw new InvalidOperationException($"A fase modelo precisa ser {cols}x{rows}.");

            for (var row = 0; row < rows; row++)
            for (var col = 0; col < cols; col++)
            {
                var cell = field.levelSquares[row * cols + col];
                var covered = TestLayout[row][col] == 'M';
                cell.position = new Vector2Int(col, row);
                cell.blocks.Clear();
                cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
                if (covered) cell.blocks.Add(new SquareTypeLayer { squareType = MossLayer.BlockType });
                cell.block = covered ? MossLayer.BlockType : SquareTypes.EmptySquare;
                cell.blockLayer = 1;
                cell.obstacle = SquareTypes.NONE;
                cell.spawners.Clear();
                cell.item = new ItemForEditor();
                // Entrada de peças: casa com peça cuja casa de cima não tem peça (mesma regra das fases da campanha).
                cell.enterSquare = !covered && (row == 0 || TestLayout[row - 1][col] == 'M');
            }
            field.frankingMachines.Clear();
            // Um foguete vertical e uma dinamite já no tabuleiro, para testar power-up acertando o musgo.
            Special(field, cols, 4, 3, ItemsTypes.VERTICAL_STRIPED);
            Special(field, cols, 1, 3, ItemsTypes.PACKAGE);
            field.layers = field.levelSquares.Where(cell => cell != null).Max(cell => cell.blocks.Count);

            Directory.CreateDirectory(Path.GetDirectoryName(TestLayoutPath));
            var layout = AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(TestLayoutPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<PlaygroundLayout>();
                AssetDatabase.CreateAsset(layout, TestLayoutPath);
            }
            layout.levelData = data;
            layout.baseLevel = TemplateLevel;
            layout.moves = 40;
            // Com fim de partida: dá para conferir se o objetivo fecha quando o último musgo sai.
            layout.noEnd = false;
            EditorUtility.SetDirty(layout);
        }

        static void Special(FieldData field, int cols, int col, int row, ItemsTypes type) =>
            field.levelSquares[row * cols + col].item = new ItemForEditor
                { Item = Resources.Load<GameObject>("Items/" + type), ItemType = type, Color = 0 };

        // Em quais fases o musgo cresce. Nasce com tudo desligado: o musgo fica parado até alguém ligar aqui.
        static void BuildGrowthConfig()
        {
            var path = "Assets/RoyalAves/Resources/" + MossGrowthConfig.ResourcePath + ".asset";
            if (AssetDatabase.LoadAssetAtPath<MossGrowthConfig>(path) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MossGrowthConfig>(), path);
        }

        [MenuItem(Menu + "Jogar fase de teste (musgo parado)")]
        public static void PlayTestStill() => PlayTestLevel(false);

        [MenuItem(Menu + "Jogar fase de teste (musgo crescendo)")]
        public static void PlayTestGrowing() => PlayTestLevel(true);

        static void PlayTestLevel(bool growing)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Saia do Play antes.");
            if (AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(TestLayoutPath) == null)
                throw new InvalidOperationException("Rode antes: " + Menu + "Preparar musgo (prefab, objetivo e fase de teste).");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // O mesmo caminho do botão Jogar da janela do Playground, com o tabuleiro de teste no lugar do da janela.
            SessionState.SetString(Playground.OverrideLayoutKey, TestLayoutPath);
            SessionState.SetString(MossGrowth.EditorOverrideKey, growing ? "on" : "off");
            SessionState.SetBool(Playground.EnabledKey, true);
            SessionState.SetBool(Playground.StartKey, true);
            Playground.tool = Playground.Tool.Jogar;
            EditorSceneManager.OpenScene(GameScene);
            EditorApplication.isPlaying = true;
        }
    }
}
