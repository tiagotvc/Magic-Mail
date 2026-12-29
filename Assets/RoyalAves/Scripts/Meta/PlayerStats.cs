// Atributos do jogador: dano, sorte e coleta de moedas. Quem dá bônus é a varinha equipada (dano) e o familiar equipado
// (qualquer atributo). As coleções de varinhas e de familiares ainda não existem: as duas tabelas abaixo são provisórias,
// só para o resto do jogo já consultar os atributos pelo lugar certo. Quando as coleções entrarem, elas passam a
// preencher Wands e Pets (ou trocam Percent) e nada mais precisa mudar.
using System;
using System.Collections.Generic;
using RoyalAves.Save;
using UnityEngine;

namespace RoyalAves.Meta
{
    public enum StatKind { Damage, Luck, Coins }

    [Serializable] public struct StatBonus
    {
        public StatKind kind;
        [Tooltip("Bônus em porcentagem (25 = +25%).")] public float percent;
        public StatBonus(StatKind kind, float percent) { this.kind = kind; this.percent = percent; }
    }

    public static class PlayerStats
    {
        const string WandKey = "royal-magic-wand-equipped", PetKey = "royal-magic-pet-equipped";
        public static event Action Changed;

        /// Provisório: varinhas e o bônus de dano de cada uma.
        public static readonly Dictionary<string, StatBonus[]> Wands = new Dictionary<string, StatBonus[]>
        {
            { "aprendiz", new StatBonus[0] },
            { "carvalho", new[] { new StatBonus(StatKind.Damage, 10f) } },
            { "cristal", new[] { new StatBonus(StatKind.Damage, 25f) } },
            { "sombras", new[] { new StatBonus(StatKind.Damage, 50f) } },
        };
        /// Provisório: familiares e os atributos que cada um melhora.
        public static readonly Dictionary<string, StatBonus[]> Pets = new Dictionary<string, StatBonus[]>
        {
            { "coruja", new[] { new StatBonus(StatKind.Luck, 25f) } },
            { "gato", new[] { new StatBonus(StatKind.Coins, 20f) } },
            { "dragao", new[] { new StatBonus(StatKind.Damage, 15f) } },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() => SaveGame.RegisterKeys(WandKey, PetKey);

        /// Varinha e familiar equipados (id; vazio = nenhum).
        public static string Wand
        {
            get => PlayerPrefs.GetString(WandKey, "");
            set { PlayerPrefs.SetString(WandKey, value ?? ""); PlayerPrefs.Save(); Changed?.Invoke(); }
        }
        public static string Pet
        {
            get => PlayerPrefs.GetString(PetKey, "");
            set { PlayerPrefs.SetString(PetKey, value ?? ""); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        /// Bônus total do atributo, em porcentagem, somando varinha e familiar equipados.
        public static float Percent(StatKind kind)
        {
            var total = 0f;
            if (Wands.TryGetValue(Wand, out var wand)) foreach (var bonus in wand) if (bonus.kind == kind) total += bonus.percent;
            if (Pets.TryGetValue(Pet, out var pet)) foreach (var bonus in pet) if (bonus.kind == kind) total += bonus.percent;
            return total;
        }

        /// Dano de um golpe a partir do dano base.
        public static int Damage(int baseDamage) => Mathf.Max(1, Mathf.RoundToInt(baseDamage * (1f + Percent(StatKind.Damage) / 100f)));
        /// Chance de um evento de sorte a partir da chance base (0 a 1).
        public static float Chance(float baseChance) => Mathf.Clamp01(baseChance * (1f + Percent(StatKind.Luck) / 100f));
        /// Moedas recebidas a partir da quantidade base.
        public static int Coins(int amount) => Mathf.RoundToInt(amount * (1f + Percent(StatKind.Coins) / 100f));
    }
}
