// Modo de edição manual da modal de vitória (MenuComplete da cena de gameplay).
// As estrelas douradas só ligam durante o jogo e a ordem de desenho só é aplicada ao abrir, então na cena a modal
// aparece incompleta. O menu abaixo mostra a modal como no jogo (três estrelas, ordem certa) e a seleciona; aí é só
// arrastar no Scene view e salvar. Ao salvar a cena ou dar Play, as estrelas voltam a ficar desligadas sozinhas.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoyalAves.EditorTools
{
    [InitializeOnLoad]
    public static class VictoryModalEditMode
    {
        const string MenuPath = "Royal Aves/Telas/Editar modal de vitória";
        const string StateKey = "RoyalAves.VictoryModalEditMode";
        const string WasActiveKey = "RoyalAves.VictoryModalEditMode.WasActive";

        static bool Editing
        {
            get => SessionState.GetBool(StateKey, false);
            set => SessionState.SetBool(StateKey, value);
        }

        static VictoryModalEditMode()
        {
            // Grava sempre no estado original (estrelas desligadas) e religa logo depois, para continuar editando.
            EditorSceneManager.sceneSaving += (scene, path) => { if (Editing) Show(false); };
            EditorSceneManager.sceneSaved += scene =>
            {
                if (!Editing) return;
                EditorApplication.delayCall += () => { if (Editing && !EditorApplication.isPlayingOrWillChangePlaymode) Show(true); };
            };
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingEditMode && Editing) { Show(false); Editing = false; }
            };
        }

        [MenuItem(MenuPath)]
        static void Toggle()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Saia do Play para editar a modal de vitória."); return; }
            var menu = Find();
            if (menu == null) { Debug.LogWarning("MenuComplete não está na cena aberta (abra a cena de gameplay)."); return; }
            Editing = !Editing;
            Show(Editing);
            if (!Editing) return;
            var body = menu.transform.Find("Image");
            Selection.activeGameObject = body != null ? body.gameObject : menu;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        }

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Editing);
            return true;
        }

        static GameObject Find()
        {
            for (var s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "MenuComplete") return t.gameObject;
            }
            return null;
        }

        // Liga ou desliga a modal e as estrelas douradas, e aplica a ordem de desenho usada no jogo.
        static void Show(bool on)
        {
            var menu = Find();
            if (menu == null) return;
            // A modal volta ao estado em que estava na cena (ela costuma ficar ligada; o jogo a esconde ao iniciar).
            if (on) { SessionState.SetBool(WasActiveKey, menu.activeSelf); menu.SetActive(true); }
            else menu.SetActive(SessionState.GetBool(WasActiveKey, true));
            for (var i = 1; i <= 3; i++)
            {
                var star = menu.transform.Find("Image/Star" + i);
                if (star != null) star.gameObject.SetActive(on);
            }
            if (on)
                foreach (var order in menu.GetComponentsInChildren<RoyalAves.UI.SiblingOrder>(true)) order.Apply();
            SceneView.RepaintAll();
        }
    }
}
