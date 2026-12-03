// Playground: com uma ferramenta escolhida na janela (power-up, cor, destruir), o clique no tabuleiro aplica a ferramenta
// na peça em vez de mover. Com a ferramenta "Jogar", o jogo funciona normalmente.
#if UNITY_EDITOR
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public sealed class PlaygroundClicker : MonoBehaviour
    {
        bool holding;

        void Update()
        {
            var level = LevelManager.THIS;
            if (!Playground.IsActive || level == null) return;
            if (Playground.tool == Playground.Tool.Jogar)
            {
                if (holding) { level.dragBlocked = false; holding = false; }
                return;
            }
            // trava o arrastar das peças enquanto a ferramenta está escolhida
            level.dragBlocked = true; holding = true;
            if (!Input.GetMouseButtonDown(0) || level.gameStatus != GameState.Playing) return;
            var cam = Camera.main;
            if (cam == null || level.field == null) return;
            var world = cam.ScreenToWorldPoint(Input.mousePosition);
            world.z = 0f;
            Item best = null; var bestDistance = level.squareWidth * 0.7f;
            foreach (var item in level.field.GetItems(false, null, true))
            {
                if (item == null) continue;
                var at = item.transform.position; at.z = 0f;
                var distance = Vector3.Distance(at, world);
                if (distance < bestDistance) { bestDistance = distance; best = item; }
            }
            Playground.Apply(best);
        }
    }
}
#endif
