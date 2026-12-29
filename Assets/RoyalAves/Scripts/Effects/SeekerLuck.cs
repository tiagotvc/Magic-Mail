// Seeker luck (a lanterna laranja e prata): cada seeker que aparece no tabuleiro tem uma chance de vir nessa versão.
// Usada sozinha, ela vira três: além do voo normal saem mais dois, cada um para um alvo próprio (o motor já reserva o
// alvo de cada voo, então não repetem). Em combinação (com bomba, line cleaner ou outro seeker) vale a regra normal.
// Por enquanto a sorte é uma chance fixa; no futuro entra um atributo por jogador no lugar de Chance.
using System.Collections.Generic;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class SeekerLuck : MonoBehaviour
    {
        /// Chance de um seeker nascer luck (0 a 1) e quantos voos ele solta ao ser usado sozinho.
        public static float Chance = 0.20f;
        public static int Flights = 3;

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
            launched = false;
            lucky = Application.isPlaying && FireworkRocket.HasLuckArt && Random.value < Chance;
        }

        void LateUpdate()
        {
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

            // a peça espera todos os voos pousarem antes de sumir
            var all = new List<MarmaladeFly>(original);
            foreach (var extra in extras) if (extra != null && !all.Contains(extra)) all.Add(extra);
            item.marmalades = all.ToArray();

            for (var i = 0; i < others.Count; i++)
            {
                var flyer = others[i];
                flyer.gameObject.SetActive(true);
                flyer.targets = first.targets;
                flyer.setJelly = first.setJelly;
                flyer.SetDirection(i % 2 == 0 ? Vector2.left : Vector2.right);
                flyer.StartFly();
            }
        }
    }
}
