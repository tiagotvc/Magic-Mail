// Movimento dos power-ups que o jogo aplica seguindo os roteiros do PowerUpVfxPlayer (bloco "Presence" do prefab):
//  - PowerUpArrivalMotion: a chegada no tabuleiro (bomba gira e para, globo gira, hélice do girocóptero vai parando,
//    line cleaner pulsa), com a luz e as fitas do efeito.
//  - PowerUpMerge: a junção de dois power-ups (brilho atrás, giro no próprio eixo, giro de um em volta do outro). No fim
//    os dois estão de volta nas casas, e a animação própria de cada combinação continua dali.
// Só visual: não decide destruição, pontuação nem tabuleiro.
using System.Collections;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class PowerUpArrivalMotion : MonoBehaviour
    {
        Item item;
        PowerUpKind kind;
        SpriteRenderer view;
        MarmaladeFly fly;
        Sprite[] frames;
        Sprite restSprite;
        Vector3 restScale, holderScale;
        Quaternion restRotation;
        float time;
        bool running, ready;
        bool globe;                            // globo de luz: as metades torcem em sentidos opostos e voltam (LightGlobe)
        bool tnt;                              // caixa TNT: gira em pé e para na pose parada (TntBox)
        bool flap;                             // seeker lanterna: na chegada bate as asas (quadros do voo) em vez de girar
        bool capsule;                          // line cleaner novo: não cresce nem pulsa, só o giro próprio (LineV2Entry)
        SeekerBeetle beetle;                   // escaravelho: abre a carapaça e bate as asas ao chegar, sem rodar o desenho
        SeekerTopSpin top;                     // pião: também só o giro próprio, no eixo dele (SeekerTopSpin)
        SeekerHeli heli;                       // seeker com hélice: só a hélice gira (passa um pouco e volta)
        PowerUpVfxPlayer.PresenceSettings settings;

        static bool KindOf(Item item, out PowerUpKind kind)
        {
            kind = PowerUpKind.Bomb;
            if (item is ItemPackage) return true;
            if (item is ItemMulticolor) { kind = PowerUpKind.Ball; return true; }
            if (item is ItemMarmalade) { kind = PowerUpKind.Seeker; return true; }
            if (item is ItemStriped) { kind = PowerUpKind.Line; return true; }
            return false;
        }

        /// Toca a chegada de um power-up recém-criado. Só durante a partida (não na montagem da fase) e só com o prefab dos efeitos.
        /// false = não tocou (quem chamou usa a entrada antiga).
        public bool IsPlaying => running;

        public static bool Play(Item item)
        {
            if (item == null || !KindOf(item, out var kind)) return false;
            var manager = LevelManager.THIS;
            if (manager == null || (manager.gameStatus != GameState.Playing && manager.gameStatus != GameState.Tutorial)) return false;
            if (!PowerUpVfx.IsAvailable) return false;
            var motion = item.GetComponent<PowerUpArrivalMotion>();
            if (motion == null) motion = item.gameObject.AddComponent<PowerUpArrivalMotion>();
            motion.Begin(item, kind);
            return true;
        }

        /// Termina a chegada na hora e devolve a pose de repouso (antes de outra animação guardar a escala da peça).
        public static void Stop(Item item)
        {
            if (item == null) return;
            var motion = item.GetComponent<PowerUpArrivalMotion>();
            if (motion != null) motion.End();
            if (LineV2Visual.Uses(item)) LineV2Entry.Finish(item.GetSpriteRenderer());
        }

        void Begin(Item owner, PowerUpKind type)
        {
            End();
            item = owner; kind = type; time = 0f; running = true; ready = false; top = null;
            settings = PowerUpVfx.Presence;
            Resolve();
        }

        void Resolve()
        {
            fly = null; frames = null; globe = false; tnt = false;
            if (kind == PowerUpKind.Seeker)
            {
                fly = item.GetComponentInChildren<MarmaladeFly>(false);
                if (fly == null) return;                                  // os filhos ainda não foram ligados: tenta no próximo quadro
                view = fly.GetComponent<SpriteRenderer>();
                frames = fly.SpinFrames;
            }
            else
            {
                view = item.GetSpriteRenderer();
                if (item is ItemMulticolor ball) frames = ball.SpinFrames;
                if (frames == null || frames.Length == 0) frames = ArcaneStone.ArrivalFrames(view);      // Light Ball nova: uma volta nos 48 quadros, parando de frente
            }
            if (view == null) return;
            // Light ball recém-criada: a arte do orbe pode ainda não ter sido aplicada nesta peça. Sem ela, a chegada não
            // reconhece o orbe e cai no efeito antigo (clarão branco, anel e giro no plano). Aplica antes de começar.
            if (kind == PowerUpKind.Ball && item is ItemMulticolor orbBall && CosmicOrb.Active && !CosmicOrb.Uses(view))
            {
                CosmicOrb.Apply(orbBall);
                frames = orbBall.SpinFrames;
            }
            // Seeker recém-criado: ao receber a cor, o motor devolve o desenho antigo do prefab (43% mais largo). Volta à arte do
            // tabuleiro antes de medir, senão a chegada inteira bate as asas no tamanho errado (e a luck, com a arte comum).
            if (kind == PowerUpKind.Seeker) SeekerBeetle.Get(view);
            if (frames != null && frames.Length == 0) frames = null;
            globe = kind == PowerUpKind.Ball && LightGlobe.Uses(view);
            var box = kind == PowerUpKind.Bomb ? TntBox.FramesFor(view) : null;
            if (box != null) { tnt = true; frames = box; }
            if (globe && frames == null) frames = LightGlobe.SpinFrames(view.sprite);      // com quadros, o fim devolve a arte parada
            restScale = view.transform.localScale;
            holderScale = view.transform.parent != null ? view.transform.parent.localScale : Vector3.one;
            restRotation = view.transform.localRotation;
            restSprite = view.sprite;
            ready = true;
            PowerUpVfx.PlayArrival(view.transform, kind);
            if (tnt && !item.IsMulticolorReserved) PowerUpVfx.PlayTntWind(view.transform, TntBox.ArrivalSeconds);
            capsule = LineV2Visual.Uses(item) && !item.IsMulticolorReserved && LineV2Entry.Begin(view) != null;
            heli = kind == PowerUpKind.Seeker && !item.IsMulticolorReserved ? SeekerHeli.Get(view) : null;
            if (heli != null) heli.PlayEntry();
            top = kind == PowerUpKind.Seeker && heli == null && !item.IsMulticolorReserved ? SeekerTopSpin.Get(view) : null;
            if (top != null) top.PlayEntry();
            beetle = kind == PowerUpKind.Seeker && top == null && heli == null && !item.IsMulticolorReserved ? SeekerBeetle.Get(view) : null;
            if (beetle != null) beetle.PlayEntry();
            flap = kind == PowerUpKind.Seeker && !item.IsMulticolorReserved && FireworkRocket.LanternArt && FireworkRocket.HasFlap(view.sprite);
            if (kind == PowerUpKind.Seeker && frames == null && beetle == null && heli == null && !flap) PowerUpVfx.PlaySeekerWhirl(view.transform, settings.seekerSeconds, PowerUpVfx.Whirl.arrivalWind);      // vento enquanto gira e pousa
            Apply();
        }

        void Apply()
        {
            // peça já reservada por outra combinação (o globo transformou esta peça): só o salto de entrada, sem giro
            var spin = !item.IsMulticolorReserved;
            // o barril tem o tempo dele: o salto de entrada é comprimido para caber no giro
            var beat = tnt && spin ? time * settings.ArrivalSeconds(kind) / Mathf.Max(0.05f, Total) : time;
            settings.ArrivalPose(kind, beat, out var scale, out var phase, spin && kind != PowerUpKind.Bomb && !ColorPotion.IsRest(view != null ? view.sprite : null));      // a bomba não gira ao chegar: só o salto de entrada
            if (flap) view.transform.localScale = SteadyScale();      // já nasce no tamanho do tabuleiro: só as asas mexem
            else if (!capsule && top == null) view.transform.localScale = Vector3.Scale(restScale, new Vector3(scale.x, scale.y, 1f));
            if (tnt)
            {
                var turn = spin ? TntBox.ArrivalFrame(time / Mathf.Max(0.05f, Total)) : null;
                if (turn != null) { view.sprite = turn; Rear(turn); }
            }
            else if (globe)
            {
                var twist = spin ? LightGlobe.ArrivalFrame(time / Mathf.Max(0.05f, settings.ArrivalSeconds(kind))) : null;
                if (twist != null) view.sprite = twist;
            }
            else if (flap) { var wing = spin ? FireworkRocket.FlapFrame(restSprite, time / Mathf.Max(0.05f, Total) * Mathf.Max(1f, Mathf.Round(Total / FireworkRocket.ArrivalFlapBeatSeconds))) : null; if (wing != null) view.sprite = wing; }
            else if (frames != null && spin) view.sprite = frames[Mathf.FloorToInt(phase * frames.Length) % frames.Length];
            // color bomb sem quadros de giro: o medalhão gira no próprio plano e para na posição de repouso
            else if ((kind == PowerUpKind.Ball || kind == PowerUpKind.Seeker) && spin && top == null && beetle == null && heli == null && !flap) view.transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, -phase * 360f);
        }

        // Escala de repouso descontando o estica e encolhe que o Animator da peça (bonus_appear) aplica no pai do desenho.
        Vector3 SteadyScale()
        {
            var now = view.transform.parent != null ? view.transform.parent.localScale : Vector3.one;
            return new Vector3(restScale.x * holderScale.x / Mathf.Max(0.01f, now.x), restScale.y * holderScale.y / Mathf.Max(0.01f, now.y), restScale.z);
        }

        // o barril TNT usa o tempo dele (TntBox.ArrivalSeconds), não o da bomba antiga
        float Total => item.IsMulticolorReserved ? settings.popSeconds : tnt ? TntBox.ArrivalSeconds : settings.ArrivalSeconds(kind);

        void LateUpdate()
        {
            if (!running) return;
            if (item == null) { running = false; return; }
            if (!ready) { Resolve(); if (!ready) return; }
            if (view == null || (item.destroying && !item.IsMulticolorReserved) || (fly != null && fly.IsFlying))
            {
                if (capsule && view != null) LineV2Entry.Finish(view);      // usada no meio do giro: volta à pose parada
                End(); return;
            }
            time += Time.deltaTime;
            var total = Total;
            if (time >= total) { End(); return; }
            Apply();
        }

        void End()
        {
            if (running && ready && view != null)
            {
                view.transform.localScale = restScale;
                if ((kind == PowerUpKind.Ball || kind == PowerUpKind.Seeker) && frames == null) view.transform.localRotation = restRotation;
                // quem já decolou troca os próprios quadros; não devolve o desenho parado por cima
                if (frames != null && restSprite != null && (fly == null || !fly.IsFlying)) { view.sprite = restSprite; if (tnt) Rear(restSprite); }
                if (flap && restSprite != null && (fly == null || !fly.IsFlying)) view.sprite = restSprite;
            }
            running = false; ready = false;
        }

        // O prefab da bomba desenha o mesmo sprite numa segunda camada atrás (Sprite/Sprite): ela gira junto.
        void Rear(Sprite sprite)
        {
            var child = view.transform.Find("Sprite");
            var rear = child != null ? child.GetComponent<SpriteRenderer>() : null;
            if (rear != null) rear.sprite = sprite;
        }

        void OnDisable() => End();
    }

    public static class PowerUpMerge
    {
        /// Junção de dois power-ups antes da combinação: brilho atrás de cada um, giro no próprio eixo e uma volta de um em
        /// volta do outro. Termina com os dois exatamente como estavam (posição, escala, ordem de desenho).
        static bool IsLine(Item item) => item.currentType == ItemsTypes.HORIZONTAL_STRIPED || item.currentType == ItemsTypes.VERTICAL_STRIPED;

        public static IEnumerator Play(Item first, Item second)
        {
            if (first == null || second == null || !PowerUpVfx.IsAvailable) yield break;
            PowerUpVfx.ArmComboFire(first, second);      // line + line / line + bomba: feixes com o fogo do Cross-X
            PowerUpArrivalMotion.Stop(first); PowerUpArrivalMotion.Stop(second);
            if (LineBombCombo.Replaces(first, second)) yield break;
            // line + line: sem junção; sai direto um feixe na horizontal e outro na vertical
            if (IsLine(first) && IsLine(second)) yield break;      // bomba + linha: a órbita do combo já é a junção
            if (PowerUpVfxPlayer.BombDuoReplaces(first, second)) yield break;      // bomba + bomba: unem direto, sem o giro (PowerUpVfxPlayerBombDuo.cs)
            // Fogo de artifício: com line cleaner ou bomba ele não gira parado, sai direto voando com o redemoinho de vento e
            // fogo (SeekerBeetle). Com outro fogo de artifício, depois do giro vem a carga azul e a subida (SuperLaunch).
            bool seekerA = first.currentType == ItemsTypes.MARMALADE, seekerB = second.currentType == ItemsTypes.MARMALADE;
            var firework = SeekerBeetle.Firework && (seekerA || seekerB);
            if (firework && seekerA != seekerB)
            {
                var cargo = (seekerA ? second : first).currentType;
                if (cargo == ItemsTypes.PACKAGE || cargo == ItemsTypes.HORIZONTAL_STRIPED || cargo == ItemsTypes.VERTICAL_STRIPED) yield break;
            }
            if (firework && seekerA && seekerB && FireworkRocket.LanternArt) yield break;      // lanterna + lanterna: sem o giro de um em volta do outro
            var a = first.GetSpriteRenderer(); var b = second.GetSpriteRenderer();
            if (a == null || b == null) yield break;
            var player = PowerUpVfx.Player;
            // o giro acontece no centro da casa onde a combinação vai disparar (a da primeira peça)
            var home = first.square != null ? first.square.transform.position : a.transform.position;
            home.z = a.transform.position.z;
            var plan = PowerUpVfx.PlayMerge(a.transform, b.transform, home);
            if (player == null || plan == null) yield break;
            ColorPotion.MergeSound();      // o vento do giro parado

            Vector3 positionA = a.transform.position, positionB = b.transform.position;
            Vector3 scaleA = a.transform.localScale, scaleB = b.transform.localScale;
            int layerA = a.sortingLayerID, layerB = b.sortingLayerID, orderA = a.sortingOrder, orderB = b.sortingOrder;
            bool animA = first.anim != null && first.anim.enabled, animB = second.anim != null && second.anim.enabled;
            if (first.anim != null) first.anim.enabled = false;
            if (second.anim != null) second.anim.enabled = false;
            a.sortingLayerName = player.sortingLayer; b.sortingLayerName = player.sortingLayer;
            try
            {
                for (var t = 0f; t < plan.Seconds; t += Time.deltaTime)
                {
                    if (a == null || b == null || !a.gameObject.activeInHierarchy || !b.gameObject.activeInHierarchy) break;
                    plan.Pose(t, out var pa, out var pb, out var sa, out var sb, out var aInFront);
                    a.transform.position = pa; b.transform.position = pb;
                    a.transform.localScale = Vector3.Scale(scaleA, new Vector3(sa.x, sa.y, 1f));
                    b.transform.localScale = Vector3.Scale(scaleB, new Vector3(sb.x, sb.y, 1f));
                    a.sortingOrder = aInFront ? player.MergeFrontOrder : player.MergeBackOrder;
                    b.sortingOrder = aInFront ? player.MergeBackOrder : player.MergeFrontOrder;
                    yield return null;
                }
            }
            finally
            {
                plan.Cancel();
                if (a != null)
                {
                    a.transform.position = positionA; a.transform.localScale = scaleA;
                    a.sortingLayerID = layerA; a.sortingOrder = orderA;
                }
                if (b != null)
                {
                    b.transform.position = positionB; b.transform.localScale = scaleB;
                    b.sortingLayerID = layerB; b.sortingOrder = orderB;
                }
                if (first != null && first.anim != null) first.anim.enabled = animA;
                if (second != null && second.anim != null) second.anim.enabled = animB;
            }
            if (firework && seekerA && seekerB && first != null && second != null) yield return SuperLaunch(first, second, home);
        }

        // Giro + giro: os dois somem e um foguete só cresce com a aura azul, sobe reto deixando o rastro forte e some por
        // cima. Quando ele some o jogo segue, e os três voos do grupo voltam como foguetes pequenos (SeekerBeetle).
        static IEnumerator SuperLaunch(Item first, Item second, Vector3 home)
        {
            var main = first.GetComponentInChildren<SeekerBeetle>(false);
            if (main == null) yield break;
            var gone = false;
            if (!main.LaunchSuper(home, () => gone = true)) yield break;
            main.HideForCombo();
            var other = second.GetComponentInChildren<SeekerBeetle>(false);
            if (other != null) other.HideForCombo();
            for (var t = 0f; !gone && t < 2.5f; t += Time.deltaTime) yield return null;
        }
    }
}
