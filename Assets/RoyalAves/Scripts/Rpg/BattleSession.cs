// Batalha da fase atual: os inimigos (minions ou o chefe), a vida de cada um, o dano e o que as mortes rendem.
// É só a conta e os eventos. Ainda NÃO está ligada ao tabuleiro: quem puser os inimigos na fase chama
// Begin(level) ao começar, Attack(...) quando uma combinação acertar um inimigo e End() ao sair.
//
//   BattleSession.Begin(level);
//   BattleSession.Attack(enemy, pieces: 4, combo: 2);   // 4 peças combinadas, segunda combinação em sequência
//   BattleSession.ScoreFromKills / CoinMultiplier       // o que as mortes renderam, para somar na vitória
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Rpg
{
    /// Um inimigo vivo na fase.
    public sealed class EnemyUnit
    {
        public EnemyDefinition Definition { get; }
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public bool IsDead => Hp <= 0;
        /// Vida restante de 0 a 1, para a barra.
        public float Fraction => MaxHp <= 0 ? 0f : Hp / (float)MaxHp;

        public EnemyUnit(EnemyDefinition definition, int maxHp)
        {
            Definition = definition;
            MaxHp = Mathf.Max(1, maxHp);
            Hp = MaxHp;
        }

        /// Tira vida e devolve quanto tirou de verdade.
        internal int Take(int damage)
        {
            var dealt = Mathf.Clamp(damage, 0, Hp);
            Hp -= dealt;
            return dealt;
        }
    }

    public static class BattleSession
    {
        static readonly List<EnemyUnit> enemies = new List<EnemyUnit>();

        public static event Action Started;
        /// Inimigo, dano tirado e se foi crítico.
        public static event Action<EnemyUnit, int, bool> EnemyDamaged;
        public static event Action<EnemyUnit> EnemyKilled;
        /// Todos os inimigos da fase morreram.
        public static event Action Cleared;
        public static event Action Ended;

        public static bool IsActive { get; private set; }
        public static EncounterPlan Plan { get; private set; }
        public static IReadOnlyList<EnemyUnit> Enemies => enemies;
        public static bool IsBossBattle => Plan != null && Plan.isBoss;
        public static int Kills { get; private set; }
        /// Pontos ganhos com as mortes, já com o bônus do equipamento.
        public static int ScoreFromKills { get; private set; }
        /// Soma do bônus de moedas dos inimigos mortos (0,5 = +50%).
        public static float CoinBonusFromKills { get; private set; }
        /// Multiplicador das moedas da fase: mortes mais equipamento.
        public static float CoinMultiplier => 1f + CoinBonusFromKills + RpgInventory.Stats.coinBonus;

        public static bool AllDead
        {
            get
            {
                foreach (var enemy in enemies)
                    if (!enemy.IsDead) return false;
                return enemies.Count > 0;
            }
        }

        /// Começa a batalha com os inimigos que RpgWorldConfig define para a fase.
        public static void Begin(int level) => Begin(RpgWorldConfig.Instance.Plan(level));

        public static void Begin(EncounterPlan plan)
        {
            Clear();
            Plan = plan;
            if (plan != null)
                foreach (var entry in plan.enemies)
                    if (entry.definition != null) enemies.Add(new EnemyUnit(entry.definition, entry.maxHp));
            IsActive = true;
            Started?.Invoke();
        }

        public static void End()
        {
            if (!IsActive) return;
            IsActive = false;
            Ended?.Invoke();
        }

        /// Dano de uma combinação: peças x dano base, mais o poder do equipamento, com bônus de combo e crítico.
        public static int RollDamage(int pieces, int combo, out bool critical)
        {
            var world = RpgWorldConfig.Instance;
            var stats = RpgInventory.Stats;
            var damage = (Mathf.Max(1, pieces) * world.damagePerPiece + stats.power)
                         * (1f + world.comboDamageStep * Mathf.Max(0, combo - 1));
            critical = stats.critChance > 0f && UnityEngine.Random.value < stats.critChance;
            if (critical) damage *= 1.5f + stats.critBonus;
            return Mathf.Max(1, Mathf.RoundToInt(damage));
        }

        /// Uma combinação acertou o inimigo. Devolve o dano tirado.
        public static int Attack(EnemyUnit target, int pieces, int combo = 1)
        {
            var damage = RollDamage(pieces, combo, out var critical);
            return Hit(target, damage, critical);
        }

        /// Dano direto, já calculado (power-up, magia do pet, mecânica de chefe). Devolve o dano tirado.
        public static int Hit(EnemyUnit target, int damage, bool critical = false)
        {
            if (!IsActive || target == null || target.IsDead || !enemies.Contains(target)) return 0;
            var dealt = target.Take(damage);
            if (dealt <= 0) return 0;
            EnemyDamaged?.Invoke(target, dealt, critical);
            if (!target.IsDead) return dealt;

            Kills++;
            ScoreFromKills += Mathf.RoundToInt(target.Definition.scoreOnKill * (1f + RpgInventory.Stats.scoreBonus));
            CoinBonusFromKills += target.Definition.coinBonusOnKill;
            EnemyKilled?.Invoke(target);
            if (AllDead) Cleared?.Invoke();
            return dealt;
        }

        static void Clear()
        {
            enemies.Clear();
            Plan = null;
            Kills = 0;
            ScoreFromKills = 0;
            CoinBonusFromKills = 0f;
            IsActive = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetOnPlay() => Clear();
    }
}
