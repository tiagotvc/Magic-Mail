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

using System.Linq;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.System.Utils;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using UnityEngine;

namespace SweetSugar.Scripts.TargetScripts.TargetSystem
{
    public class TargetCounter
    {
          public GameObject targetPrefab;
        TargetGUI boundGui;

        public int count;
        int Savecount;
        public Sprite extraObject;
        public Sprite[] extraObjects;
        public int color;
        public TargetContainer targetLevel;
        public CollectingTypes collectingAction;
        public bool NotFinishUntilMoveOut;
        private bool showScores;
        private int countALlsquares;

        public TargetCounter(GameObject _target, int _count, Object[] _extraObject, int color, TargetContainer argTargetLevel, bool _NotFinishUntilMoveOut,
            TargetObject targetObject, LevelData owner = null)
        {
            targetPrefab = _target;
            count = _count;
            if(argTargetLevel.name == "Stars" && targetObject.ShowTheScoreForStar.ShowTheScore)
            {
                showScores = targetObject.ShowTheScoreForStar.ShowTheScore;
                if (targetObject.CountDrawer.count == 1) count = LevelData.THIS.star1; 
                if (targetObject.CountDrawer.count == 2) count = LevelData.THIS.star2; 
                if (targetObject.CountDrawer.count == 3) count = LevelData.THIS.star3; 
            }
            targetLevel = argTargetLevel;
            extraObjects = (Sprite[]) _extraObject;
            if (extraObjects != null && extraObjects.Length > 0)
            {
                var uiSprite = targetObject.sprites.FirstOrDefault(i => i.uiSprite == true);
                extraObject = extraObjects[0];
                if (uiSprite != null) extraObject = uiSprite.icon;
            }
            if (targetLevel.name == "SolidBlock")
                extraObject = targetLevel.defaultSprites.SelectMany(group => group.sprites).FirstOrDefault(s => s.uiSprite)?.icon ?? extraObject;
            RoyalAves.Effects.Soft3DTargetVisuals.Resolve(this);
            count = targetLevel.name == "RoutePotions" && owner != null
                ? RoyalAves.Gameplay.PendingElementCounts.Potions(owner)
                : targetLevel.name == "SortingSignals" && owner != null
                ? RoyalAves.Gameplay.PendingElementCounts.Signals(owner)
                : targetLevel.name == "Safe" && owner != null
                ? RoyalAves.Gameplay.SafeFootprint.Count(owner)
                : targetLevel.name == "Inkwell" && owner != null
                ? RoyalAves.Gameplay.InkwellCell.CountCells(owner)
                : targetLevel.name == "IceBlock" && owner != null
                ? RoyalAves.Gameplay.IceLayer.CountCells(owner)
                : targetLevel.name == "MailCubby" && owner != null
                ? RoyalAves.Gameplay.MailCubbyCell.CountLetters(owner)
                : targetLevel.name == "FlyingLetters" && owner != null
                ? RoyalAves.Gameplay.ItemFlyingLetter.CountLetters(owner)
                : targetLevel.name == "Mailbags" && owner != null
                ? RoyalAves.Gameplay.ItemMailbag.CountBags(owner)
                : targetLevel.name == "SugarSquare" && RoyalAves.Gameplay.BlockerGoals.HasBushGrass(owner)
                ? RoyalAves.Gameplay.BlockerGoals.GrassLeft(owner) : GetCountForSquares(false);
            NotFinishUntilMoveOut = _NotFinishUntilMoveOut;
            Savecount = count;
            this.color = color;
            collectingAction = argTargetLevel.collectAction;
        }

        private int GetCountForSquares(bool subLevel)
        {
            // Correio Mágico: com arbusto na fase, a grama conta também a que ele ainda vai plantar (e é contada direto no
            // tabuleiro, porque a que nasce no meio da partida não entra na lista de TargetComponent).
            if (targetLevel.name == "SugarSquare")
            {
                var playing = LevelManager.THIS != null ? LevelManager.THIS.levelData : null;
                if (RoyalAves.Gameplay.BlockerGoals.HasBushGrass(playing))
                    return count = RoyalAves.Gameplay.BlockerGoals.GrassLeft(playing);
            }
            if (targetLevel.name == "RoutePotions")
                return subLevel && LevelManager.THIS != null && LevelManager.THIS.field != null
                    ? LevelManager.THIS.field.GetComponentsInChildren<RoyalAves.Gameplay.RouteCentralCell>().Sum(c => 4-c.BrokenCount)/4 : count;
            if (targetLevel.name == "SortingSignals")
                return subLevel && LevelManager.THIS != null && LevelManager.THIS.field != null
                    ? LevelManager.THIS.field.GetComponentsInChildren<RoyalAves.Gameplay.SortingSignalCell>().Length : count;

            if (targetLevel.name == "Safe")
                return subLevel && LevelManager.THIS != null && LevelManager.THIS.field != null
                    ? LevelManager.THIS.field.GetComponentsInChildren<RoyalAves.Gameplay.SafeCell>().Length : count;
            if (targetLevel.name == "Inkwell")
                return subLevel && LevelManager.THIS != null && LevelManager.THIS.field != null
                    ? LevelManager.THIS.field.GetComponentsInChildren<RoyalAves.Gameplay.InkwellCell>().Length : count;
            if (targetLevel.name == "FlyingLetters" || targetLevel.name == "RoutePotions" || targetLevel.name == "Mailbags" || targetLevel.name == "BagOpenings") return count;
            // Ice and the mail cabinet start from authored cells, not scene components absent from
            // the start popup. Each delivered letter decrements the cabinet goal exactly once.
            if (targetLevel.name == "IceBlock" || targetLevel.name == "MailCubby")
                return subLevel ? GetSquareTargetCount(true) : count;
            if (targetLevel != null && targetLevel.setCount == TargetSystem.SetCount.FromLevel)
            {
                if (targetLevel.collectAction == CollectingTypes.Destroy || targetLevel.collectAction == CollectingTypes.Clear)
                {
                    count = GetSquareTargetCount(false);
                    return GetSquareTargetCount(subLevel);
                }
                if (targetLevel.collectAction == CollectingTypes.Spread) return GetSquareSpreadCount(subLevel);
            }
            return count;
        }

        private int GetSquareSpreadCount(bool subLevel)
        {
            int countJelly;
            countALlsquares = LevelManager.THIS.fieldBoards.Sum(i => i.GetSquares().Where(x => x.IsAvailable()).Count());
            int countALl;
            if(!subLevel)
            {
                countJelly = LevelManager.THIS.fieldBoards.Sum(i => i.GetSquares().Sum(x => x.GetSpriteRenderers().Distinct().Sum(y => extraObjects.Count(z => z == y.sprite))));
                countALl = LevelManager.THIS.fieldBoards.Sum(i => i.GetSquares().Where(x => x.IsAvailable()).Count());
            }
            else
            {
                countJelly = LevelManager.THIS.field.GetSquares().Sum(x => x.GetSpriteRenderers().Sum(y => extraObjects.Count(z => z == y.sprite)));
                countALl = LevelManager.THIS.field.GetSquares().Where(x => x.IsAvailable()).Count();
            }
            return countALl - countJelly;
        }
        
        private int GetSquareTargetCount(bool subLevel)
        {
            var targetComponents = ComponentCache.GetAllComponentsOfType<TargetComponent>();
            int totalCount = 0;
            
            for (int i = 0; i < targetComponents.Length; i++)
            {
                var targetComponent = targetComponents[i];
                var parcel = targetComponent.GetComponent<RoyalAves.Gameplay.ParcelStackLayer>();
                if (parcel != null && !parcel.CountsAsObjective) continue;
                var ink = targetComponent.GetComponent<RoyalAves.Gameplay.InkFloorLayer>();
                if (ink != null && !ink.CountsAsObjective) continue;
                var ice = targetComponent.GetComponent<RoyalAves.Gameplay.IceLayer>();
                if (ice != null && !ice.CountsAsObjective) continue;
                var mailCubby = targetComponent.GetComponent<RoyalAves.Gameplay.MailCubbyCell>();
                if (mailCubby != null && !mailCubby.CountsAsObjective) continue;
                
                // Skip if we're checking sublevel and component is not in the current field
                if (subLevel)
                {
                    var fieldComponent = targetComponent.GetComponent<IField>();
                    if (fieldComponent == null || fieldComponent.GetField() != LevelManager.THIS.field)
                        continue;
                }
                
                var squareItem = targetComponent.GetComponent<ISquareItemCommon>();
                if (squareItem == null)
                    continue;
                    
                var spriteRenderers = squareItem.GetSpriteRenderers();
                for (int j = 0; j < spriteRenderers.Length; j++)
                {
                    var sprite = spriteRenderers[j].sprite;
                    // Count if sprite matches any in extraObjects
                    // Several damage states can share a sprite. Count the layer once.
                    if (extraObjects.Any(candidate => candidate == sprite))
                        totalCount++;
                }
            }
            
            return totalCount;
        }

        public void OnCheckTarget(GameObject obj, Sprite spr)
        {
            if (targetLevel.name == "SortingSignals") return;
            if (targetLevel.name == "Safe") return;
            if (targetLevel.name == "FlyingLetters" || targetLevel.name == "RoutePotions" || targetLevel.name == "Mailbags" || targetLevel.name == "BagOpenings") return;
            var item = obj.GetComponent<ISquareItemCommon>();
            var spriteRenderers = item.GetSpriteRenderers();
            if (collectingAction == CollectingTypes.ReachBottom && !item.IsBottom()) return;
            // Matches and specials also check whole cells directly. Parcels collect exclusively
            // in the final-completion callback, never through the generic sprite flight path.
            var objects = spriteRenderers.Where(x =>
                x.GetComponent<RoyalAves.Gameplay.InkwellCell>() == null &&
                x.GetComponent<RoyalAves.Gameplay.ParcelStackLayer>() == null &&
                x.GetComponent<RoyalAves.Gameplay.InkFloorLayer>() == null &&
                x.GetComponent<RoyalAves.Gameplay.IceLayer>() == null &&
                x.GetComponent<RoyalAves.Gameplay.MailCubbyCell>() == null &&
                x.GetComponent<RoyalAves.Gameplay.FrankingMachineCell>() == null &&
                extraObjects.Any(i => i == x.sprite)).ToArray();
            if (objects.Count() > 0 && count > 0)
            {
                var animCompLinkObject = objects.OrderByDescending(i=>i.sortingOrder).First().gameObject;
                var square = animCompLinkObject.GetComponent<Square>();
                if (LevelManager.THIS.animateItems.Any(i => square != null && i.linkObjectHash == square.hashCode)) return;
                // Correio Mágico: o que quebra só quebra e conta; voa até o painel apenas o que sai inteiro (ingrediente que
                // chega embaixo). A mesma casa é conferida mais de uma vez por golpe, daí o intervalo.
                if (collectingAction != CollectingTypes.ReachBottom)
                {
                    if (square != null)
                    {
                        if (brokenAt.TryGetValue(square, out var when) && Time.time - when < 0.7f) return;
                        brokenAt[square] = Time.time;
                    }
                    CountBroken();
                    return;
                }
                Vector3 pos = TargetGUI.GetTargetGUIPosition(extraObject.name);
                var itemAnim = new GameObject();
                var animComp = itemAnim.AddComponent<AnimateItems>();
                LevelManager.THIS.animateItems.Add(animComp);
                if (square != null) animComp.linkObjectHash = square.hashCode;
                animComp.target = true;
                animComp.InitAnimation(animCompLinkObject, pos, obj.transform.localScale, () => { 
                    changeCount(-1);
                }, destination: boundGui!=null && boundGui.gameObject.activeInHierarchy ? boundGui : null);
            }

            if (targetLevel.name == "Stars")
            {
                if(!showScores) count = Savecount - LevelManager.THIS.stars;
                else count = Savecount - LevelManager.Score;
                if (count < 0) count = 0;
            }
        }

        readonly global::System.Collections.Generic.Dictionary<Square, float> brokenAt = new global::System.Collections.Generic.Dictionary<Square, float>();

        /// Correio Mágico: algo do objetivo quebrou: o ícone do painel dá um pulinho e o número desce um.
        public void CountBroken()
        {
            if (boundGui != null && boundGui.gameObject.activeInHierarchy) boundGui.PlayCollectionArrival();
            changeCount(-1);
        }

        public void changeCount(int i)
        {
            count += i;
            if (count < 0) count = 0;
            if(!LevelManager.THIS.DragBlocked && count == 0) LevelManager.THIS.CheckWinLose();
        }

        public int GetCount(bool game=false)
        {
            if(!IsTargetStars() && !game)
            {
                var countForSquares = GetCountForSquares(false);
                if (countForSquares < 0) countForSquares = 0;
                return countForSquares;
            }
            else if (!IsTargetStars() && game)
            {
                if (targetLevel.collectAction == CollectingTypes.Spread) return countALlsquares - count;
                return count;
            }

            return count;
        }

        public virtual bool IsTargetReachedSublevel()
        {
            if (targetLevel.CanSwithSublevel) return true;
            if (targetLevel.collectAction == CollectingTypes.ReachBottom && LevelManager.THIS.field.IngredientsByEditor)
            {
                if (LevelManager.THIS.field.GetItems().Count(i => i.currentType == ItemsTypes.INGREDIENT) == 0) return true;
            }
            return GetCountForSquares(true) <= 0;
        }

        public virtual bool IsTotalTargetReached()
        {
            return GetCountForSquares(false) <= 0;
        }

        public void BindGUI(TargetGUI targetGui)
        {
            boundGui=targetGui;
            if (targetLevel.name == "Stars" && !showScores)
            {
                var stars = GameObject.Find("ProgressBar").transform.Find("Stars");
                var star = stars.GetChild(Savecount - 1).gameObject;
                LeanTween.Framework.LeanTween.delayedCall(star, 5f, () => { LeanTween.Framework.LeanTween.scale(star, Vector3.one * 1.2f, 0.4f).setLoopPingPong().setRepeat(4); }).setRepeat(-1);
            }
        }

        public string GetTargetName() => targetLevel.name;

        public bool IsTargetStars() => GetTargetName() == "Stars";

        public void CheckTarget(Item[] items)
        {
                foreach (var item in items)
                {
                    if (item != null)
                        OnCheckTarget(item.gameObject, item.GetSprite());
                }
        }

        public void CheckTarget(Square[] squares, bool afterDestroy=true)
        {
            if(targetLevel.collectAction == CollectingTypes.Spread)
            {
                if (squares.SelectMany(i => i.GetSpriteRenderers().Select(x=>x.sprite)).Any(i=>extraObjects.Any(x=>x==i)))
                {
                    foreach (var item in squares)
                    {
                        if (item != null && item.type == SquareTypes.EmptySquare) item.SetType(SquareTypes.JellyBlock, 1, SquareTypes.NONE, 1);
                    }
                }
            }
            else if (targetLevel.collectAction == CollectingTypes.Clear && !afterDestroy)
            {
                var obj = ComponentCache.GetAllComponentsOfType<TargetComponent>().Where(i => extraObjects.Any(x =>
                {
                    var spriteRenderer = i.GetComponent<SpriteRenderer>();
                    return spriteRenderer != null && x == spriteRenderer.sprite;
                }));
                foreach (var component in obj)
                {
                    if(component.GetComponent<Square>().IsCleared())
                    {
                        OnCheckTarget(component.gameObject, component.GetComponent<Square>().GetSprite());
                    }
                }
            }
            else if (targetLevel.collectAction != CollectingTypes.Clear)
                foreach (var item in squares)
                    OnCheckTarget(item.gameObject, item.GetSprite());
        }

        public void CheckBottom()
        {
            var sqList = LevelManager.THIS.field.GetBottomRow();
                foreach (var hItem in sqList)
                {
                    if (hItem.Item == null || hItem.Item.falling) continue;
                    var obj = hItem.Item;
                    var sprName = obj.GetSprite().name;
                    if(extraObjects.Any(i=>i.name == sprName))
                    {
                        OnCheckTarget(obj.gameObject, obj.GetSprite());
                        obj.DestroyBehaviour();
                    }
                }
        }
    }
}
