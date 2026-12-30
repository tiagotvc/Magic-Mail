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
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Effects;
using SweetSugar.Scripts.GUI.Boost;
using SweetSugar.Scripts.Items._Interfaces;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.System.Combiner;
using SweetSugar.Scripts.System.Pool;
using SweetSugar.Scripts.System.Utils;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEngine;
using UnityEngine.Playables;
using Random = UnityEngine.Random;

namespace SweetSugar.Scripts.Items
{
    //types of items
    public enum ItemsTypes
    {
        NONE = 0,
        VERTICAL_STRIPED = 4,
        HORIZONTAL_STRIPED = 5,
        PACKAGE = 3,
        MULTICOLOR = 1,
        INGREDIENT = 6,
        SPIRAL = 7,
        MARMALADE = 2,
        TimeBomb = 8,
        FLYING_LETTER = 9,
        MAILBAG = 10,
        // Correio Mágico: o Cross-X é uma peça própria (nasce do L); as listradas voltaram a ser o line cleaner.
        CROSS_X = 11
    }

    /// <summary>
    /// Item class is control item behaviour like switchings, animations, turning to another bonus item, destroying
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(Animator))]
    public class Item : ItemMonoBehaviour, ISquareItemCommon, IField, IColorChangable, IMarmaladeTargetable
    {
        [NonSerialized] public string instanceID;
        [Header("Item can MATCH with other items")]
        public bool Combinable;
        // Correio Mágico: power-up não entra em combinação por cor (nem caindo ao lado de peças iguais). Ele só dispara
        // com toque, troca ou atingido por outro power-up/booster.
        // Correio Mágico: peça embaixo da folhagem não combina (nem conta em dica ou embaralhar) até a folhagem sair.
        public bool CanMatchByColor => Combinable && !IsPlayerPowerUpType(currentType) && !RoyalAves.Gameplay.FoliageLayer.Covers(square);
        [Header("Item can MATCH with a bonus items")]
        public bool CombinableWithBonus;
        [Header("Item can be destroy by neighbour items")]
        public bool DestroyByNeighbour;
        [Header("Item score")]
        public int scoreForItem = 10;
        public SpawnAmountObj SpawnAmount;
        public bool Explodable
        {
            get
            {
                bool? v = GetTopItemInterface()?.IsExplodable();
                return v ?? false;
            }
        }

        //sprite rendered reference
        public SpriteRenderer[] sprRenderer
        {
            get
            {
                if(SpriteRenderers == null || SpriteRenderers.Length==0)
                    SpriteRenderers = GetComponentsInChildren<SpriteRenderer>();
                return SpriteRenderers;
            }
        }

        private SpriteRenderer[] SpriteRenderers;
        // Add cached main renderer
        private SpriteRenderer mainRenderer;
        //square object reference
        public Square square;
        /// Square from the item falling out
        [HideInInspector]
        public Square previousSquare;
        //should item fall after check
        public bool needFall;
        //current field reference
        [HideInInspector]
        public FieldBoard field;
        //is that item dragging
        [HideInInspector]
        public bool dragThis;
        //Not null if this items targeted by marmalade
        [HideInInspector]
        public GameObject marmaladeTarget;
        [HideInInspector]
        public Vector3 deltaPos;
        //direction of switching this item
        [HideInInspector]
        public Vector3 switchDirection;
        //neighborSquare for switching
        private Square neighborSquare;
        //Item switching with
        private Item switchItem;
        //true if the item falling
        public bool falling;
        //Next type which item is going to became
        private ItemsTypes nextType = ItemsTypes.NONE;
        //current item type
        public ItemsTypes currentType = ItemsTypes.NONE;
        [HideInInspector] public ItemsTypes debugType = ItemsTypes.NONE;
        public ItemsTypes NextType
        {
            get { return nextType; }

            set
            {
                if (LevelManager.THIS.DebugSettings.BonusCombinesShowLog)
                    DebugLogKeeper.Log("set next " + value + " " + this.GetObjectId(), DebugLogKeeper.LogType.BonusAppearance);
                nextType = value;
            }
        }
        //child transform with sprite
        [HideInInspector] public Transform itemAnimTransform;
        //order in the squares sequence
        [HideInInspector] public int orderInSequence;
        //restriction from getting from pool
        [HideInInspector]
        public bool canBePooled;
        private int COLOR;
        public int color
        {
            get
            {
                if (colorableComponent != null) return colorableComponent.color;
                return GetHashCode();
            }
            set => colorableComponent?.SetColor(value);
        }

        //if true - item just created
        private bool justCreatedItem;
        public bool JustCreatedItem
        {
            get { return justCreatedItem; }

            set
            {
                if (value)
                    sprRenderer.WhereNotNull().ToList().ForEach(i => i.sortingLayerID = SortingLayer.NameToID("Item mask"));
                else
                    sprRenderer.WhereNotNull().ToList().ForEach(i => i.sortingLayerID = 0);

                justCreatedItem = value;
            }
        }
        //animator component
        [HideInInspector]
        public Animator anim;
        //gonna be destroy
        [HideInInspector] public bool destroying;
        // Escala da peça no tabuleiro. Royal Postman: a peça ocupa ~85% da casa (era 0.42, bem menor que o mock).
        // Correio Mágico: 0.58 → 0.65 para a peça ocupar ~86% da casa, como no Royal Kingdom (antes ~77%).
        public const float BoardItemScale = 0.65f;
        // Modificadores (listradas, pacote, bola de luz, bomba...) ficam menores que as peças comuns: sua arte já é bem cheia.
        public const float SpecialItemFactor = 0.78f;
        //item was set by editor
        [HideInInspector] public bool tutorialItem;
        //true - item should be switched in interactive tutorial
        [HideInInspector] public bool tutorialUsableItem;
        //true - item destroyed by multicolor
        [HideInInspector] public bool globalExplEffect;
        /// The destroy in the next destroying iteration
        internal bool destroyNext;
        //dont destroy this item, i.e. just appeared bonus item
        [HideInInspector] public bool dontDestroyOnThisMove;
        //editor item link
        [HideInInspector] public ItemForEditor itemForEditor;
        /// set this item Undestroyable for current combine
        public bool dontDestroyForThisCombine;
        /// playable director for package animation
        public GameObject plusTime;
        public GameObject plusTimeObj;

        [HideInInspector] public Item explodedItem;
        /// Correio Mágico: a peça foi quebrada pelo line cleaner; a quebra dela não golpeia as casas vizinhas.
        [global::System.NonSerialized] public bool hitByLineCleaner;
        private bool destroycoroutineStarted;
        [HideInInspector] public bool powerUpFormationMatch;
        bool fallingDebrisVisual;
        public static Item usedItem;
        public static Item usedItemSecond;

#if UNITY_EDITOR
        // Diagnóstico (só no editor): quando a peça nasceu, para achar power-ups que disparam sozinhos.
        [global::System.NonSerialized] public float bornAt;
#endif
        protected virtual void OnEnable()
        {
#if UNITY_EDITOR
            bornAt = Time.time;
#endif
            if (powerUpFormationMatch || fallingDebrisVisual) HideSprites(false);
            fallingDebrisVisual = false;
            powerUpFormationMatch = false;
            hitByLineCleaner = false;
            switch (currentType)
            {
                case ItemsTypes.INGREDIENT:
                    anim.SetBool("ingredient_idle", true);
                    anim.SetFloat("ingredient_offset", Random.Range(0.0f, 1.0f));
                    break;
                case ItemsTypes.PACKAGE:
                    anim.SetBool("package_idle", true);
                    break;
            }
            InitItem();
            // Subscribe to input events
            InputHandler.OnMove += OnMouseMove;
            
            // Periodically check type changes and squares below without Update
            StartCoroutine(PeriodicChecks());
        }

        protected virtual void OnDisable()
        {
            // Unsubscribe from events when disabled
            InputHandler.OnMove -= OnMouseMove;
        }

        // Replace Update with coroutine for less frequent checks
        private IEnumerator PeriodicChecks()
        {
            while (gameObject.activeSelf)
            {
                // Handle type changes if needed
                if (currentType != debugType && currentType != ItemsTypes.INGREDIENT && NextType == ItemsTypes.NONE)
                {
                    NextType = debugType;
                    ChangeType();
                    DestroyItem();
                }
                
                // Check square below only when needed
                if (!falling && square && LevelManager.GetGameStatus() != GameState.RegenLevel && 
                    field == LevelManager.THIS.field && usedItem != this && usedItemSecond != this && 
                    NextType == ItemsTypes.NONE)
                {
                    CheckSquareBelow();
                }
                
                // During resolution, react to newly emptied cells on the next frame.
                // Keep the cheaper polling interval while the board is idle.
                if (LevelManager.THIS.findMatchesStarted)
                    yield return null;
                else
                    yield return new WaitForSeconds(0.1f);
            }
        }
        
        // Event handler for mouse movement
        public void OnMouseMove(Vector2 mousePosition)
        {
            if (dragThis && !LevelManager.THIS.findMatchesStarted)
            {
                deltaPos = InputHandler.Instance.GetMouseDelta();
                if (switchDirection == Vector3.zero)
                {
                    (usedItem, usedItemSecond) = SwitchDirection(deltaPos);
                }
            }
        }
        
        // Called externally when dragging starts
        public void StartDragging()
        {
            dragThis = true;
        }
        
        // Called externally when dragging ends
        public void StopDragging()
        {
            dragThis = false;
            usedItem = usedItemSecond = null;
        }
        
        // Used to manually trigger type changes
        public void CheckTypeChange()
        {
            if (currentType != debugType && currentType != ItemsTypes.INGREDIENT && NextType == ItemsTypes.NONE)
            {
                NextType = debugType;
                ChangeType();
                DestroyItem();
            }
        }

        // Method to explicitly trigger square below check
        public void TriggerSquareBelowCheck()
        {
            if (!falling && square && LevelManager.GetGameStatus() != GameState.RegenLevel && 
                field == LevelManager.THIS.field && usedItem != this && usedItemSecond != this && 
                NextType == ItemsTypes.NONE)
            {
                CheckSquareBelow();
            }
        }

        //init variable after getting from pool
        public virtual void InitItem()
        {
            if (!gameObject.activeSelf)
                return;
            anim?.Rebind();
            if(anim?.runtimeAnimatorController!=null)
                anim?.ResetTrigger("disappear");
            destroycoroutineStarted = false;
            var animController = anim.runtimeAnimatorController;
            bool animoffset=false || _spriteObjectRef.transform.localPosition != Vector3.zero;
#if UNITY_2019_4_OR_NEWER
            if(animoffset)
              anim.runtimeAnimatorController = null;
#endif
            anim.enabled = false;
            if(transform.childCount>0)
            {
                transform.GetChild(0).transform.localPosition = Vector3.zero;
            }
            globalExplEffect = false;
            StartCoroutine(RareUpdate());
            GetComponentsInChildren<SpriteRenderer>().ForEachY(i => i.enabled = true);
            destroying = false;
            falling = false;
            destroyNext = false;
            tutorialItem = false;
            previousSquare = null;
            switchDirection = Vector3.zero;
            dragThis = false;
            fallingID = 0;
            debugType = currentType;
            ResetAnimTransform();
            anim.enabled = true;
            anim.runtimeAnimatorController = animController;
            RestoreBoardScale();
            marmaladeTarget = null;
            combinationID = -1;
            if(animoffset)
            {
                anim.enabled = false;
                Invoke("AnimAwake", .1f);
            }
        }

        void AnimAwake()
        {
            anim.enabled = true;
            // Correio Mágico: isto roda 0,1 s depois de a peça sair do estoque, quase sempre com ela já caindo. O InitItem
            // apagava "caindo" no meio da queda: a peça ganhava a casa de baixo, não ia até ela e segurava a coluna inteira.
            if (destroying || IsMulticolorReserved) return;
            var wasFalling = falling;
            var wasFallingID = fallingID;
            var wasPrevious = previousSquare;
            var wasMatched = destroyNext;
            var wasCombination = combinationID;
            InitItem();
            falling = wasFalling;
            fallingID = wasFallingID;
            previousSquare = wasPrevious;
            destroyNext = wasMatched;
            combinationID = wasCombination;
        }

        public void CheckPlusFive()
        {
            var range = Random.Range(0, 30);
            if (LevelManager.THIS.gameStatus == GameState.PrepareGame) range = Random.Range(0, 5);
            if (currentType == ItemsTypes.NONE && LevelManager.THIS.levelData.limitType == LIMIT.TIME)
            {
                if (range == 1 && square.field?.GetItems().Where(i => i.GetComponentInChildren<PlusFiveBonus>() != null).Count() < SpawnAmount.SpawnAmount)
                {
                    plusTimeObj = Instantiate(plusTime, transform.position, Quaternion.identity, transform);
                    BindSortingOrder bindSortingOrder = plusTimeObj.transform.GetChild(0).GetComponent<BindSortingOrder>();
                    bindSortingOrder.sourceObject = GetSpriteRenderer();
                    bindSortingOrder.destObjectSR = plusTimeObj.GetComponent<SpriteRenderer>();
                }
            }
        }

        private void Awake()
        {
            colorableComponent = GetComponent<IColorableComponent>();
            anim = GetComponent<Animator>();
            mainRenderer = GetComponent<SpriteRenderer>();
            instanceID = this.GetObjectId();
            name = "item " + currentType + instanceID;
            itemAnimTransform = transform.childCount>0 ? transform.GetChild(0): transform;
            defaultTransformPosition = itemAnimTransform.localPosition;
            defaultTransformScale = itemAnimTransform.localScale;
            defaultTransformRotation = itemAnimTransform.localRotation;
            gameObject.AddComponent<ItemDebugInspector>();
            _spriteObjectRef = transform.Find("Sprite");
            if (_spriteObjectRef != null) defaultSpriteScale = _spriteObjectRef.localScale;
        }


        protected override void Start()
        {
            if (NextType != ItemsTypes.NONE)
            {
                transform.position = square.transform.position;
                falling = false;
            }
            base.Start();
        }

        /// Generate color for this Item
        /// <param name="colorGenerator"></param>
        public void GenColor(IColorGenerator colorGenerator)
        {
            GenMarmalade();
            if (colorableComponent != null) colorableComponent.RandomizeColor(colorGenerator);
        }

        private void GenMarmalade()
        {
            if (LevelManager.THIS.enableMarmalade && Random.Range(0, 10) == 0 &&
                LevelManager.THIS.gameStatus == GameState.Playing && currentType == ItemsTypes.NONE && !tutorialItem)
            {
                var marmaladeCount = LevelManager.THIS.field.GetItems()?.Where(i => i.currentType == ItemsTypes.MARMALADE)
                                         ?.Count() ?? 0;
            }
        }
        //animation event "Appear"
        public void SetAppeared()
        {
            if (currentType == ItemsTypes.PACKAGE || currentType == ItemsTypes.MULTICOLOR || currentType == ItemsTypes.VERTICAL_STRIPED || currentType == ItemsTypes.HORIZONTAL_STRIPED || currentType == ItemsTypes.CROSS_X || currentType == ItemsTypes.MARMALADE)
                anim.SetBool("package_idle", true);
        }
        //animation event "Disappear"
        public void SetDissapeared()
        {
            SmoothDestroy();
        }
        //reset drag variables
        private void ResetDrag()
        {
            dragThis = false;
            usedItem = null;
            usedItemSecond = null;
            if (!falling) transform.position = square.transform.position + Vector3.back * 0.2f;
            switchDirection = Vector3.zero;
            if (switchItem != null && neighborSquare != null)
            {
                // Correio Mágico: só se ela ainda for a dona da casa; a que explodiu já voltou como peça nova em outra coluna.
                if (StillOn(switchItem, neighborSquare) && !switchItem.falling) switchItem.transform.position = neighborSquare.transform.position + Vector3.back * 0.2f;
                neighborSquare = null;
            }

            switchItem = null;
            LevelManager.THIS.DragBlocked = false;
        }

        //check destroying, changing type, falling and switching details
        private IEnumerator RareUpdate()
        {
            while (true)
            {

                if (dontDestroyForThisCombine)
                {
                    yield return new WaitForSeconds(0.5f);
                    dontDestroyForThisCombine = false;
                }

                yield return new WaitForSeconds(0.3f);
            }
        }

        static void RustleFoliage(Square cell)
        {
            var foliage = cell != null && cell.GetSubSquare() != null ? cell.GetSubSquare().GetComponent<RoyalAves.Gameplay.FoliageLayer>() : null;
            if (foliage != null) foliage.Rustle();
        }

        //Switching start method
        public (Item currentItem, Item neighborItem) SwitchDirection(Vector3 delta)
        {
            if (IsMulticolorReserved) return (null, null);
            if (square != null && square.IsItemLocked) return (null, null);
            // Correio Mágico: a peça embaixo da folhagem não é trocada pelo jogador (só a folhagem balança).
            if (RoyalAves.Gameplay.FoliageLayer.Covers(square)) { RustleFoliage(square); ResetDrag(); return (null, null); }
            deltaPos = delta;
            if (Vector3.Magnitude(deltaPos) > 0.1f)
            {
                switchItem = null;
                if (Mathf.Abs(deltaPos.x) > Mathf.Abs(deltaPos.y) && deltaPos.x > 0)
                    switchDirection.x = 1;
                else if (Mathf.Abs(deltaPos.x) > Mathf.Abs(deltaPos.y) && deltaPos.x < 0)
                    switchDirection.x = -1;
                else if (Mathf.Abs(deltaPos.x) < Mathf.Abs(deltaPos.y) && deltaPos.y > 0)
                    switchDirection.y = 1;
                else if (Mathf.Abs(deltaPos.x) < Mathf.Abs(deltaPos.y) && deltaPos.y < 0)
                    switchDirection.y = -1;

                if (switchDirection.x > 0)
                    neighborSquare = square.GetNeighborLeft();
                else if (switchDirection.x < 0)
                    neighborSquare = square.GetNeighborRight();
                else if (switchDirection.y > 0)
                    neighborSquare = square.GetNeighborBottom();
                else if (switchDirection.y < 0)
                    neighborSquare = square.GetNeighborTop();

                if (neighborSquare != null)
                {
                    switchItem = neighborSquare.Item;
                }

                if (switchItem != null && switchItem.IsMulticolorReserved) { ResetDrag(); return (null, null); }
                if (switchItem != null && RoyalAves.Gameplay.FoliageLayer.Covers(switchItem.square)) { RustleFoliage(switchItem.square); ResetDrag(); return (null, null); }
                // Correio Mágico: peça que está explodindo não entra em troca (ela some no meio do movimento).
                if (destroying || switchItem != null && switchItem.destroying) { ResetDrag(); return (null, null); }
                LevelManager.THIS.DragBlocked = true;
                if (switchItem != null)
                {
                    if (switchItem.square.GetSubSquare().CanGoOut())
                        LevelManager.THIS.StartCoroutine(Switching());
                    else if (((currentType != ItemsTypes.NONE || switchItem.currentType != ItemsTypes.NONE) && (currentType != ItemsTypes.INGREDIENT && switchItem.currentType != ItemsTypes.INGREDIENT)) &&
                             switchItem.square.GetSubSquare().CanGoOut())
                        LevelManager.THIS.StartCoroutine(Switching());
                    else
                    {
                        ResetDrag();
                        return (null, null);
                    }
                }
                else
                {
                    // Correio Mágico: troca recusada (casa vazia, bloqueio, borda). O ResetDrag já soltou a jogada; devolver esta
                    // peça fazia quem chamou marcá-la de novo como usedItem, e peça marcada não olha a casa de baixo: ela parava
                    // em cima de um buraco até a próxima jogada (fase 34).
                    ResetDrag();
                    return (null, null);
                }

                return (this, switchItem);
            }

            return (null, null);
        }

        //switching animation and check rest conditions
        private IEnumerator Switching()
        {
            if (switchDirection != Vector3.zero && neighborSquare)
            {
                Square[] backupSquares = { square, neighborSquare };
                // Correio Mágico: guardada aqui porque a peça arrastada, se explodir, passa a apontar para quem a explodiu (ou para ninguém).
                var partner = switchItem;
                Item[] switchingItems = { this, partner };
                SoundBase.PlayPieceSwap();
                var backMove = false;
                neighborSquare.Item = this;
                square.Item = switchItem;
                switchItem.square = backupSquares[0];
                square = backupSquares[1];
                var combines2 = GetMatchesAround().Concat(backupSquares.First().Item.GetMatchesAround());
                var startTime = Time.time;
                var startPos = transform.position;
                float speed = 5;
                float distCovered = 0;
                while (distCovered < 1)
                {
                    // Correio Mágico: a peça que explode aqui volta como peça nova no topo; continuar movendo ela deixava a nova
                    // fora do lugar, e a coluna dela parava de cair.
                    if (switchItem != partner || !StillOn(this, backupSquares[1]) || !StillOn(partner, backupSquares[0])) break;
                    distCovered = (Time.time - startTime) * speed;
                    if(currentType == ItemsTypes.MULTICOLOR || switchItem.currentType == ItemsTypes.MULTICOLOR)
                        transform.position = Vector3.Lerp(startPos, neighborSquare.transform.position + Vector3.back * 0.3f,
                            distCovered);
                    else
                    {
                        transform.position = Vector3.Lerp(startPos, neighborSquare.transform.position + Vector3.back * 0.3f,
                            distCovered);
                        switchItem.transform.position = Vector3.Lerp(neighborSquare.transform.position + Vector3.back * 0.2f,
                            startPos, distCovered);
                    }
                    yield return new WaitForFixedUpdate();
                }
                // Correio Mágico: uma das duas saiu do tabuleiro durante a troca (explosão ao lado). Desfazer a troca devolvia
                // a peça já guardada no estoque para a casa: ela ficava ocupada por algo invisível e nunca mais enchia.
                if (switchItem != partner || !StillOn(this, backupSquares[1]) || !StillOn(partner, backupSquares[0]))
                {
                    if (StillOn(this, backupSquares[1])) SettleAfterBrokenSwap(this);
                    if (StillOn(partner, backupSquares[0])) SettleAfterBrokenSwap(partner);
                    usedItem = usedItemSecond = null;
                    LevelManager.THIS.FindMatches();      // no fim dela o tabuleiro volta a aceitar jogada
                    yield break;
                }
                var list = new[] {this, switchItem};

                // condition for determining invalid moves
                bool shouldRevertSwap = false;

                // No matches found and not using special boosts/combinations
                bool noValidMatches = !combines2.Any() && !IsSwitchBonus();

                // Special item combinations that are allowed/disallowed
                bool invalidItemCombination = NotContainsBoth(ItemsTypes.MULTICOLOR, ItemsTypes.MULTICOLOR) ||
                                             ContainsBoth(ItemsTypes.MULTICOLOR, ItemsTypes.INGREDIENT) ||
                                             ContainsBoth(ItemsTypes.MULTICOLOR, ItemsTypes.SPIRAL);

                // Two time bombs with no matches
                bool invalidTimeBombSwap = ContainsBoth(ItemsTypes.TimeBomb, ItemsTypes.TimeBomb) && !combines2.Any();

                // Special items that cannot be combined. Magic Mail: a plain candy (NONE) is excluded here even when
                // it isn't itself CombinableWithBonus — that flag is about two specials combining with each other,
                // not about a special landing on an ordinary candy. Reverting that swap was the other half of the
                // "moving a special always sets it off" fix above (IsSwitchBonus); this one used a different flag,
                // so it kept reverting the swap before IsLoneBonus below ever got a chance to fire the piece.
                bool nonCombinableSpecialItems = !combines2.Any() &&
                    list.Any(i => i.currentType != ItemsTypes.NONE &&
                                 i.currentType != ItemsTypes.TimeBomb &&
                                 i.currentType != ItemsTypes.SPIRAL &&
                                 i.currentType != ItemsTypes.INGREDIENT) &&
                    list.Any(i => !i.CombinableWithBonus) &&
                    !list.Any(i => i.currentType == ItemsTypes.NONE);

                // Determine if we should revert the swap
                shouldRevertSwap = !list.Any(i => IsPlayerPowerUpType(i.currentType)) &&
                    ((noValidMatches && invalidItemCombination) || invalidTimeBombSwap || nonCombinableSpecialItems);

                if (shouldRevertSwap)
                {
                    square = backupSquares[0];
                    switchItem.square = backupSquares[1];
                    neighborSquare.Item = switchItem;
                    square.Item = this;
                    backMove = true;
                    SoundBase.Instance?.PlayOneShot(SoundBase.Instance.wrongMatch);

                }
                else
                {
                    if (LevelManager.THIS.levelData.limitType == LIMIT.MOVES)
                        LevelManager.THIS.levelData.limit--;
                    LevelManager.THIS.moveID++;

                    LevelManager.THIS.lastDraggedItem = this;
                    LevelManager.THIS.lastSwitchedItem = switchItem;
                }

                if (!backMove)
                {
                    BonusesAnimation(this, switchItem);
                    yield return new WaitWhile(() => LevelManager.THIS.StopFall);
                    Check(this, switchItem);

                    // A match made by the other piece must not suppress the moved power-up.
                    // Two power-ups retain their existing combination path above.
                    if (IsPlayerPowerUpType(currentType) && !IsPlayerPowerUpType(switchItem.currentType))
                        ActivateFromSwap();
                    else if (IsPlayerPowerUpType(switchItem.currentType) && !IsPlayerPowerUpType(currentType))
                        switchItem.ActivateFromSwap();

                    foreach (var combine in combines2)
                    {
                        if (combine.nextType != ItemsTypes.NONE)
                        {
                            if (combine.color == LevelManager.THIS.lastDraggedItem.color &&
                                LevelManager.THIS.lastDraggedItem.currentType == ItemsTypes.NONE)
                            {
                                LevelManager.THIS.lastDraggedItem.NextType = combine.nextType;
                                RoyalAves.Effects.PowerUpFormation.Register(LevelManager.THIS.lastDraggedItem, combine.items);
                            }
                            else if (combine.color == LevelManager.THIS.lastSwitchedItem.color &&
                                LevelManager.THIS.lastSwitchedItem.currentType == ItemsTypes.NONE)
                            {
                                LevelManager.THIS.lastSwitchedItem.NextType = combine.nextType;
                                RoyalAves.Effects.PowerUpFormation.Register(LevelManager.THIS.lastSwitchedItem, combine.items);
                            }
                        }
                    }

                    if (!list.All(i=>i.currentType != ItemsTypes.NONE && i.CombinableWithBonus)
                    ) //MULTICOLOR has own FindMatches
                    {
                        var destroyItems = combines2.SelectMany(i => i.items).ToList();
                        yield return new WaitWhileDestroyPipeline(destroyItems, new Delays { after = new WaitForSecCustom() });
                        LevelManager.THIS.FindMatches();
                    }

                    LevelManager.THIS.levelData.GetTargetsByAction(CollectingTypes.ReachBottom).ForEachY(i => i?.CheckBottom());
                    CheckAndChangeTypes();
                }

                startTime = Time.time;
                distCovered = 0;
                while (distCovered < 1 && backMove)
                {
                    if (switchItem != partner || !StillOn(this, backupSquares[0]) || !StillOn(partner, backupSquares[1])) break;
                    distCovered = (Time.time - startTime) * speed;
                    transform.position = Vector3.Lerp(neighborSquare.transform.position + Vector3.back * 0.3f, startPos,
                        distCovered);
                    switchItem.transform.position = Vector3.Lerp(startPos,
                        neighborSquare.transform.position + Vector3.back * 0.2f, distCovered);
                    yield return new WaitForFixedUpdate();
                }

                if (backMove)
                {
                    if (StillOn(partner, backupSquares[1])) SettleAfterBrokenSwap(partner);
                    ResetDrag();
                }
            }
            if(switchDirection == Vector3.zero && !neighborSquare)
                ResetDrag();
        }

        static bool StillOn(Item item, Square cell) =>
            item != null && item.gameObject.activeSelf && cell != null && item.square == cell && cell.Item == item;

        static void SettleAfterBrokenSwap(Item item)
        {
            item.dragThis = false;
            item.switchDirection = Vector3.zero;
            if (!item.falling) item.transform.position = item.square.transform.position + Vector3.back * 0.2f;
        }

        private bool NotContainsBoth(ItemsTypes type1, ItemsTypes type2) => (currentType != type1 && switchItem.currentType != type2);

        private bool ContainsBoth(ItemsTypes type1, ItemsTypes type2) =>
            currentType == type1 && switchItem.currentType == type2 ||
            currentType == type2 && switchItem.currentType == type1;

        /// Cloud effect animation for different direction levels
        public IEnumerator DirectionAnimation(Action callback)
        {
            GameObject itemPrefabObject = gameObject;

            var duration = 0.5f;
            Vector2 destPos = itemPrefabObject.transform.localPosition + (Vector3)square.direction * 0.1f;
            var startPos = itemPrefabObject.transform.localPosition;
            var curveX = new AnimationCurve(new Keyframe(0, startPos.x), new Keyframe(duration / 2, destPos.x));
            var curveY = new AnimationCurve(new Keyframe(0, startPos.y), new Keyframe(duration / 2, destPos.y));
            curveX.postWrapMode = WrapMode.PingPong;
            curveY.postWrapMode = WrapMode.PingPong;

            var startTime = Time.time;
            float distCovered = 0;
            while (distCovered < duration)
            {
                if (itemPrefabObject == null || !square || falling || needFall || destroying || destroyNext || LevelManager.THIS.DragBlocked)
                {
                    itemPrefabObject.transform.localPosition = startPos;
                    callback();
                    yield break;
                }
                if (distCovered > duration / 10)
                    callback();
                distCovered = (Time.time - startTime);
                if (itemPrefabObject)
                    itemPrefabObject.transform.localPosition = new Vector3(curveX.Evaluate(distCovered), curveY.Evaluate(distCovered), 0);
                else
                    yield break;
                yield return new WaitForFixedUpdate();
            }
        }

        //Change type if necessary
        public void CheckAndChangeTypes()
        {
            var itemsTypeChange = field.GetItems();
            var listChangingType = itemsTypeChange.Where(i => i.NextType != ItemsTypes.NONE);
            if (LevelManager.THIS.gameStatus == GameState.Playing)
            {
                foreach (var item in listChangingType)
                {
                    item.ChangeType();
                }
            }
        }

        //virtual method for bonus items
        public virtual void Check(Item item1, Item item2)
        {


        }

        //bonus animation after switching
        public void BonusesAnimation(Item item1, Item item2)
        {
            var list = new[] {item1, item2};
            if(list.Any(i=>!i.Combinable || !i.CombinableWithBonus)) return;
            bool isMulticolor = list.Any(i=>i.currentType == ItemsTypes.MULTICOLOR);
            if (item1.currentType != ItemsTypes.NONE && item2.currentType != ItemsTypes.NONE || isMulticolor)
            {
                // Each combo owns its actual animation/impact blocker. A placeholder here
                // would block Check below before that combo has even started.
                Vector2 middlePos = item2.transform.position + (item1.transform.position - item2.transform.position).normalized * 0.5f;
                list = list.OrderBy(i => i.GetComponent<ItemCombineBehaviour>()?.priority?? 100).ToArray();
                item1 = list.First();
                item2 = list.Last();
                item1.sprRenderer.FirstOrDefault().sortingOrder = 3;
            }
        }

        /// Correio Mágico: resolve as combinações em volta desta peça (o que a peça faz ao terminar de cair). Também é
        /// chamado pelo vigia do tabuleiro quando sobra um match parado (FieldBoard.HealMatches).
        public IEnumerator ResolveMatchesAround()
        {
            var combines2 = GetMatchesAround();

            if (LevelManager.THIS.DebugSettings.FallingLog)
                DebugLogKeeper.Log(this.GetObjectId() + " count " + combines2.Count, DebugLogKeeper.LogType.Falling);

            foreach (var combine in combines2)
            {
                if (combine.nextType == ItemsTypes.NONE)
                    continue;
                var firstOrDefault = combine.items[0];
                if (firstOrDefault != null && firstOrDefault.NextType == ItemsTypes.NONE)
                {
                    firstOrDefault.NextType = combine.nextType;
                    RoyalAves.Effects.PowerUpFormation.Register(firstOrDefault, combine.items);
                }
            }

            var selectMany = combines2.SelectMany(i => i.items);
            var cascadeMatch = selectMany.Distinct().ToList();
            if (cascadeMatch.Any(x => x != null && x.NextType != ItemsTypes.NONE))
                yield return new WaitWhileDestroyPipeline(cascadeMatch, new Delays());
            else
            {
                DestroyingByMatch = true;
                try { cascadeMatch.ForEach(x => x?.DestroyItem()); }
                finally { DestroyingByMatch = false; }
            }
            if(square != null && square.type == SquareTypes.JellyBlock)
                LevelManager.THIS.levelData.GetTargetObject().CheckSquares(selectMany.Select(i => i.square).ToArray());
        }

        ///get mathes around this item, local check
        public List<Combine> GetMatchesAround()
        {
            var list = square.FindMatchesAround();
            var combine = new Combine().ConvertToCombine(list);
            var combineManager = LevelManager.THIS.CombineManager;
            var dic = new Dictionary<Item, Combine>();
            foreach (var item in combine.items) dic.Add(item, combine);
            var combines2 = combineManager.CheckCombines(dic, new List<Combine> { combine });
            LevelManager.THIS.combo += combines2.Count;
            return combines2;
        }

        ///is switching item is bonus
        private bool IsSwitchBonus()
        {
            if (IsPlayerPowerUpType(currentType) || IsPlayerPowerUpType(switchItem.currentType)) return true;
            if (((currentType == ItemsTypes.MULTICOLOR || switchItem.currentType == ItemsTypes.MULTICOLOR) &&
                 (Combinable || switchItem.Combinable)) || (currentType == ItemsTypes.MULTICOLOR && switchItem.currentType == ItemsTypes.MULTICOLOR))
                return true;
            if (currentType > 0 && switchItem.currentType > 0 && (currentType != ItemsTypes.INGREDIENT && switchItem.currentType != ItemsTypes.INGREDIENT) && Combinable && switchItem.Combinable)
                return true;
            // Magic Mail: moving a special piece always sets it off, not only when it lands next to another special
            // one — swapping a striped/wrapped/colour-bomb/marmalade piece into a plain candy used to be reverted
            // whenever that swap made no new match by itself.
            if (((currentType > 0 && currentType != ItemsTypes.INGREDIENT && Combinable) ||
                 (switchItem.currentType > 0 && switchItem.currentType != ItemsTypes.INGREDIENT && switchItem.Combinable)))
                return true;
            if (!Combinable && !switchItem.Combinable && currentType != ItemsTypes.MULTICOLOR && switchItem.currentType != ItemsTypes.MULTICOLOR)
                return false;
            return false;
        }

        /// <summary>
        /// Get main item of the current hierarchy
        /// </summary>
        /// <returns></returns>
        public IItemInterface GetTopItemInterface()
        {
            return GetComponent<IItemInterface>();
        }

        /// <summary>
        /// change square link and start fall
        /// </summary>
        /// <param name="_square"></param>
        public void ReplaceCurrentSquareToFalling(Square _square)
        {
            _square.Item = this;
            square.Item = null;
            previousSquare = square;
            square = _square;
            needFall = true;
            if (!justCreatedItem || currentType != ItemsTypes.NONE)
                StartFalling();
        }

        /// <summary>
        /// checking square below and start fall if square is empty
        /// </summary>
        public void CheckSquareBelow()
        {
            if (IsMulticolorReserved) return;
            // Correio Mágico: só a dona da casa pede a queda. A peça que a light ball transforma volta ao estoque lembrando da
            // casa antiga; ao ser reaproveitada, ela mandava cair a peça que estava lá agora (já caindo). Essa ganhava a
            // casa de baixo sem nunca chegar nela, e a coluna parava de encher.
            if (square.Item != this) return;
            if (!falling)
                square.CheckFallOut();
            if (!needFall && !falling) CheckNearEmptySquares();
        }

        /// <summary>
        /// start falling animation
        /// </summary>
        public void StartFalling()
        {
            StartFallingTo(GenerateWaypoints(square));
        }

        public void StartFallingTo(List<Waypoint> generateWaypoints)
        {
            if (IsMulticolorReserved) return;
            if (!falling && needFall && fallingID == 0)
            {
                if (LevelManager.THIS.DebugSettings.FallingLog) DebugLogKeeper.Log(name + " start fall, target - " + square, DebugLogKeeper.LogType.Falling);
                falling = true;

                StartCoroutine(FallingCor(generateWaypoints, true));
            }
        }

        /// <summary>
        /// start falling diagonally
        /// </summary>
        private void StartFallingSides()
        {
            if (falling || !needFall || destroying || fallingID > 0) return;
            var waypoints = new List<Waypoint>
            {
                new Waypoint(transform.position, null),
                new Waypoint(square.transform.position, null)
            };
            if (LevelManager.THIS.DebugSettings.FallingLog) DebugLogKeeper.Log(name + " start side fall, target - " + square, DebugLogKeeper.LogType.Falling);
            falling = true;

            StartCoroutine(FallingCor(waypoints, true));
        }

        public List<Waypoint> GenerateWaypoints(Square targetSquare)
        {
            var waypoints = LevelManager.THIS.field.GetWaypoints(previousSquare, targetSquare, new List<Square>());
            if (waypoints.Any()) return waypoints;
            if (!targetSquare.isEnterPoint)
                waypoints = LevelManager.THIS.field.GetWaypoints(targetSquare.enterSquare, targetSquare, new List<Square>());
            if (waypoints.Any()) return waypoints;
            waypoints.Add(new Waypoint(targetSquare.transform.position + Vector3.back * 0.2f, null));
            waypoints.Add(new Waypoint(targetSquare.transform.position + Vector3.back * 0.2f, null));
            return waypoints;
        }


        //show teleportation effect
        private void TeleportationEffect(Square _square)
        {
            _square.teleport.StartTeleport(this,null);
        }

        int fallingID;
        private Vector3 defaultTransformPosition;
        private Vector3 defaultTransformScale;
        private Vector3 defaultSpriteScale = Vector3.one;
        private Quaternion defaultTransformRotation;
        [HideInInspector]
        public IColorableComponent colorableComponent;

        private Transform _spriteObjectRef;

        ///falling item animation
        private IEnumerator FallingCor(List<Waypoint> waypoints, bool animate, Action callback = null)
        {
            if (fallingID > 0) yield break;
            fallingID++;
            LevelManager.THIS.FindMatches();
            falling = true;
            needFall = false;
            var destPos = waypoints.LastOrDefault().destPosition + Vector3.back * 0.2f;
            var startTime = Time.time;
            var startPos = transform.position;
            var distance = Vector2.Distance(startPos, waypoints.FirstOrDefault().destPosition);
            float speed = LevelManager.THIS.fallingCurve.Evaluate(0);
            int sideFall = 2;
            if (LevelManager.THIS.gameStatus == GameState.PreWinAnimations)
                speed = 10;
            var pauseTime = Time.time;
            float totalPauseTime = 0.0f;
            var fallStopped = false;

            yield return new WaitWhile(() => LevelManager.THIS.StopFall);

            var startTimeGlobal = Time.time;

            for (var i = 0; i < waypoints.Count; i++)
            {
                var waypoint = waypoints[i];
                destPos = waypoint.destPosition + Vector3.back * 0.2f;
                startPos = transform.position;
                distance = Vector2.Distance(startPos, destPos);
                if (distance < 0.2f) continue;
                startTime = Time.time;
                float fracJourney = 0;
                if (waypoint.square?.teleportDestination != null) TeleportationEffect(waypoint.square);
                else if (waypoint.square?.teleportOrigin != null) TeleportationEffect(waypoint.square);
                // o último trecho vai até o fim (antes parava em 90% e estalava para o lugar); os do meio passam direto para o seguinte
                while (fracJourney < (i == waypoints.Count - 1 ? 1f : .9f))
                {
                    if(LevelManager.THIS.StopFall)
                    {
                        fallStopped = true;
                        pauseTime = Time.time;
                    }
                    yield return new WaitWhile(() => LevelManager.THIS.StopFall);
                    if (LevelManager.THIS.StopFall) continue;
                    if(fallStopped && !LevelManager.THIS.StopFall)
                    {
                        fallStopped = false;
                        totalPauseTime += Time.time - pauseTime;
                        startTime += totalPauseTime;
                        startTimeGlobal += totalPauseTime;
                    }

                    speed = LevelManager.THIS.fallingCurve.Evaluate(Time.time - startTimeGlobal ) * sideFall;
                    var direction = (destPos - startPos).normalized;
                    RaycastHit2D[] raycastHits = new RaycastHit2D[2];
                    Physics2D.RaycastNonAlloc(transform.position + direction*-.5f, direction, raycastHits,.8f, 1 << LayerMask.NameToLayer("Item"));
                    RaycastHit2D hit2D = raycastHits.FirstOrDefault(x=>x.transform != transform);
                    if(!hit2D || !hit2D.transform.GetComponent<Item>().falling
                              || ((Vector2)destPos-(Vector2)startPos).normalized != ((Vector2)square.transform.position-(Vector2)startPos).normalized
                              || ((Vector2)destPos-(Vector2)startPos).normalized != square.direction
                              || !ShouldSkipItem(hit2D))
                    {
                        // Anda a velocidade da curva a cada quadro (antes era tempo do trecho x velocidade atual: a cada casa o
                        // tempo zerava e a peça dava um tranco, e a velocidade nunca era contínua).
                        var step = speed * Time.deltaTime;
                        var remaining = Vector2.Distance(transform.position, destPos);
                        transform.position = Vector2.MoveTowards(transform.position, destPos, step);
                        fracJourney = 1f - Mathf.Max(0f, remaining - step) / Mathf.Max(0.0001f, distance);
                    }
                    else if(ShouldSkipItem(hit2D))
                    {
                        startPos = transform.position;
                        startTimeGlobal = Time.time;
                        startTime = Time.time;
                    }

                    if (LevelManager.THIS.DebugSettings.FallingLog)
                        DebugLogKeeper.Log(this + " " + transform.position + " frac " + fracJourney + " dist " +distance + " pauseTime " + totalPauseTime + " time " + Time.time
                                           + "speed " + speed +" start " + startPos + " dest " + destPos + " to " + square
                            ,DebugLogKeeper.LogType.Falling);
                    if (fracJourney < 1)
                        // Position interpolation must advance even when the editor Simulator/Scene
                        // is visible. Waiting for a Game View render can stall, then snap the piece.
                        yield return null;
                    if (waypoint.instant && Vector2.Distance(square.transform.position, transform.position)>2)
                    {
                        Vector3 pos = square.GetReverseDirection();
                        transform.position = destPos + pos * field.squareHeight + Vector3.back * 0.2f;
                        JustCreatedItem = true;
                        falling = false;
                        needFall = true;
                        fallingID = 0;
                        List<Waypoint> list = new List<Waypoint> {new Waypoint(square.transform.position, square)};
                        StartFallingTo(list);
                        yield break;
                    }
                    if (fracJourney >= 0.5f)
                    {
                        var squareNew = square.GetNextSquare();
                        if (squareNew != null && squareNew.Item == null && squareNew.IsFree())
                        {
                            JustCreatedItem = false;
                            square.Item = null;
                            squareNew.Item = this;
                            if (LevelManager.THIS.DebugSettings.FallingLog) DebugLogKeeper.Log(name + " change square from " + square + " to " + squareNew, DebugLogKeeper.LogType.Falling);
                            square = squareNew;
                            waypoints.Add(new Waypoint(squareNew.transform.position + Vector3.back * 0.2f, squareNew));
                            destPos = waypoint.destPosition + Vector3.back * 0.2f;
                            distance = Vector2.Distance(startPos, destPos);
                        }
                    }

                }
            }

            yield return new WaitWhile(() => LevelManager.THIS.StopFall);
            JustCreatedItem = false;
            if (previousSquare?.Item == this) previousSquare.Item = null;
            destPos = waypoints.LastOrDefault().destPosition + Vector3.back * 0.2f;
            if (!waypoints.Any()) destPos = square.transform.position + Vector3.back * 0.2f;
            // Finish placement before publishing falling=false. A later landing snap could
            // otherwise move an apparently settled piece during a newly activated rocket.
            transform.position = destPos;

            anim.SetTrigger("stop");
            if (distance > 0.5f && animate)
            {
                SoundBase.Instance?
                    .PlayOneShot(SoundBase.Instance.drop[Random.Range(0, SoundBase.Instance.drop.Length)]);
            }

            fallingID = 0;
            StopFallFinished();
            yield return new WaitWhile(() => falling);
            yield return new WaitForSeconds(LevelManager.THIS.waitAfterFall);
            CheckSquareBelow();
            if (callback != null) callback();
            if (!needFall)
            {
                ResetAnimTransform();

                yield return new WaitForSeconds(0.06f);
                if(!square.GetAllNeghborsCross().Any(i => (i.Item && i.Item.falling && i.Item.color == color)))
                {
                    yield return ResolveMatchesAround();
                }
                OnStopFall();
            }
        }
        /// <summary>
        ///  Compare collided items, item with bigger magnitude should fall first
        /// </summary>
        /// <param name="hit2D"></param>
        /// <returns></returns>
        private bool ShouldSkipItem(RaycastHit2D hit2D)
        {
            return (hit2D.transform.GetComponent<Item>().square.transform.position - transform.position).magnitude > (square.transform.position-transform.position).magnitude
                   && square.direction == hit2D.transform.GetComponent<Item>().square.direction;
        }

        /// <summary>
        /// fall finished events
        /// </summary>
        public void StopFallFinished()
        {
            falling = false;
            if (LevelManager.THIS.DebugSettings.FallingLog) DebugLogKeeper.Log(name + " stop fall " + square + " pos " + transform.position, DebugLogKeeper.LogType.Falling);
            if (square.Item != this) DestroyBehaviour();
        }

        /// <summary>
        /// On stop after fall event for Ingredient
        /// </summary>
        public virtual void OnStopFall()
        {

        }

        public void ResetAnimTransform()
        {
            canBePooled = true;
            itemAnimTransform.transform.localPosition = defaultTransformPosition;
            itemAnimTransform.transform.localScale = defaultTransformScale;
            itemAnimTransform.transform.localRotation = defaultTransformRotation;
            RestoreBoardScale();
        }

        public void RestoreBoardScale()
        {
            var boardScale = currentType == ItemsTypes.NONE ? BoardItemScale : BoardItemScale * SpecialItemFactor;
            transform.localScale = new Vector3(boardScale, boardScale, 1f);
            if (itemAnimTransform != null && itemAnimTransform != transform)
                itemAnimTransform.localScale = defaultTransformScale;
            if (_spriteObjectRef != null && _spriteObjectRef != itemAnimTransform)
                _spriteObjectRef.localScale = defaultSpriteScale;
        }

        /// <summary>
        /// check near diagonally square
        /// </summary>
        public void CheckNearEmptySquares()
        {
            var nearEmptySquareDetected = false;
            if (!square.CanGoOut() || LevelManager.THIS.StopFall) return;
            Vector2 lookingDirection1 = new Vector2(1, 1);
            float dirAngle = Vector2.Angle(Vector2.down, square.direction);
            dirAngle = Mathf.Sign(Vector3.Cross(lookingDirection1, square.direction).z) < 0 ? (360 - dirAngle) % 360 : dirAngle;
            lookingDirection1 = (Quaternion.Euler(0f, 0f, dirAngle) * lookingDirection1);
            var checkingSquare = field.GetSquare(square.GetPosition() + lookingDirection1);
            if (checkingSquare && (!checkingSquare.IsItemAbove() && GetBarrierBefore(checkingSquare)))
                nearEmptySquareDetected = CheckNearSquare(nearEmptySquareDetected, checkingSquare);

            checkingSquare = field.GetSquare((Vector3)square.GetPosition() + Quaternion.Euler(0f, 0f, 90f) * lookingDirection1);
            if (checkingSquare && (!checkingSquare.IsItemAbove() && GetBarrierBefore(checkingSquare)))
                nearEmptySquareDetected = CheckNearSquare(nearEmptySquareDetected, checkingSquare);
        }

        private bool GetBarrierBefore(Square checkingSquare)
        {
            Square[] orderedEnumerable = checkingSquare.sequenceBeforeThisSquare;
            if (orderedEnumerable.Count() == 0) return true;
            foreach (var sq in orderedEnumerable)
            {
                if (!sq.IsFree()) return true;
                if (sq.isEnterPoint) return false;
                if (!sq.linkedEnterSquare) return true;
            }
            return false;
        }


        private bool CheckNearSquare(bool nearEmptySquareDetected, Square checkingSquare)
        {
            if (!square.CanFallDiagonallyTo(checkingSquare)) return nearEmptySquareDetected;
            if (!checkingSquare.IsNone() && checkingSquare.CanGoInto() && checkingSquare.Item == null && !checkingSquare.RefillHeld && !falling)
            {
                if ((checkingSquare.Item == null || (bool)checkingSquare.Item?.destroying ||
                     (bool)checkingSquare.Item?.falling) && checkingSquare.GetItemAbove() == null)
                {
                    if (square.Item != this)
                        return false;
                    square.Item = null;
                    previousSquare = square;
                    checkingSquare.Item = this;
                    square = checkingSquare;
                    needFall = true;
                    StartFallingSides();
                    nearEmptySquareDetected = true;
                }
            }

            return nearEmptySquareDetected;
        }

        public Item GetLeftItem()
        {
            var sq = square.GetNeighborLeft();
            if (sq != null)
            {
                if (sq.Item != null)
                    return sq.Item;
            }

            return null;
        }

        public Item GetTopItem()
        {
            var sq = square.GetNeighborTop();
            if (sq != null)
            {
                if (sq.Item != null)
                    return sq.Item;
            }

            return null;
        }
        /// <summary>
        /// Change item type methods
        /// </summary>
        /// <param name="newType"></param>
        /// <param name="callback"></param>
        public void SetType(ItemsTypes newType, Action<Item> callback, bool destroyBlock = true)
        {
            NextType = newType;
            ChangeType(callback, false, destroyBlock);
        }

        public void ChangeType(Action<Item> callback=null, bool dontDestroyForThisCombine = true, bool destroyBlock = true)
        {
            if (IsMulticolorReserved) return;
            if ( NextType != ItemsTypes.NONE )
            {
                StartCoroutine(ChangeTypeCor(callback,dontDestroyForThisCombine, destroyBlock));
            }
        }

        IEnumerator ChangeTypeCor(Action<Item> callback=null,bool dontDestroyForThisCombine = true, bool destroyBlock = true)
        {
            if (square.IsItemLocked) { NextType = ItemsTypes.NONE; yield break; }
            if (NextType == ItemsTypes.NONE) yield break;
            if(LevelManager.GetGameStatus() != GameState.PrepareGame)
                SoundBase.Instance?.PlayLimitSound(SoundBase.Instance.appearStipedColorBomb);
            Item newItem = square.GenItem(false, NextType, color);
            if (explodedItem != null)
            {
                newItem.combinationID = explodedItem.GetHashCode();
            }

            newItem.dontDestroyForThisCombine = dontDestroyForThisCombine;
            newItem.transform.position = transform.position;
            newItem.debugType = newItem.currentType;
            if (LevelManager.THIS.DebugSettings.BonusCombinesShowLog)
                DebugLogKeeper.Log("set " + NextType + " " + name + " to " + newItem.name,DebugLogKeeper.LogType.BonusAppearance);
            newItem.square.Item = newItem;
            newItem.transform.position = newItem.square.transform.position;
            if (powerUpFormationMatch) RoyalAves.Effects.PowerUpFormation.Born(newItem);
            NextType = ItemsTypes.NONE;
            if(destroyBlock)
                square.DestroyBlock();
            if (square && this == square.Item)
                square.Item = null;
            if(!destroying)
                ObjectPooler.Instance.PutBack(gameObject);
            callback?.Invoke(newItem);
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>
        /// hide item
        /// </summary>
        /// <param name="hide"></param>
        public void Hide(bool hide)
        {
            gameObject.SetActive(!hide);
        }
        /// <summary>
        /// hide sprites
        /// </summary>
        /// <param name="hide"></param>
        public void HideSprites(bool hide)
        {
            GetComponentsInChildren<SpriteRenderer>().ForEachY(i => i.enabled = !hide);
        }

        #region Destroying

        /// <summary>
        /// destroying item
        /// </summary>
        /// <param name="showScore"></param>
        /// <param name="particles"></param>
        /// <param name="explodedItem"></param>
        /// <param name="explEffect"></param>

        public static bool IsPlayerPowerUpType(ItemsTypes type) => type == ItemsTypes.MARMALADE ||
            type == ItemsTypes.PACKAGE || type == ItemsTypes.HORIZONTAL_STRIPED ||
            type == ItemsTypes.VERTICAL_STRIPED || type == ItemsTypes.CROSS_X || type == ItemsTypes.MULTICOLOR;

        public void ActivateFromSwap()
        {
            if (!IsPlayerPowerUpType(currentType) || destroying || !gameObject.activeSelf || square.IsItemLocked) return;
            needFall = false;
            dontDestroyOnThisMove = false;
            dontDestroyForThisCombine = false;
            DestroyItem(true, playerActivated: true);
        }

        public ItemMulticolor MulticolorOwner { get; private set; }
        public bool IsMulticolorReserved => MulticolorOwner != null;
        public void ReserveForMulticolor(ItemMulticolor owner)
        {
            MulticolorOwner = owner;
            destroying = true;
            NextType = ItemsTypes.NONE;
        }
        public void ReleaseFromMulticolor(ItemMulticolor owner)
        {
            if (MulticolorOwner != owner) return;
            MulticolorOwner = null;
            destroying = false;
        }

        /// Correio Mágico: quanto a casa que um power-up/booster esvaziou espera, a partir da quebra, para receber peça.
        public static float PowerUpRefillHold = 0.35f;
        /// Ligado enquanto as peças de um match são quebradas (essas não seguram a casa).
        public static bool DestroyingByMatch;

        public void DestroyItem(bool showScore = false, bool particles = true, Item explodedItem = null, bool explEffect = false, bool playerActivated = false)
        {
            if (IsMulticolorReserved) return;
            if (!gameObject.activeSelf) return;
            if (destroying) return;
            if (square.IsItemLocked)
            {
                square.DestroyBlock();
                NextType = ItemsTypes.NONE;
                StopDestroy();
                return;
            }

            if (this is RoyalAves.Gameplay.ItemFlyingLetter flyingLetter)
            {
                flyingLetter.TryBreak();
                return;
            }
            if (this is RoyalAves.Gameplay.ItemMailbag mailbag)
            {
                mailbag.TryHit();
                return;
            }

            this.explodedItem = explodedItem;
            hitByLineCleaner = Square.LineCleanerImpact > 0;
            if (!playerActivated && ((!explodedItem && (!marmaladeTarget || (!marmaladeTarget?.activeSelf ?? false)) &&
                (combinationID == explodedItem?.GetHashCode() || dontDestroyOnThisMove || needFall)) || !Explodable))
            {
                StopDestroy();
                return;
            }

            // Correio Mágico: peça coberta por folhagem. O golpe tira só a folhagem; a peça só sai num golpe seguinte.
            // Não vale para a peça que está virando especial nesta combinação nem para o especial que o jogador dispara.
            if (!playerActivated && NextType == ItemsTypes.NONE && RoyalAves.Gameplay.FoliageLayer.ShieldItem(square))
            {
                StopDestroy();
                return;
            }

            if (currentType == ItemsTypes.INGREDIENT && square.nextSquare != null) return;

            if (destroying) return;
#if UNITY_EDITOR
            // [AutoAtivação] power-up destruído logo depois de nascer sem o jogador tocar nele: registra quem disparou.
            if (!playerActivated && IsPlayerPowerUpType(currentType) && Time.time - bornAt < 1.5f)
                Debug.LogWarning($"[AutoAtivação] {currentType} em ({square?.col},{square?.row}) {Time.time - bornAt:0.00}s depois de nascer; atingido por {(explodedItem != null ? explodedItem.currentType + " em (" + explodedItem.square?.col + "," + explodedItem.square?.row + ")" : "nenhum power-up (match ou bloco)")}; needFall={needFall} falling={falling} combo={combinationID} justCreated={JustCreatedItem} cor={color}\n{UnityEngine.StackTraceUtility.ExtractStackTrace()}");
#endif
            if (this == null) return;
            RestoreBoardScale();
            destroying = true;
            // Correio Mágico: quebra por power-up ou booster (não por match): a casa demora um pouco mais para receber
            // peça nova, para a explosão ser vista com a casa vazia.
            if (!DestroyingByMatch && square != null) square.HoldRefill(PowerUpRefillHold);
            LevelManager.THIS.FindMatches();

            if (LevelManager.THIS.DebugSettings.DestroyLog)
                DebugLogKeeper.Log("start destroy " + " type " + currentType + " nextType " + NextType + this.GetObjectId(), DebugLogKeeper.LogType.Destroying);

            if(!destroycoroutineStarted)
                StartCoroutine(DestroyCor(showScore, particles, explodedItem, explEffect));
        }

        private IEnumerator DestroyCor(bool showScore = false, bool particles = true, Item explodedItem = null, bool explEffect = false)
        {
#if UNITY_EDITOR
            ItemMulticolor.ObserveExplosion(this);
#endif
            destroycoroutineStarted = true;
            if (explodedItem != null)
                switchItem = explodedItem;
            // Rockets play their own launch cue in ItemStriped; do not add a match-break cue on activation.
            if (currentType != ItemsTypes.HORIZONTAL_STRIPED && currentType != ItemsTypes.VERTICAL_STRIPED && currentType != ItemsTypes.CROSS_X
                && (!(explodedItem is ItemMulticolor ball) || ball.TakeBreakSound()))      // Correio Mágico: um som só no estouro da light ball
                SoundBase.Instance?.PlayOneShot(SoundBase.Instance?.destroy[Random.Range(0, SoundBase.Instance.destroy.Length)]);
            if ((explEffect || globalExplEffect) && currentType != ItemsTypes.PACKAGE)
            {
                var partcl1 =
                    Instantiate(Resources.Load("Prefabs/Effects/Replace"), transform.position,
                        Quaternion.identity) as GameObject;
                Destroy(partcl1, 1f);
            }

            if ((currentType == ItemsTypes.NONE && NextType == ItemsTypes.NONE || currentType == ItemsTypes.SPIRAL) && particles)
            {
                if (currentType == ItemsTypes.NONE)
                {
                    // Correio Mágico: peça de objetivo também quebra aqui; só o que sai inteiro (ingrediente) voa até o painel.
                    bool collectInstead = HasActiveCollectionTarget();
                    // Correio Magico: match normal ganha o efeito magico (anel unico, 3 estrelinhas, confetes na cor da peca)
                    // alem dos cacos de sempre. So visual: nada aqui decide pontuacao ou remocao.
                    if (!collectInstead)
                        RoyalAves.Effects.PowerUpVfx.PlayMatch(transform.position, RoyalAves.Effects.PieceColors.Of(this));
                    if (!collectInstead)
                        foreach (var renderer in GetSpriteRenderers())
                            if (renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.sprite != null)
                                RoyalAves.Effects.FallingBoardDebris.Shatter(renderer);
                    fallingDebrisVisual = true;
                    HideSprites(true);
                }
                else PlayDestroyAnimation("destroy");

                if (currentType == ItemsTypes.SPIRAL)
                {
                    var partcl2 = ObjectPooler.Instance.GetPooledObject("FireworkSplashSpiral", this);
                    if (partcl2 != null)
                    {
                        partcl2.transform.position = transform.position;
                        partcl2.GetComponent<SplashParticles>().SetColor(0);
                    }
                }
            }

            if (LevelManager.THIS.levelData.limitType == LIMIT.TIME && plusTimeObj)
            {
                plusTimeObj.GetComponent<PlusFiveBonus>().Destroy();
            }

            if (showScore)
                LevelManager.THIS.ShowPopupScore(scoreForItem, transform.position, color);
            LevelManager.Score += scoreForItem;
            LevelManager.THIS.CheckStars();
            LevelManager.THIS.levelData.GetTargetObject().CheckItems(new[] { this });
            yield return null;
            GetTopItemInterface()?.Destroy(this, null);
        }

        public void StopDestroy()
        {
            if (IsMulticolorReserved) return;
            if (LevelManager.THIS.DebugSettings.DestroyLog) DebugLogKeeper.Log("Stop destroy " + this.GetObjectId(),DebugLogKeeper.LogType.Destroying);
            destroying = false;
            destroyNext = false;
            destroycoroutineStarted = false;
            // Correio Mágico: peça de uma combinação que vira power-up some (o desenho voa até ele) antes de ser quebrada.
            // Se ela acabou não sendo quebrada, volta a aparecer; senão a casa parece vazia e nada cai nela.
            if (powerUpFormationMatch) { powerUpFormationMatch = false; HideSprites(false); }
        }

        public bool HasActiveCollectionTarget()
        {
            var renderers = GetSpriteRenderers();
            return LevelManager.THIS.levelData.TargetCounters.Any(target => target.count > 0 &&
                target.collectingAction == CollectingTypes.ReachBottom && IsBottom() &&
                target.extraObjects != null && renderers.Any(renderer => renderer.sprite != null &&
                    target.extraObjects.Contains(renderer.sprite)));
        }

        private void PlayDestroyAnimation(string anim_name)
        {
            if (anim != null ) anim.SetTrigger(anim_name);
        }

        public void SmoothDestroy()
        {
            if (IsMulticolorReserved) return;
            if(gameObject.activeSelf)
                StartCoroutine(SmoothDestroyCor());
        }

        private IEnumerator SmoothDestroyCor()
        {
            anim.SetTrigger("destroy");
            if(currentType == ItemsTypes.MULTICOLOR)
            {
                var partcl2 = ObjectPooler.Instance.GetPooledObject("FireworkSplashMulticolor", this);
                partcl2.transform.position = transform.position;
            }
            yield return new WaitForSeconds(0.5f);
            square.Item = null;
            HideSprites(true);
            DestroyBehaviour();
        }
        /// <summary>
        /// animation event trigger after destroy
        /// </summary>
        public void SetAnimationDestroyingFinished()
        {
        }

        #endregion

        public Sprite GetSprite()
        {
            return mainRenderer != null
                ? mainRenderer.sprite
                : transform.GetComponentInChildren<SpriteRenderer>()?.sprite;
        }

        public SpriteRenderer[] GetSpriteRenderers()
        {
            return sprRenderer.WhereNotNull().ToArray();
        }

        public SpriteRenderer GetSpriteRenderer()
        {
            return sprRenderer.FirstOrDefault();
        }

        public FieldBoard GetField()
        {
            return field;
        }

        public class Waypoint
        {
            public Vector3 destPosition;
            public Square square;
            public bool instant;

            public Waypoint(Vector3 vector, Square _square)
            {
                destPosition = vector;
                square = _square;
                if (square?.teleportOrigin != null) instant = true;
            }
        }

        public void OnColorChanged(int color)
        {
            COLOR = color;
        }
        public GameObject GetMarmaladeTarget
        {
            get => marmaladeTarget;
            set => marmaladeTarget = value;
        }

        public GameObject GetGameObject => gameObject;
        public Item GetItem => this;
        public int combinationID { get; set; }

        public bool IsBottom() => square != null && square.IsBottom();
    }
    [Serializable]
    public class SpawnAmountObj
    {
        public int SpawnAmount;
    }
}
