// Mundo do RPG: as áreas (Floresta, Deserto...), cada uma com 100 fases, seus minions e seus 4 chefes.
// As fases continuam numa sequência só (1, 2, 3...); a área de uma fase sai do número dela.
//
//   RpgWorldConfig.Instance.AreaOfLevel(137)  -> Deserto
//   RpgWorldConfig.Instance.Plan(137)         -> quais inimigos a fase tem e com quanta vida
//
// Não confundir com AreaProgressionConfig (Meta), que são as áreas da agência no lobby (tarefas e baú).
// Edite Assets/RoyalAves/Resources/RoyalAvesRpgWorld.asset (menu Royal Aves/RPG/Criar configurações padrão).
// Sem o asset, o jogo usa os valores padrão de CreateDefault().
using System;
using System.Collections.Generic;
using RoyalAves.Meta;
using UnityEngine;

namespace RoyalAves.Rpg
{
    [CreateAssetMenu(fileName = "RoyalAvesRpgWorld", menuName = "Royal Aves/RPG/Mundo (áreas e inimigos)")]
    public class RpgWorldConfig : ScriptableObject
    {
        public const string ResourcePath = "RoyalAvesRpgWorld";

        [Header("Dano")]
        [Tooltip("Dano de cada peça combinada, antes do equipamento.")]
        [Min(0)] public int damagePerPiece = 1;
        [Tooltip("Dano a mais por combinação em sequência (0,25 = +25% na segunda, +50% na terceira...).")]
        [Min(0)] public float comboDamageStep = 0.25f;

        [Tooltip("Na ordem em que o jogador passa por elas.")]
        public List<WorldArea> areas = new List<WorldArea>();
        [Tooltip("Todos os minions e chefes do jogo. As áreas apontam para eles pelo id.")]
        public List<EnemyDefinition> enemies = new List<EnemyDefinition>();

        static RpgWorldConfig instance;

        public static RpgWorldConfig Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<RpgWorldConfig>(ResourcePath);
                if (instance == null) instance = CreateDefault();
                return instance;
            }
        }

        /// Área da fase, ou null se a fase passa da última área configurada.
        public WorldArea AreaOfLevel(int level)
        {
            foreach (var area in areas)
                if (area.Contains(level)) return area;
            return null;
        }

        public int AreaIndexOfLevel(int level) => areas.FindIndex(a => a.Contains(level));

        public EnemyDefinition Enemy(string id) => enemies.Find(e => e.id == id);

        /// Chefe da fase, ou null se a fase não é de chefe.
        public EnemyDefinition BossOfLevel(int level)
        {
            var area = AreaOfLevel(level);
            if (area == null) return null;
            var local = area.LocalLevel(level);
            var slot = area.bosses.Find(b => b.localLevel == local);
            return slot == null ? null : Enemy(slot.enemyId);
        }

        public bool IsBossLevel(int level) => BossOfLevel(level) != null;

        /// Inimigos da fase e a vida de cada um. A mesma fase dá sempre o mesmo resultado.
        public EncounterPlan Plan(int level)
        {
            var plan = new EncounterPlan { level = level, area = AreaOfLevel(level) };
            var area = plan.area;
            if (area == null) return plan;

            var hpScale = Mathf.Lerp(area.hpScaleAtStart, area.hpScaleAtEnd, area.Progress(level));
            var boss = BossOfLevel(level);
            if (boss != null)
            {
                plan.isBoss = true;
                plan.enemies.Add(new EncounterEnemy { definition = boss, maxHp = Hp(boss, hpScale) });
                return plan;
            }

            if (area.minionIds.Count == 0) return plan;
            var count = Mathf.RoundToInt(Mathf.Lerp(area.minionsAtStart, area.minionsAtEnd, area.Progress(level)));
            var local = area.LocalLevel(level);
            for (var i = 0; i < count; i++)
            {
                var minion = Enemy(area.minionIds[(local - 1 + i) % area.minionIds.Count]);
                if (minion != null) plan.enemies.Add(new EncounterEnemy { definition = minion, maxHp = Hp(minion, hpScale) });
            }
            return plan;
        }

        static int Hp(EnemyDefinition enemy, float scale) => Mathf.Max(1, Mathf.RoundToInt(enemy.baseHp * scale));

        /// Floresta (fases 1 a 100) e Deserto (101 a 200), com 3 minions (1 de vida: morrem com um golpe) e 4 chefes provisórios em cada.
        public static RpgWorldConfig CreateDefault()
        {
            var config = CreateInstance<RpgWorldConfig>();
            config.name = ResourcePath;
            AddDefaultArea(config, "forest", "Floresta", "Forest", 1);
            AddDefaultArea(config, "desert", "Deserto", "Desert", 101);
            return config;
        }

        static void AddDefaultArea(RpgWorldConfig config, string id, string namePt, string nameEn, int firstLevel)
        {
            var area = new WorldArea { id = id, namePt = namePt, nameEn = nameEn, firstLevel = firstLevel };
            for (var i = 1; i <= 3; i++)
            {
                var minion = new EnemyDefinition
                {
                    id = $"{id}-minion-{i}", namePt = $"Minion {i} ({namePt})", nameEn = $"{nameEn} minion {i}",
                    kind = EnemyKind.Minion, baseHp = 1, scoreOnKill = 100 * i,
                };
                config.enemies.Add(minion);
                area.minionIds.Add(minion.id);
            }
            var bossLevels = new[] { 25, 50, 75, 100 };
            for (var i = 0; i < bossLevels.Length; i++)
            {
                var boss = new EnemyDefinition
                {
                    id = $"{id}-boss-{i + 1}", namePt = $"Chefe {i + 1} ({namePt})", nameEn = $"{nameEn} boss {i + 1}",
                    kind = EnemyKind.Boss, baseHp = 120, scoreOnKill = 2000, coinBonusOnKill = 0.5f,
                };
                config.enemies.Add(boss);
                area.bosses.Add(new BossSlot { localLevel = bossLevels[i], enemyId = boss.id });
            }
            config.areas.Add(area);
        }
    }

    [Serializable]
    public class WorldArea
    {
        public string id;
        public string namePt;
        public string nameEn;
        [Tooltip("Número da primeira fase da área na sequência do jogo.")]
        [Min(1)] public int firstLevel = 1;
        [Min(1)] public int levelCount = 100;

        [Header("Minions")]
        [Tooltip("Ids dos minions que aparecem nesta área.")]
        public List<string> minionIds = new List<string>();
        [Tooltip("Quantos minions por fase no começo e no fim da área.")]
        [Min(0)] public int minionsAtStart = 1;
        [Min(0)] public int minionsAtEnd = 4;
        [Tooltip("Multiplicador da vida dos inimigos no começo e no fim da área.")]
        [Min(0.1f)] public float hpScaleAtStart = 1f;
        [Min(0.1f)] public float hpScaleAtEnd = 1f;

        [Header("Chefes (4 por área)")]
        public List<BossSlot> bosses = new List<BossSlot>();

        public int LastLevel => firstLevel + levelCount - 1;
        public bool Contains(int level) => level >= firstLevel && level <= LastLevel;
        /// Posição da fase dentro da área, de 1 a levelCount.
        public int LocalLevel(int level) => level - firstLevel + 1;
        /// 0 na primeira fase da área, 1 na última.
        public float Progress(int level) => levelCount <= 1 ? 0f : Mathf.Clamp01((level - firstLevel) / (float)(levelCount - 1));
        public string Name => LocalizedImage.Current == GameLanguage.Portuguese ? namePt : nameEn;
    }

    [Serializable]
    public class BossSlot
    {
        [Tooltip("Em qual fase da área o chefe aparece (1 a 100).")]
        [Min(1)] public int localLevel = 100;
        public string enemyId;
    }

    [Serializable]
    public class EnemyDefinition
    {
        public string id;
        public string namePt;
        public string nameEn;
        public EnemyKind kind;
        [Tooltip("Vida antes do multiplicador da área.")]
        [Min(1)] public int baseHp = 10;
        [Tooltip("Pontos somados ao derrotar.")]
        [Min(0)] public int scoreOnKill = 100;
        [Tooltip("Moedas a mais no fim da fase por derrotar este inimigo (0,1 = +10%).")]
        [Min(0)] public float coinBonusOnKill;
        [Tooltip("Só chefes: nome da mecânica própria dele. Quem implementa a mecânica lê este texto.")]
        public string mechanicId;
        public Sprite portrait;

        public string Name => LocalizedImage.Current == GameLanguage.Portuguese ? namePt : nameEn;
    }

    /// O que uma fase tem de inimigos. Sai de RpgWorldConfig.Plan(level).
    public class EncounterPlan
    {
        public int level;
        public WorldArea area;
        public bool isBoss;
        public readonly List<EncounterEnemy> enemies = new List<EncounterEnemy>();
    }

    public class EncounterEnemy
    {
        public EnemyDefinition definition;
        public int maxHp;
    }
}
