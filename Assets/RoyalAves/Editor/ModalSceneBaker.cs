// Grava as modais novas (pré-jogo, compra de power-up, mais vidas, vitória e derrota) dentro das janelas do motor no
// CanvasGlobal, para a cena mostrar a modal certa também com o jogo parado. O desenho antigo fica desligado (os
// objetos, botões e animações dele continuam lá: é por eles que a regra do jogo passa). Em jogo, os adaptadores usam
// a modal gravada. Antes de mexer, o CanvasGlobal original é copiado para Backups/CanvasGlobal-<data>/.
// Pode rodar de novo a qualquer momento: a modal gravada anterior é trocada pela atual.
using System.IO;
using System.Linq;
using RoyalAves.Meta;
using SweetSugar.Scripts.System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.EditorTools
{
    public static class ModalSceneBaker
    {
        const string PrefabPath = "Assets/SweetSugar/Prefabs/CanvasGlobal.prefab";
        const string ArtResources = "Assets/Royal Postman Art/Resources/";

        [MenuItem("Royal Aves/Modais/Gravar modais novas no CanvasGlobal")]
        public static void Bake()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Saia do Play antes de gravar as modais."); return; }
            Debug.Log(Run());
        }

        public static string Run()
        {
            var backup = Backup();
            var report = "";
            using (var scope = new PrefabUtility.EditPrefabContentsScope(PrefabPath))
            {
                var menus = scope.prefabContentsRoot.GetComponentInChildren<MenuReference>(true);
                if (menus == null) return "CanvasGlobal sem MenuReference: nada gravado.";
                report += Put<PreGameModalView>(menus.MenuPlay, PreGameModalView.ResourcePath, "PreGameModal", false, out _);
                report += Put<BoostShopModalView>(menus.BoostShop, BoostShopModalView.ResourcePath, "BoostShopModal", false, out _);
                var heart = menus.LiveShop == null ? null : menus.LiveShop.GetComponentsInChildren<Image>(true)
                    .Where(i => i.sprite != null && i.sprite.name.ToLowerInvariant().StartsWith("heart")).Select(i => i.sprite).FirstOrDefault();
                report += Put<BoostShopModalView>(menus.LiveShop, BoostShopModalView.ResourcePath, "LifeShopModal", false, out var lives);
                if (lives != null)
                {
                    // Só o que aparece com o jogo parado; em jogo o LifeShopModal preenche tudo.
                    if (lives.title != null) lives.title.text = "Mais vidas!";
                    if (lives.description != null) lives.description.text = "Faltam 12:50 para a próxima vida";
                    if (lives.icon != null && heart != null) lives.icon.sprite = heart;
                    if (lives.count != null) lives.count.gameObject.SetActive(false);
                }
                report += Put<LevelClearModalView>(menus.MenuComplete, LevelClearModalView.ResourcePath, "LevelClearModal", true, out _);
                report += Put<LevelClearModalView>(menus.MenuFailed, LevelClearModalView.FailedResourcePath, "LevelFailedModal", true, out _);
            }
            return "Modais gravadas no CanvasGlobal (backup em " + backup + "):" + report + HideSceneLeftovers();
        }

        static string Put<T>(GameObject menu, string resource, string name, bool renderers, out T view) where T : Component
        {
            view = null;
            if (menu == null) return "\n- " + name + ": janela do motor não encontrada";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtResources + resource + ".prefab");
            if (prefab == null || prefab.GetComponent<T>() == null) return "\n- " + name + ": prefab " + resource + " não encontrado";
            foreach (var previous in menu.transform.Cast<Transform>().Where(c => c.GetComponent<T>() != null).ToList())
                Object.DestroyImmediate(previous.gameObject);
            var hidden = 0;
            foreach (var graphic in menu.GetComponentsInChildren<Graphic>(true)) if (graphic.enabled) { graphic.enabled = false; hidden++; }
            if (renderers) foreach (var renderer in menu.GetComponentsInChildren<Renderer>(true)) if (renderer.enabled) { renderer.enabled = false; hidden++; }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, menu.transform);
            instance.name = name;
            instance.transform.SetAsLastSibling();
            foreach (var child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = menu.layer;
            view = instance.GetComponent<T>();
            return "\n- " + name + " em " + menu.name + " (" + hidden + " desenhos antigos desligados)";
        }

        // Peças do desenho antigo que só existem na cena aberta (não no CanvasGlobal): desliga também, e a cena fica
        // marcada como alterada para o usuário salvar.
        static string HideSceneLeftovers()
        {
            var report = "";
            foreach (var menus in UnityEngine.Resources.FindObjectsOfTypeAll<MenuReference>())
            {
                var scene = menus.gameObject.scene;
                if (!scene.IsValid() || !scene.isLoaded) continue;
                var hidden = 0;
                foreach (var menu in new[] { menus.MenuPlay, menus.BoostShop, menus.LiveShop, menus.MenuComplete, menus.MenuFailed })
                {
                    if (menu == null) continue;
                    var views = menu.transform.Cast<Transform>().Where(c => c.GetComponent<PreGameModalView>() != null
                        || c.GetComponent<BoostShopModalView>() != null || c.GetComponent<LevelClearModalView>() != null).ToList();
                    if (views.Count == 0) continue;
                    var end = menu == menus.MenuComplete || menu == menus.MenuFailed;
                    foreach (var graphic in menu.GetComponentsInChildren<Graphic>(true))
                        if (graphic.enabled && !views.Any(v => graphic.transform.IsChildOf(v))) { Undo.RecordObject(graphic, "Desligar desenho antigo"); graphic.enabled = false; hidden++; }
                    if (end) foreach (var renderer in menu.GetComponentsInChildren<Renderer>(true))
                        if (renderer.enabled && !views.Any(v => renderer.transform.IsChildOf(v))) { Undo.RecordObject(renderer, "Desligar desenho antigo"); renderer.enabled = false; hidden++; }
                }
                if (hidden > 0)
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                    report += "\n- cena " + scene.name + ": " + hidden + " peças antigas que só existiam na cena foram desligadas (salve a cena)";
                }
            }
            return report;
        }

        static string Backup()
        {
            var folder = "Backups/CanvasGlobal-" + System.DateTime.Now.ToString("yyyy-MM-dd");
            Directory.CreateDirectory(folder);
            var target = folder + "/CanvasGlobal.prefab";
            // Só a primeira cópia do dia vale: rodar de novo não pode trocar o original pelo já gravado.
            if (!File.Exists(target))
            {
                File.Copy(PrefabPath, target);
                File.Copy(PrefabPath + ".meta", target + ".meta");
            }
            return folder;
        }
    }
}
