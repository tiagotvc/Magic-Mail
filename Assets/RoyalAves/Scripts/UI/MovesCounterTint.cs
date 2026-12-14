// O contador de jogadas do motor (Counter_ "Limit") pinta o número de rosa com contorno branco quando restam 5 jogadas
// ou menos, e nunca devolve o contorno. Aqui o número fica sempre com as cores da própria arte do HUD (a cor do texto
// e o contorno do material da fonte), inclusive no zero do fim da fase.
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI;
using TMPro;
using UnityEngine;

namespace RoyalAves.UI
{
    public sealed class MovesCounterTint : MonoBehaviour
    {
        /// Cor do número de jogadas (a mesma dos outros números do HUD).
        public static Color Face = Color.white;

        TextMeshProUGUI text;
        Color outline;
        bool hasOutline;

        // Vigia: o HUD da fase é criado depois da cena; de tempos em tempos procura contadores novos.
        sealed class Watcher : MonoBehaviour
        {
            float next;
            void Update()
            {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.5f;
                foreach (var counter in FindObjectsByType<Counter_>(FindObjectsSortMode.None))
                    if (counter.name == "Limit" && counter.GetComponent<MovesCounterTint>() == null)
                        counter.gameObject.AddComponent<MovesCounterTint>();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            var go = new GameObject("Cor do contador de jogadas (vigia)") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        void Awake()
        {
            text = GetComponent<TextMeshProUGUI>();
            // O contorno autorado está no material compartilhado da fonte (o motor troca só o da instância).
            var shared = text != null ? text.fontSharedMaterial : null;
            hasOutline = shared != null && shared.HasProperty(ShaderUtilities.ID_OutlineColor);
            if (hasOutline) outline = shared.GetColor(ShaderUtilities.ID_OutlineColor);
        }

        void LateUpdate()
        {
            if (text == null) return;
            // em fase por tempo o motor cuida das cores do relógio: aqui só o número de jogadas
            var game = LevelManager.THIS;
            if (game == null || game.levelData == null || game.levelData.limitType != LIMIT.MOVES) return;
            if (text.color != Face) text.color = Face;
            if (hasOutline && (Color)text.outlineColor != outline) text.outlineColor = outline;
        }
    }
}
