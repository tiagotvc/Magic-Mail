// Seeker luck (a lanterna laranja e prata): cada seeker que aparece no tabuleiro tem uma chance de vir nessa versão.
// Usada sozinha, ela vira três: além do voo normal saem mais dois, cada um para um alvo próprio (o motor já reserva o
// alvo de cada voo, então não repetem). Em combinação (com bomba, line cleaner ou outro seeker) vale a regra normal.
// Por enquanto a sorte é uma chance fixa; no futuro entra um atributo por jogador no lugar de Chance.
using System.Collections.Generic;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class SeekerLuck : MonoBehaviour
    {
        // abre o voo extra para o lado logo na largada; depois disso quem manda na posição é o voo do motor
        static System.Collections.IEnumerator Open(Transform flyer, Vector3 from, Vector3 offset)
        {
            var seconds = Mathf.Max(0.01f, SpreadSeconds);
            for (var t = 0f; t < seconds && flyer != null; t += Time.deltaTime)
            {
                var u = t / seconds; u = 1f - (1f - u) * (1f - u);
                flyer.position = from + offset * u;
                yield return null;
            }
            if (flyer != null) flyer.position = from + offset;
        }

        /// Chance de um seeker nascer luck (0 a 1) e quantos voos ele solta ao ser usado sozinho.
        public static float Chance = 0.20f;
        public static int Flights = 3;
        /// Os voos a mais já saem ao lado do primeiro (em casas) e levam este tempo para abrir: desde a largada são três.
        public static float Spread = 0.55f, SpreadRise = 0.18f, SpreadSeconds = 0.1f;
        /// Cada voo guarda para si as casas em volta do alvo dele (em casas para cada lado), para os três não irem no
        /// mesmo obstáculo. Os voos a mais procuram alvo um depois do outro, com este intervalo, para a guarda valer.
        public static int KeepAway = 1;
        public static float SearchGap = 0.07f;

        readonly List<(IMarmaladeTargetable target, GameObject owner)> guarded = new List<(IMarmaladeTargetable, GameObject)>();
        readonly List<MarmaladeFly> guarding = new List<MarmaladeFly>();
        readonly HashSet<MarmaladeFly> guardDone = new HashSet<MarmaladeFly>();

        void Guard(MarmaladeFly flyer)
        {
            var target = flyer.TargetItem;
            var level = LevelManager.THIS;
            if (!(target is Object alive) || alive == null || level == null || level.field == null) return;
            var centre = target is Item piece ? piece.square : target as Square;
            if (centre == null) return;
            for (var dx = -KeepAway; dx <= KeepAway; dx++)
                for (var dy = -KeepAway; dy <= KeepAway; dy++)
                {
                    var square = level.field.GetSquare(centre.col + dx, centre.row + dy);
                    if (square == null) continue;
                    Reserve(square, flyer.gameObject);
                    if (square.Item != null) Reserve(square.Item, flyer.gameObject);
                }
        }

        void Reserve(IMarmaladeTargetable target, GameObject owner)
        {
            if (target.GetMarmaladeTarget != null) return;
            target.GetMarmaladeTarget = owner; guarded.Add((target, owner));
        }

        // devolve as casas guardadas (todas, ou só as de voos que já pousaram)
        void Release(bool all)
        {
            for (var i = guarded.Count - 1; i >= 0; i--)
            {
                var (target, owner) = guarded[i];
                if (!all && owner != null && owner.activeInHierarchy) continue;
                if (target is Object alive && alive != null && target.GetMarmaladeTarget == owner) target.GetMarmaladeTarget = null;
                guarded.RemoveAt(i);
            }
            if (all) { guarding.Clear(); guardDone.Clear(); }
        }

        void OnDisable() { FireworkRocket.LanternDash -= OnDash; pending = null; Release(true); }

        void WatchTargets()
        {
            foreach (var flyer in guarding)
            {
                if (flyer == null || guardDone.Contains(flyer) || !flyer.gameObject.activeInHierarchy) continue;
                if (flyer.TargetItem is Object target && target != null) { Guard(flyer); guardDone.Add(flyer); }
            }
            if (guarded.Count > 0) Release(false);
        }

        System.Collections.IEnumerator StartLater(MarmaladeFly flyer, float wait)
        {
            yield return new WaitForSeconds(wait);
            if (flyer != null && flyer.gameObject.activeInHierarchy) flyer.StartFly();
        }

        ItemMarmalade item;
        MarmaladeFly[] original;
        readonly List<MarmaladeFly> extras = new List<MarmaladeFly>();
        bool lucky, launched;

        public bool Lucky => lucky;

        /// A peça dona deste desenho é um seeker luck?
        public static bool IsLucky(Component part)
        {
            if (part == null) return false;
            var luck = part.GetComponentInParent<SeekerLuck>();
            return luck != null && luck.lucky;
        }

        /// Chamado quando o seeker entra no tabuleiro (antes de montar o desenho): sorteia a versão.
        public static void Attach(ItemMarmalade item)
        {
            if (item == null || item.marmalades == null || item.marmalades.Length == 0) return;
            var luck = item.GetComponent<SeekerLuck>();
            if (luck == null) luck = item.gameObject.AddComponent<SeekerLuck>();
            luck.Setup(item);
        }

        void Setup(ItemMarmalade owner)
        {
            item = owner;
            if (original == null) original = item.marmalades;
            item.marmalades = original;      // a peça volta do pool com os voos de sempre
            foreach (var extra in extras) if (extra != null) extra.gameObject.SetActive(false);
            pending = null; splitFirst = null;
            foreach (var flyer in original) if (flyer != null) flyer.flightTimeOverride = 0f;
            foreach (var extra in extras) if (extra != null) extra.flightTimeOverride = 0f;
            launched = false; Release(true);
            lucky = Application.isPlaying && FireworkRocket.HasLuckArt && Random.value < RoyalAves.Meta.PlayerStats.Chance(Chance);      // a sorte do jogador (familiar) aumenta a chance
        }

        void LateUpdate()
        {
            if (launched) WatchTargets();
            if (!lucky || launched || item == null || original == null || original.Length == 0) return;
            var first = original[0];
            if (first == null || !first.IsFlying) return;
            launched = true;
            // com carga ou em grupo (seeker + seeker) a combinação segue a regra dela
            if (first.nextItemType != ItemsTypes.NONE || first.IsCombinedPropeller) return;

            var others = new List<MarmaladeFly>();
            for (var i = 1; i < original.Length && others.Count < Flights - 1; i++)
                if (original[i] != null && !original[i].gameObject.activeSelf) others.Add(original[i]);
            var model = original.Length > 1 && original[1] != null ? original[1] : null;
            for (var i = 0; others.Count < Flights - 1 && model != null && !model.gameObject.activeSelf; i++)
            {
                // falta voo: copia o segundo (que está guardado, desligado) e liga o desenho dele de novo
                if (i >= extras.Count || extras[i] == null)
                {
                    var copy = Instantiate(model.gameObject, model.transform.parent).GetComponent<MarmaladeFly>();
                    copy.name = model.name + " (luck)";
                    SeekerBeetle.Get(copy.GetComponent<SpriteRenderer>());
                    if (i < extras.Count) extras[i] = copy; else extras.Add(copy);
                }
                others.Add(extras[i]);
            }
            if (others.Count == 0) return;

            // os voos extras ficam guardados: saem só quando o primeiro, depois de se aproximar da tela, larga a pairada
            pending = others;
            splitFirst = first;
            guarding.Add(first);
        }

        List<MarmaladeFly> pending;
        MarmaladeFly splitFirst;

        void OnEnable() => FireworkRocket.LanternDash += OnDash;

        // O primeiro voo (um só, luck) chegou ao ponto da divisão: dali saem os outros dois, cada um por uma curva própria.
        void OnDash(FireworkRocket rocket, Vector3 world, float remaining)
        {
            if (pending == null || splitFirst == null || item == null) return;
            if (!(rocket.Owner is SeekerBeetle owner) || owner == null || owner.gameObject != splitFirst.gameObject) return;
            var others = pending; pending = null;
            var all = new List<MarmaladeFly>(original);
            foreach (var extra in extras) if (extra != null && !all.Contains(extra)) all.Add(extra);
            item.marmalades = all.ToArray();      // a peça espera todos os voos pousarem antes de sumir
            for (var i = 0; i < others.Count; i++)
            {
                var flyer = others[i];
                flyer.gameObject.SetActive(true);
                var at = world; at.z = flyer.transform.position.z;
                flyer.transform.position = at;
                flyer.targets = splitFirst.targets;
                flyer.setJelly = splitFirst.setJelly;
                flyer.SetDirection(i % 2 == 0 ? Vector2.left : Vector2.right);
                flyer.flightTimeOverride = Mathf.Max(0.25f, remaining - SearchGap * (i + 1));
                var beetle = flyer.GetComponent<SeekerBeetle>();
                if (beetle != null) { beetle.SplitSide = i % 2 == 0 ? -rocket.LanternSideOf : rocket.LanternSideOf; beetle.SplitSwerve = i % 2 == 0 ? 1.4f : 2.4f; }
                StartCoroutine(StartLater(flyer, SearchGap * (i + 1)));      // um de cada vez: quem procura depois já vê a guarda do anterior
                guarding.Add(flyer);
            }
        }
    }
}
