// Livro no lugar do caixote: nas fases da lista, o bloco SolidBlock de uma camada aparece como o livro marrom liso. O
// bloco, a dificuldade e a contagem da meta continuam os mesmos; muda só o desenho, a quebra, o som e o ícone da meta.
using System;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class BookBlockerArt : ScriptableObject
    {
        public const string ResourcePath = "Blockers/BookBlockerArt";

        [Tooltip("Livro liso, sem ornamentos.")] public Sprite book;
        [Tooltip("Fases em que o caixote aparece como livro.")] public int[] levels = { 1 };

        static BookBlockerArt instance;
        public static BookBlockerArt Instance => instance != null ? instance : instance = Resources.Load<BookBlockerArt>(ResourcePath);

        /// Desenho do livro nesta fase; nulo = a fase continua com o caixote.
        public static Sprite For(LevelData data) =>
            data != null && Instance != null && Instance.levels != null && Array.IndexOf(Instance.levels, data.levelNum) >= 0 ? Instance.book : null;

        public static bool Is(SpriteRenderer source) =>
            source != null && source.sprite != null && Instance != null && source.sprite == Instance.book;
    }
}
