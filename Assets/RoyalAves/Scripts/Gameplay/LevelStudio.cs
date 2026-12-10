// Editor de fases (Royal Magic > Editor de fases): o lado de dentro do jogo. Com o editor em "modo edição", as peças não
// se movem e clicar (ou arrastar) numa casa do tabuleiro, na janela Game, avisa o editor qual casa pintar. Em "modo
// jogar" este componente não faz nada e o jogo corre normalmente.
// A janela do editor (LevelStudioWindow) é quem altera a fase e manda o tabuleiro se refazer.
#if UNITY_EDITOR
using System;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public sealed class LevelStudio : MonoBehaviour
    {
        public const string EnabledKey = "MagicMail.LevelStudio";

        /// true = pintando a fase; false = jogando. Sobrevive à recarga da cena dentro do mesmo Play.
        // Começa sempre jogando. (Estático volta ao valor inicial quando o Play começa, então o padrão é que vale.)
        public static bool Editing = false;
        /// Casa clicada no tabuleiro: coluna, linha e se é continuação de um arrasto.
        public static event Action<int, int, bool> CellPainted;

        Vector2Int last = new Vector2Int(-1, -1);
        Transform cursor;
        bool wasEditing;

        void Update()
        {
            var level = LevelManager.THIS;
            if (!Playground.IsActive || level == null) return;
            Playground.ForceNoEnd = Editing;
            if (!Editing)
            {
                if (wasEditing) { level.dragBlocked = false; wasEditing = false; }
                if (cursor != null) cursor.gameObject.SetActive(false);
                return;
            }
            // trava o arrastar das peças enquanto se pinta
            level.dragBlocked = true;
            wasEditing = true;

            var cell = level.gameStatus == GameState.Playing ? CellUnderMouse(level) : null;
            ShowCursor(cell, level);
            if (cell == null || !Input.GetMouseButton(0)) { if (!Input.GetMouseButton(0)) last = new Vector2Int(-1, -1); return; }
            var here = new Vector2Int(cell.col, cell.row);
            var first = Input.GetMouseButtonDown(0);
            if (!first && here == last) return;
            last = here;
            CellPainted?.Invoke(cell.col, cell.row, !first);
        }

        static Square CellUnderMouse(LevelManager level)
        {
            var cam = Camera.main;
            var field = level.field;
            if (cam == null || field == null || field.squaresArray == null) return null;
            var world = cam.ScreenToWorldPoint(Input.mousePosition);
            world.z = 0f;
            Square best = null;
            // a casa cujo centro está a menos de meia casa do ponteiro
            float halfX = field.squareWidth * Mathf.Abs(field.transform.lossyScale.x) * 0.5f;
            float halfY = field.squareHeight * Mathf.Abs(field.transform.lossyScale.y) * 0.5f;
            foreach (var square in field.squaresArray)
            {
                if (square == null) continue;
                var at = square.transform.position;
                if (Mathf.Abs(at.x - world.x) <= halfX && Mathf.Abs(at.y - world.y) <= halfY) { best = square; break; }
            }
            return best;
        }

        // Quadro claro sobre a casa apontada.
        void ShowCursor(Square cell, LevelManager level)
        {
            if (cell == null) { if (cursor != null) cursor.gameObject.SetActive(false); return; }
            if (cursor == null)
            {
                var holder = new GameObject("Editor de fases (cursor)");
                holder.transform.SetParent(transform, false);
                var renderer = holder.AddComponent<SpriteRenderer>();
                var texture = Texture2D.whiteTexture;
                renderer.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f, texture.width);
                renderer.color = new Color(1f, 1f, 1f, 0.28f);
                renderer.sortingOrder = 60;
                cursor = holder.transform;
            }
            var field = level.field;
            cursor.gameObject.SetActive(true);
            cursor.position = new Vector3(cell.transform.position.x, cell.transform.position.y, -1f);
            cursor.localScale = new Vector3(field.squareWidth * Mathf.Abs(field.transform.lossyScale.x),
                field.squareHeight * Mathf.Abs(field.transform.lossyScale.y), 1f);
        }

        void OnDestroy()
        {
            var level = LevelManager.THIS;
            if (wasEditing && level != null) level.dragBlocked = false;
        }
    }
}
#endif
