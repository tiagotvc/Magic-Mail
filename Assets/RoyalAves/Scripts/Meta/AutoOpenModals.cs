// Fila das modais que abrem sozinhas quando a tela inicial aparece (recompensa diária, eventos...). Uma por vez: a
// próxima só abre quando a anterior fecha. Cada modal se cadastra com Register e decide se quer abrir agora.
// Cada uma abre no máximo uma vez por visita à tela inicial: fechou, só volta quando o jogador sair (entrar numa
// fase, por exemplo) e voltar, e só se ainda quiser abrir (wants).
//
// Exemplo (uma modal de evento):
//     AutoOpenModals.Register("evento-natal", 20, wants: () => NatalEvent.ShouldShow, open: NatalScreen.Open,
//                             isOpen: () => NatalScreen.IsOpen);
// Prioridade menor abre antes (a recompensa diária usa 10).
using System;
using System.Collections.Generic;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class AutoOpenModals : MonoBehaviour
    {
        sealed class Entry
        {
            public string id;
            public int priority;
            public Func<bool> wants, open, isOpen;
        }

        const float SettleSeconds = 1.0f;  // tela inicial parada (sem carregamento por cima) antes da primeira modal
        const float GapSeconds = 0.45f;   // respiro entre uma modal e a próxima

        static readonly List<Entry> entries = new List<Entry>();
        Entry current;
        readonly HashSet<string> shownThisVisit = new HashSet<string>();
        float readySince = -1f, nextAllowed;

        /// Cadastra (ou troca) uma modal automática. wants: quer abrir agora? open: abre (true se abriu). isOpen: ainda aberta?
        public static void Register(string id, int priority, Func<bool> wants, Func<bool> open, Func<bool> isOpen)
        {
            entries.RemoveAll(e => e.id == id);
            entries.Add(new Entry { id = id, priority = priority, wants = wants, open = open, isOpen = isOpen });
            entries.Sort((a, b) => a.priority.CompareTo(b.priority));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var host = new GameObject("AutoOpenModals") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            host.AddComponent<AutoOpenModals>();
        }

        /// A tela inicial está visível e livre: mapa, sem tela de carregamento por cima.
        static bool HomeReady()
        {
            if (!HomeScreen.Exists || LevelManager.THIS == null || LevelManager.GetGameStatus() != GameState.Map) return false;
            var loading = FindAnyObjectByType<RoyalLoadingScreen>();
            return loading == null || !loading.isActiveAndEnabled;
        }

        void Update()
        {
            if (current != null)
            {
                if (Safe(current.isOpen)) return;
                current = null;
                nextAllowed = Time.unscaledTime + GapSeconds;
            }
            if (!HomeReady()) { readySince = -1f; shownThisVisit.Clear(); return; }
            if (readySince < 0f) { readySince = Time.unscaledTime; return; }
            if (Time.unscaledTime - readySince < SettleSeconds || Time.unscaledTime < nextAllowed) return;

            foreach (var entry in entries)
            {
                if (shownThisVisit.Contains(entry.id) || !Safe(entry.wants)) continue;
                if (Safe(entry.open)) { current = entry; shownThisVisit.Add(entry.id); }
                else nextAllowed = Time.unscaledTime + 2f;   // não abriu (prefab faltando?): tenta de novo depois
                return;
            }
        }

        static bool Safe(Func<bool> f)
        {
            try { return f != null && f(); }
            catch (Exception e) { Debug.LogException(e); return false; }
        }
    }
}
