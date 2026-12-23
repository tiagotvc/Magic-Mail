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
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Effects;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Items._Interfaces;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.Spawner;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.System.Pool;
using SweetSugar.Scripts.System.Utils;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SweetSugar.Scripts.Blocks
{
    public enum FindSeparating
    {
        NONE = 0,
        HORIZONTAL,
        VERTICAL
    }

//TODO: Add new target

    public enum SquareTypes
    {
        NONE = 0,
        EmptySquare,
        SugarSquare,
        WireBlock,
        SolidBlock,
        ThrivingBlock,
        JellyBlock,
        SpiralBlock,
        UndestrBlock,
        BigBlock,
        Marshmello,
        ChocoSpread,
        // Magic Mail elements. Append only: levels serialize this enum as an integer.
        MailCubby,
        FrankingMachine,
        IceBlock,
        EnchantedStone,
        Inkwell,
        Safe,
        PostalTape,
        RoutePotions,
        BagOpenings,
        SortingSignals,
    }
    
    //Added_feature
    public enum Spawners
    {
        None,
        SpiralBlock,
        TimeBomb,
        Ingredient,
        HORIZONTAL_STRIPED,
        VERTICAL_STRIPED,
        MARMALADE,
        MULTICOLOR
    }
    
    /// <summary>
    /// Handles square behaviour like destroying, generating item if the square empty, determines items directions, and obstacles behaviour
    /// </summary>
    public class Square : MonoBehaviour, ISquareItemCommon, IField, IMarmaladeTargetable
    {
        [Header("Score for destroying")]
        public int score;
        /// Item occupies this square
        public Item item;
        public Item Item
        {
            get { return item; }
            set
            {
                if (value == null)
                {
                    if (LevelManager.THIS.DebugSettings.FallingLog) DebugLogKeeper.Log(item + " set square " + name + " empty ", DebugLogKeeper.LogType.Falling);
                }
                else
                {
                    if (LevelManager.THIS.DebugSettings.FallingLog) DebugLogKeeper.Log(value + " set square " + name, DebugLogKeeper.LogType.Falling);
                }
                item = value;
                if(item != null)
                {
                    if (GetSubSquare().aboveItem && (item.GetSpriteRenderer().sortingOrder >= GetSpriteRenderer().sortingOrder || subSquares.Count>1 && subSquares[^2].mainRenderer.sortingOrder >= item.GetSpriteRenderer().sortingOrder))
                    {
                        item.GetComponent<IItemInterface>().SetOrder(GetDeepestSubSquareAboveItem().GetSpriteRenderer().sortingOrder );
                        var sortingOrder = item.GetSpriteRenderer().sortingOrder;
                        foreach (var subSquare in subSquares)
                        {
                            if(subSquare.aboveItem)
                            {
                                sortingOrder++;
                                subSquare.mainRenderer.sortingOrder = sortingOrder;
                            }
                        }
                    }
                    // Royal Aves: bloqueio que não deixa peça entrar (caixote) fica sempre NA FRENTE da peça da casa
                    else if (!GetSubSquare().aboveItem && !GetSubSquare().canMoveIn)
                    {
                        var lowest = subSquares.Where(s => s != null && !s.canMoveIn && s.mainRenderer != null).Select(s => s.mainRenderer.sortingOrder).DefaultIfEmpty(GetSpriteRenderer().sortingOrder).Min();
                        if (item.GetSpriteRenderer().sortingOrder >= lowest) item.GetComponent<IItemInterface>().SetOrder(lowest - 1);
                    }
                    else if (!GetSubSquare().aboveItem && item.GetSpriteRenderer().sortingOrder <= GetSpriteRenderer().sortingOrder)
                    {
                        item.GetComponent<IItemInterface>().SetOrder( GetSpriteRenderer().sortingOrder +1);
                    }
                }

                if (item == null && gameObject.activeSelf && isEnterPoint && LevelManager.GetGameStatus() != GameState.RegenLevel) StartCoroutine(CheckNullItem());
            }
        }
        /// position on the field
        public int row;
        public int col;
        /// square type
        public SquareTypes type;
        /// sprite of border
        private Sprite borderSprite;

        [Header("can item move inside the square")]
        public bool canMoveIn;
        [Header("can item fall out of the square")]
        public bool canMoveOut;
        [Header("cannot be destroyed by Item")]
        public bool cannotBeDestroy;
        [HideInInspector]
        public bool undestroyable;
        [Header("Size in squares")]
        public Vector2Int sizeInSquares = Vector2Int.one;
        [Header("Block overlap an item")]
        public bool aboveItem;
        /// EDITOR: direction of items
        [HideInInspector] public Vector2 direction;
        /// EDITOR: true - square is begging of the items flow
        [HideInInspector] public bool isEnterPoint;
        ///EDITOR: enter square for current sequence of the squares, Sequence is array of squares along with direction (all squares by column)
        [HideInInspector] public Square enterSquare;
        /// Next square by direction flow
        [HideInInspector] public Square nextSquare;
        /// teleport destination position
        [HideInInspector] public Vector2Int teleportDestinationCoord;
        /// teleport destionation square
        [HideInInspector] public Square teleportDestination;
        /// teleport started square
        [HideInInspector] public Square teleportOrigin;
        /// current field
        [HideInInspector] public FieldBoard field;
        /// mask for the top squares
        public GameObject mask;
        /// teleport effect gameObject
        public GameObject teleportEffect;
        /// teleport square object
        public TeleportDirector teleport;
        
        public Square mainSquareInGrid;  // main square in grid for big blocks

        //Add_feature
        [HideInInspector] public bool isSpawnerPoint;
        [HideInInspector] public SingleSpawn SpawnerType;
        [HideInInspector] public float SpawnPersentage = 0;
        [HideInInspector] public float SpawnPersentage_2 = 0;
        Spawners Prev = Spawners.None;
        public GameObject SpawnerObject;
        private Disperser Spawner;
        
        /// subsquares of the current square, obstacle or jelly
        public List<Square> subSquares = new List<Square>();
        /// if true - this square has enter square upper by items flow
        [HideInInspector] public bool linkedEnterSquare;
        [HideInInspector]
        public SpriteRenderer mainRenderer;
        private void Awake()//init some objects
        {
            mainRenderer = GetComponent<SpriteRenderer>();
            gameObject.AddComponent<ItemDebugInspector>();
            border = Resources.Load<GameObject>("Border");
        }

        
        void Start()//init some objects
        {
            if(mainSquare == null)
                name = "Square_" + col + "_" + row;
            if ((LevelData.THIS.IsTargetByActionExist(CollectingTypes.ReachBottom) || direction != Vector2.down) && enterSquare && type != SquareTypes.NONE)
            {
                if (orderInSequence == 0 && field.fieldData.levelSquares[row * field.fieldData.maxCols + col].separatorIndexes[3] == false)
                    CreateArrow(isEnterPoint);
                else if (direction != Vector2.down && isEnterPoint)
                    CreateArrow(isEnterPoint);
            }
            isSquareToClear = LevelManager.THIS.levelData.IsTargetByActionExist(CollectingTypes.Clear) && LevelManager.THIS.levelData.GetTargetSprites().Any(i => i.name == 
                                                                                                                                                                  mainRenderer.sprite.name);

        }
        /// <summary>
        /// Create animated arrow for bottom row
        /// </summary>
        /// <param name="enterPoint"></param>
        void CreateArrow(bool enterPoint)
        {
            var obj = Instantiate(Resources.Load("Prefabs/Arrow")) as GameObject;
            obj.transform.SetParent(transform);
            obj.transform.localScale = Vector3.one;
            obj.transform.localPosition = Vector3.zero + Vector3.down * 0.5f;
            if(enterPoint)
                obj.transform.localPosition = Vector3.zero - Vector3.down * 2f;
            var angle = Vector3.Angle(Vector2.down, direction);
            angle = Mathf.Sign(Vector3.Cross(Vector2.down, direction).z) < 0 ? (360 - angle) % 360 : angle;
            Vector2 pos = obj.transform.localPosition;
            pos = Quaternion.Euler(0, 0, angle) * pos;
            obj.transform.localPosition = pos;
            obj.transform.rotation = Quaternion.Euler(0, 0, angle);
            ParticleSystem.MainModule mainModule = obj.GetComponent<ParticleSystem>().main;
            mainModule.startRotation = -angle * Mathf.Deg2Rad;
            if(teleportDestination == null && teleportOrigin == null && !enterPoint)
                bottomRow = true;
        }
        /// <summary>
        /// Check is the square is empty
        /// </summary>
        /// <returns></returns>
        /// Royal Aves: começa a gerar peças nesta casa se ela é entrada e está vazia (entrada promovida em jogo).
        // Correio Mágico: casa esvaziada por power-up espera um pouco antes de receber peça (Item.PowerUpRefillHold).
        float refillHoldUntil;
        /// Até quando alguma casa do jogo está segurando a reposição (a jogada só termina depois disso).
        public static float RefillHoldUntilAny;
        public bool RefillHeld => Time.time < refillHoldUntil;
        public void HoldRefill(float seconds)
        {
            if (seconds <= 0f) return;
            refillHoldUntil = Mathf.Max(refillHoldUntil, Time.time + seconds);
            RefillHoldUntilAny = Mathf.Max(RefillHoldUntilAny, refillHoldUntil);
        }

        public void KickSpawn()
        {
            if (item == null && gameObject.activeInHierarchy && isEnterPoint && LevelManager.GetGameStatus() != GameState.RegenLevel) StartCoroutine(CheckNullItem());
        }

         IEnumerator CheckNullItem()
        {
            while (item == null)
            {

                if (!LevelManager.THIS.StopFall && !RefillHeld && !IsHaveSolidAbove() && !IsHaveItemsAbove() && isEnterPoint && item == null)
                {
                    if (isSpawnerPoint && !LevelManager.THIS.levelData.IsTotalTargetReached())
                    {
                        //if dispendser is not spawning ingredient
                        if (SpawnerType.SpawnersType != Spawners.Ingredient && SpawnerType.SpawnersType_2 != Spawners.Ingredient)
                        {
                            Spawners res = getSpawnersProbability(SpawnerType);
                            if (res != Spawners.None) Spawner.Animate();
                            switch (res)
                            {
                                case Spawners.None:
                                    GenItem();
                                    break;
                                case Spawners.SpiralBlock:

                                    GenItem(itemType: ItemsTypes.SPIRAL);

                                    break;
                                case Spawners.TimeBomb:

                                    GenItem(itemType: ItemsTypes.TimeBomb, noAnim:true);

                                    break;
                                case Spawners.Ingredient:
                                    GenItem(itemType: ItemsTypes.INGREDIENT, noAnim:true);
                                    break;
                                case Spawners.HORIZONTAL_STRIPED:
                                    GenItem(itemType: ItemsTypes.HORIZONTAL_STRIPED, noAnim:true);
                                    break;
                                case Spawners.VERTICAL_STRIPED:
                                    GenItem(itemType: ItemsTypes.VERTICAL_STRIPED, noAnim:true);
                                    break;
                                case Spawners.MARMALADE:
                                    GenItem(itemType: ItemsTypes.MARMALADE, noAnim:true);
                                    break;
                                case Spawners.MULTICOLOR:
                                    GenItem(itemType: ItemsTypes.MULTICOLOR, noAnim:true);
                                    break;
                                default:
                                    break;
                            }

                        }
                        else
                        {
                            //spawning ingredient
                            var IngredientSpawn = SpawnerType.IngredentSpawner_01;
                            if (SpawnerType.SpawnersType == Spawners.Ingredient)
                            {
                                IngredientSpawn = SpawnerType.IngredentSpawner_01;

                            }
                            else if (SpawnerType.SpawnersType_2 == Spawners.Ingredient)
                            {
                                IngredientSpawn = SpawnerType.IngredentSpawner_02;
                            }

                            //method use to spawn the ingredients one buy one
                            if (IngredientSpawn.Ingredient_01 && IngredientSpawn.Ingredient_02)
                            {
                                //CurrentIngredientType = IngredientType.ingredient_02;
                                if (!SpawnOneByOne)
                                {
                                    GenIngredientOneByOne();
                                    SpawnOneByOne = !SpawnOneByOne;
                                }
                                else SpawnOneByOne = !SpawnOneByOne;
                            }
                            else if (IngredientSpawn.Ingredient_01)
                            {
                                CurrentIngredientType = IngredientType.ingredient_01;
                                if (!SpawnOneByOne)
                                {
                                    GenIngredientOneByOne(CurrentIngredientType);
                                    SpawnOneByOne = !SpawnOneByOne;
                                }
                                else SpawnOneByOne = !SpawnOneByOne;
                            }
                            else if (IngredientSpawn.Ingredient_02)
                            {
                                CurrentIngredientType = IngredientType.ingredient_02;
                                if (!SpawnOneByOne)
                                {
                                    GenIngredientOneByOne(CurrentIngredientType);
                                    SpawnOneByOne = !SpawnOneByOne;
                                }
                                else SpawnOneByOne = !SpawnOneByOne;
                            }


                        }
                    }
                    else
                    {
                        GenItem();
                    }
                    //GenItem();
                }

                else if (IsHaveDestroybleObstacle())
                {
                    break;
                }

                yield return null;
            }
        }

        //Added_feature
        private bool SpawnOneByOne = false;

        private enum IngredientType
        {
            ingredient_01,
            ingredient_02
        }
        private IngredientType CurrentIngredientType = IngredientType.ingredient_01;


        //two function for creating the spawners like genitem
        //gen specific ingredient (only one ingredient spawn)
        private void GenIngredientOneByOne(IngredientType ingredientType)
        {
            //Check for item in field
            var allIngredientTargets = LevelManager.THIS.levelData.GetTargetCounters()
                .Where(i => i.collectingAction == CollectingTypes.ReachBottom && !i.IsTotalTargetReached()).ToArray();
            if (allIngredientTargets.Length == 0)
            {
                GenItem();
                return;
            }
            
            TargetCounter selectedTarget = null;
            if (allIngredientTargets.Length > 0)
            {
                //selectedTarget = allIngredientTargets[Random.Range(0, allIngredientTargets.Length)];
                var TargetsList = allIngredientTargets.Where(i => i.extraObject.name == "" + ingredientType).ToList();
                if (TargetsList.Count > 0)
                    selectedTarget = TargetsList[0];
            }

            var restCount = selectedTarget?.count ?? 0;
            var fieldCount = LevelManager.THIS.field.GetItems()?.Where(i => selectedTarget != null && selectedTarget.extraObjects.Any(x => x == i.GetSprite()))?.Count() ?? 0;
            fieldCount += LevelManager.THIS.animateItems.Where(i => selectedTarget != null && selectedTarget.extraObjects.Any(x => x == i.GetComponent<SpriteRenderer>().sprite)).Count();
            //var spawnAmount = selectedTarget?.targetPrefab.GetComponent<Item>().SpawnAmount.SpawnAmount ?? 0;

            if (fieldCount == 0)
            {
                if (!IsBottom())
                {
                    if (restCount - fieldCount > 0)
                    {
                        GenItem(itemType: ItemsTypes.INGREDIENT);
                    }
                    else
                    {
                        GenItem();
                    }
                }
                else
                {
                    GenItem();
                }
            }
            else
            {
                GenItem();
            }

        }
        //gen random among any ingredient (if two ingredient spawn)
        private void GenIngredientOneByOne()
        {
            //Check for item in field
            var allIngredientTargets = LevelManager.THIS.levelData.GetTargetCounters()
                .Where(i => i.collectingAction == CollectingTypes.ReachBottom && !i.IsTotalTargetReached()).ToArray();
            if (allIngredientTargets.Length == 0)
            {
                GenItem();
                return;
            }
            
            TargetCounter selectedTarget = null;
            if (allIngredientTargets.Length > 0)
            {
                selectedTarget = allIngredientTargets[Random.Range(0, allIngredientTargets.Length)];
                CurrentIngredientType = (IngredientType)Enum.Parse(typeof(IngredientType), selectedTarget.extraObject.name);
            }

            var restCount = selectedTarget?.count ?? 0;
            var fieldCount = LevelManager.THIS.field.GetItems()?.Where(i => selectedTarget != null && selectedTarget.extraObjects.Any(x => x == i.GetSprite()))?.Count() ?? 0;
            fieldCount += LevelManager.THIS.animateItems.Where(i => selectedTarget != null && selectedTarget.extraObjects.Any(x => x == i.GetComponent<SpriteRenderer>().sprite)).Count();

            if (fieldCount == 0)
            {
                if (!IsBottom())
                {
                    if (restCount - fieldCount > 0)
                    {
                        GenItem(itemType: ItemsTypes.INGREDIENT);
                    }
                    else
                    {
                        GenItem();
                    }
                }
                else
                {
                    GenItem();
                }
            }
            else
            {
                GenItem();
            }

        }


        private Spawners getSpawnersProbability(SingleSpawn singleSpawn)
        {
            int SpawnersCount = 0;
            Spawners res = Spawners.None;
            Dictionary<float, Spawners> resValue = new Dictionary<float, Spawners>() {
                { (singleSpawn.SpawnPersentage == 0)?(singleSpawn.SpawnPersentage + 0.0001f) : (singleSpawn.SpawnPersentage - 0.0001f)  ,singleSpawn.SpawnersType },
                {  singleSpawn.SpawnPersentage_2,singleSpawn.SpawnersType_2 }
            };

            foreach (KeyValuePair<float, Spawners> item in resValue.OrderBy(key => key.Value))
            {
                //Debug.Log("Key: " + author.Key + " , Value: " + author.Value);
                if (item.Value != Spawners.None)
                    SpawnersCount++;
            }

            float Rand = Random.value;

            if (Rand < resValue.Last().Key)
            {
                res = resValue.Last().Value;
            }
            else if (Rand < resValue.First().Key + resValue.Last().Key)
            {
                res = resValue.First().Value;
            }
            if (SpawnersCount >= 2)
                if (res == Prev)
                {
                    res = Spawners.None;
                }
                else
                {
                    Prev = res;
                }

            return res;
        }

        /// <summary>
        /// set mask for top squares
        /// </summary>
        public void SetMask()
        {
            if (isEnterPoint || teleportOrigin)
            {
                var m = Instantiate(mask, transform.position + Vector3.up * (field.squareHeight + 3.05f), Quaternion.identity, transform);
                var angle = Vector3.Angle(Vector2.down, direction);
                angle = Mathf.Sign(Vector3.Cross(Vector2.down, direction).z) < 0 ? (360 - angle) % 360 : angle;
                Vector2 pos = m.transform.localPosition;
                pos = Quaternion.Euler(0, 0, angle) * pos;
                m.transform.localPosition = pos;
                m.transform.rotation = Quaternion.Euler(0, 0, angle);
            }

        }

        /// <summary>
        /// Generate new item
        /// </summary>
        /// <returns>The item.</returns>
        /// <param name="falling">If set to <c>true</c> prepare for falling animation.</param>
        /// <param name="itemType"></param>
        /// <param name="color"></param>
        /// <param name="squareBlockItem"></param>
        public Item GenItem(bool falling = true, ItemsTypes itemType = ItemsTypes.NONE, int color = -1, ItemForEditor squareBlockItem=null,  bool noAnim = false)
        {
            if (IsNone() && !CanGoInto())
                return null;
            GameObject item = null;
            if (itemType == ItemsTypes.NONE)
            {
                if (LevelData.THIS.IsTargetByActionExist(CollectingTypes.ReachBottom) && !IsObstacle() &&
                    (!falling && !field.IngredientsByEditor || (falling && field.IngredientsByEditor)))
                {
                    var wantsToSetIngredientOnLevelDefault =
                        (LevelManager.THIS.levelData.generateIngredientOnlyFromSpawner && LevelManager.THIS.levelData.SpawnerExits) ? false : true;
                    
                    if (wantsToSetIngredientOnLevelDefault)
                    {
                        item = GetIngredientItem();
                    }
                }
                if(!item)
                    item = ObjectPooler.Instance.GetPooledObject("Item", this);
                if (LevelManager.THIS.DebugSettings.FallingLog) DebugLogKeeper.Log(item + " type by " + itemType, DebugLogKeeper.LogType.Falling, true );

            }
            else
            {
                item = ObjectPooler.Instance.GetPooledObject(itemType.ToString(), this);
                if(!noAnim)
                    item?.GetComponent<Item>().anim?.SetTrigger("bonus_appear");
            }
            if (item == null)
            {
                if (squareBlockItem != null) item = ObjectPooler.Instance.GetPooledObject(squareBlockItem.Item.name);
                if (itemType == ItemsTypes.INGREDIENT && (LevelManager.THIS.levelData.SpawnerExits))
                {
                    item = ObjectPooler.Instance.GetPooledObject("" + ((CurrentIngredientType == IngredientType.ingredient_01) ? "Ingredient1" : "Ingredient2"));
                }
                if (item == null)
                    Debug.LogError("there is no " + itemType + " in pool ");
            }
            Item itemComponent = item.GetComponent<Item>();
            itemComponent.RestoreBoardScale();
            if(LevelManager.THIS.levelData.GetTargetCounters().Any(i=> (i.collectingAction == CollectingTypes.Destroy || i.collectingAction==CollectingTypes.ReachBottom) && i.extraObject==itemComponent.GetSpriteRenderer().sprite))
            {
                var targetComponent = item.AddCachedComponent<TargetComponent>();
                targetComponent.field = field;
            }

            itemComponent.square = this;
            itemComponent.CheckPlusFive();
            IColorableComponent colorableComponent = item.GetComponent<IColorableComponent>();
            // Painted starter pieces must follow the same palette as refill pieces.
            if (color >= 0 && itemComponent.Combinable && itemType != ItemsTypes.MULTICOLOR &&
                !LevelManager.THIS.levelData.IsPieceColorEnabled(color))
                color = LevelManager.THIS.levelData.RandomPieceColor();
            if (color == -1)
                itemComponent.GenColor(colorGenerator);
            else if (colorableComponent != null) colorableComponent.SetColor(color); 
            itemComponent.field = field;
            itemComponent.needFall = falling;
            if(!falling)
            {
                item.transform.position = (Vector3) ((Vector2) transform.position) + Vector3.back * 0.2f;
            }
            if (LevelManager.THIS.gameStatus != GameState.Playing && LevelManager.THIS.gameStatus != GameState.Tutorial)
                Item = itemComponent;
            else if (!IsHaveFallingItemsAbove())
                Item = itemComponent;
            if (falling)
            {
                Vector3 startPos = GetReverseDirection();
                item.transform.position = transform.position + startPos * field.squareHeight + Vector3.back * 0.2f;
                itemComponent.JustCreatedItem = true;

            }
            else
            {
                itemComponent.JustCreatedItem = false;
            }
            if (LevelManager.THIS.DebugSettings.DestroyLog) DebugLogKeeper.Log(name + " gen item " + item.name + " color " + colorableComponent.color + " pos " + item.transform.position, DebugLogKeeper.LogType.Destroying);

            itemComponent.needFall = falling;
            itemComponent.StartFallingTo(itemComponent.GenerateWaypoints(this));
            // Correio Mágico: chegada dos power-ups (bomba gira, globo gira, hélice vai parando, line cleaner pulsa). Na montagem
            // da fase, ou sem o prefab dos efeitos, fica a entrada antiga.
            if (!noAnim && !RoyalAves.Effects.PowerUpArrivalMotion.Play(itemComponent))
            {
                if (itemComponent is ItemMulticolor multicolor) multicolor.PlayAppearance();
                if (itemComponent is ItemPackage package) package.PlayAppearance();
            }
            return itemComponent;
        }
        /// <summary>
        /// Generates ingredient
        /// </summary>
        /// <returns></returns>
        private GameObject GetIngredientItem()
        {
            GameObject item = null;
            var allIngredientTargets = LevelManager.THIS.levelData.GetTargetCounters()
                .Where(i => i.collectingAction == CollectingTypes.ReachBottom && !i.IsTotalTargetReached()).ToArray();
            if (allIngredientTargets.Length == 0) return item;
            TargetCounter selectedTarget = null;
            if(allIngredientTargets.Length>0)
            {
                selectedTarget = allIngredientTargets[Random.Range(0, allIngredientTargets.Length)];
            }

            var restCount = selectedTarget?.count??0;
            var fieldCount = LevelManager.THIS.field.GetItems()?.Where(i => selectedTarget != null && selectedTarget.extraObjects.Any(x=>x== i.GetSprite()))?.Count() ?? 0;
            fieldCount += LevelManager.THIS.animateItems.Where(i => selectedTarget != null && selectedTarget.extraObjects.Any(x=>x== i.GetComponent<SpriteRenderer>().sprite )).Count();
            var spawnAmount = selectedTarget.targetPrefab.GetComponent<Item>().SpawnAmount.SpawnAmount;
            if (fieldCount < spawnAmount)
            {
                if (!IsBottom())
                {
                    if (restCount - fieldCount > 0)
                    {
                        if (Random.Range(0, LevelManager.THIS.levelData.limit / 3) == 0)
                        {
                            item = ObjectPooler.Instance.GetPooledObject(selectedTarget.targetPrefab.name, this);
                            item.GetComponent<Item>().sprRenderer[0].sprite = selectedTarget.extraObject;
                        }
                    }
                }
            }

            return item;
        }


        /// <summary>
        /// set square with teleport
        /// </summary>
        public void SetTeleports()
        {
            if (teleportDestinationCoord != Vector2Int.one * -1)
            {
                var sq = field.GetSquare(teleportDestinationCoord);
                teleportDestination = sq;
                sq.teleportOrigin = this;
            }
        }
        /// set square with teleport
        public void CreateTeleports()
        {
            if (teleportDestination != null || teleportOrigin != null)
            {
                teleport = Instantiate(teleportEffect).GetComponent<TeleportDirector>();
                teleport.transform.SetParent(transform);
                teleport.SetTeleport(teleportDestination != null && teleportOrigin == null);
                var pos = new Vector2(0, -0.92f);
                var angle = Vector3.Angle(Vector2.down, direction);
                angle = Mathf.Sign(Vector3.Cross(Vector2.down, direction).z) < 0 ? (360 - angle) % 360 : angle;
                if (teleportOrigin != null) angle += 180;
                pos = Quaternion.Euler(0, 0, angle) * pos;
                teleport.transform.localPosition = pos;
                teleport.transform.rotation = Quaternion.Euler(0, 0, angle);
                CreateArrow(teleportOrigin);
            }
        }
        
        //Added_feature
        public void CreateSpawner()
        {
            if (SpawnerType.SpawnersType != Spawners.None)
            {
                Spawner = Instantiate(LevelManager.THIS.dispenserSpawner).GetComponent<Disperser>();
                Spawner.transform.SetParent(transform);
                Spawner.transform.localScale = new Vector3(1.6f, 1.6f, 1);
                Spawner.transform.localPosition = new Vector3(0, 1.6f, 0);
                Spawner.spawn = SpawnerType;
                Spawner.SetSpawnRenderer(SpawnerType);
                Spawner.SetRotation(SpawnerType.rotationType);
            }
        }
        
        /// <summary>
        /// set square direction on field creation
        /// </summary>
        public void SetDirection()
        {
            Square nextSq = null;
            if (teleportDestination != null) nextSq = teleportDestination;
            else if (direction == Vector2.down) nextSq = GetNeighborBottom(true);
            else if (direction == Vector2.up) nextSq = GetNeighborTop(true);
            else if (direction == Vector2.left) nextSq = GetNeighborLeft(true);
            else if (direction == Vector2.right) nextSq = GetNeighborRight(true);
//        if (!nextSq?.IsNone() ?? false)
            {
                nextSquare = nextSq;
            }
            CreateTeleports();
            //Added_feature
            CreateSpawner();
        }
    
        /// <summary>
        /// change square type
        /// </summary>
        /// <param name="sqBlock"></param>
        public void SetType(SquareBlocks sqBlock)
        {
            if(sqBlock.blocks.Count == 0)
                SetType(sqBlock.block, sqBlock.blockLayer, sqBlock.obstacle, sqBlock.obstacleLayer);
            else
            { 
                int typeCounter = 0;
                for (var index = 0; index < sqBlock.blocks.Count; index++)
                {
                    var squareTypese = sqBlock.blocks[index];
                    var prefabs = GetBlockPrefab(squareTypese.squareType);
                    if (index > 0 && squareTypese.squareType == sqBlock.blocks[index - 1].squareType) typeCounter++;
                    else typeCounter = 0;
                    // Old levels may still contain the retired fourth crate layer.
                    if (squareTypese.squareType == SquareTypes.SolidBlock &&
                        subSquares.Count(s => s.type == SquareTypes.SolidBlock) >= RoyalAves.Gameplay.ParcelStackLayer.MaxLayers) continue;
                    CreateSubblock(squareTypese.squareType, prefabs[Mathf.Clamp(typeCounter,0,prefabs.Length-1)], index, squareTypese);
                    if (type == SquareTypes.ChocoSpread)
                        type = SquareTypes.NONE;
                }
            }
        }

        public void SetType(SquareTypes _type, int sqLayer, SquareTypes obstacleType, int obLayer)
        {
            if (mainSquare == null)
                mainSquare = this;
            var prefabs = GetBlockPrefab(_type);
            if (_type == SquareTypes.SolidBlock)
                sqLayer = Mathf.Min(sqLayer, RoyalAves.Gameplay.ParcelStackLayer.MaxLayers);
            if (type != _type && type != SquareTypes.SolidBlock && type != SquareTypes.WireBlock && !IsTypeExist(_type) && IsAvailable())
            {
                for (var i = 0; i < sqLayer; i++)
                {
                    var prefab = prefabs[i];
                    if (prefab != null && _type != SquareTypes.EmptySquare && _type != SquareTypes.NONE)
                    {
                        var b = Instantiate(prefab);
                        LevelManager.THIS.levelData.SetSquareTarget(b, _type, prefab);
                        b.transform.SetParent(mainSquare.transform);
                        var square = b.GetComponent<Square>();
                        square.field = field;
                        b.transform.localScale = Vector2.one;
                        square.hashCode = GetHashCode();
                        b.transform.localPosition = new Vector3(0, 0, -0.01f);
                        b.GetComponent<SpriteRenderer>().sortingOrder = 0 + i + GetComponent<SpriteRenderer>().sortingOrder;
                        if (_type != SquareTypes.JellyBlock)
                            mainSquare.subSquares.Add(square);
                        else
                            mainSquare.subSquares.Insert(0, square);
                        type = GetSubSquare().type;
                    }
                }
            }

            if (obstacleType != SquareTypes.NONE)
                CreateObstacle(obstacleType, obLayer);
        }

        /// <summary>
        /// Is type exist among sub-squares
        /// </summary>
        /// <param name="_type"></param>
        /// <returns></returns>
        private bool IsTypeExist(SquareTypes _type)
        {
            return subSquares.Count(i => i.type == _type) > 0;
        }
        /// <summary>
        /// create obstacle on the square
        /// </summary>
        /// <param name="obstacleType"></param>
        /// <param name="obLayer"></param>
        public void CreateObstacle(SquareTypes obstacleType, int obLayer)
        {
            if (obstacleType == SquareTypes.SpiralBlock)
            {
                GenSpiral();
                return;
            }
            var prefabs = GetBlockPrefab(obstacleType);
            if (obstacleType == SquareTypes.SolidBlock)
                obLayer = Mathf.Min(obLayer, RoyalAves.Gameplay.ParcelStackLayer.MaxLayers);
            for (var i = 0; i < obLayer; i++)
            {
                var prefab = prefabs[i];
                var b = Instantiate(prefab);
                b.transform.SetParent(transform);
                Square square = b.GetComponent<Square>();
                square.field = field;
                square.mainSquare = this;
                square.hashCode = GetHashCode();
                b.transform.localPosition = new Vector3(0, 0, -0.5f);
                b.transform.localScale = Vector2.one;
                LevelManager.THIS.levelData.SetSquareTarget(b, obstacleType, prefab);
                if (obstacleType != SquareTypes.JellyBlock)
                    subSquares.Add(b.GetComponent<Square>());
                else
                    subSquares.Insert(0, b.GetComponent<Square>());
                type = GetSubSquare().type;
                undestroyable = square.undestroyable;
            }
        }

        private void CreateSubblock(SquareTypes _type, GameObject prefab, int index, SquareTypeLayer layerSquare)
        {
            if (prefab != null && _type != SquareTypes.EmptySquare && _type != SquareTypes.NONE)
            {
                if (_type == SquareTypes.SpiralBlock)
                {
                    GenSpiral();
                    return;
                }
                if(!layerSquare.anotherSquare)
                {
                    var b = Instantiate(prefab, transform, true);
                    if (_type == SquareTypes.RoutePotions)
                        b.GetComponent<RoyalAves.Gameplay.RouteCentralCell>().ConfigureAuthoredCell(layerSquare.originalPos);
                    Square square = b.GetComponent<Square>();
                    square.field = field;
                    square.mainSquare = this;
                    square.hashCode = GetHashCode();
                    
                        b.transform.localPosition = new Vector3(1.95f * (square.sizeInSquares.x - 1), -(1.95f * (square.sizeInSquares.y - 1))) / 2;
                        b.transform.localScale = Vector2.one;

                    if(layerSquare.rotate)
                    {
                        b.transform.Rotate(Vector3.back * 90, Space.Self);
                        b.transform.localPosition = new Vector3(1.95f * (square.sizeInSquares.y - 1), -(1.95f * (square.sizeInSquares.x - 1))) / 2;
                    }
                    b.GetComponent<SpriteRenderer>().sortingOrder = 0 + index + mainRenderer.sortingOrder;
                    if (_type != SquareTypes.EmptySquare)
                        LevelManager.THIS.levelData.SetSquareTarget(b, _type, prefab);
                    if (_type != SquareTypes.JellyBlock)
                    {
                        subSquares.Add(b.GetComponent<Square>());
                    }
                    else
                        subSquares.Insert(0, b.GetComponent<Square>());
                    type = GetSubSquare().type;
                    b.name = type.ToString();
                    undestroyable = square.undestroyable;
                }
                else
                {
                    var square = field.GetSquare(layerSquare.originalPos).subSquares.FirstOrDefault(i=>i.type==layerSquare.squareType);
                    if (square != null)
                    {
                        subSquares.Add(square);
                        if (_type == SquareTypes.Safe) type = GetSubSquare().type;
                    }
                }
            }
        }

        /// <summary>
        /// generate spiral item
        /// </summary>
        void GenSpiral()
        {
            LevelManager.OnLevelLoaded += () =>
            {
                if (Item != null) Item.transform.position = transform.position;
            };
            GenItem(false, ItemsTypes.SPIRAL);
        }
        /// <summary>
        /// check is which direction is restricted
        /// </summary>
        /// <param name="dir"></param>
        /// <returns></returns>
        public bool IsDirectionRestricted(Vector2 dir)
        {
            foreach (var restriction in directionRestriction)
            {
                if (restriction == dir) return true;
            }
            return false;
        }

        // A diagonal slides around a blocker, so one open L-shaped route is enough: either around the
        // side cell or around the cell below. It is refused only when both routes are sealed by a wall,
        // an obstacle, a missing cell or the edge of the field.
        public bool CanFallDiagonallyTo(Square destination)
        {
            if (destination == null || field == null || destination.field != field ||
                IsNone() || destination.IsNone() || !CanGoOut() || !destination.CanGoInto()) return false;
            int dx = destination.col - col, dy = destination.row - row;
            if (Mathf.Abs(dx) != 1 || Mathf.Abs(dy) != 1) return false;
            var horizontal = new Vector2(dx, 0);
            var vertical = new Vector2(0, -dy);
            var side = field.GetSquare(col + dx, row);
            var forward = field.GetSquare(col, row + dy);
            bool viaSide = side != null && side.IsFree() &&
                PassageOpen(this, side, horizontal) && PassageOpen(side, destination, vertical);
            bool viaForward = forward != null && forward.IsFree() &&
                PassageOpen(this, forward, vertical) && PassageOpen(forward, destination, horizontal);
            return viaSide || viaForward;
        }

        static bool PassageOpen(Square from, Square to, Vector2 direction)
            => !from.IsDirectionRestricted(direction) && !to.IsDirectionRestricted(-direction);
        /// <summary>
        /// Get neighbor methods
        /// </summary>
        /// <param name="considerRestrictions"></param>
        /// <param name="safe"></param>
        /// <returns></returns>
        public Square GetNeighborLeft(bool considerRestrictions = true, bool safe = false)
        {
            if (considerRestrictions && (IsDirectionRestricted(Vector2.left))) return null;
            if (col == 0 && !safe)
                return null;
            var square = field.GetSquare(col - 1, row, safe);
            return square;
        }

        public Square GetNeighborRight(bool considerRestrictions = true, bool safe = false)
        {
            if (considerRestrictions && (IsDirectionRestricted(Vector2.right))) return null;
            if (col >= field.fieldData.maxCols && !safe)
                return null;
            var square = field.GetSquare(col + 1, row, safe);
            return square;
        }

        public Square GetNeighborTop(bool considerRestrictions = true, bool safe = false)
        {
            if (considerRestrictions && (IsDirectionRestricted(Vector2.up))) return null;
            if (row == 0 && !safe)
                return null;
            var square = field.GetSquare(col, row - 1, safe);
            return square;
        }

        public Square GetNeighborBottom(bool considerRestrictions = true, bool safe = false)
        {
            if (considerRestrictions && (IsDirectionRestricted(Vector2.down))) return null;
            if (row >= field.fieldData.maxRows && !safe)
                return null;
            var square = field.GetSquare(col, row + 1, safe);
            return square;
        }

        /// <summary>
        /// Get next square along with direction
        /// </summary>
        /// <param name="safe"></param>
        /// <returns></returns>
        public Square GetNextSquare(bool safe = false)
        {
            return nextSquare;
        }
        /// <summary>
        /// Get previous square along with direction
        /// </summary>
        /// <param name="safe"></param>
        /// <returns></returns>
        public Square GetPreviousSquare(bool safe = false)
        {
            if (teleportOrigin != null) return teleportOrigin;
            if (GetNeighborBottom(true, safe)?.direction == Vector2.up) return GetNeighborBottom(true, safe);
            if (GetNeighborTop(true, safe)?.direction == Vector2.down) return GetNeighborTop(true, safe);
            if (GetNeighborLeft(true, safe)?.direction == Vector2.right) return GetNeighborLeft(true, safe);
            if (GetNeighborRight(true, safe)?.direction == Vector2.left) return GetNeighborRight(true, safe);

            return null;
        }
        /// <summary>
        /// Get squares sequence before this square
        /// </summary>
        /// <returns></returns>
        public Square[] GetSeqBeforeFromThis()
        {
            var sq = sequence;//field.GetCurrentSequence(this);
            return sq.Where(i => i.orderInSequence > orderInSequence).OrderBy(i => i.orderInSequence).ToArray();
        }
        /// <summary>
        /// Check is there any falling items in this sequence
        /// </summary>
        /// <param name="color"></param>
        /// <returns></returns>
        public bool AnyFallingItemsInSeq(int color = -1)
        {
            var sq = sequence;//field.GetCurrentSequence(this);
            if (color > -1)
            {
                var anyFallingItemsInSeq = sq.Any(i => i.Item != null && i.Item?.color == color && i.Item.falling);
                return anyFallingItemsInSeq;
            }

            return sq.Any(i => i.Item?.falling ?? false);
        }

        /// <summary>
        /// Get item above the square by flow
        /// </summary>
        /// <returns></returns>
        public Item GetItemAbove()
        {
            if (isEnterPoint) return null;
            var sq = sequence;//field.GetCurrentSequence(this);
            var list = sq.Where(i => i.orderInSequence > orderInSequence).OrderBy(i => i.orderInSequence);
            //		var list = GetSeqBeforeFromThis();
            foreach (var square in list)
            {
                if (square.IsFree() && square.Item)
                    return square.Item;
                if (!square.IsFree())
                    return null;
            }
            if (list.Count() == 0) return GetPreviousSquare()?.Item;
            return null;
        }
        /// <summary>
        /// Get reverse direction
        /// </summary>
        /// <returns></returns>
        public Vector2 GetReverseDirection()
        {
            Vector3 pos = Vector2.up;
            if (direction == Vector2.down) pos = Vector2.up;
            if (direction == Vector2.up) pos = Vector2.down;
            if (direction == Vector2.left) pos = Vector2.right;
            if (direction == Vector2.right) pos = Vector2.left;
            return pos;
        }

        /// <summary>
        /// Gets the match color around to set right color for Generated item
        /// </summary>
        /// <returns>The count match color around.</returns>
        public int GetMatchColorAround(int col)
        {
            var matches = 0;
            if ((GetNeighborBottom()?.Item?.color ?? -1) == col)
                matches=1;
            if (((GetNeighborBottom()?.GetNeighborBottom())?.Item?.color ?? -1) == col)
                matches++;
            if ((GetNeighborTop()?.Item?.color ?? -1) == col)
                matches=1;
            if (((GetNeighborTop()?.GetNeighborTop())?.Item?.color ?? -1) == col)
                matches++;
            if ((GetNeighborRight()?.Item?.color ?? -1) == col)
                matches=1;
            if (((GetNeighborRight()?.GetNeighborRight())?.Item?.color ?? -1) == col)
                matches++;
            if ((GetNeighborLeft()?.Item?.color ?? -1) == col)
                matches=1;
            if (((GetNeighborLeft()?.GetNeighborLeft())?.Item?.color ?? -1) == col)
                matches++;
            return matches;
        }
        /// <summary>
        /// Match 3 search methods
        /// </summary>
        /// <param name="spr_COLOR"></param>
        /// <param name="countedSquares"></param>
        /// <param name="separating"></param>
        /// <param name="countedSquaresGlobal"></param>
        /// <returns></returns>
        Hashtable FindMoreMatches(int spr_COLOR, Hashtable countedSquares, FindSeparating separating, Hashtable countedSquaresGlobal = null)
        {
            if (Item == null || Item.destroying || Item.falling)
                return countedSquares;
            if (Item.color == spr_COLOR && !countedSquares.ContainsValue(Item) && Item.currentType != ItemsTypes.INGREDIENT && Item.currentType != ItemsTypes.MULTICOLOR && !Item
                    .falling && Item.CanMatchByColor)
            {
                if (LevelManager.THIS.onlyFalling && Item.JustCreatedItem)
                    countedSquares.Add(countedSquares.Count - 1, Item);
                else if (!LevelManager.THIS.onlyFalling)
                    countedSquares.Add(countedSquares.Count - 1, Item);
                else
                    return countedSquares;
                if (GetNeighborTop() != null)
                    countedSquares = GetNeighborTop().FindMoreMatches(spr_COLOR, countedSquares, FindSeparating.VERTICAL);
                if (GetNeighborBottom() != null)
                    countedSquares = GetNeighborBottom().FindMoreMatches(spr_COLOR, countedSquares, FindSeparating.VERTICAL);
                if (GetNeighborLeft() != null)
                    countedSquares = GetNeighborLeft().FindMoreMatches(spr_COLOR, countedSquares, FindSeparating.HORIZONTAL);
                if (GetNeighborRight() != null)
                    countedSquares = GetNeighborRight().FindMoreMatches(spr_COLOR, countedSquares, FindSeparating.HORIZONTAL);
            }
            return countedSquares;
        }

        public List<Item> FindMatchesAround(int matches = 3, Hashtable countedSquaresGlobal = null)
        {
            //var globalCounter = true;
            var newList = new List<Item>();
            if (countedSquaresGlobal == null)
            {
                countedSquaresGlobal = new Hashtable();
            }
            var countedSquares = new Hashtable();
            countedSquares.Clear();
            if (Item == null)
                return newList;
            if (!Item.CanMatchByColor)
                return newList;
            countedSquares = FindMoreMatches(Item.color, countedSquares, FindSeparating.VERTICAL, countedSquaresGlobal);

            foreach (DictionaryEntry de in countedSquares)
            {
                field.countedSquares.Add(field.countedSquares.Count - 1, de.Value);
            }

            foreach (DictionaryEntry de in countedSquares)
            {
                field.countedSquares.Add(field.countedSquares.Count - 1, de.Value);
            }

            if (countedSquares.Count < matches)
                countedSquares.Clear();

            foreach (DictionaryEntry de in countedSquares)
            {
                newList.Add((Item)de.Value);
            }
            // print(countedSquares.Count);
            return newList.Distinct().ToList();
        }
        /// <summary>
        /// Check should Item fall down
        /// </summary>
        public void CheckFallOut()
        {
            if (LevelManager.THIS.StopFall) return;
            if (Item != null && CanGoOut())
            {
                var nxtSq = Vector2.Distance(this.transform.position,Item.transform.position)>0.3f ? this: GetNextSquareRecursively(this);//GetNextSquareRecursively();
                if (nxtSq)
                {
                    if (nxtSq.CanGoInto())
                    {
                        if (nxtSq.Item == null)
                        {
                            Item.ReplaceCurrentSquareToFalling(nxtSq);
                        }
                    }
                }
            }
        }
        /// <summary>
        /// Get next square with Item 
        /// </summary>
        /// <returns></returns>
        public Square GetNextSquareRecursively(Square originSquare)
        {
            var sq = GetNextSquare();
            if (sq != null)
            {
                if (sq.IsNone())
                    return this;
                if (sq.Item != null || !sq.CanGoInto() || sq.RefillHeld || (Vector2.Distance(sq.GetPosition(), GetPosition())>=2 && originSquare.orderInSequence-sq.orderInSequence>1 ))
                    return this;
                sq = sq.GetNextSquareRecursively(originSquare);
            }
            else
                sq = this;
            return sq;
        }
        /// <summary>
        /// true if square disabled in editor
        /// </summary>
        /// <returns></returns>
        public bool IsNone()
        {
            return type == SquareTypes.NONE;
        }
        /// <summary>
        /// true if square available and non Undestroyable
        /// </summary>
        /// <returns></returns>
        public bool IsAvailable()
        {
            return !IsNone() && !IsUndestroyable();
        }
        /// <summary>
        /// true if has destroyable obstacle
        /// </summary>
        /// <returns></returns>
        public bool IsHaveDestroybleObstacle()
        {
            return !IsUndestroyable() && (!GetSubSquare()?.canMoveIn ?? false) ;
        }
        /// <summary>
        /// true if the square has obstacle
        /// </summary>
        /// <returns></returns>
        public bool IsObstacle()
        {
            return (!GetSubSquare().CanGoInto() || !GetSubSquare().CanGoOut() || IsUndestroyable() || HasSolidLayer());
        }

        public bool IsUndestroyable()
        {
            return GetSubSquare()?.undestroyable?? false;
        }

        /// <summary>
        /// true if the square available for Item
        /// </summary>
        /// <returns></returns>
        public bool IsFree()
        {
            return (!IsNone() && !IsObstacle());
        }
        /// <summary>
        /// Can item fall out of the square
        /// </summary>
        /// <returns></returns>
        public bool CanGoOut()
        {
            return !RoyalAves.Gameplay.PostalTapeLayer.Holds(this) && (GetSubSquare()?.canMoveOut ?? false) && (!IsUndestroyable()) ;
        }

        bool iceAbsorbedImpact;

        public void AbsorbIceImpact()
        {
            iceAbsorbedImpact = true;
            LevelManager.THIS.delayedCall(0.2f, () => { iceAbsorbedImpact = false; });
        }

        public bool IsItemLocked => RoyalAves.Gameplay.PostalTapeLayer.Holds(this) || iceAbsorbedImpact || type == SquareTypes.WireBlock ||
            subSquares.Any(layer => layer != null && layer.GetComponent<RoyalAves.Gameplay.IceLayer>() != null);
        /// <summary>
        /// can item fall to the square
        /// </summary>
        /// <returns></returns>
        public bool CanGoInto()
        {
            // Correio Mágico: casa com caixa, arbusto etc. não recebe peça nem com folhagem (que deixa entrar) por cima
            return !RoyalAves.Gameplay.PostalTapeLayer.Holds(this) && (GetSubSquare()?.canMoveIn ?? false) && (!IsUndestroyable()) &&
                   !HasSolidLayer();
        }

        /// Correio Mágico: alguma camada da casa barra a peça (caixa, arbusto...), mesmo escondida por baixo de uma
        /// cobertura que deixa a peça entrar (folhagem). O motor só olhava a camada de cima.
        public bool HasSolidLayer()
        {
            if (subSquares == null) return false;
            for (var i = 0; i < subSquares.Count; i++)
                if (subSquares[i] != null && !subSquares[i].canMoveIn) return true;
            return false;
        }
        /// <summary>
        /// Next move event
        /// </summary>
        void OnNextMove()
        {
            LevelManager.OnTurnEnd -= OnNextMove;
        }

        /// <summary>
        /// destroy block (obstacle or jelly)
        /// </summary>
        public void DestroyBlock(bool destroyTarget=false, Square impactOrigin = null)
        {
            var tape = RoyalAves.Gameplay.PostalTapeLayer.For(this);
            if (tape != null && tape.HandleHit(impactOrigin)) return;
            var sortingSignal = GetSubSquare().GetComponent<RoyalAves.Gameplay.SortingSignalCell>();
            if (sortingSignal != null) { sortingSignal.HandleHit(impactOrigin); return; }
            var safe = GetSubSquare().GetComponent<RoyalAves.Gameplay.SafeCell>();
            if (safe != null) { safe.HandleHit(this, impactOrigin); return; }
            var inkwell = GetSubSquare().GetComponent<RoyalAves.Gameplay.InkwellCell>();
            if (inkwell != null) { inkwell.HandleHit(this, impactOrigin); return; }
            var stone = GetSubSquare().GetComponent<RoyalAves.Gameplay.EnchantedStone>();
            if (stone != null) { stone.HandleHit(this, impactOrigin == null || impactOrigin == this); return; }
            var openingBag = GetSubSquare().GetComponent<RoyalAves.Gameplay.BagOpeningStation>();
            if (openingBag != null) {openingBag.HandleHit(impactOrigin ?? this);return;}
            var routeCentral = GetSubSquare().GetComponent<RoyalAves.Gameplay.RouteCentralCell>();
            if (routeCentral != null) { routeCentral.HandleHit(impactOrigin ?? this); return; }
            var mailbag = Item as RoyalAves.Gameplay.ItemMailbag;
            if (mailbag != null)
            {
                mailbag.HandleHit(impactOrigin ?? this);
                return;
            }
            // Keep the original hit when blockers forward damage: a second hop
            // must not turn a diagonal match into an adjacent hit on an egg.
            if (impactOrigin != null && Item is RoyalAves.Gameplay.ItemFlyingLetter &&
                !RoyalAves.Gameplay.ItemFlyingLetter.IsAdjacentMatch(row, col, impactOrigin.row, impactOrigin.col))
                return;
            // Only direct hits reach foliage here. Adjacent matches are handled by the match pipeline.
            if (impactOrigin != null && impactOrigin != this &&
                GetSubSquare().type == RoyalAves.Gameplay.FoliageLayer.BlockType) return;
            // Correio Mágico: a folhagem desta casa acabou de sair; o resto do mesmo golpe (a combinação ao lado, a peça
            // coberta que foi atingida) não chega na camada de baixo.
            if (RoyalAves.Gameplay.FoliageLayer.Shields(this)) return;
            if (impactOrigin == null) impactOrigin = this;
            if (iceAbsorbedImpact) return;
            if (destroyIteration == 0)
            {
                destroyIteration = LevelManager.THIS.destLoopIterations;
                // Correio Mágico: o golpe é só da camada que está no topo agora. Se ela sair (folhagem), a de baixo não
                // leva o mesmo golpe enquanto o marcador continua ligado.
                hitLayer = GetSubSquare();
                LevelManager.THIS.delayedCall(0.2f, () => { destroyIteration = 0; });
            }
            else return;
            if (IsUndestroyable() || cannotBeDestroy)
                return;
            if (LevelManager.THIS.DebugSettings.DestroyLog)
                DebugLogKeeper.Log("DestroyBlock " + " " + type + " " + this.GetObjectId(), DebugLogKeeper.LogType.Destroying);
            // Correio Mágico: o golpe nas casas vizinhas é só de combinação. O line cleaner acerta só a linha/coluna dele.
            if (GetSubSquare().CanGoInto() && !HasSolidLayer() && LineCleanerImpact == 0 && !(Item?.hitByLineCleaner ?? false))
            {
                var sqList = GetAllNeghborsCross();
                foreach (var sq in sqList)
                {
                    if (RoyalAves.Gameplay.PostalTapeLayer.Holds(sq) || !sq.GetSubSquare().CanGoInto() || ((sq.Item?.DestroyByNeighbour??false) && !(Item?.DestroyByNeighbour ?? false)))
                        sq.DestroyBlock(impactOrigin: impactOrigin);
                }
            }

            if ((Item?.DestroyByNeighbour ?? false) && !IsItemLocked)
            {
                Item.DestroyItem();
                return;
            }

            if (subSquares.Count > 0)
            {
                var subSquare = GetSubSquare();
                if (subSquare.cannotBeDestroy && !destroyTarget) return;
                if (type == SquareTypes.JellyBlock) return;

                var mailCubby = subSquare.GetComponent<RoyalAves.Gameplay.MailCubbyCell>();
                var frankingMachine = subSquare.GetComponent<RoyalAves.Gameplay.FrankingMachineCell>();
                if (frankingMachine != null) { frankingMachine.HandleHit(); return; }
                if (mailCubby != null)
                {
                    mailCubby.HandleHit();
                    return;
                }

                var ink = subSquare.GetComponent<RoyalAves.Gameplay.InkFloorLayer>();
                if (ink != null)
                {
                    ink.HandleHit(this);
                    return;
                }

                var ice = subSquare.GetComponent<RoyalAves.Gameplay.IceLayer>();
                if (ice != null) { ice.HandleHit(this); return; }

                var parcel = subSquare.GetComponent<RoyalAves.Gameplay.ParcelStackLayer>();
                if (parcel != null && parcel.TryHandleFinalHit(this)) return;
                if (parcel != null) parcel.PlayAccessoryRemoval();

                if (parcel == null && subSquare.GetCachedComponent<TargetComponent>() == null)
                {
                    SoundBase.Instance?.PlayOneShot(SoundBase.Instance.block_destroy);
                    if (LevelManager.THIS.animateItems.Any(i => i.linkObjectHash == gameObject.GetHashCode())) return;
                    var itemAnim = new GameObject();
                    var animComp = itemAnim.AddComponent<AnimateItems>();
                    LevelManager.THIS.animateItems.Add(animComp);
                    animComp.linkObjectHash = gameObject.GetHashCode();
                    animComp.InitAnimation(subSquare.gameObject, new Vector2(transform.position.x, -5), subSquare.transform.localScale, null);
                }
                if (parcel == null)
                    LevelManager.THIS.levelData.GetTargetObject().CheckSquare(new[] { subSquare });
                LevelManager.THIS.ShowPopupScore(subSquare.score, transform.position, 0);
                LevelManager.Score += score;
                subSquares.Remove(subSquare);
                Destroy(subSquare.gameObject);
                subSquare = GetSubSquare();
                if (parcel != null)
                    subSquare.GetComponent<RoyalAves.Gameplay.ParcelStackLayer>()?.PlayHitReaction();
                if (subSquares.Count > 0)
                    type = subSquare.type;

                if (subSquares.Count == 0)
                    type = SquareTypes.EmptySquare;

                if (subSquare.CanGoInto() && Item == null) Item = null;

            }

            CheckBigBlockCleared();

            if (IsFree() && Item == null) Item = null;
        }

        // Removes an explicitly handled layer; parcel completion calls this after its animation.
        public bool CompleteLayerRemoval(Square layer)
        {
            if (layer == null || !subSquares.Remove(layer)) return false;
            LevelManager.THIS.ShowPopupScore(layer.score, transform.position, 0);
            LevelManager.Score += score;
            layer.gameObject.SetActive(false);
            Destroy(layer.gameObject);
            type = subSquares.Count > 0 ? GetSubSquare().type : SquareTypes.EmptySquare;
            if (GetSubSquare().CanGoInto() && Item == null) Item = null;
            CheckBigBlockCleared();
            if (IsFree() && Item == null) Item = null;
            return true;
        }

        public void CheckBigBlockCleared()
        {
            if (GetSubSquare().isSquareToClear)
                StartCoroutine(CheckClearTarget());
        }

        private IEnumerator CheckClearTarget()
        {
            LevelManager.THIS.checkTarget = true;
            yield return new WaitForSeconds(1.5f);
            if(GetSubSquare().IsCleared()) LevelManager.THIS.levelData.GetTargetsByAction(CollectingTypes.Clear).ForEachY(i=>
            {
                if(i.extraObject == GetSprite())
                {
                    i.CheckTarget(new[] {this}, false);
                    if (GetSubSquare() != null)
                        GetSubSquare().enabled = false;
                    destroyIteration = 0;
                    DestroyBlock(true);
                }
            });
            LevelManager.THIS.checkTarget = false;
        }
        public bool IsCleared()
        {
            var enumerable = field.GetSquares().Where(i=> i.subSquares.Contains(this));
            if (enumerable.Count() == 0) return false;
            var isCleared = enumerable.All(i=>i.subSquares.Last()==this && i.Item?.currentType != ItemsTypes.SPIRAL);
            return  isCleared;
        }

        /// <summary>
        /// Get sub-square (i.e. layered obstacles)
        /// </summary>
        /// <returns></returns>
        public Square GetSubSquare()
        {
            if (subSquares.Count == 0)
                return this;

            return subSquares?.LastOrDefault();
        }
        
        /// <summary>
        /// Get deepest sub-square which option  "above the item" enabled
        /// </summary>
        /// <returns></returns>
        private Square GetDeepestSubSquareAboveItem()
        {
            for (var i = 0; i < subSquares.Count; i++)
            {
                if (subSquares[i].aboveItem)
                    return subSquares[i];
            }
            return null;
        }
        
        /// <summary>
        /// Get group of squares for cloud animation on different direction levels
        /// </summary>
        /// <param name="groups"></param>
        /// <param name="group"></param>
        /// <param name="forPair"></param>
        /// <returns></returns>
        public List<List<Square>> GetGroupsSquare(List<List<Square>> groups, List<Square> group = null, bool forPair = true)
        {
            var list = GetAllNeghborsCross();
            if (forPair)
            {
                list = list.Where(i => i.direction == direction).ToList();
                if (direction.y == 0)
                    list = list.Where(i => i.col == col).ToList();
                else
                    list = list.Where(i => i.row == row).ToList();
            }
            else
            {
                list = list.Where(i => i.direction == direction).ToList();
            }

            if (group == null)
            {
                foreach (var sq in list)
                {
                    group = groups.Find(i => i.Contains(sq));
                }
                if (group == null) { group = new List<Square>(); groups.Add(group); }
            }
            if (!group.Contains(this))
                group.Add(this);
            list.RemoveAll(i => group.Any(x => x.Equals(i)));
            foreach (var sq in list)
            {
                groups = sq.GetGroupsSquare(groups, group);
            }
            return groups;
        }


        public List<Square> squaresGroup;

        /// <summary>
        /// Get square position on the field
        /// </summary>
        /// <returns></returns>
        public Vector2 GetPosition()
        {
            return new Vector2(col, row);
        }

        /// <summary>
        /// check square is bottom 
        /// </summary>
        /// <returns></returns>
        public bool IsBottom()
        {
            return orderInSequence == 0;
        }

        public List<Square> GetAllNeghborsCross()
        {
            var sqList = new List<Square>();
            Square nextSquare = null;
            nextSquare = GetNeighborBottom();
            if (nextSquare != null && !nextSquare.IsNone())
                sqList.Add(nextSquare);
            nextSquare = GetNeighborTop();
            if (nextSquare != null && !nextSquare.IsNone())
                sqList.Add(nextSquare);
            nextSquare = GetNeighborLeft();
            if (nextSquare != null && !nextSquare.IsNone())
                sqList.Add(nextSquare);
            nextSquare = GetNeighborRight();
            if (nextSquare != null && !nextSquare.IsNone())
                sqList.Add(nextSquare);
            return sqList;
        }
    
        /// <summary>
        /// Have square solid obstacle above, used for diagonally falling items animation
        /// </summary>
        /// <returns></returns>
        public bool IsHaveSolidAbove()
        {
            if (isEnterPoint) return false;
            var seq = sequenceBeforeThisSquare;
            return seq.Any(square => square != this && (square.GetSubSquare().CanGoOut() == false || square.GetSubSquare().CanGoInto() == false || square.HasSolidLayer() ||
                                                        IsUndestroyable() || square.IsNone()));
        }
        /// <summary>
        /// Have square item above
        /// </summary>
        /// <returns></returns>
        public bool IsHaveItemsAbove()
        {
            if (isEnterPoint) return false;
            var seq = sequenceBeforeThisSquare;
            foreach (var square in seq)
            {
                if (square.Item ?? false)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// Have square falling item above
        /// </summary>
        /// <returns></returns>
        public bool IsHaveFallingItemsAbove()
        {
            if (isEnterPoint) return false;
            var seq = sequenceBeforeThisSquare;
            foreach (var square in seq)
            {
                if (square.Item && !square.Item.falling && !square.Item.needFall)
                    return true;
            }
            return false;
        }
        /// Have square falling item above
        public bool IsItemAbove()
        {
            if (isEnterPoint) return false;
            var seq = sequenceBeforeThisSquare;
            foreach (var square in seq)
            {
                if (!square.IsFree())
                    return false;
                if (square.Item)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// Methods for the editor
        /// </summary>
        /// <param name="sqType"></param>
        /// <returns></returns>
        public static GameObject[] GetBlockPrefab(SquareTypes sqType, int layer=-1)
        {
            var list = new List<GameObject>();
            var item1 = Resources.Load("Blocks/" + sqType) as GameObject;
#if UNITY_EDITOR
            item1 = RoyalAves.Gameplay.MailCubbyLaboratory.GetPrefab(sqType) ?? item1;
            item1 = RoyalAves.Gameplay.FrankingMachineLaboratory.GetPrefab(sqType) ?? item1;
            item1 = RoyalAves.Gameplay.InkLaboratory.GetPrefab(sqType) ?? item1;
            item1 = RoyalAves.Gameplay.RouteCentralLaboratory.GetPrefab(sqType) ?? item1;
            item1 = RoyalAves.Gameplay.MailbagLaboratory.GetPrefab(sqType) ?? item1;
            item1 = RoyalAves.Gameplay.EnchantedStoneLaboratory.GetPrefab(sqType) ?? item1;
            item1 = RoyalAves.Gameplay.InkwellLaboratory.GetPrefab(sqType) ?? item1;
            item1 = RoyalAves.Gameplay.SortingSignalLaboratory.GetPrefab(sqType) ?? item1;
#endif
            var layeredBlock = item1?.GetComponent<LayeredBlock>();
            if (layeredBlock != null)
            {
                int range = layer == -1 ? layeredBlock.layers.Length : layer+1;
                list.AddRange(layeredBlock.layers.Select(i => i.gameObject).Take(range));
            }
            if (list.Count() == 0 && item1 != null) list.Add(item1);
            return list.ToArray();
        }

        public Sprite GetSprite()
        {
            subSquares = subSquares.WhereNotNull().ToList();
            if (subSquares.Count > 0)
                return subSquares.Last().mainRenderer.sprite;
            return mainRenderer.sprite;
        }

        public SpriteRenderer[] GetSpriteRenderers()
        {
            IEnumerable<SpriteRenderer> sq = null;
            sq = subSquares.Count > 0 ? subSquares.WhereNotNull().Select(i => i.mainRenderer) : new[] {mainRenderer};
            return sq.ToArray();
        }

        public SpriteRenderer GetSpriteRenderer()
        {
            if (subSquares.LastOrDefault() != null && subSquares.Count > 0)
                return subSquares.LastOrDefault()?.mainRenderer;
            return mainRenderer;
        }

        public void SetBorderDirection()
        {
            var square = GetNeighborRight();
            if(IsNone()) return;
            if (direction + (square?.direction ?? direction) == Vector2.zero && (!square?.IsNone() ?? false))
            {
                SetBorderDirection(Vector2.right);
            }
            square = GetNeighborBottom();
            if (direction + (square?.direction ?? direction) == Vector2.zero && (!square?.IsNone() ?? false))
            {
                SetBorderDirection(Vector2.down);
            }

        }

        public List<Vector2> directionRestriction = new List<Vector2>();
        public int orderInSequence; //latest square has 0, enter square has last number
        public List<Square> sequence = new List<Square>();
        [HideInInspector]public int destroyIteration;
        /// Correio Mágico: ligado (contador) enquanto o line cleaner golpeia as casas dele; aí o golpe não passa para as
        /// casas vizinhas (colmeia, vaso, caixa... ao lado da linha não quebram).
        public static int LineCleanerImpact;
        public static global::System.IDisposable LineCleanerScope() { LineCleanerImpact++; return new LineCleanerScopeEnd(); }
        sealed class LineCleanerScopeEnd : global::System.IDisposable
        {
            bool done;
            public void Dispose() { if (done) return; done = true; LineCleanerImpact = Mathf.Max(0, LineCleanerImpact - 1); }
        }
        /// Camada que estava no topo quando o golpe atual começou (vale enquanto destroyIteration != 0).
        [HideInInspector]public Square hitLayer;
        //private bool dontDestroyOnThisMove;
        public Square[] sequenceBeforeThisSquare;
        public GameObject border;
        //Added_feature 
        public Square mainSquare;
        private GameObject marmaladeTarget;
        private bool isSquareToClear;
        public int hashCode;
        [HideInInspector]public bool destroyedTarget;
        public Sprite separatorSprite;
        [HideInInspector]public bool bottomRow;
        public IColorGenerator colorGenerator;

        private void SetBorderDirection(Vector2 dir)
        {
            var border = new GameObject();
            var spr = border.AddComponent<SpriteRenderer>();
            spr.sortingOrder = 1;
            spr.sprite = borderSprite;
            border.transform.SetParent(transform);
            border.transform.localScale = Vector3.one;
            if (dir != Vector2.down && dir != Vector2.up) border.transform.rotation = Quaternion.Euler(0, 0, 90);
            border.transform.localPosition = Vector2.zero + dir * (LevelManager.THIS.squareWidth + 0.1f);
            SetSquareRestriction(dir);
        }

        public void SetSquareRestriction(Vector2 dir, bool neibhour = false)
        {
            directionRestriction.Add(dir);
            if (neibhour)
                return;
            if (dir == Vector2.right)
                GetNeighborRight(false)?.SetSquareRestriction(Vector2.left, true);
            if (dir == Vector2.left)
                GetNeighborLeft(false)?.SetSquareRestriction(Vector2.right, true);
            if (dir == Vector2.down)
                GetNeighborBottom(false)?.SetSquareRestriction(Vector2.up, true);
            if (dir == Vector2.up)
                GetNeighborTop(false)?.SetSquareRestriction(Vector2.down, true);
        }

        public void SetSeparators()
        {
            var squareBlocks = field.fieldData.levelSquares[row * field.fieldData.maxCols + col];;
            for (int i = 0; i < squareBlocks.separatorIndexes.Length; i++)
            {
                if (!squareBlocks.separatorIndexes[i]) continue;
                var border = new GameObject();
                var spr = border.AddComponent<SpriteRenderer>();
                spr.sortingOrder = 2;
                spr.sprite = separatorSprite;
                border.transform.SetParent(transform);
                border.transform.localScale = Vector3.one;
                var dir = squareBlocks.GetSeparatorOffsetSimple(i);
                border.transform.localPosition = Vector2.zero + dir * (LevelManager.THIS.squareWidth + 0.1f);

                if (i == 0)
                {
                    border.transform.rotation = Quaternion.Euler(0, 0, 90);
                }
                if (i == 1)
                {
                    border.transform.rotation = Quaternion.Euler(0, 0, 90);
                }
                SetSquareRestriction(dir);

            }
        }

        public FieldBoard GetField()
        {
            return field;
        }

        void OnDrawGizmos()
        {
            if (nextSquare != null)
            {
                if (teleportDestination == null)
                    SetNextArrow();
                else
                    SetNextArrowTeleport();
            }
        }

        private void SetNextArrowTeleport()
        {
            Gizmos.color = Color.green;
            var pivot = nextSquare.transform.position + Vector3.left * .1f;
            Gizmos.DrawLine(transform.position + Vector3.left * .1f, pivot);
            RotateGizmo(pivot, 20);
            RotateGizmo(pivot, -20);
        }

        private void SetNextArrow()
        {
            Gizmos.color = Color.blue;
            var pivot = nextSquare.transform.position;
            Gizmos.DrawLine(transform.position, pivot);
            RotateGizmo(pivot, 20);
            RotateGizmo(pivot, -20);
        }

        private void RotateGizmo(Vector3 pivot, float angle)
        {
            var rightPoint = Vector3.zero;
            var dir = (transform.position - pivot) * 0.2f;
            dir = Quaternion.AngleAxis(angle, Vector3.back) * dir;
            rightPoint = dir + pivot;
            Gizmos.DrawLine(pivot, rightPoint);
        }

        public void SetOutline()
        {
            if (GetNeighborBottom()?.IsNone() ?? true) Instantiate(border, transform.position, Quaternion.Euler(0, 0, 90), transform);
            if (GetNeighborTop()?.IsNone() ?? true) Instantiate(border, transform.position, Quaternion.Euler(0, 0, -90), transform);
            if (GetNeighborLeft()?.IsNone() ?? true) Instantiate(border, transform.position, Quaternion.Euler(0, 0, 0), transform);
            if (GetNeighborRight()?.IsNone() ?? true) Instantiate(border, transform.position, Quaternion.Euler(0, 0, 180), transform);
        }

        public GameObject GetMarmaladeTarget
        {
            get => marmaladeTarget;
            set => marmaladeTarget = value;
        }
        public GameObject GetGameObject => gameObject;
        public Item GetItem => Item;
    }

    public class Texture2DSize
    {
        public Texture2D Texture2D;
        public Vector2Int size = Vector2Int.one;
        public Vector2Int offset = Vector2Int.zero;
        public int order;
        public bool rotate;
        public Vector2 sizeMod = Vector2.one;
        
        public Texture2DSize(Texture2D texture2D, Vector2Int v, bool rotate =false)
        {
            Texture2D = texture2D;
            size = v;
            this.rotate = rotate;
        }

        public Texture2DSize(Texture2D texture2D, Vector2Int v, int _order, bool rotate = false, Vector2Int _offset = default)
        {
            Texture2D = texture2D;
            size = v;
            order = _order;
            offset = _offset;
            this.rotate = rotate;

        }
    }
}
