// Janela para digitar os mesmos códigos de trapaça do celular (CheatCodes) no editor, com o jogo rodando ou parado.
// Menu: Royal Magic > Códigos de trapaça...
using RoyalAves.Meta;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public class RoyalMagicCheatWindow : EditorWindow
    {
        string code = "MOEDAS 5000";
        string reply = "";
        string newPassword = "";
        string newHash = "";

        [MenuItem("Royal Magic/Códigos de trapaça...")]
        static void Open()
        {
            var window = GetWindow<RoyalMagicCheatWindow>(true, "Códigos de trapaça", true);
            window.minSize = new Vector2(380, 340);
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Mesmos códigos do celular (7 toques no painel da tela de configurações, ou F8).\n" + CheatCodes.Help(true), MessageType.None);
            GUILayout.Space(6);
            GUI.SetNextControlName("code");
            code = EditorGUILayout.TextField("Código", code);
            var enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                        && GUI.GetNameOfFocusedControl() == "code";
            if (GUILayout.Button("Aplicar") || enter) Run(code);

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Atalhos", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("+5.000 moedas")) Run("MOEDAS 5000");
                if (GUILayout.Button("+50.000 moedas")) Run("MOEDAS 50000");
                if (GUILayout.Button("Vidas cheias")) Run("VIDAS 99");
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Fase 1")) Run("FASE 1");
                if (GUILayout.Button("Fase 51")) Run("FASE 51");
                if (GUILayout.Button("Fase 100")) Run("FASE 100");
            }
            GUILayout.Space(8);
            EditorGUILayout.LabelField("Senha do aparelho", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                newPassword = EditorGUILayout.TextField("Nova senha", newPassword);
                if (GUILayout.Button("Gerar hash", GUILayout.Width(90)) && !string.IsNullOrWhiteSpace(newPassword)) newHash = CheatCodes.Hash(newPassword.Trim());
            }
            if (!string.IsNullOrEmpty(newHash))
            {
                EditorGUILayout.SelectableLabel(newHash, EditorStyles.textField, GUILayout.Height(18));
                EditorGUILayout.LabelField("Cole em CheatCodes.PasswordHash (Scripts/Meta/CheatCodes.cs).", EditorStyles.miniLabel);
            }
            GUILayout.Space(8);
            if (!string.IsNullOrEmpty(reply)) EditorGUILayout.HelpBox(reply, MessageType.Info);
            EditorGUILayout.LabelField(EditorApplication.isPlaying ? "Jogo rodando: aplica na hora." : "Jogo parado: grava no progresso salvo (PlayerPrefs).", EditorStyles.miniLabel);
        }

        void Run(string text)
        {
            reply = CheatCodes.Apply(text);
            Debug.Log("[Correio Mágico] código \"" + text + "\": " + reply.Replace('\n', ' '));
            if (Event.current != null && Event.current.type == EventType.KeyDown) Event.current.Use();
            Repaint();
        }
    }
}
