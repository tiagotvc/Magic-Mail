// Caixa roxa de 3 camadas: duas tábuas e a caixa (substitui a pilha de encomendas no bloco SolidBlock).
// Menu Royal Aves > Elementos > Caixa > Aplicar arte nova: importa os três desenhos de estado, garante
// que o prefab tem três camadas (cria as que faltam, remove as que sobram), troca os desenhos e atualiza o ícone do objetivo em todas as fases.
// Também roda sozinho quando existe o arquivo Logs/box-upgrade.request (usado para aplicar sem abrir o menu).
using System;
using System.IO;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class BoxBlockerTools
    {
        const string PrefabPath = "Assets/SweetSugar/Resources/Blocks/SolidBlock.prefab";
        const string ArtRoot = "Assets/RoyalAves/Art/Obstacles/CrateV2/";
        // Caixote novo, do mais fraco ao mais forte: inteiro, uma tábua, duas tábuas, tábuas presas com ferro.
        static readonly string[] States = { "caixote_2_inteiro", "caixote_3_uma_tabua", "caixote_4_duas_tabuas", "caixote_5_ferro" };
        const string RequestPath = "Logs/box-upgrade.request", ResultPath = "Logs/box-upgrade.result";
        // A caixa antiga ocupava 1,853 unidades de largura na casa; a nova tem 492 px de desenho numa tela de 544 px
        // (a sobra em volta é o brilho suave da borda).
        const float PixelsPerUnit = 546f / 1.853f; // o desenho novo ocupa a imagem inteira (546 px), sem sobra em volta
        /// Quanto da casa a imagem da caixa ocupa no jogo: 512 px na escala acima, vezes a escala da casa (0,42), sobre a
        /// largura da casa (0,82). O desenho em si (492 px) fica com 95% da casa; a imagem inteira (544 px), com 105%.
        public const float CellFill = 546f / PixelsPerUnit * 0.42f / 0.82f;
        static double nextPoll;

        [InitializeOnLoadMethod]
        static void Watch()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1d;
            if (!File.Exists(RequestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestPath);
            try { Apply(); }
            catch (Exception exception)
            {
                File.WriteAllText(ResultPath, "ERRO: " + exception);
                Debug.LogException(exception);
            }
        }

        static string StatePath(int state) => ArtRoot + States[state - 1] + ".png";

        [MenuItem("Royal Aves/Elementos/Caixa/Aplicar arte nova")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Pare o Play antes de aplicar a caixa nova.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var art = new Sprite[ParcelStackLayer.MaxLayers];
            for (var i = 0; i < art.Length; i++)
            {
                var path = StatePath(i + 1);
                if (!File.Exists(path)) throw new FileNotFoundException("Desenho de estado da caixa não encontrado.", path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
                art[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (art[i] == null) throw new InvalidOperationException("Não foi possível carregar o sprite " + path);
            }

            // material padrão de sprite do projeto (o da caixa antiga era de outro estilo e preso à textura antiga)
            var probe = new GameObject("probe") { hideFlags = HideFlags.HideAndDontSave };
            var plain = probe.AddComponent<SpriteRenderer>().sharedMaterial;
            UnityEngine.Object.DestroyImmediate(probe);

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            int added = 0, removed = 0;
            try
            {
                var layered = root.GetComponent<LayeredBlock>();
                if (layered == null || layered.layers == null || layered.layers.Length == 0) throw new InvalidOperationException("SolidBlock sem camadas.");
                var layers = layered.layers.ToList();
                while (layers.Count < ParcelStackLayer.MaxLayers)
                {
                    // camada nova: cópia da última (mesmo bloco, mesmos ajustes), logo depois dela
                    var last = layers[layers.Count - 1];
                    var clone = UnityEngine.Object.Instantiate(last.gameObject, last.transform.parent);
                    clone.name = last.gameObject.name;
                    clone.transform.SetSiblingIndex(last.transform.GetSiblingIndex() + 1);
                    layers.Add(clone.GetComponent<Square>());
                    added++;
                }
                while (layers.Count > ParcelStackLayer.MaxLayers)
                {
                    // camada que sobrou de uma versão com mais batidas
                    var extra = layers[layers.Count - 1];
                    layers.RemoveAt(layers.Count - 1);
                    if (extra != null) UnityEngine.Object.DestroyImmediate(extra.gameObject);
                    removed++;
                }
                layered.layers = layers.ToArray();
                for (var i = 0; i < layered.layers.Length; i++)
                {
                    var layer = layered.layers[i];
                    layer.canMoveIn = layer.canMoveOut = false;
                    layer.cannotBeDestroy = layer.undestroyable = false;
                    var marker = layer.GetComponent<ParcelStackLayer>() ?? layer.gameObject.AddComponent<ParcelStackLayer>();
                    marker.remainingLayers = i + 1;
                    marker.visualScale = Vector2.one;
                    marker.visualOffset = Vector2.zero;
                    var renderer = layer.GetComponent<SpriteRenderer>();
                    renderer.sprite = art[Mathf.Min(i, art.Length - 1)];
                    renderer.sharedMaterial = plain;
                    renderer.color = Color.white;
                    renderer.sortingOrder = i + 1;
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            ParcelStackTools.UpdateTargetArt(art);     // ícone do objetivo (a base) e as referências de todas as fases
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ResultPath, $"OK: caixa com {ParcelStackLayer.MaxLayers} camadas aplicada; {added} camada(s) nova(s) e {removed} removida(s) no prefab; objetivos atualizados.");
            Debug.Log("[Correio Mágico] Caixote novo aplicado: inteiro, uma tábua, duas tábuas e ferro (4 batidas).");
        }
    }
}
