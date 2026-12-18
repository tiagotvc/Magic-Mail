// // ©2015 - Present Candy Smith
// // All rights reserved
// // Redistribution of this software is strictly not allowed.
// // Copy of this software can be obtained from unity asset store only.
// // THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// // IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// // FITNESS FOR A PARTICULAR PURPOSE AND NON-INFRINGEMENT. IN NO EVENT SHALL THE
// // AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// // LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// // OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// // THE SOFTWARE.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Effects;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.System.Utils;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SweetSugar.Scripts.Items
{
    /// <summary>
    /// Item multicolor
    /// </summary>
    public class ItemMulticolor : Item, IItemInterface
    {
        // public bool Combinable;
        public bool ActivateByExplosion;
        public bool StaticOnStart;

        public GameObject LightningPrefab;
        private bool jellySpread;

        private bool activated;

        // The fast spin while the bomb is active (RoyalAvesColorBombSpinBuilder fills this with the 12 frames of the
        // rotation sheet). The icon renderer is cached because Item's own renderer field is private.
        public Sprite[] SpinFrames;
        const float SpinFrameTime = 0.018f;
        SpriteRenderer iconRenderer;
        Coroutine spinRoutine;
        bool finishSpinCycle;
        Sprite restingSprite;
        Vector3 spinRestScale, spinRestPosition;
        Quaternion spinRestRotation;
        // Som de quando a color bomb é usada. Vazio = Resources/Audio/ColorBombCast (e, se faltar, o som antigo).
        public AudioClip CastSound;
        static AudioClip volleySound;
        static bool volleySoundLoaded;
        static AudioClip defaultCastSound;
        static bool castSoundLoaded;
        bool spinPoseSaved, spinAnimatorWasEnabled;
        float combinationScale=1f;
        // Combinação de dois light balls com a sequência cinematográfica (órbita, vórtice, ondas): só visual + ritmo da destruição.
        bool doubleCombo, raisedAboveDim;
        int raisedLayer, raisedOrder;
        Vector3 orbitOffset;
        float orbitScale=1f;
        PowerUpVfxPlayer.DoubleBallPlan doublePlan;
        const float DoubleCombinationScale=1.3f;
        const int DoubleMarkBatchSize=16;
        readonly List<Lightning> electricArcs = new List<Lightning>();
        MulticolorSpinTrail sourceTrail;
        bool appearing;
        bool sourceVisualExploded;
        float appearanceTime;
        Vector3 appearanceScale;
        const float AppearanceDuration = .28f;
        // Correio Mágico: uso novo do orbe (giro 3D, branco, quicadas, lasers um a um e estouro junto). Ver LightBallLaser.
        RoyalAves.Effects.LightBallLaser laser;
        bool laserAnimSaved, laserUsed;

        public void PlayAppearance()
        {
            EndAppearance();
            if (iconRenderer == null) iconRenderer = GetSpriteRenderer();
            if (iconRenderer == null) return;
            appearanceScale = iconRenderer.transform.localScale;
            appearanceTime = 0f;
            appearing = true;
            iconRenderer.transform.localScale = appearanceScale * .12f;
        }

        public static float AppearanceScaleAt(float progress)
        {
            progress = Mathf.Clamp01(progress);
            return progress < .6f
                ? Mathf.Lerp(.12f, 1.13f, 1f - Mathf.Pow(1f - progress / .6f, 3f))
                : Mathf.Lerp(1.13f, 1f, Mathf.SmoothStep(0f, 1f, (progress - .6f) / .4f));
        }

        void LateUpdate()
        {
            if (!appearing) return;
            if (destroying || activated || iconRenderer == null) { EndAppearance(); return; }
            appearanceTime += Time.deltaTime;
            iconRenderer.transform.localScale = appearanceScale * AppearanceScaleAt(appearanceTime / AppearanceDuration);
            if (appearanceTime >= AppearanceDuration) EndAppearance();
        }

        void EndAppearance()
        {
            if (appearing && iconRenderer != null) iconRenderer.transform.localScale = appearanceScale;
            appearing = false;
        }

        public override void InitItem()
        {
            ClearSelection();
            Phase = SequencePhase.Idle;
            TargetCount = MarkedCount = 0;
            sourceVisualExploded = false;
            laserUsed = false;
            doubleCombo = false;
            jellySpread = false;
            EndAppearance();
            base.InitItem();
            EndSpin();
            RoyalAves.Effects.ArcaneStone.Attach(this);          // Pedra Arcana: energia nas fissuras e esfera de energia no uso
            RoyalAves.Effects.PowerUpJewelShine.Attach(this, RoyalAves.Effects.JewelShineKind.Talisman);      // feixe de luz, glow e fumaça mágica
            ColorBombIdleGlow.Attach(this);      // brilho permanente enquanto está parada no tabuleiro
            // The visible sprite is on the child "Sprite", not on this root GameObject.
            if (iconRenderer == null) iconRenderer = GetComponentInChildren<SpriteRenderer>();
            activated = false;
        }

        public enum SequencePhase { Idle, Marking, Charged, Detonating, Finished, Cancelled }
        public SequencePhase Phase { get; private set; }
        public int TargetCount { get; private set; }
        public int MarkedCount { get; private set; }
        public bool IsSpinning => spinRoutine != null || (laser != null && laser.Running);
        public int ActiveArcCount => electricArcs.Count(arc => arc != null && arc.gameObject.activeInHierarchy);
#if UNITY_EDITOR
        public static event Action<ItemMulticolor, string, Item> AuditEvent;
        public static event Action<Item> ActualExplosion;
        internal static void ObserveExplosion(Item item) => ActualExplosion?.Invoke(item);
#endif
        void Trace(string action, Item target = null)
        {
#if UNITY_EDITOR
            AuditEvent?.Invoke(this, action, target);
#endif
        }

        sealed class MarkedTarget
        {
            public Item Item;
            public SelectionHighlight Highlight;
            public ElectricChargeParticles Charge;
        }
        readonly List<Item> reservations = new List<Item>();
        readonly List<MarkedTarget> markedTargets = new List<MarkedTarget>();
        Coroutine selectionPulse;
        readonly List<SelectionHighlight> activeHighlights = new List<SelectionHighlight>();
        Item pairedMulticolor;
        AnimateItems sequenceBarrier;
        LevelManager sequenceManager;

        public override void Check(Item item1, Item item2)
        {
            if (activated || (IsMulticolorReserved && MulticolorOwner != this)) return;
            if (item2 == null) { Destroy(item1, null); return; }
            if (!item2.Combinable && item2.currentType != ItemsTypes.MULTICOLOR) return;
            StartSelection(item2, item2.color);
        }

        public void Destroy(Item item1, Item item2)
        {
            if (activated || (IsMulticolorReserved && MulticolorOwner != this)) return;
            if (square == null) return;
            if (square.IsItemLocked) { square.DestroyBlock(); StopDestroy(); return; }
            int color = explodedItem != null ? explodedItem.color : LevelManager.THIS.levelData.RandomPieceColor();
            StartSelection(item2, item2 != null ? item2.color : color);
        }

        void StartSelection(Item partner, int color)
        {
            if (activated || square == null) return;
            if (square.IsItemLocked) { square.DestroyBlock(); StopDestroy(); return; }
            activated = true;
            jellySpread = square.type == SquareTypes.JellyBlock || partner?.square?.type == SquareTypes.JellyBlock;
            Phase = SequencePhase.Marking;
            sequenceManager = LevelManager.THIS;
            var barriers = RoyalAves.Gameplay.ImpactBarrierSnapshot.Capture(square.field);
            bool doubleBomb = partner != null && partner.currentType == ItemsTypes.MULTICOLOR;
            bool dynamitePair=partner!=null && partner.currentType==ItemsTypes.PACKAGE;
            if(dynamitePair)
                color=field.GetItems().Where(i=>i!=null && i.currentType==ItemsTypes.NONE && !i.destroying &&
                    !i.IsMulticolorReserved && i.square!=null && !i.square.IsItemLocked)
                    .GroupBy(i=>i.color).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key)
                    .Select(g=>g.Key).DefaultIfEmpty(color).First();
            IEnumerable<Item> candidates = doubleBomb ? (IEnumerable<Item>)field.GetItems() : field.GetItemsByColor(color);
            var eligible=candidates.Where(i=>i!=this && i!=partner && !i.IsMulticolorReserved && !i.destroying &&
                (doubleBomb || i.currentType==ItemsTypes.NONE) && (!dynamitePair || !i.square.IsItemLocked));
            var items=(dynamitePair?eligible:barriers.FilterItems(square,eligible)).Distinct().ToList();
            if (partner != null && partner != this && !partner.IsMulticolorReserved) items.Add(partner);
            TargetCount = items.Count;
            MarkedCount = 0;
            pairedMulticolor = doubleBomb ? partner : null;
            Claim(this);
            foreach (var item in items) Claim(item);
            sequenceBarrier = gameObject.AddComponent<AnimateItems>();
            sequenceBarrier.target = true;
            sequenceManager.animateItems.Add(sequenceBarrier);
            bool cinematic = doubleBomb && partner is ItemMulticolor && PowerUpVfx.IsAvailable;
            doubleCombo = cinematic;
            if (cinematic) ((ItemMulticolor)partner).doubleCombo = true;
            if (!doubleBomb && RoyalAves.Effects.LightBallLaser.Wants(iconRenderer)) BeginLaser();
            else BeginSpin(cinematic?1f:doubleBomb?DoubleCombinationScale:1f);
            if(pairedMulticolor is ItemMulticolor paired)paired.BeginSpin(cinematic?1f:DoubleCombinationScale);
            Trace("Begin");
            var convertTo = partner != null && !doubleBomb ? partner.currentType : ItemsTypes.NONE;
            var castClip=CastSound!=null?CastSound:RoyalAves.Audio.GameSounds.TalismanCast;
            if (laser != null && RoyalAves.Effects.LightBallLaser.ChargeClip != null) castClip = RoyalAves.Effects.LightBallLaser.ChargeClip;      // laser novo: carga subindo de tom
            SoundBase.Instance?.PlayOneShot(castClip!=null?castClip:SoundBase.Instance.colorBombExpl);
            StartCoroutine(RunSelection(items, partner, convertTo, doubleBomb, barriers));
        }

        void Claim(Item item)
        {
            if (item == null) return;
            item.ReserveForMulticolor(this);
            if (!reservations.Contains(item)) reservations.Add(item);
        }

        void Unclaim(Item item)
        {
            if (item == null) return;
            item.ReleaseFromMulticolor(this);
            reservations.Remove(item);
        }

        IEnumerator RunSelection(List<Item> items, Item partner, ItemsTypes convertTo, bool doubleBomb,
            RoyalAves.Gameplay.ImpactBarrierSnapshot barriers)
        {
            bool completed = false;
            try
            {
                if (doubleCombo) yield return RunDoubleCombo(items, barriers);
                else
                {
                bool laserCast = laser != null;
                if (laserCast) yield return RunLaser(items, partner, convertTo);
                // Rajada: o talismã carrega um instante, dispara um projétil para cada peça ao mesmo tempo e as peças
                // quebram quando eles chegam (sem a marcação uma a uma nem a espera do giro).
                bool volley = !laserCast && !doubleBomb && PowerUpVfx.LightBallVolley;
                if (volley)
                {
                    var windup = PowerUpVfx.LightBallVolleyWindup;
                    if (windup > 0f) yield return new WaitForSeconds(windup);
                    SoundBase.Instance?.PlayOneShot(RoyalAves.Audio.GameSounds.TalismanVolley);
                }
                if(doubleBomb)yield return MarkDoubleTargets(items);
                else if (!laserCast) foreach (var original in items)
                {
                    var item = original;
                    if (item == null || !item.gameObject.activeSelf) continue;
                    if (convertTo != ItemsTypes.NONE && item != partner && item.currentType == ItemsTypes.NONE && !item.square.IsItemLocked)
                    {
                        Unclaim(item);
                        item.NextType = convertTo == ItemsTypes.HORIZONTAL_STRIPED || convertTo == ItemsTypes.VERTICAL_STRIPED
                            ? (Random.value < .5f ? ItemsTypes.HORIZONTAL_STRIPED : ItemsTypes.VERTICAL_STRIPED) : convertTo;
                        Item created = null;
                        item.powerUpFormationMatch = false;
                        item.ChangeType(next => { created = next; Claim(next); }, false, false);
                        if (created == null) { Claim(item); }
                        else item = created;
                    }
                    CreateLightning(transform.position, item.transform.position, item.transform, true);
                    if (volley) { MarkTarget(item); continue; }
                    yield return new WaitForSeconds(Lightning.TravelTime);
                    MarkTarget(item);
                    yield return new WaitForSeconds(BeamStepDelay - Lightning.TravelTime);
                }
                Phase = SequencePhase.Charged;
                Trace("AllMarked");
                if(pairedMulticolor is ItemMulticolor spinningPartner)spinningPartner.finishSpinCycle=true;
                if (volley) yield return new WaitForSeconds(PowerUpVfx.LightBallVolleySeconds);
                else if (!laserCast) yield return FinishMarkingSpin();
                if(pairedMulticolor is ItemMulticolor finishingPartner)
                    while(finishingPartner.spinRoutine!=null)yield return null;

                // Hard boundary: no beam, spinning frame or orbiting charge survives into detonation.
                EndSpin();
                if(pairedMulticolor is ItemMulticolor finishedPartner)finishedPartner.EndSpin();
                foreach (var target in markedTargets)
                {
                    if (target.Charge != null) { target.Charge.Clear(); target.Charge = null; }
                    Restore(target.Highlight);
                }
                Phase = SequencePhase.Detonating;
                Trace("RaysOff");
                if (laserUsed && RoyalAves.Effects.LightBallLaser.BurstClip != null) SoundBase.Instance?.PlayOneShot(RoyalAves.Effects.LightBallLaser.BurstClip);      // estouro de todas juntas
                // clarão branco no lugar da bola, que abre num anel
                if (laserUsed) RoyalAves.Effects.LightBallBurst.Play(iconRenderer != null ? iconRenderer.transform.position : transform.position,
                    field.squareWidth, iconRenderer != null ? iconRenderer.sortingLayerID : 0);
                ExplodeSourceVisual();
                if (pairedMulticolor is ItemMulticolor paired) paired.ExplodeSourceVisual();
                if (doubleBomb && LevelManager.THIS.AdditionalSettings.DoubleMulticolorDestroySquaresAndSpreadJelly)
                {
                    foreach (var cell in barriers.Filter(square, field.squaresArray))
                    {
                        if (cell.type == SquareTypes.SolidBlock) cell.DestroyBlock();
                        if (jellySpread) cell.SetType(SquareTypes.JellyBlock, 1, SquareTypes.NONE, 1);
                    }
                }
                for (int i = 0; i < markedTargets.Count; i++)
                {
                    var target = markedTargets[i];
                    var item = target.Item;
                    Restore(target.Highlight);
                    if (item == null || !item.gameObject.activeSelf || item == pairedMulticolor) continue;
                    Unclaim(item);
                    item.dontDestroyOnThisMove = false;
                    item.dontDestroyForThisCombine = false;
                    item.globalExplEffect = false;
                    item.needFall = false;
                    item.NextType = ItemsTypes.NONE;
                    if (jellySpread) item.square?.SetType(SquareTypes.JellyBlock, 1, SquareTypes.NONE, 1);
                    Trace("Detonate", item);
                    if (!PowerUpVfx.IsAvailable) ElectricChargeParticles.Discharge(item.transform.position, field.squareWidth, ElectricPieceColor(item.color));
                    item.DestroyItem(true, true, this, false);
                }
                }
                if (pairedMulticolor is ItemMulticolor other && other.gameObject.activeSelf)
                {
                    Unclaim(other);
                    other.ExplodeMarkedSource();
                }
                Phase = SequencePhase.Finished;
                Trace("SourceDetonate", this);
                completed = true;
                Unclaim(this);
                ClearSelection();
                sequenceManager.FindMatches();
                ExplodeMarkedSource();
            }
            finally
            {
                if (!completed)
                {
                    Phase = SequencePhase.Cancelled;
                    Trace("Cancelled");
                    // Correio Mágico: sem isto a bola cancelada ficava girando para sempre.
                    EndSpin();
                    if (pairedMulticolor is ItemMulticolor cancelledPartner) cancelledPartner.EndSpin();
                    ClearSelection();
                    if (gameObject.activeSelf) { activated = false; StopDestroy(); }
                }
            }
        }

        // Correio Mágico: carga girando, um laser de cada vez (como se escolhesse as peças), pausa, e o estouro junto
        // acontece no fluxo normal logo depois (Detonating).
        void BeginLaser()
        {
            EndAppearance();
            PowerUpArrivalMotion.Stop(this);
            if (anim != null && !laserAnimSaved) { spinAnimatorWasEnabled = anim.enabled; anim.enabled = false; laserAnimSaved = true; }
            laserUsed = true;
            laser = RoyalAves.Effects.LightBallLaser.Begin(iconRenderer, field.squareWidth);
        }

        IEnumerator RunLaser(List<Item> items, Item partner, ItemsTypes convertTo)
        {
            yield return new WaitForSeconds(RoyalAves.Effects.LightBallLaser.Windup);
            var step = RoyalAves.Effects.LightBallLaser.StepFor(items.Count);
            var reach = Mathf.Min(step, RoyalAves.Effects.LightBallLaser.Reach);
            // estalos elétricos em ritmo próprio (não um por raio), do primeiro ao último raio
            int zaps = 0;
            float firstRay = Time.time;
            // os raios saem pelo relógio (um a cada "step"), não por espera quadro a quadro: uma espera curta dessas
            // dura no mínimo um quadro e atrasaria cada raio
            float nextRay = firstRay;
            var arriving = new Queue<KeyValuePair<Item, float>>();      // peça e instante em que o raio chega nela
            foreach (var original in items)
            {
                var item = original;
                if (item == null || !item.gameObject.activeSelf) continue;
                while (Time.time < nextRay)
                {
                    while (arriving.Count > 0 && Time.time >= arriving.Peek().Value) MarkTarget(arriving.Dequeue().Key);
                    yield return null;
                }
                nextRay += step;
                if (convertTo != ItemsTypes.NONE && item != partner && item.currentType == ItemsTypes.NONE && !item.square.IsItemLocked)
                {
                    Unclaim(item);
                    item.NextType = convertTo == ItemsTypes.HORIZONTAL_STRIPED || convertTo == ItemsTypes.VERTICAL_STRIPED
                        ? (Random.value < .5f ? ItemsTypes.HORIZONTAL_STRIPED : ItemsTypes.VERTICAL_STRIPED) : convertTo;
                    Item created = null;
                    item.powerUpFormationMatch = false;
                    item.ChangeType(next => { created = next; Claim(next); }, false, false);
                    if (created == null) { Claim(item); }
                    else item = created;
                }
                if (laser != null) laser.Fire(item.transform);
                if (Time.time - firstRay >= RoyalAves.Effects.LightBallLaser.ZapTime(zaps))
                {
                    var zap = RoyalAves.Effects.LightBallLaser.LaserClip(zaps++);
                    if (zap != null) SoundBase.Instance?.PlayOneShot(zap);
                }
                arriving.Enqueue(new KeyValuePair<Item, float>(item, Time.time + reach));
            }
            while (arriving.Count > 0)
            {
                while (Time.time < arriving.Peek().Value) yield return null;
                MarkTarget(arriving.Dequeue().Key);
            }
            while (Time.time < nextRay) yield return null;
            // pausa em silêncio: os raios somem, as peças ficam acesas e a luz da bola se recolhe até o estouro
            if (laser != null) laser.Gather();
            yield return new WaitForSeconds(RoyalAves.Effects.LightBallLaser.Hold);
        }

        // Dois light balls: os globos giram um em volta do outro até colapsar no centro (posições dadas pelo roteiro do VFX),
        // explodem, e cada peça é destruída quando a onda da sua faixa de distância chega nela. Quais peças são destruídas e
        // como (DestroyItem, blocos, geleia) é o mesmo da sequência antiga.
        IEnumerator RunDoubleCombo(List<Item> items, RoyalAves.Gameplay.ImpactBarrierSnapshot barriers)
        {
            var twin = (ItemMulticolor)pairedMulticolor;
            var live = items.Where(i => i != null && i.gameObject.activeSelf && i != twin).ToList();
            Vector3 homeA = iconRenderer != null ? iconRenderer.transform.position : transform.position;
            Vector3 homeB = twin.iconRenderer != null ? twin.iconRenderer.transform.position : twin.transform.position;
            doublePlan = PowerUpVfx.PlayDoubleLightBall(iconRenderer != null ? iconRenderer.transform : transform,
                twin.iconRenderer != null ? twin.iconRenderer.transform : twin.transform,
                live.Select(i => i.transform.position).ToList(), live.Select(i => PieceColors.Of(i)).ToList());
            var plan = doublePlan;
            foreach (var item in live)
            {
                markedTargets.Add(new MarkedTarget { Item = item, Highlight = new SelectionHighlight() });
                MarkedCount++; Trace("Marked", item);
            }
            if (plan != null)
            {
                for (float t = 0f; t < plan.ExplodeAt; )
                {
                    t += Time.deltaTime;
                    plan.Pose(t, out var a, out var b, out var scaleA, out var scaleB, out var aInFront);
                    ApplyOrbit(a - homeA, scaleA);
                    twin.ApplyOrbit(b - homeB, scaleB);
                    // órbita deitada: o globo que passa na frente é desenhado por cima do outro
                    if (raisedAboveDim && iconRenderer != null) iconRenderer.sortingOrder = aInFront ? plan.FrontOrder : plan.BackOrder;
                    if (twin.raisedAboveDim && twin.iconRenderer != null) twin.iconRenderer.sortingOrder = aInFront ? plan.BackOrder : plan.FrontOrder;
                    yield return null;
                }
            }
            Phase = SequencePhase.Charged;
            Trace("AllMarked");
            EndSpin();
            twin.EndSpin();
            Phase = SequencePhase.Detonating;
            Trace("RaysOff");
            ExplodeSourceVisual();
            twin.ExplodeSourceVisual();
            if (LevelManager.THIS.AdditionalSettings.DoubleMulticolorDestroySquaresAndSpreadJelly)
            {
                foreach (var cell in barriers.Filter(square, field.squaresArray))
                {
                    if (cell.type == SquareTypes.SolidBlock) cell.DestroyBlock();
                    if (jellySpread) cell.SetType(SquareTypes.JellyBlock, 1, SquareTypes.NONE, 1);
                }
            }
            var order = live.Select(i => new KeyValuePair<Item, float>(i, plan != null && i != null ? plan.HitTime(i.transform.position) : 0f))
                .OrderBy(pair => pair.Value).ToList();
            float wave = 0f;
            for (int next = 0; next < order.Count; )
            {
                while (next < order.Count && order[next].Value <= wave) { DetonateDoubleTarget(order[next].Key); next++; }
                if (next >= order.Count) break;
                yield return null;
                wave += Time.deltaTime;
            }
        }

        void DetonateDoubleTarget(Item item)
        {
            if (item == null || !item.gameObject.activeSelf || item == pairedMulticolor) return;
            Unclaim(item);
            item.dontDestroyOnThisMove = false;
            item.dontDestroyForThisCombine = false;
            item.globalExplEffect = false;
            item.needFall = false;
            item.NextType = ItemsTypes.NONE;
            if (jellySpread) item.square?.SetType(SquareTypes.JellyBlock, 1, SquareTypes.NONE, 1);
            Trace("Detonate", item);
            item.DestroyItem(true, true, this, false);
        }

        // Deslocamento (em mundo) e escala do globo durante a órbita; o giro (SpinCor) soma isto à pose dele.
        void ApplyOrbit(Vector3 worldOffset, float scale)
        {
            orbitOffset = worldOffset; orbitScale = scale;
            if (spinRoutine != null || iconRenderer == null || !spinPoseSaved) return;
            iconRenderer.transform.localScale = Vector3.Scale(spinRestScale, new Vector3(combinationScale * orbitScale, combinationScale * orbitScale, 1));
            iconRenderer.transform.localPosition = spinRestPosition + OrbitLocal();
        }

        Vector3 OrbitLocal()
        {
            var parent = iconRenderer != null ? iconRenderer.transform.parent : null;
            return parent != null ? parent.InverseTransformVector(orbitOffset) : orbitOffset;
        }

        void ClearSelection()
        {
            PowerUpVfx.CancelLightBall(transform);
            if (doublePlan != null && Phase != SequencePhase.Finished) doublePlan.Cancel();
            doublePlan = null;
            EndSpin();
            if(pairedMulticolor is ItemMulticolor paired && paired!=this)paired.EndSpin();
            if (selectionPulse != null) StopCoroutine(selectionPulse);
            selectionPulse = null;
            foreach (var target in markedTargets)
            {
                Restore(target.Highlight);
                if (target.Charge != null) target.Charge.Clear();
            }
            markedTargets.Clear();
            activeHighlights.Clear();
            foreach (var item in reservations.ToArray()) Unclaim(item);
            reservations.Clear();
            if (sequenceManager != null && sequenceBarrier != null) sequenceManager.animateItems.Remove(sequenceBarrier);
            if (sequenceBarrier != null) UnityEngine.Object.Destroy(sequenceBarrier);
            sequenceBarrier = null;
            pairedMulticolor = null;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Phase != SequencePhase.Finished && Phase != SequencePhase.Idle)
            {
                Phase = SequencePhase.Cancelled;
                Trace("Cancelled");
            }
            ClearSelection();
        }

        void ExplodeMarkedSource()
        {
            if (IsMulticolorReserved) Unclaim(this);
            ExplodeSourceVisual();
            NextType = ItemsTypes.NONE;
            dontDestroyOnThisMove = false;
            dontDestroyForThisCombine = false;
            DestroyBehaviour();
        }

        void ExplodeSourceVisual()
        {
            if (sourceVisualExploded) return;
            sourceVisualExploded = true;
            // laser novo: sem o estouro de raios antigo, só a energia saindo do desenho (PowerUpEnergyExit abaixo)
            if (!doubleCombo && !laserUsed && !PowerUpVfx.DetonateLightBall(transform))
            {
                ElectricChargeParticles.Flash(transform.position, field.squareWidth * .85f);
                ElectricChargeParticles.Discharge(transform.position, field.squareWidth);
            }
            EndSpin();
            EndAppearance();
            if (anim != null) anim.enabled = false;
            foreach (var renderer in GetSpriteRenderers())
                if (!doubleCombo && renderer != null && renderer.enabled && renderer.sprite != null) PowerUpEnergyExit.Play(renderer);
            HideSprites(true);
            Trace("SourceVisualDetonate", this);
        }

        const float BeamStepDelay = 0.08f;

        IEnumerator MarkDoubleTargets(List<Item> items)
        {
            // Broad simultaneous waves mark the board quickly; only beam travel separates waves.
            for(int start=0;start<items.Count;start+=DoubleMarkBatchSize)
            {
                int end=Mathf.Min(start+DoubleMarkBatchSize,items.Count);
                for(int i=start;i<end;i++)if(items[i]!=null&&items[i].gameObject.activeSelf)
                    CreateLightning(transform.position,items[i].transform.position,items[i].transform,true);
                yield return new WaitForSeconds(Lightning.TravelTime);
                for(int i=start;i<end;i++)if(items[i]!=null&&items[i].gameObject.activeSelf)MarkTarget(items[i]);
            }
        }

        void MarkTarget(Item item)
        {
            // laser novo: a peça acende pelo próprio LightBallLaser, sem o contorno amarelo
            var highlight=laser!=null?new SelectionHighlight():MakeHighlight(item);activeHighlights.Add(highlight);
            // com o laser novo a peça escolhida fica só acesa, sem as faíscas em volta
            markedTargets.Add(new MarkedTarget{Item=item,Highlight=highlight,Charge=laser!=null?null:ElectricChargeParticles.Charge(item.transform,field.squareWidth)});
            MarkedCount++;Trace("Marked",item);
            if(selectionPulse==null)selectionPulse=StartCoroutine(PulseOutlines(activeHighlights));
        }

        static Color ElectricPieceColor(int color)
        {
            switch (color)
            {
                case 0: return new Color(.7f, .32f, 1f);
                case 1: return new Color(1f, .76f, .16f);
                case 2: return new Color(.35f, 1f, .28f);
                case 3: return new Color(1f, .22f, .25f);
                case 4: return new Color(.2f, .65f, 1f);
                default: return new Color(.4f, .85f, 1f);
            }
        }
        const float PulsePeriod = 0.3f;
        // Neon: a bright inner outline and a wider, softer halo behind it.
        const float OutlineSpread = 1.065f;
        const float HaloSpread = 1.18f;
        const float HaloStrength = 0.4f;
        static readonly Color NeonColor = new Color(1f, .84f, .5f, 1f);

        // The yellow copies drawn under a selected piece (one per sprite of the piece), and the piece's own orders, so
        // they can be put back when it explodes.
        private class SelectionHighlight
        {
            public readonly List<OutlineCopy> Outlines = new List<OutlineCopy>();
            public readonly List<(SpriteRenderer renderer, int order)> Raised = new List<(SpriteRenderer, int)>();
        }

        private class OutlineCopy
        {
            public SpriteRenderer Renderer;
            public float Spread;
            public float Strength;
            public float Born;
            public bool Surface;
        }

        // Each sprite of the piece gets a bigger neon copy under it. Raising the piece one order makes the copy show as an
        // outline that follows the piece's own silhouette.
        private static SelectionHighlight MakeHighlight(Item item)
        {
            var highlight = new SelectionHighlight();
            var artwork=item.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled && r.sprite!=null).ToArray();
            var top=artwork.OrderBy(r=>SortingLayer.GetLayerValueFromID(r.sortingLayerID)).ThenBy(r=>r.sortingOrder).LastOrDefault();
            if(top==null)return highlight;
            int topLayer=top.sortingLayerID, surfaceOrder=top.sortingOrder+2;
            foreach (var renderer in artwork)
            {
                var order = renderer.sortingOrder;
                highlight.Outlines.Add(MakeCopy(renderer, HaloSpread, HaloStrength, order));
                highlight.Outlines.Add(MakeCopy(renderer, OutlineSpread, 1f, order));
                renderer.sortingOrder = order + 1;
                highlight.Raised.Add((renderer, order));
                // The original implementation only outlined the back of the piece.
                // This tight overlay lights its actual face above the original artwork.
                var surface=MakeCopy(renderer,1f,1f,surfaceOrder);
                surface.Renderer.sortingLayerID=topLayer;
                surface.Surface=true;surface.Born=Time.time;
                surface.Renderer.name="MarkedPieceGlow";
                surface.Renderer.sharedMaterial=TargetChargeMaterial();
                highlight.Outlines.Add(surface);
            }
            return highlight;
        }

        // One shared material: a flat neon silhouette (RoyalAves/NeonSilhouette), so the colour of the piece's art doesn't show.
        static Material neonMaterial, targetChargeMaterial;
        static Material TargetChargeMaterial()
        {
            if(targetChargeMaterial==null)targetChargeMaterial=Resources.Load<Material>("ElectricEffects/TargetCharge");
            return targetChargeMaterial;
        }

        private static Material NeonMaterial()
        {
            if (neonMaterial == null)
            {
                // Shader.Find só acha no celular o que entrou no build: a cópia em Resources/Shaders garante que entre.
                // Sem ele, "new Material(null)" dava erro no meio da light ball (giro infinito e buracos no tabuleiro).
                var shader = Shader.Find("RoyalAves/NeonSilhouette");
                if (shader == null) shader = Resources.Load<Shader>("Shaders/NeonSilhouette");
                if (shader == null) { Debug.LogWarning("Shader RoyalAves/NeonSilhouette não encontrado; o destaque sai sem neon."); shader = Shader.Find("Sprites/Default"); }
                neonMaterial = new Material(shader);
                neonMaterial.SetColor("_NeonColor", NeonColor);
            }
            return neonMaterial;
        }

        private static OutlineCopy MakeCopy(SpriteRenderer renderer, float spread, float strength, int order)
        {
            var copy = new GameObject("SelectOutline");
            copy.transform.SetParent(renderer.transform, false);
            var outline = copy.AddComponent<SpriteRenderer>();
            outline.sprite = renderer.sprite;
            outline.flipX = renderer.flipX;
            outline.flipY = renderer.flipY;
            outline.sharedMaterial = NeonMaterial();
            outline.color = Color.white;
            outline.sortingLayerID = renderer.sortingLayerID;
            outline.sortingOrder = order;
            outline.transform.localScale = Vector3.one * spread;
            return new OutlineCopy { Renderer = outline, Spread = spread, Strength = strength };
        }

        // Bright at the start of each pulse, fading but never gone, then bright again.
        private IEnumerator PulseOutlines(List<SelectionHighlight> highlights)
        {
            while (true)
            {
                var phase = (Time.time % PulsePeriod) / PulsePeriod;
                var intensity = Mathf.Lerp(1f, 0.7f, phase);
                foreach (var highlight in highlights)
                    foreach (var outline in highlight.Outlines)
                    {
                        if (outline.Renderer == null) continue;
                        var color = Color.white;
                        float age=Time.time-outline.Born;
                        float impact=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.14f));
                        float sustained=.72f+.10f*Mathf.Sin(age*Mathf.PI*2/PulsePeriod);
                        color.a=outline.Surface?Mathf.Lerp(sustained,1,impact):intensity*outline.Strength;
                        outline.Renderer.color = color;
                        outline.Renderer.transform.localScale = Vector3.one * (outline.Surface?1: outline.Spread + 0.015f * intensity);
                    }
                yield return null;
            }
        }

        private static void Restore(SelectionHighlight highlight)
        {
            foreach (var outline in highlight.Outlines)
                if (outline.Renderer != null)
                {
                    outline.Renderer.enabled=false;outline.Renderer.sprite=null;
                    Destroy(outline.Renderer.gameObject);
                }
            foreach (var (renderer, order) in highlight.Raised)
                if (renderer != null) renderer.sortingOrder = order;
            highlight.Outlines.Clear();
            highlight.Raised.Clear();
        }

        private Lightning CreateLightning(Vector3 pos1, Vector3 pos2, Transform target = null, bool hold = false)
        {
            if (target != null && PowerUpVfx.PlayLightBallBeam(transform, target, PieceColors.Of(target.GetComponentInParent<Item>()))) return null;
            var lightning = Lightning.Rent();
            if (lightning == null) return null;
            lightning.SetLight(pos1, pos2, square.field.squareWidth, hold, iconRenderer!=null?iconRenderer.transform:transform, target);
            electricArcs.Add(lightning);
            return lightning;
        }

        // The bomb spins fast for as long as it's active (from the moment it's touched until it explodes). Started once
        // per activation; EndSpin runs right before the bomb destroys itself, on every path that does so.
        private void BeginSpin(float scaleMultiplier=1f)
        {
            EndAppearance();
            PowerUpArrivalMotion.Stop(this);
            if(iconRenderer==null) iconRenderer=GetSpriteRenderer();
            if(iconRenderer!=null && !spinPoseSaved)
            {
                spinRestScale=iconRenderer.transform.localScale;
                spinRestPosition=iconRenderer.transform.localPosition;
                spinRestRotation=iconRenderer.transform.localRotation;
                spinPoseSaved=true;
                if(anim!=null) {spinAnimatorWasEnabled=anim.enabled;anim.enabled=false;}
            }
            combinationScale=scaleMultiplier;
            if(iconRenderer!=null&&spinPoseSaved)iconRenderer.transform.localScale=Vector3.Scale(spinRestScale,new Vector3(combinationScale,combinationScale,1));
            ElectricChargeParticles.Flash(transform.position, field.squareWidth);
            bool magic = doubleCombo || PowerUpVfx.PlayLightBallCharge(transform, iconRenderer != null ? iconRenderer.transform : transform);
            if (doubleCombo && iconRenderer != null && !raisedAboveDim)
            {
                raisedLayer = iconRenderer.sortingLayerID; raisedOrder = iconRenderer.sortingOrder; raisedAboveDim = true;
                PowerUpVfx.RaiseAboveDim(iconRenderer);
            }
            if (!magic && sourceTrail == null) sourceTrail = MulticolorSpinTrail.Rent(iconRenderer!=null?iconRenderer.transform:transform, field.squareWidth,
                Mathf.Max(1,SpinFrames != null ? SpinFrames.Length : 12)*SpinFrameTime);
            if (spinRoutine != null) return;
            finishSpinCycle = false;
            restingSprite = iconRenderer != null ? iconRenderer.sprite : null;
            spinRoutine = StartCoroutine(SpinCor());
        }

        // Marking owns the spin: complete its current revolution before releasing any target.
        private IEnumerator FinishMarkingSpin()
        {
            finishSpinCycle = true;
            while (spinRoutine != null) yield return null;
        }

        private void EndSpin()
        {
            if (laser != null) { laser.Finish(); laser = null; }
            if (laserAnimSaved) { if (anim != null) anim.enabled = spinAnimatorWasEnabled; laserAnimSaved = false; }
            if (sourceTrail != null) { sourceTrail.Release(); sourceTrail = null; }
            foreach (var arc in electricArcs)
                if (arc != null) arc.Release();
            electricArcs.Clear();
            if (spinRoutine != null) StopCoroutine(spinRoutine);
            spinRoutine = null;
            finishSpinCycle = false;
            var spinBlur = iconRenderer != null ? iconRenderer.GetComponent<RoyalAves.Effects.LightBallSpin>() : null;
            if (spinBlur != null) spinBlur.Hide();
            if (iconRenderer != null && restingSprite != null) iconRenderer.sprite = restingSprite;
            if(spinPoseSaved && iconRenderer!=null)
            {
                iconRenderer.transform.localScale=spinRestScale;
                iconRenderer.transform.localPosition=spinRestPosition;
                iconRenderer.transform.localRotation=spinRestRotation;
            }
            if(spinPoseSaved && anim!=null)anim.enabled=spinAnimatorWasEnabled;
            spinPoseSaved=false;
            combinationScale=1f;
            if (raisedAboveDim && iconRenderer != null) { iconRenderer.sortingLayerID = raisedLayer; iconRenderer.sortingOrder = raisedOrder; }
            raisedAboveDim = false;
            orbitOffset = Vector3.zero; orbitScale = 1f;
        }

        public static Vector2 SpinScaleAt(float age)
        {
            if(age<.09f)
            {
                float squeeze=Mathf.Sin(Mathf.Clamp01(age/.09f)*Mathf.PI);
                return new Vector2(1+squeeze*.09f,1-squeeze*.14f);
            }
            float rise=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.09f)/.13f));
            return new Vector2(1+rise*.16f,.98f-rise*.045f+Mathf.Sin(age*25)*.018f*rise);
        }

        private IEnumerator SpinCor()
        {
            float age=0,phase=0;
            var presence=PowerUpVfx.Presence;
            // Sem quadros de giro (medalhão novo): gira o próprio desenho no plano.
            bool hasFrames=SpinFrames!=null && SpinFrames.Length>0;
            float period=hasFrames ? SpinFrames.Length*SpinFrameTime : 360f/Mathf.Max(1f,Mathf.Abs(presence.ballSpin));
            // Light Ball V2 (48 quadros no eixo Y): gira muito rápido com motion blur, luz interna e esticão na altura
            var blur=hasFrames && iconRenderer!=null ? RoyalAves.Effects.LightBallSpin.Get(iconRenderer) : null;
            do
            {
                float dt=Time.deltaTime;age+=dt;
                float rate=Mathf.Lerp(.35f,1,Mathf.Clamp01(age/.16f));
                float speed=blur!=null?RoyalAves.Effects.LightBallSpin.Speed(age):rate/period;
                float previous=phase;phase+=dt*speed;
                if(iconRenderer!=null)
                {
                    if(blur!=null)blur.Step(SpinFrames,phase,speed,age,dt);
                    else if(hasFrames)iconRenderer.sprite=SpinFrames[Mathf.FloorToInt(phase*SpinFrames.Length)%SpinFrames.Length];
                    else if(!RoyalAves.Effects.ArcaneStone.On(this))iconRenderer.transform.localRotation=spinRestRotation*Quaternion.Euler(0,0,-phase*360f);   // a Pedra Arcana não roda no plano: quem gira é a energia por cima dela
                    var scale=blur!=null?RoyalAves.Effects.LightBallSpin.Pose(age):SpinScaleAt(age);
                    // Medalhão girando no plano: escala igual nos dois eixos, senão ele vira um oval rodando.
                    if(!hasFrames){float round=(scale.x+scale.y)*.5f;scale=new Vector2(round,round);}
                    // respira enquanto gira: encolhe um pouco e volta
                    scale*=1f-presence.ballBreath*(.5f-.5f*Mathf.Cos(age*Mathf.PI*2f*presence.ballBreathFrequency));
                    iconRenderer.transform.localScale=Vector3.Scale(spinRestScale,new Vector3(scale.x*combinationScale*orbitScale,scale.y*combinationScale*orbitScale,1));
                    // Convert board-cell lift into the sprite parent's coordinates; never move the logical cell.
                    float parentY=iconRenderer.transform.parent!=null?Mathf.Abs(iconRenderer.transform.parent.lossyScale.y):1;
                    float lift=field.squareWidth*.09f*Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.09f)/.13f));
                    iconRenderer.transform.localPosition=spinRestPosition+Vector3.up*(lift/Mathf.Max(.001f,parentY))+OrbitLocal();
                }
                if(sourceTrail!=null)sourceTrail.FollowPhase(phase);
                // Com quadros: termina a volta. Medalhão: para no próximo oitavo de volta, para a marcação não esperar mais do que antes.
                int steps=hasFrames?1:8;
                if(finishSpinCycle && Mathf.FloorToInt(phase*steps)>Mathf.FloorToInt(previous*steps))break;
                yield return null;
            }
            while(true);
            if(blur!=null)blur.Hide();
            spinRoutine=null;
        }

        public Item GetParentItem()
        {
            return transform.GetComponentInParent<Item>();
        }

        public bool IsExplodable()
        {
            return ActivateByExplosion;
        }

        public void SetOrder(int i)
        {
            var spriteRenderers = GetSpriteRenderers();
            var orderedEnumerable = spriteRenderers.OrderBy(x => x.sortingOrder).ToArray();
            for (int index = 0; index < orderedEnumerable.Length; index++)
            {
                var spr = orderedEnumerable[index];
                spr.sortingOrder = i + index;
            }
        }


    }
}
