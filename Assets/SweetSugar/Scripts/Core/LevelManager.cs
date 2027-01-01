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
using RoyalAves.Meta;
using SweetSugar.Scriptable.Rewards;
using SweetSugar.Scripts.AdsEvents;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Effects;
using SweetSugar.Scripts.GUI;
using SweetSugar.Scripts.GUI.Boost;
using SweetSugar.Scripts.GUI.Utils;
using SweetSugar.Scripts.Integrations.Network;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.MapScripts;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.System.Combiner;
using SweetSugar.Scripts.System.Orientation;
using SweetSugar.Scripts.System.Utils;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SweetSugar.Scripts.Core
{
//game state enum
    public enum GameState
    {
        Map,
        PrepareGame,
        RegenLevel,
        Tutorial,
        Pause,
        Playing,
        PreFailed,
        GameOver,
        ChangeSubLevel,
        PreWinAnimations,
        Win,
        WaitForPopup,
        WaitAfterClose,
        BlockedGame,
        BombFailed
    }

    // References to replace transform.Find calls
    /// <summary>
    /// core-game class, using for handle game states, blocking, sync animations and search mathing and map
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        // References to replace GameObject.Find calls
        [SerializeField] private Canvas canvasBack;
        [SerializeField] private Transform canvasScoreTransform;

        [SerializeField] private GameObject levelCanvasObject;
        [SerializeField] private GraphicRaycaster levelCanvasRaycaster;

        // MenuReference cached items
        private GameObject preFailedMenu;
        private GameObject preCompleteBanner;

        public static LevelManager THIS;
        //life shop reference
        public LifeShop lifeShop;
        //true if Unity in-apps is enable and imported
        public bool enableInApps;
        //square width for border placement
        public float squareWidth = 1.2f;
        //item which was dragged recently 
        public Item lastDraggedItem;
        //item which was switched succesfully recently 
        public Item lastSwitchedItem;
        //makes scores visible in the game
        public GameObject popupScore;
        //current game level
        public int currentLevel = 1;
        //current sub-level
        private int currentSubLevel = 1;
        public int CurrentSubLevel
        {
            get { return currentSubLevel; }
            set
            {
                currentSubLevel = value;
                levelData.currentSublevelIndex = currentSubLevel - 1;
            }
        }
        //current field reference
        public FieldBoard field => fieldBoards.Count > 0? fieldBoards[CurrentSubLevel - 1]: null;
        //EDITOR: cost of continue after failing 
        public int FailedCost;
        // Correio Mágico: cada continuação comprada com moedas na mesma tentativa dobra o preço da próxima (900, 1800, 3600...).
        public int ContinuesBought;
        public int ContinueCost => (int)global::System.Math.Min(int.MaxValue, (long)FailedCost << Mathf.Min(ContinuesBought, 30));
        //EDITOR: moves gived to continue
        public int ExtraFailedMoves = 5;
        //EDITOR: time gived to continue
        public int ExtraFailedSecs = 30;
        //in-app products for purchasing
        public List<GemProduct> gemsProducts = new List<GemProduct>();
        //in-apps product IDs
        public string[] InAppIDs;
        //true if thriving block destroyed on current move
        public bool thrivingBlockDestroyed;
        
        
        //Added_feature
        public GameObject dispenserSpawner;
        public bool thrivingBlockMachine;
        public Dictionary<string, List<Square>> IfanythrivingBlock = new Dictionary<string, List<Square>>();
        private int Res;

        public void GenerateRandom()
        {
            Res = Random.Range(1, IfanythrivingBlock.Count + 1);
        }

        public int Getint { get { return Res; } }

        public string SubScribeChocoSpread()
        {
            string res = "" + (IfanythrivingBlock.Count + 1);

            IfanythrivingBlock.Add(res, new List<Square>());

            return res;
        }
        public void UnSubscribeChocoSpread(string Key)
        {
            if (IfanythrivingBlock.ContainsKey(Key))
                IfanythrivingBlock.Remove(Key);
        }
        
        
        //variables for boost which place bonus candies on the field
        public int BoostColorfullBomb;
        public int BoostPackage;
        public int BoostStriped;
        public int BoostMarmalade;
        //put some marmalade bears to the field on start
        public bool enableMarmalade => levelData.enableMarmalade;
        //empty boost reference for system
        public BoostIcon emptyBoostIcon;
        //debug settings reference
        public DebugSettings DebugSettings;
        //additional gameplay settings reference
        public AdditionalSettings AdditionalSettings;
        //activate boost in game
        public BoostIcon activatedBoost;
        public BoostIcon ActivatedBoost
        {
            get { return activatedBoost == null ? emptyBoostIcon : activatedBoost; }
            set
            {
                if (value == null)
                {
                    // Correio Mágico: toda fase começa em Tutorial e só vira Playing na primeira jogada. Exigir Playing
                    // aqui deixava usar o power-up de graça, quantas vezes quisesse, antes dessa jogada. Só não desconta
                    // quando a fase está sendo montada (PrepareGame) ou no mapa; cancelar usa o campo, não passa por aqui.
                    if (activatedBoost != null && gameStatus != GameState.PrepareGame && gameStatus != GameState.Map)
                    {
                        InitScript.Instance.SpendBoost(activatedBoost.type);
                        UnLockBoosts();
                    }
                }

                activatedBoost = value;

                if (value != null)
                {
                    LockBoosts();
                }

                if (activatedBoost == null) return;
                // Correio Mágico: ExtraMoves virou a flecha (destrói uma linha escolhida no tabuleiro), então
                // não aplica mais na hora - ela agora espera o toque, igual martelo/canhão (ver MouseDown).
                if (activatedBoost.type == BoostType.ExtraTime)
                {
                    if (THIS.levelData.limitType == LIMIT.MOVES)
                        THIS.levelData.limit += 5;
                    else
                        THIS.levelData.limit += 30;
                    ActivatedBoost = null;
                }
                // Correio Mágico: FreeMove virou o chapéu (embaralha as peças existentes), aplica na hora, sem
                // precisar de toque no tabuleiro - igual ExtraTime acima.
                else if (activatedBoost.type == BoostType.Cap)
                {
                    // Chapéu de Mago: abre a tela do power-up com o botão "Usar!" (o embaralhamento só começa ao tocar nele).
                    // Sem a tela (prefab/arte faltando), embaralha na hora, como antes.
                    if (!RoyalAves.Meta.MagicHat.Begin(activatedBoost))
                    {
                        THIS.ShuffleBoard();
                        ActivatedBoost = null;
                    }
                }
                // Correio Magico: martelo, flecha e canhao esperam o toque no tabuleiro; mostra a tela intermediaria
                // (escurece tudo menos o tabuleiro, com nome e como usar). Sem prefab/entrada no catalogo, nada muda.
                else if (activatedBoost.type == BoostType.Hammer || activatedBoost.type == BoostType.Arrow || activatedBoost.type == BoostType.Cannon)
                {
                    RoyalAves.Meta.BoosterIntroScreen.Show(activatedBoost);
                }
            }
        }
        //score gain on this game
        public static int Score;
        //stars gain on this game
        public int stars;
        //striped effect reference
        public GameObject stripesEffect;
        //show popup score on field
        public bool showPopupScores;
        //popup score color
        public Color[] scoresColors;
        //popup score outline
        public Color[] scoresColorsOutline;
        //congratulation words popup reference
        public GameObject[] gratzWords;
        //Level gameobject reference
        public GameObject Level;
        //Gameobject reference
        public GameObject LevelsMap;
        //Gameobject reference
        public GameObject FieldsParent;
        //Gameobject reference
        public GameObject NoMoreMatches;
        //Gameobject reference
        public GameObject CompleteWord;
        //Gameobject reference
        public GameObject FailedWord;
        //in game boost reference
        public BoostIcon[] InGameBoosts;
        //levels passed for the current session
        //reference to orientation handler
        public OrientationGameCameraHandle orientationGameCameraHandle;
        [HideInInspector]public List<AnimateItems> animateItems = new List<AnimateItems>();
        //blocking to drag items for a time
        public bool dragBlocked;
        private Coroutine resetBlockCourotine;
        private float blockTime;
        public bool DragBlocked
        {
            get
            {
                if (dragBlocked && blockTime > 0 && Time.time - blockTime >= 10 && gameStatus == GameState.Playing)
                    dragBlocked = false;
                return dragBlocked;
            }
            set
            {
                if(!value)
                {
                    Item.usedItem = null;
                    Item.usedItemSecond = null;
                }
                dragBlocked = value;
                blockTime = Time.time;
                var moveID = THIS.moveID;
                if (dragBlocked)
                    resetBlockCourotine = StartCoroutine(ResetBlock(moveID));
                else if(resetBlockCourotine != null)
                    StopCoroutine(resetBlockCourotine);
            }
        }

        private IEnumerator ResetBlock(int moveID)
        {
            yield return new WaitForSeconds(3);
            if (moveID == THIS.moveID && dragBlocked)
            {
                dragBlocked = false;
                Item.usedItem = null;
                Item.usedItemSecond = null;
            }
        }

        //current move ID
        public int moveID;
        //value for regeneration, items with falling or not
        public bool onlyFalling;
        //level loaded, wait until true for some courotines
        public bool levelLoaded;
        //true if Facebook plugin installed
        public bool FacebookEnable;
        //combine manager listener
        public CombineManager combineManager;
        //true if search of matches has started
        public bool findMatchesStarted;
        //true if need to check matches again
        private bool checkMatchesAgain;
        //if true - start the level avoind the map for debug
        public bool testByPlay;

        //game events
        #region EVENTS

        public delegate void GameStateEvents();
        public static event GameStateEvents OnMapState;
        public static event GameStateEvents OnEnterGame;
        public static event GameStateEvents OnLevelLoaded;
        public static event GameStateEvents OnWaitForTutorial;
        public static event GameStateEvents OnMenuPlay;
        public static event GameStateEvents OnSublevelChanged;
        public static event GameStateEvents OnMenuComplete;
        public static event GameStateEvents OnStartPlay;
        public static event GameStateEvents OnWin;
        public static event GameStateEvents OnLose;
        public static event GameStateEvents OnTurnEnd;
        public static event GameStateEvents OnCombo;
        public static event GameStateEvents OnMove;

        //current game state
        private GameState GameStatus;
        public GameState gameStatus
        {
            get { return GameStatus; }
            set
            {
                if(value==GameState.Win && GameStatus==GameState.Win)return;
                if(GameStatus != value)
                    AdsManager.THIS?.CheckAdsEvents(value);
                GameStatus = value;
                switch (value)
                {
                    case GameState.PrepareGame://preparing and initializing  the game
                        StartCoroutine(AI.THIS.CheckPossibleCombines());
                        CrosssceneData.passLevelCounter++;
                        ContinuesBought = 0;
                        PrepareGame();
                        _colorGenerator = new ColorGenerator();
                        GenerateLevel(_colorGenerator);
                        levelLoaded = true;
                        OnLevelLoaded?.Invoke();
                        break;
                    case GameState.WaitForPopup://waiting for pre game banners
                        StopCoroutine(IdleItemsDirection());
                        StartCoroutine(IdleItemsDirection());
                        if (canvasBack == null)
                            canvasBack = ReferenceRestorer.FindCanvasBack();
                        if (canvasBack != null) canvasBack.GetComponent<GraphicRaycaster>().enabled = false;
                        if (orientationGameCameraHandle != null)
                        {
                            OrientationGameCameraHandle.CameraParameters cameraParameters = orientationGameCameraHandle.GetCameraParameters();
                            Vector2 cameraCenter = orientationGameCameraHandle.GetCenterOffset();
                            StartCoroutine(AnimateField(field.GetPosition() + cameraCenter, cameraParameters.size));
                        }

                        break;
                    case GameState.Tutorial://tutorial state
                        OnWaitForTutorial?.Invoke();
                        break;
                    case GameState.PreFailed://chance to continue the game, shows menu PreFailed
                        AdsManager.THIS.CacheRewarded();
                        // Correio Mágico: com a modal nova (OutOfMovesModal) não passa a palavra antiga e a janela abre logo.
                        var outOfMoves = RoyalAves.Meta.OutOfMovesModal.Ready;
                        if (!outOfMoves) LeanTween.Framework.LeanTween.delayedCall(1, ()=>FailedWord.SetActive(true));
                        LeanTween.Framework.LeanTween.delayedCall(outOfMoves ? RoyalAves.Meta.OutOfMovesModal.OpenDelay : 3, () =>
                        {
                            var preFailedObject = ReferenceRestorer.FindPreFailed();
                            if (preFailedObject != null)
                            {
                                preFailedObject.GetComponent<PreFailed>().SetFailed();
                                preFailedObject.SetActive(true);
                            }
                        });
                        break;
                    case GameState.BombFailed:
                        LeanTween.Framework.LeanTween.delayedCall(0.3f, () =>
                        {
                            var preFailedObject = ReferenceRestorer.FindPreFailed();
                            if (preFailedObject != null)
                            {
                                preFailedObject.GetComponent<PreFailed>().SetBombFailed();
                                preFailedObject.SetActive(true);
                            }
                        });
                        break;
                    case GameState.Map://map state
                        //open map or test level
                        if (PlayerPrefs.GetInt("OpenLevelTest") <= 0 || FindObjectOfType<RestartLevel>())
                        {
                            EnableMap(true);
                            OnMapState?.Invoke();
                        }
                        else
                        {
                            THIS.gameStatus = GameState.PrepareGame;
                            if (!testByPlay)
                                PlayerPrefs.SetInt("OpenLevelTest", 0);
                            PlayerPrefs.Save();
                        }
                        if (CrosssceneData.passLevelCounter > 0 && InitScript.Instance.ShowRateEvery > 0)
                        {
                            if (CrosssceneData.passLevelCounter % InitScript.Instance.ShowRateEvery == 0 &&
                                InitScript.Instance.ShowRateEvery > 0 && PlayerPrefs.GetInt("Rated", 0) == 0)
                                InitScript.Instance.ShowRate();
                        }
                        break;
                    case GameState.Playing://playing state
                        StartCoroutine(AI.THIS.CheckPossibleCombines());
                        break;
                    case GameState.GameOver://game over
                        MenuReference.THIS.MenuFailed.gameObject.SetActive(true);
                        OnLose?.Invoke();
                        break;
                    case GameState.PreWinAnimations://animations after win
                        StartCoroutine(PreWinAnimationsCor());
                        break;
                    case GameState.ChangeSubLevel://changing sub level state
                        if (CurrentSubLevel != GetLastSubLevel())
                            ChangeSubLevel();
                        break;
                    case GameState.Win://shows MenuComplete, or the Correio Mágico envelope when the lobby is in the scene
                        OnMenuComplete?.Invoke();
                        if (LobbyController.Instance != null)
                            LobbyController.Instance.ShowVictory(currentLevel);
                        else
                            MenuReference.THIS.MenuComplete.gameObject.SetActive(true);
                        SoundBase.Instance.PlayOneShot(SoundBase.Instance.complete[1]);
                        if(winRewardAmount > 0)
                            InitScript.Instance.ShowGemsReward(winRewardAmount);// InitScript.Instance.ShowGemsReward(10);
                        OnWin();
                        break;
                }
            }
        }

        //Combine manager reference
        public CombineManager CombineManager
        {
            get
            {
                if(combineManager == null)         combineManager = new CombineManager();
                return combineManager;
            }
        }

        //if true - pausing all falling animations
        public bool StopFall => _stopFall.Count > 0;
        //returns last sub-level of this level
        private int GetLastSubLevel()
        {
            return fieldBoards.Count;
        }
        //returns current game state
        public static GameState GetGameStatus()
        {
            return THIS.gameStatus;
        }
        //menu play enabled invokes event
        public void MenuPlayEvent()
        {
            OnMenuPlay?.Invoke();
        }
        //Switch sub level to next 
        private void ChangeSubLevel()
        {
            CurrentSubLevel++;
            OrientationGameCameraHandle.CameraParameters cameraParameters = orientationGameCameraHandle.GetCameraParameters();
            Vector2 cameraCenter = orientationGameCameraHandle.GetCenterOffset();
            StartCoroutine(AnimateField(field.GetPosition() + cameraCenter, cameraParameters.size));
        }

        #endregion
        //Lock boosts
        private void LockBoosts()
        {
            foreach (var item in InGameBoosts.Where(b => b != null))
            {
                if (item.type != ActivatedBoost.type)
                    item.LockBoost();
            }
        }
        //unlock boosts
        public void UnLockBoosts()
        {
            foreach (var item in InGameBoosts.Where(b => b != null))
            {
                item.UnLockBoost();
            }
        }
        //Load the level from "OpenLevel" player pref
        public void LoadLevel()
        {
            currentLevel = PlayerPrefs.GetInt("OpenLevel");
            if (currentLevel == 0)
                currentLevel = 1;
            LoadLevel(currentLevel);
        }
        //enable map. When the Correio Mágico lobby (LobbyController) is in the scene it replaces the path map
        public void EnableMap(bool enable)
        {
            bool isRun = false;
            if (Camera.main == null)
                return;
            var mapCamera = Camera.main.GetComponent<MapCamera>();
            var useLobby = LobbyController.Instance != null;
            Camera.main.orthographicSize = 5.3f;
            if (enable)
            {
                ComponentCache.ClearAllCaches();
                if (!useLobby)
                    mapCamera.SetPosition(new Vector2(0, GetComponent<Camera>().transform.position.y));
                if (FindObjectOfType<RestartLevel>() == null && DebugSettings.AI && DebugSettings.testLevel > 0)
                {
                    PlayerPrefs.SetInt("OpenLevel", DebugSettings.testLevel);
                    RestartLevel();
                }
                else
                {
                    if (!useLobby && mapCamera.enabled == enable)
                    {
                        isRun = true;
                        setNumbers();
                    }
                }
            }
            else
            {
                GetComponent<Camera>().orthographicSize = 4;
                if (ServerTime.THIS.dateReceived)
                    InitScript.DateOfExit = ServerTime.THIS.serverTime.ToString();
                MenuReference.THIS.GetComponent<GraphicRaycaster>().enabled = false;
                MenuReference.THIS.GetComponent<GraphicRaycaster>().enabled = true;
                
                // Use cached references with fallbacks
                if (levelCanvasObject == null && Level != null)
                    levelCanvasObject = ReferenceRestorer.FindLevelCanvasObject(Level);
                if (levelCanvasRaycaster == null && levelCanvasObject != null)
                    levelCanvasRaycaster = ReferenceRestorer.FindLevelCanvasRaycaster(levelCanvasObject);
                    
                if (levelCanvasRaycaster != null)
                {
                    levelCanvasRaycaster.enabled = false;
                    levelCanvasRaycaster.enabled = true;
                }
                else if (Level != null)
                {
                    ReferenceRestorer.ToggleLevelCanvasRaycaster(Level);
                }
            }

            mapCamera.enabled = enable && !useLobby;
            if (useLobby)
                LevelsMap.SetActive(false);
            else
            {
                LevelsMap.SetActive(!enable);
                LevelsMap.SetActive(enable);
            }
            Level.SetActive(!enable);

            if (!isRun && mapCamera.isActiveAndEnabled)
                setNumbers();

            if (!enable)
                Camera.main.transform.position = new Vector3(0, 0, -10) - (Vector3)orientationGameCameraHandle.offsetFieldPosition;

            foreach (var item in fieldBoards)
            {
                if (item != null)
                    Destroy(item.gameObject);
            }

            isRun = false;
        }

        private void setNumbers()
        {
            var numberObject = Resources.Load<GameObject>("Prefabs/Number");
            var parentObj = FindObjectOfType<Path>();
            StartCoroutine(SetLevelNumberToMapObject(numberObject, parentObj.Waypoints));
        }

        private IEnumerator SetLevelNumberToMapObject(GameObject numberObj, List<Transform> levelParentObject)
        {
            yield return new WaitForSeconds(0.01f);
            int counter = 0;
            foreach (var t in levelParentObject)
            {
                counter++;
                if (Camera.main.GetComponent<MapCamera>().isActiveAndEnabled)
                {
                    if (t.parent.GetComponentInChildren<MapLevelNumber>(true) != null)
                        continue;

                    var obj = Instantiate(numberObj, t.parent, false);
                    var text = obj.GetComponentInChildren<TextMeshPro>();
                    if (text != null)
                        text.text = counter.ToString();
                    var rt = obj.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.localPosition = new Vector3(0.011f, 0.235f, 90f);
                        rt.sizeDelta = new Vector2(30.25f, 28.47f);
                    }
                }
                else
                    break;
            }
        }
        
        private void Awake()
        {
            THIS = this;
            testByPlay = false;

            if (canvasBack == null)
                canvasBack = ReferenceRestorer.FindCanvasBack();
            if (canvasScoreTransform == null)
                canvasScoreTransform = ReferenceRestorer.FindCanvasScoreTransform();
                
            if (Level != null)
            {
                if (levelCanvasObject == null)
                    levelCanvasObject = ReferenceRestorer.FindLevelCanvasObject(Level);
                if (levelCanvasRaycaster == null && levelCanvasObject != null)
                    levelCanvasRaycaster = ReferenceRestorer.FindLevelCanvasRaycaster(levelCanvasObject);
            }
        }

        private void Start()
        {
            inputHandler = gameObject.AddComponent<InputHandler>();
            InputHandler.OnDown += MouseDown;
            InputHandler.OnUp += MouseUp;
            InputHandler.OnDownRight += MouseDownRight;
            DebugSettings = Resources.Load<DebugSettings>("Scriptable/DebugSettings");
            AdditionalSettings = Resources.Load<AdditionalSettings>("Scriptable/AdditionalSettings");
            LeanTween.Framework.LeanTween.init( 800 );
            LeanTween.Framework.LeanTween.reset();

#if FACEBOOK
            FacebookEnable = true;
            /*if (FacebookEnable && (!NetworkManager.THIS?.IsLoggedIn ?? false))
                FacebookManager.THIS.CallFBInit();
            else Debug.LogError("Facebook not initialized, please, install database service");*/
#else
        FacebookEnable = false;

#endif
#if UNITY_INAPPS
            gameObject.AddComponent<UnityInAppsIntegration>();
            enableInApps = true;
#else
        enableInApps = false;

#endif

            gameStatus = GameState.Map;
            winRewardAmount = Resources.Load<WinReward>("Scriptable/WinReward").winRewardAmount;

        }

        private void OnDisable()
        {
            InputHandler.OnDown -= MouseDown;
            InputHandler.OnUp -= MouseUp;
            InputHandler.OnDownRight -= MouseDownRight;
        }

        private void PrepareGame()
        {
            resolvingWin=false;winResolved=false;
     
            ActivatedBoost = null;
            Score = 0;
            stars = 0;
            moveID = 0;
            fieldBoards = new List<FieldBoard>();
            transform.position += Vector3.down * 1000;
            thrivingBlockDestroyed = false;

            EnableMap(false);

            LoadLevel();

            CurrentSubLevel = 1;
            if (ProgressBarScript.Instance != null)
                ProgressBarScript.Instance.InitBar();

            if (levelData.limitType == LIMIT.MOVES)
            {
                InGameBoosts.Where(i => i != null && i.type == BoostType.Arrow).ToList().ForEach(i => i.gameObject.SetActive(true));
                InGameBoosts.Where(i => i != null && i.type == BoostType.ExtraTime).ToList().ForEach(i => i.gameObject.SetActive(false));
            }
            else
            {
                InGameBoosts.Where(i => i != null && i.type == BoostType.Arrow).ToList().ForEach(i => i.gameObject.SetActive(false));
                InGameBoosts.Where(i => i != null && i.type == BoostType.ExtraTime).ToList().ForEach(i => i.gameObject.SetActive(true));
            }

            OnEnterGame?.Invoke();
        }

        public List<FieldBoard> fieldBoards = new List<FieldBoard>();
        public GameObject FieldBoardPrefab;
        public LevelData levelData;
        internal bool tutorialTime;

        //Generate loaded level
        public void GenerateLevel(IColorGenerator colorGenerator)
        {
            var fieldPos = new Vector3(-0.9f, 0, -10);
            var latestFieldPos = Vector3.right * ((GetLastSubLevel() - 1) * 10) + Vector3.back * 10;

            var i = 0;
            foreach (var item in fieldBoards)
            {
                var _field = item.gameObject;
                _field.transform.SetParent(FieldsParent?.transform);
                _field.transform.position = fieldPos + Vector3.right * (i * 15);
                var fboard = _field.GetComponent<FieldBoard>();

                fboard.CreateField(colorGenerator);
                latestFieldPos = fboard.GetPosition();

                i++;
            }
            levelData.TargetCounters.RemoveAll(x => x.targetLevel.setCount == SetCount.FromLevel && x.GetCount()==0);

            if (orientationGameCameraHandle != null)
            {
                transform.position = latestFieldPos + Vector3.right * 10 + Vector3.back * 10 - (Vector3)orientationGameCameraHandle.offsetFieldPosition;
            }

            SetPreBoosts();
        }

        public bool animStarted;
        /// <summary>
        /// move camera to the field
        /// </summary>
        /// <param name="destPos">position of the field</param>
        /// <param name="cameraParametersSize">camera size</param>
        /// <returns></returns>
        private IEnumerator AnimateField(Vector3 destPos, float cameraParametersSize)
        {
            var _camera = GetComponent<Camera>();
            if(animStarted) yield break;
            animStarted = true;
            //var duration = 2f;
            var speed = 10f;
            var startPos = transform.position;
            var distance = Vector2.Distance(startPos, destPos);
            var time = distance / speed;
            var curveX = new AnimationCurve(new Keyframe(0, startPos.x), new Keyframe(time, destPos.x));
            var startTime = Time.time;
            float distCovered = 0;
            while (distCovered < distance)
            {
                distCovered = (Time.time - startTime) * speed;
                transform.localPosition = new Vector3(curveX.Evaluate(Time.time - startTime), transform.position.y, 0);
                _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, cameraParametersSize, Time.deltaTime*5);
                yield return new WaitForFixedUpdate();
            }

            _camera.orthographicSize = cameraParametersSize;
            transform.position = destPos;
            yield return new WaitForSeconds(0.5f);
            animStarted = false;
            GameStart();
        }

        public static bool SkipGoalsBannerAtStart = true;
        // Correio Mágico: janela antiga "You win" antes da modal de vitória. Ponha true para ela voltar.
        public static bool ShowLegacyWinBanner = false;

        //game start
        private void GameStart()
        {
            if (CurrentSubLevel - 1 == 0)
            {
                // Correio Magico: a janela de pre-jogo (MenuPlay) ja mostra os objetivos, entao a faixa "Seu objetivo"
                // (PrePlay) nao abre mais ao iniciar a fase. Faz direto o que o fim da animacao dela fazia
                // (AnimationEventManager.OnFinished "PrePlay"). Ponha false para a faixa voltar.
                if (SkipGoalsBannerAtStart)
                {
                    gameStatus = GameState.Tutorial;
                    RoyalAves.Meta.ElementIntroPrototype.ShowAfterGoals();
                    if (levelData.limitType == LIMIT.TIME) SoundBase.Instance.PlayOneShot(SoundBase.Instance.timeOut);
                }
                else
                    MenuReference.THIS.PrePlay.gameObject.SetActive(true);
            }
            else
            {
                OnSublevelChanged?.Invoke();
                gameStatus = GameState.Playing;
            }
        }
        /// Cloud effect animation for different direction levels
        private IEnumerator IdleItemsDirection()
        {
            if (field.squaresArray.Select(i => i.direction).Distinct().Count() > 1)
            {
                while (true)
                {
                    yield return new WaitForSeconds(3);
                    if (gameStatus == GameState.Playing && !findMatchesStarted)
                    {

                        var orderedEnumerableCol = THIS.field.GetItems()
                            .GroupBy(i => i.square.squaresGroup).ToList()
                            .Select(x => new
                            {
                                items = x,
                                Num = x.Max(i => i.square.orderInSequence),
                                Count = x.Count(),
                                x.Key
                            }).OrderByDescending(i => i.Num).ToList();

                        foreach (var items in orderedEnumerableCol)
                        {
                            var animationFinished = false;
                            foreach (var item in items.items)
                            {
                                if(item.destroying) continue;
                                StartCoroutine(item.DirectionAnimation(() => { animationFinished = true; }));
                            }

                            yield return new WaitUntil(() => animationFinished);
                        }
                    }

                    yield return new WaitForSeconds(1);
                }
            }
        }

        //Check win or lose conditions
        public void CheckWinLose()
        {
            // Early exit without allocations
            if (animateItems.Count > 0 || findMatchesStarted) return; 
            
            // Get items once to avoid multiple calls
            var items = field.GetItems();
            
            // Check falling ingredients without LINQ
            bool hasAnyFallingIngredients = false;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item != null && 
                    item.currentType == ItemsTypes.INGREDIENT && 
                    (item.falling || item.transform.position.y > item.square.transform.position.y + 0.1f))
                {
                    hasAnyFallingIngredients = true;
                    break;
                }
            }
            
            if (hasAnyFallingIngredients)
            {
                waitForIngredients = true;
                StartCoroutine(WaitForIngredientsToSettle());
                return;
            }
            
            if (waitForIngredients) return;
            
            var lose = false;
            var win = false;

            if (levelData.limit <= 0)
            {
                levelData.limit = 0;

                if (!levelData.IsTotalTargetReached())
                    lose = true;
                else win = true;
            }

            else
            {
                if (levelData.IsTotalTargetReached() && !levelData.WaitForMoveOut())
                {
                    win = true;
                }
                else if (levelData.IsTargetReachedSublevel() && fieldBoards.Count>1)
                    gameStatus = GameState.ChangeSubLevel;
                else if(noTip && !lose && fieldBoards.Count>1 && levelData.GetField().switchSublevelNoMatch)
                {
                    noTip = false;
                    gameStatus = GameState.ChangeSubLevel;
                }
            }

#if UNITY_EDITOR
            // Keep the stone bench open so the last debris finishes falling; no campaign result/reward.
            if ((win || lose) && (RoyalAves.Gameplay.Playground.NoEnd || RoyalAves.Gameplay.PostalTapeLaboratory.IsActive || RoyalAves.Gameplay.SortingSignalLaboratory.IsActive || RoyalAves.Gameplay.InkwellLaboratory.IsActive || RoyalAves.Gameplay.ExplosivePackageLaboratory.IsActive || RoyalAves.Gameplay.EnchantedStoneLaboratory.IsActive || RoyalAves.Gameplay.LightBallLaboratory.IsActive)) return;
            if ((win || lose) && (RoyalAves.Gameplay.MailbagLaboratory.IsActive || RoyalAves.Gameplay.RouteCentralLaboratory.IsActive || RoyalAves.Gameplay.FlyingLetterLaboratory.IsActive || RoyalAves.Gameplay.ParcelStackLaboratory.IsActive || RoyalAves.Gameplay.InkLaboratory.IsActive || RoyalAves.Gameplay.MailCubbyLaboratory.IsActive || RoyalAves.Gameplay.FrankingMachineLaboratory.IsActive))
            {
                Debug.Log(win ? "[Correio Mágico] Laboratório concluído: todas as camadas removidas." : "[Correio Mágico] Laboratório encerrado: jogadas esgotadas.");
                UnityEditor.EditorApplication.isPlaying = false;
                return;
            }
#endif
            if (lose)
            {
                gameStatus = GameState.PreFailed;
            }

            else if (win && !lose)
                gameStatus = GameState.PreWinAnimations;
            else if (!win && !lose)
            {
                // Check for expired bomb timers without LINQ
                bool hasExpiredBomb = false;
                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item == null) continue;
                    
                    var timeBomb = item.GetCachedComponent<itemTimeBomb>();
                    if (timeBomb != null && timeBomb.timer <= 0)
                    {
                        hasExpiredBomb = true;
                        break;
                    }
                }
                
                if (hasExpiredBomb)
                {
                    gameStatus = GameState.BombFailed;
                }
            }

            if (DebugSettings.AI && (win || lose))
            {
                Debug.Log((win ? "win " : "lose ") + " score " + Score + " stars " + stars + " moves/time rest " + THIS.levelData.limit);
                RestartLevel();
            }
        }

        public GameObject winTrail;
        public Transform movesTransform;
        public int destLoopIterations;
        //Animations after win
        private bool resolvingWin, winResolved;
        // Correio Mágico: fase da campanha = lobby antigo OU tela inicial nova (HomeScreen, que substituiu o RoyalAvesLobby).
        // Conferir só o lobby deixava o fim de fase no bônus antigo do Sweet Sugar (estrelas voando e Tap to Skip).
        public static bool CampaignFlow => LobbyController.Instance != null || RoyalAves.Meta.HomeScreen.Exists;
        private IEnumerator PreWinAnimationsCor()
        {
            if(resolvingWin || winResolved)yield break;
            resolvingWin=true;
            var winningData=levelData;
            var campaignWin=CampaignFlow;
            var skipView=campaignWin?CampaignBonusSkip.Begin(this):null;
            campaignSkip=skipView;
            // Só visual: moedas do bônus sobem do tabuleiro até o lugar dos objetivos. Um erro aqui nunca trava o fim da fase.
            if(campaignWin){try{LevelEndCoins.Begin(this);}catch(Exception e){Debug.LogException(e);}}
            try
            {
            // Resolve the campaign bonus before calculating score-based stars and showing the envelope.
            if (!campaignWin)
                tapToSkip = Instantiate((GameObject) Resources.Load("Prefabs/TapToSkip"),MenuReference.THIS.transform);
            if (!InitScript.Instance.losingLifeEveryGame && InitScript.lifes < InitScript.Instance.CapOfLife)
                InitScript.Instance.AddLife(1);

            // Correio Mágico: a faixa antiga de "fase completa" não abre mais; só a modal de vitória nova aparece.

            var limit = Mathf.Clamp(levelData.limit, 0, 5);

            if (campaignWin)
            {
                skipWin = false;
                yield return null;
                yield return CampaignWinBonus();
                stars = 0;
                CheckStars();
                stars = Mathf.Clamp(stars, 1, 3);
            }
            else if(!skipWin)
            {
                var c1 = StartCoroutine(PreWinLoop(limit));
                yield return c1;
            }
            if(skipWin && !campaignWin)
            {
                Score += limit * Random.Range(500, 3000) / levelData.colorLimit;
                CheckStars();
                skipWin = false;
                Destroy(tapToSkip);
            }
            // Correio Mágico: sem o toque para pular, o aviso ficava na tela por cima da modal de vitória.
            if (tapToSkip != null) Destroy(tapToSkip);
            if(levelData!=winningData || gameStatus!=GameState.PreWinAnimations)yield break;
            skipView?.Complete();
            // Correio Mágico: o "Tap to Skip" só acelera o bônus. Depois dele (já em velocidade normal), uma pausa
            // curta com o tabuleiro parado antes da modal, contada a partir do fim do último movimento (com limite).
            yield return WaitBoardSettled(EndSettleSeconds, EndSettleTimeout);
            if(levelData!=winningData || gameStatus!=GameState.PreWinAnimations)yield break;
            winResolved=true;
            if (PlayerPrefs.GetInt($"Level.{currentLevel:000}.StarsCount", 0) < stars)
                PlayerPrefs.SetInt($"Level.{currentLevel:000}.StarsCount", stars);
            if (Score > PlayerPrefs.GetInt("Score" + currentLevel))
            {
                PlayerPrefs.SetInt("Score" + currentLevel, Score);
            }
            if(PlayerPrefs.GetInt("ReachedLevel") <= currentLevel)
                PlayerPrefs.SetInt("ReachedLevel",currentLevel+1);
            PlayerPrefs.Save();
            if(Application.isEditor)
                Debug.Log("Level " + currentLevel + " score " + Score + " stars " + stars);
            CrosssceneData.win = true;
#if PLAYFAB || GAMESPARKS
            NetworkManager.dataManager.SetPlayerScore(currentLevel, Score);
            NetworkManager.dataManager.SetPlayerLevel(currentLevel + 1);
            NetworkManager.dataManager.SetStars(currentLevel);
#elif EPSILON
              NetworkManager.dataManager.SetPlayerLevel(new EpsilonLevel(currentLevel, stars, Score));
#endif
              
            gameStatus = GameState.Win;
            }
            finally
            {
                skipView?.Complete();resolvingWin=false;
            }
        }

        // Correio Mágico: tempo (real, em s) com o tabuleiro parado antes de abrir a modal de vitória, e o máximo de espera.
        public static float EndSettleSeconds = .45f, EndSettleTimeout = 3f;

        bool BoardBusy()
        {
            if (field == null) return false;
            return findMatchesStarted || StopFall || animateItems.Any(animation => animation != null) ||
                   RocketSplitEffect.HasActiveFlights ||
                   field.GetComponentInChildren<PowerUpBirthGlow>() != null ||
                   field.GetItems(nonDestroying: false).Any(candidate => candidate != null &&
                       (candidate.falling || candidate.destroying || candidate.IsMulticolorReserved ||
                        candidate.NextType != ItemsTypes.NONE));
        }

        // Espera o tabuleiro ficar parado por "quiet" segundos seguidos; nunca passa de "timeout" (tempo real).
        private IEnumerator WaitBoardSettled(float quiet, float timeout)
        {
            var start = Time.unscaledTime;
            var quietSince = -1f;
            while (Time.unscaledTime - start < timeout)
            {
                bool busy;
                try { busy = BoardBusy(); }
                catch (Exception e) { Debug.LogException(e); yield break; }
                if (busy) quietSince = -1f;
                else
                {
                    if (quietSince < 0f) quietSince = Time.unscaledTime;
                    if (Time.unscaledTime - quietSince >= quiet) yield break;
                }
                yield return null;
            }
        }

        private IEnumerator CampaignWinBonus()
        {
            var scoreBeforeBonus = Score;
            var remainingMoves = levelData.limitType == LIMIT.MOVES ? levelData.limit : 0;
            var pendingPlacements = 0;
            ItemMonoBehaviour.finishBonusCounter = 0;
            FindMatches();
            yield return new WaitWhile(() => findMatchesStarted);
            // Correio Mágico: o tabuleiro para por inteiro antes de as jogadas começarem a saltar.
            yield return WaitBoardSettled(.25f, EndSettleTimeout);
            var bonusData = levelData;
            var launchInterval = MoveBonusLaunch.IntervalFor(levelData.limit);
            // Correio Mágico: antes de o foguete ser apresentado as jogadas que sobram viram só pontos.
            if (levelData.limitType == LIMIT.MOVES && levelData.limit > 0 && !RoyalAves.Meta.PowerUpUnlocks.IsUnlocked(ItemsTypes.HORIZONTAL_STRIPED))
            {
                Score += levelData.limit * 100;
                levelData.limit = 0;
            }
            // Timed levels do not convert seconds to moves, but still fire existing specials.
            while (levelData.limitType == LIMIT.MOVES && levelData.limit > 0)
            {
                var candidates = field.GetItems(true)
                    .Where(item => item != null && item.gameObject.activeInHierarchy && !item.falling &&
                        !item.IsMulticolorReserved && item.square != null && !item.square.IsItemLocked)
                    .ToList();
                if (candidates.Count == 0)
                {
                    // A small board may run out of normal pieces before it runs out of moves.
                    // Detonate this batch and refill before placing the next batch.
                    yield return new WaitUntil(() => pendingPlacements == 0);
                    yield return new WaitWhile(() => field.GetComponentInChildren<PowerUpBirthGlow>() != null);
                    yield return new WaitForSeconds(.18f);
                    yield return FireCampaignWinSpecials();
                    candidates = field.GetItems(true)
                        .Where(item => item != null && item.gameObject.activeInHierarchy && !item.falling &&
                            !item.IsMulticolorReserved && item.square != null && !item.square.IsItemLocked)
                        .ToList();
                    if (candidates.Count == 0)
                    {
                        // Degenerate authored boards with no convertible cells still bank every move.
                        Score += levelData.limit * 100;
                        levelData.limit = 0;
                        break;
                    }
                }

                var target = candidates[Random.Range(0, candidates.Count)];
                target.NextType = Random.value < .5f ? ItemsTypes.HORIZONTAL_STRIPED : ItemsTypes.VERTICAL_STRIPED;
                pendingPlacements++;
                levelData.limit--;
                // Correio Mágico: o line cleaner salta do contador de jogadas e só vira power-up quando cai na casa.
                MoveBonusLaunch.Fly(target, target.NextType, levelData.limit, () =>
                {
                    if (levelData != bonusData) return;
                    if (target == null || !target.gameObject.activeInHierarchy || target.destroying || target.square == null ||
                        target.square.IsItemLocked || target.NextType == ItemsTypes.NONE)
                    {
                        // A peça sumiu durante o salto: a jogada vale os mesmos pontos de quando não há casa livre.
                        Score += 100;
                        pendingPlacements--;
                        return;
                    }
                    target.ChangeType(created =>
                    {
                        PowerUpFormation.Born(created);
                        pendingPlacements--;
                    }, false, false);
                });
                yield return new WaitForSeconds(launchInterval);
            }
            // Finish placing the whole batch before launching it. Wait for actual placement/glow,
            // rather than a guessed pause between explosions.
            yield return new WaitUntil(() => pendingPlacements == 0);
            yield return new WaitWhile(() => field.GetComponentInChildren<PowerUpBirthGlow>() != null);
            MoveBonusLaunch.End();
            yield return new WaitForSeconds(remainingMoves > 0 ? MoveBonusLaunch.BeforeFire : .18f);
            yield return FireCampaignWinSpecials();
            if (Application.isEditor)
                Debug.Log($"[Campaign bonus] level={currentLevel} remainingMoves={remainingMoves} " +
                    $"scoreBefore={scoreBeforeBonus} bonusScore={Score - scoreBeforeBonus} scoreAfter={Score} " +
                    $"starThresholds={levelData.star1}/{levelData.star2}/{levelData.star3}");
        }

        private IEnumerator FireCampaignWinSpecials()
        {
            float quietSince = -1f;
            int quietFrame = -1;
            var fireInterval = MoveBonusLaunch.FireIntervalFor(field.GetAllExtaItems().Count());
            while (gameStatus == GameState.PreWinAnimations)
            {
                var item = field.GetAllExtaItems().FirstOrDefault(candidate => candidate != null &&
                    !candidate.destroying && !candidate.falling && !candidate.IsMulticolorReserved &&
                    candidate.square != null && !candidate.square.IsItemLocked &&
                    (candidate.currentType == ItemsTypes.HORIZONTAL_STRIPED ||
                     candidate.currentType == ItemsTypes.VERTICAL_STRIPED || candidate.currentType == ItemsTypes.CROSS_X || candidate.currentType == ItemsTypes.PACKAGE ||
                     candidate.currentType == ItemsTypes.SPIRAL || candidate.currentType == ItemsTypes.MULTICOLOR ||
                     candidate.currentType == ItemsTypes.MARMALADE));
                if (item == null)
                {
                    // Wait only when active effects/settling may reveal another special.
                    // Do not wait for an entire cascade between individual launches.
                    if (findMatchesStarted || StopFall || animateItems.Any(animation => animation != null) ||
                        RocketSplitEffect.HasActiveFlights ||
                        MarmaladeFly.ActiveCount > 0 ||
                        field.GetComponentInChildren<PowerUpBirthGlow>() != null ||
                        field.GetItems(nonDestroying: false).Any(candidate => candidate != null &&
                            (candidate.falling || candidate.destroying || candidate.IsMulticolorReserved ||
                             candidate.NextType != ItemsTypes.NONE)))
                    {
                        quietSince = -1f;
                        quietFrame = -1;
                        yield return null;
                        continue;
                    }
                    // FallingCor checks for new matches after a 0.2s pause. Require a quiet
                    // interval longer than that pause so the result cannot overtake a cascade.
                    if (quietSince < 0f){quietSince = Time.time;quietFrame = Time.frameCount;}
                    if (Time.time - quietSince < .4f || Time.frameCount-quietFrame < 4)
                    {
                        yield return null;
                        continue;
                    }
                    yield break;
                }

                quietSince = -1f;
                item.dontDestroyForThisCombine = false;
                item.dontDestroyOnThisMove = false;
                var partner = item.currentType == ItemsTypes.MULTICOLOR
                    ? field.GetItems(true).FirstOrDefault(candidate => candidate != null && !candidate.falling &&
                        !candidate.IsMulticolorReserved && candidate.square != null && !candidate.square.IsItemLocked)
                    : null;
                if (partner != null) item.Check(item, partner);
                else item.DestroyItem(showScore: true, playerActivated: true);
                // Correio Mágico: um disparo de cada vez, com um respiro curto entre eles (os efeitos ainda se sobrepõem).
                yield return new WaitForSeconds(fireInterval);
            }
        }

        private IEnumerator PreWinLoop(int limit)
        {
            var items = field.GetRandomItems(levelData.limitType == LIMIT.MOVES ? limit : 5);
            var list = new List<object>();
            for (var i = 0; i < items.Count; i++)
            {
                if (items?[i] == null) continue;
                var go = Instantiate(winTrail);
                go.transform.position = movesTransform.position;
                go.GetComponent<TrailEffect>().target = items[i];
                list.Add(go);
                go.GetComponent<TrailEffect>().StartAnim(target =>
                {
                    if (levelData.limitType == LIMIT.MOVES)
                    {
                        levelData.limit--;
                    }

                    if (target != null && target.gameObject.activeSelf)
                    {
                        target.NextType = (ItemsTypes) Random.Range(4, 6);
                        target.ChangeType();
                    }
                });
                if(skipWin) yield break;
                yield return new WaitForSeconds(0.3f);
            }


            if (list.Count > 0)
            {
                if(skipWin) yield break;
                yield return new WaitForListNull(list);
            }
            levelData.limit = 0;

            do
            {
                while (field.GetAllExtaItems().Count > 0 && gameStatus != GameState.Win)
                {
                    var item = field.GetAllExtaItems()[0];
                    if (item != null && item.currentType != ItemsTypes.MULTICOLOR) item.DestroyItem();
                    else if (item.currentType == ItemsTypes.MULTICOLOR) item.Check(item, field.GetRandomItems(1).First());
                    dragBlocked = true;
                    if(skipWin) yield break;
                    yield return new WaitForSeconds(0.1f);
                    FindMatches();
                }
                if(skipWin) yield break;

                yield return new WaitWhile(() => findMatchesStarted);
            } while (field.GetAllExtaItems().Count > 0);

            FindMatches();
            while (dragBlocked)
                yield return new WaitForFixedUpdate();

            if(skipWin) yield break;
            yield return new WaitForSeconds(1f);

            preCompleteBanner = ReferenceRestorer.FindPreCompleteBanner();
            // Correio Mágico: a janela antiga "You win" (PreCompleteBanner) e a espera de 3 s dela foram desligadas.
            if (ShowLegacyWinBanner && preCompleteBanner != null)
            {
                preCompleteBanner.SetActive(true);
                yield return new WaitForSeconds(3);
                preCompleteBanner.SetActive(false);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(DebugSettings.Regen) && DebugSettings.enableHotkeys)
            {
                NoMatches();
            }

            if (Input.GetKeyDown(DebugSettings.Win) && DebugSettings.enableHotkeys)
            {
                stars = Mathf.Clamp(stars,1, stars);
                gameStatus = GameState.PreWinAnimations;
            }

            if (Input.GetKeyDown(DebugSettings.Lose) && DebugSettings.enableHotkeys)
            {
                levelData.limit = 1;
            }

            if (Input.GetKeyDown(DebugSettings.Restart) && DebugSettings.enableHotkeys)
            {
                InitScript.Instance.AddLife(1);
                RestartLevel();
            }

#if !TEST
            if (gameStatus == GameState.Playing)
                Time.timeScale = DebugSettings.TimeScaleItems;
            else
                Time.timeScale = DebugSettings.TimeScaleUI;
#endif

            if (Input.GetKeyDown(DebugSettings.SubSwitch) && DebugSettings.enableHotkeys)
            {
                gameStatus = GameState.ChangeSubLevel;
            }

            if (Input.GetKeyUp(DebugSettings.Back) && DebugSettings.enableHotkeys)
            {
                if (THIS.gameStatus != GameState.Playing)
                {
                    if (THIS.gameStatus == GameState.Map)
                        Application.Quit();
                }
            }
            
            
        }

        void MouseDown(Vector2 pos)
        {
            if (gameStatus == GameState.PreWinAnimations && !CampaignFlow)
            {
                skipWin = true;
            }
            // Correio Mágico: na campanha, tocar em qualquer lugar acelera o bônus (texto "Tap to Skip").
            else if (gameStatus == GameState.PreWinAnimations && campaignSkip != null)
            {
                campaignSkip.RequestSkip();
            }
            if (gameStatus != GameState.Playing && gameStatus != GameState.Tutorial)
                return;
            if (gameStatus == GameState.Playing && TouchOverUI(true))
                return;

            var hit = Physics2D.OverlapPoint(pos,
                1 << LayerMask.NameToLayer("Item"));
            if (hit == null && AdditionalSettings.SelectableSolidBlock)
            {
                var hit1 = Physics2D.OverlapPoint(pos,
                    1 << LayerMask.NameToLayer("Square"));
                if (hit1 != null)
                {
                    var o = hit.gameObject;
                    Debug.Log("hit 0:::: " + o,o);
                    var fakeItemSquare = hit1.GetComponent<Square>();
                    if(fakeItemSquare.type == SquareTypes.SolidBlock || fakeItemSquare.type == SquareTypes.SpiralBlock || fakeItemSquare.type == SquareTypes.ThrivingBlock)
                    {
                        var fakeItem = fakeItemSquare.GenItem(false);
                        fakeItem.HideSprites(true);
                        fakeItem.square = fakeItemSquare;
                        fakeItemSquare.Item = fakeItem;
                        hit = fakeItem.GetComponent<Collider2D>();
                    }
                }
            }
            // Correio Mágico: com machado, cajado/canhão ou martelo armado, tocar numa casa sem peça (caixa, vaso, grama...)
            // também usa o power-up nela, como já acontece quando a casa entra na linha/coluna de uma peça tocada.
            if (hit == null && !tutorialTime && !THIS.DragBlocked && IsAimedBoost(THIS.ActivatedBoost.type))
            {
                var aimed = SquareAt(pos);
                if (aimed != null)
                {
                    OnStartPlay?.Invoke();
                    if (THIS.ActivatedBoost.type == BoostType.Cannon) THIS.DestroyColumnWithCannon(aimed);
                    else if (THIS.ActivatedBoost.type == BoostType.Arrow) THIS.DestroyLine(aimed, true);
                    else THIS.DestroySquareWithHammer(aimed, null);
                    return;
                }
            }
            if (hit != null)
            {
                var o = hit.gameObject;
                lastTouchedItem = hit.gameObject.GetComponent<Item>();
                        
                if (tutorialTime && !lastTouchedItem.tutorialUsableItem) return;
                if (!THIS.DragBlocked &&
                    (gameStatus == GameState.Playing || gameStatus == GameState.Tutorial))
                {
                    OnStartPlay?.Invoke();
                    tutorialTime = false;
                    if (THIS.ActivatedBoost.type == BoostType.Cannon &&
                        lastTouchedItem.currentType != ItemsTypes.MULTICOLOR && lastTouchedItem.currentType != ItemsTypes.INGREDIENT)
                    {
                        // Correio Mágico: ExplodeArea virou o canhão (destrói a coluna tocada).
                        THIS.DestroyColumnWithCannon(lastTouchedItem);
                    }
                    else if (THIS.ActivatedBoost.type == BoostType.Arrow &&
                             lastTouchedItem.currentType != ItemsTypes.MULTICOLOR && lastTouchedItem.currentType != ItemsTypes.INGREDIENT)
                    {
                        // Correio Mágico: ExtraMoves virou a flecha (destrói a linha tocada).
                        THIS.DestroyLine(lastTouchedItem, true);
                    }
                    else if (THIS.ActivatedBoost.type == BoostType.Hammer &&
                             lastTouchedItem.currentType != ItemsTypes.MULTICOLOR && lastTouchedItem.currentType != ItemsTypes.INGREDIENT)
                    {
                        // Correio Mágico: martelo (boost Bomb) - ver DestroySquareWithHammer pro efeito visual.
                        THIS.DestroySquareWithHammer(lastTouchedItem);
                    }
                    else if (lastTouchedItem.square.GetSubSquare().CanGoOut()/* && lastTouchedItem.Combinable*/)
                    {
                        lastTouchedItem.dragThis = true;
                        lastTouchedItem.deltaPos = Vector3.zero;
                    }
                }
            }
        }

        void MouseUp(Vector2 pos)
        {
            if (gameStatus != GameState.Playing && gameStatus != GameState.Tutorial)
                return;
            if (gameStatus == GameState.Playing && TouchOverUI())
                return;
            if (lastTouchedItem != null)
            {
                // A tap: released on the same piece without dragging it towards a neighbour.
                var tapped = lastTouchedItem.switchDirection == Vector3.zero && ItemAt(pos) == lastTouchedItem;
                lastTouchedItem.dragThis = false;
                lastTouchedItem.switchDirection = Vector3.zero;
#if UNITY_EDITOR
                // [ToqueBooster] diagnóstico: por que um toque num power-up não disparou.
                if (Item.IsPlayerPowerUpType(lastTouchedItem.currentType))
                    Debug.Log($"[ToqueBooster] {lastTouchedItem.currentType} tocado={tapped} direcao={lastTouchedItem.switchDirection} sobOToque={(ItemAt(pos) != null ? ItemAt(pos).currentType.ToString() : "nada")} lobby={LobbyController.Instance != null} travado={lastTouchedItem.square != null && lastTouchedItem.square.IsItemLocked} DragBlocked={DragBlocked} procurando={findMatchesStarted} caindo={lastTouchedItem.falling} destruindo={lastTouchedItem.destroying}");
#endif
                // Antes exigia o LobbyController na cena; a fase hoje abre sem ele, então o toque nunca disparava.
                if (tapped)
                    ActivateTappedBonus(lastTouchedItem);
            }
        }

        static bool IsAimedBoost(BoostType type) => type == BoostType.Cannon || type == BoostType.Arrow || type == BoostType.Hammer;

        /// A casa do tabuleiro embaixo do ponto (a mais próxima, até meia casa de distância); null fora do tabuleiro.
        Square SquareAt(Vector2 pos)
        {
            if (field == null || field.squaresArray == null) return null;
            var step = field.squareWidth * Mathf.Abs(field.transform.lossyScale.x);
            Square best = null; var bestDistance = float.MaxValue;
            foreach (var square in field.squaresArray)
            {
                if (square == null || square.IsNone()) continue;
                var distance = Vector2.Distance(square.transform.position, pos);
                if (distance < bestDistance) { bestDistance = distance; best = square; }
            }
            return best != null && bestDistance <= step * 0.55f ? best : null;
        }

        static Item ItemAt(Vector2 pos)
        {
            var hit = Physics2D.OverlapPoint(pos, 1 << LayerMask.NameToLayer("Item"));
            return hit != null ? hit.GetComponent<Item>() : null;
        }

        // Correio Mágico: tapping a bonus piece fires it, as in the web prototype, and costs one move.
        void ActivateTappedBonus(Item item)
        {
            var type = item.currentType;
            var isBonus = type == ItemsTypes.HORIZONTAL_STRIPED || type == ItemsTypes.VERTICAL_STRIPED || type == ItemsTypes.CROSS_X ||
                          type == ItemsTypes.PACKAGE || type == ItemsTypes.MULTICOLOR || type == ItemsTypes.MARMALADE;
            if (!isBonus || item.square == null || item.square.IsItemLocked || gameStatus != GameState.Playing || DragBlocked || findMatchesStarted || item.destroying || item.falling)
                return;
            if (levelData.limitType == LIMIT.MOVES)
                levelData.limit--;
            moveID++;
            lastDraggedItem = item;
            DragBlocked = true;
            if (type == ItemsTypes.MULTICOLOR)
            {
                // Without a partner, the card bomb clears the most common piece on the board.
                var target = field.GetItems()
                    .Where(i => i != null && i.currentType == ItemsTypes.NONE && i.Combinable && !i.destroying)
                    .GroupBy(i => i.color).OrderByDescending(g => g.Count()).FirstOrDefault()?.First();
                if (target != null)
                {
                    item.Check(item, target);
                    return;
                }
            }
            item.DestroyItem(true);
        }

        static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        // Correio Mágico: há interface embaixo do toque? A pergunta é feita na posição do toque atual.
        // Antes era EventSystem.IsPointerOverGameObject(-1), que só devolve o que o ponteiro do mouse guardou
        // na última atualização. O StandaloneInputModule não atualiza esse ponteiro enquanto há um dedo na tela
        // (Simulator e celular), então a resposta valia para o lugar onde o toque anterior tinha terminado
        // e toques no tabuleiro eram ignorados sem nada na frente.
        static bool TouchOverUI(bool log = false)
        {
            var system = EventSystem.current;
            if (system == null) return false;
            uiHits.Clear();
            system.RaycastAll(new PointerEventData(system) { position = Input.mousePosition }, uiHits);
#if UNITY_EDITOR
            if (log && uiHits.Count > 0)
                Debug.Log("[MagicMail] toque no tabuleiro ignorado, bloqueado por: " + string.Join(" | ", uiHits.Select(h => h.gameObject.name)));
#endif
            return uiHits.Count > 0;
        }

        void MouseDownRight(Vector2 pos)
        {
            if (gameStatus != GameState.Playing && gameStatus != GameState.Tutorial)
                return;
            if (gameStatus == GameState.Playing && TouchOverUI())
                return;
            var hit = Physics2D.OverlapPoint(pos,
                1 << LayerMask.NameToLayer("Item"));
            if (hit != null)
            {
                var item = hit.gameObject.GetComponent<Item>();
                Camera.main.GetComponent<ItemChangerTest>().ShowMenuItems(item);

            }
        }

        private void RestartLevel()
        {
            GameObject gm = new GameObject();
            gm.AddComponent<RestartLevel>();
            string scene = SceneManager.GetActiveScene().name;
            SceneManager.LoadScene(scene);
        }

        #region RegenerateLevel
        //No matches detected, regenerate level
        public void NoMatches()
        {
            // Protect every caller, including delayed searches, from shuffling a playable board.
            if (StopFall || AI.HasUsablePowerUp()) return;
            if (field.fieldData.noRegenLevel)
            {
                if (GameStatus == GameState.Playing)
                {
                    noTip = true;
                    CheckWinLose();
                }
                return;
            }
            StartCoroutine(NoMatchesCor());
        }

        private IEnumerator NoMatchesCor()
        {
            if (gameStatus == GameState.Playing)
            {
                DragBlocked = true;

                // Correio Mágico: sem jogadas, a Ferradura Magnética embaralha as peças do tabuleiro (sem o texto na tela).
                // Sem a arte dela, ou sem arrumação boa, fica o de antes: texto e peças com cores novas.
                if (RoyalAves.Effects.PowerUpVfxPlayer.HasMagnet)
                {
                    var movable = RoyalAves.Gameplay.ShufflePlanner.Movable(this);
                    var plan = RoyalAves.Gameplay.ShufflePlanner.Plan(this, movable);
                    if (plan != null)
                    {
                        gameStatus = GameState.RegenLevel;
                        yield return ShuffleBoardCor(movable, plan);
                        if (gameStatus == GameState.RegenLevel) gameStatus = GameState.Playing;
                        yield break;
                    }
                }

                SoundBase.Instance.PlayOneShot(SoundBase.Instance.noMatch);

                NoMoreMatches.gameObject.SetActive(true);

                gameStatus = GameState.RegenLevel;
                yield return new WaitForSeconds(1);
                ReGenLevel();
            }
        }

        public void ReGenLevel()
        {
            DragBlocked = true;
            StartCoroutine(RegenMatches());
            OnLevelLoaded?.Invoke();
        }

        private IEnumerator RegenMatches(bool onlyFalling = false)
        {
            if (gameStatus == GameState.RegenLevel)
            {
                yield return new WaitForSeconds(0.5f);
            }
            if (!onlyFalling)
                field.RegenItems(false);
            else
                THIS.onlyFalling = true;
            field.GetItems().ForEach(i=>i.Hide(true));
            yield return new WaitForFixedUpdate();

            var combs = new List<List<Item>>();
            do
            {
                yield return new WaitWhileFall();
                combs = CombineManager.GetCombinedItems(field);
                combs.Add( AI.THIS.GetMarmaladeCombines()?.items);
                combs = combs.WhereNotNull().Where(i => i.Count() > 0).ToList();
                yield return new WaitForEndOfFrame();
                foreach (var comb in combs)
                {
                    foreach (var item in comb)
                    {
                        item.GenColor(_colorGenerator);
                    }
                }
            } while (combs.Count > 0);

            SetPreBoosts();
            if (!onlyFalling)
                DragBlocked = false;
            THIS.onlyFalling = false;
            if (gameStatus == GameState.RegenLevel)
                gameStatus = GameState.Playing;
            yield return new WaitForEndOfFrame();
            field.GetItems().ForEach(i=>
            {
                var transformLocalScale = i.transform.localScale;
                i.transform.localScale = Vector3.zero;
                LeanTween.Framework.LeanTween.scale(i.gameObject, transformLocalScale, .3f); i.Hide(false);  });
        }

        #endregion


        /// <summary>
        /// Place boosts in the field which bought before in Play menu
        /// </summary>
        private void SetPreBoosts()
        {
            if (BoostPackage > 0)
            {
                InitScript.Instance.SpendBoost(BoostType.Packages);
                foreach (var item in field.GetRandomItems(BoostPackage))
                {
                    item.NextType = ItemsTypes.PACKAGE;
                    item.ChangeType(null, true, false);
                }

                BoostPackage = 0;
            }

            if (BoostColorfullBomb > 0)
            {
                InitScript.Instance.SpendBoost(BoostType.MulticolorCandy);
                foreach (var item in field.GetRandomItems(BoostColorfullBomb))
                {
                    item.NextType = ItemsTypes.MULTICOLOR;
                    item.ChangeType(null, true, false);
                }

                BoostColorfullBomb = 0;
            }

            if (BoostStriped > 0)
            {
                InitScript.Instance.SpendBoost(BoostType.Stripes);
                foreach (var item in field.GetRandomItems(BoostStriped))
                {
                    item.NextType = (ItemsTypes)Random.Range(4, 6);
                    item.ChangeType(null, true, false);
                }

                BoostStriped = 0;
            }

            if (BoostMarmalade > 0)
            {
                InitScript.Instance.SpendBoost(BoostType.Marmalade);
                foreach (var item in field.GetRandomItems(BoostMarmalade))
                {
                    item.NextType = ItemsTypes.MARMALADE;
                    item.ChangeType(null, true, false);
                }

                BoostStriped = 0;
            }
        }


        //Find matches with delay
        public IEnumerator FindMatchDelay(float extraDelay = 0f)
        {
            yield return new WaitForSeconds(0.2f + extraDelay);
            THIS.FindMatches();
        }

        //start sync matches search then wait while items destroy and fall
        public void FindMatches()
        {
            if (!findMatchesStarted)
                StartCoroutine(FallingDown());
            else
                checkMatchesAgain = true;
        }

        internal List<GameBlocker> _stopFall = new List<GameBlocker>();
        public int combo;
        public AnimationCurve fallingCurve = AnimationCurve.Linear(0, 10, 1, 10);
        public float waitAfterFall = 0.02f;
        private bool collectIngredients;

        public Item lastTouchedItem;
        private int winRewardAmount;
        public bool skipWin;
        private GameObject tapToSkip;
        private CampaignBonusSkip campaignSkip;
        private bool noTip;
        public bool checkTarget;
        private InputHandler inputHandler;
        private ColorGenerator _colorGenerator;
        private bool waitForIngredients;
        private float ingredientCheckDelay = 1f;
        private bool turnEndTriggered;
        private int lastTurnEndMoveID = -1;

        private IEnumerator FallingDown()
        {
            OnMove?.Invoke();
            findMatchesStarted = true;
            turnEndTriggered = false;  // Reset the flag at start of new move
            THIS.thrivingBlockDestroyed = false;
            combo = 0;
            AI.THIS.allowShowTip = false;
            var it = field.GetItems();
            for (var i = 0; i < it.Count; i++)
            {
                var item = it[i];
                if (item != null)
                {
                    item.anim.StopPlayback();
                }
            }

            destLoopIterations = 0;
            destLoopIterations++;
            checkMatchesAgain = false;

            var destroyItemsListed = field.GetItems().Where(i => i.destroyNext).ToList();
            if (destroyItemsListed.Count > 0)
                yield return new WaitWhileDestroyPipeline(destroyItemsListed, new Delays());
            yield return new WaitWhileDestroying();
            yield return new WaitWhile(()=>StopFall);
            yield return new WaitWhileFall();
            yield return new WaitWhileCollect();
            // Correio Mágico: casas esvaziadas por power-up seguram a reposição um pouco (Square.HoldRefill). A jogada só
            // termina depois que elas recebem as peças.
            if (Time.time < Square.RefillHoldUntilAny)
            {
                for (var held = 0f; held < 3f && Time.time < Square.RefillHoldUntilAny; held += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.15f);
                yield return new WaitWhileFall();
            }
            // Correio Mágico: a light ball solta as peças só no fim da sequência dela, quando as esperas acima já passaram.
            // Sem isto a jogada era liberada com peças e bombas ainda explodindo. Tem limite para nunca prender o jogo.
            for (var waited = 0f; waited < 6f && (StopFall || field.GetItems(false, null, false).Any(i => i != null && (i.destroying || i.IsMulticolorReserved))); waited += Time.deltaTime)
                yield return null;

            if (!animateItems.Any())
                levelData.TargetCounters.ForEachY(i => i.GetCount());
            CheckBigBlocksCleared();

            if (combo > 2 && gameStatus == GameState.Playing)
            {
                gratzWords[Random.Range(0, gratzWords.Length)].SetActive(true);
                combo = 0;
                OnCombo?.Invoke();
            }

            DragBlocked = false;
            findMatchesStarted = false;
            checkMatchesAgain = false;
            if (gameStatus == GameState.Playing)
                StartCoroutine(AI.THIS.CheckPossibleCombines());

            if (gameStatus == GameState.Playing)
            {
                if (!animateItems.Any())
                {
                    if (lastTurnEndMoveID != moveID)
                    {
                        lastTurnEndMoveID = moveID;
                        OnTurnEnd?.Invoke();
                    }
                    THIS.CheckWinLose();
                }
                else
                {
                    yield return new WaitWhile(()=>animateItems.Any() || checkTarget || waitForIngredients);
                    if (lastTurnEndMoveID != moveID)
                    {
                        lastTurnEndMoveID = moveID;
                        OnTurnEnd?.Invoke();
                    }
                    THIS.CheckWinLose();
                }
            }
        }

        private void CheckBigBlocksCleared()
        {
            field.GetSquares().ForEach(i => i.CheckBigBlockCleared());
        }

        /// <summary>
        /// Get square by position
        /// </summary>
        public Square GetSquare(int col, int row, bool safe = false)
        {
            return field.GetSquare(col, row, safe);
        }
        /// <summary>
        /// Get bunch of squares by row number
        /// </summary>
        public List<Square> GetRowSquare(int row)
        {
            var itemsList = new List<Square>();
            for (var col = 0; col < levelData.maxCols; col++)
            {
                Square square = GetSquare(col, row, true);
                if(square.type == SquareTypes.UndestrBlock && AdditionalSettings.StripedStopByUndestroyable) break;
                if (!square.IsNone()) 
                    itemsList.Add(square);
            }

            return itemsList;
        }
        /// Get bunch of squares by column number
        public List<Square> GetColumnSquare(int col)
        {
            var itemsList = new List<Square>();
            for (var row = 0; row < levelData.maxRows; row++)
            {
                Square square = GetSquare(col, row, true);
                if(square.type == SquareTypes.UndestrBlock && AdditionalSettings.StripedStopByUndestroyable) break;
                if (!square.IsNone()) 
                    itemsList.Add(square);
            }

            return itemsList;
        }
        /// <summary>
        /// Get bunch of items by row number
        /// </summary>
        public List<Item> GetRow(Square square)
        {
            var itemsList = new List<Item>();
            for (var col = square.col; col < levelData.maxCols; col++)
            {
                var square1 = GetSquare(col, square.row, true);
                if(square1.type == SquareTypes.UndestrBlock && AdditionalSettings.StripedStopByUndestroyable) break;
                itemsList.Add(square1.Item);
            }
            for (var col =  square.col; col >= 0; col--)
            {
                var square1 = GetSquare(col, square.row, true);
                if(square1.type == SquareTypes.UndestrBlock && AdditionalSettings.StripedStopByUndestroyable) break;
                itemsList.Add(square1.Item);
            }
            return itemsList.WhereNotNull().ToList();
        }
        /// Get bunch of items by column number
        public List<Item> GetColumn(Square square)
        {
            var itemsList = new List<Item>();
            for (var row = square.row; row < levelData.maxRows; row++)
            {
                var square1 = GetSquare(square.col, row, true);
                if(square1.type == SquareTypes.UndestrBlock && AdditionalSettings.StripedStopByUndestroyable) break;
                itemsList.Add(square1.Item);
            }
            
            for (var row =  square.row; row >= 0; row--)
            {
                var square1 = GetSquare(square.col, row, true);
                if(square1.type == SquareTypes.UndestrBlock && AdditionalSettings.StripedStopByUndestroyable) break;
                itemsList.Add(square1.Item);
            }

            return itemsList.WhereNotNull().ToList();
        }
        
        public List<Item> GetColumn(int col)
        {
            var itemsList = new List<Item>();
            for (var row = 0; row < levelData.maxRows; row++)
            {
                var square1 = GetSquare(col, row, true);
                itemsList.Add(square1.Item);
            }
            return itemsList.WhereNotNull().ToList();
        }
        /// <summary>
        /// Get squares around the square
        /// </summary>
        /// <param name="square"></param>
        /// <returns></returns>
        public List<Square> GetSquaresAroundSquare(Square square, RoyalAves.Gameplay.ImpactBarrierSnapshot barriers = null, int radius = 1)
            => RoyalAves.Gameplay.ImpactBarrierSnapshot.AreaAround(square, radius, barriers);

        /// <summary>
        /// get 9 items around the square
        /// </summary>
        /// <param name="square"></param>
        /// <returns></returns>
        public List<Item> GetItemsAround9(Square square)
        {
            var itemsList = GetItemsAround8(square);
            itemsList.Add(square.Item);
            return itemsList;
        }

        /// get 8 items around the square
        public List<Item> GetItemsAround8(Square square)
        {
            return GetSquaresAroundSquare(square).Where(s => s != square && s.Item != null)
                .Select(s => s.Item).Distinct().ToList();
        }

        //striped effect
        public void StripedShow(GameObject obj, bool horrizontal)
        {
            // Correio Mágico: o foguete se parte ao meio e cada metade voa pra uma ponta da linha/coluna com um
            // rastro de chama, em vez de só sumir. Só dispara quando dá pra achar a peça e sua posição no tabuleiro
            // (alguns dos chamadores de StripedShow passam o quadrado, não o item) - nesse caso sobra o feixe
            // original do Sweet Sugar como alternativa, pra sempre ter algum aviso visual.
            var rocketItem = obj.GetComponentsInParent<Item>().FirstOrDefault(item => item.square != null);
            var origin = rocketItem != null ? rocketItem.square : obj.GetComponent<Square>();
            var lineSquares = origin != null
                ? (horrizontal ? GetRowSquare(origin.row) : GetColumnSquare(origin.col))
                : new List<Square>();
            StripedShowPass(obj, horrizontal, lineSquares, null);
        }

        // Correio Mágico: no foguete horizontal, cada coluna da linha perde só 1 peça - assim que ela estoura, a
        // gravidade (FallingDown -> WaitWhileDestroying) já deixa a peça de cima cair, porque nesse intervalo pode
        // não haver mais nenhuma peça com "destroying" true pra essa espera perceber (o buraco daquela coluna já
        // terminou de estourar antes do próximo da fila começar). No vertical isso não chama atenção porque a coluna
        // inteira vai embora em sequência e a queda já leva mais tempo (distância maior). Esse tempo extra trava a
        // queda do tabuleiro inteiro (mesmo mecanismo do GameBlocker) até a linha toda terminar de estourar + uma
        // pausa, pra dar tempo de ver a linha vazia antes de cair.
        // 07/12/2026: sem pausa. No foguete horizontal a queda não é mais travada (cada coluna cai assim que a sua peça
        // estoura, atrás do foguete); no vertical a trava dura só até a última casa ser atingida, para as peças de cima
        // não caírem no buraco antes de o foguete chegar nelas.
        const float RocketImpactFallHold = 0f;

        // Correio Mágico: como StripedShow, mas chama onPassed uma vez por quadrado da linha/coluna no instante em que
        // a metade do foguete que voa por ele chega ali - assim as peças estouram conforme o foguete passa, e não tudo
        // de uma vez. Sem efeito de foguete, onPassed roda na hora pra todos os quadrados. Devolve quanto tempo
        // levou até o último quadrado ser passado (0 quando não houve efeito de foguete).
        public float StripedShowPass(GameObject obj, bool horrizontal, List<Square> line, Action<Square> onPassed)
        {
            var sourceItem = obj.GetComponentsInParent<Item>().FirstOrDefault(item => item.square != null);
            var origin = sourceItem != null ? sourceItem.square : obj.GetComponent<Square>();
            // Only cells on this rocket's logical row/column can be hit, regardless of its visual position.
            line = line.Where(cell => cell != null && (origin == null ||
                (cell.field == origin.field && (horrizontal ? cell.row == origin.row : cell.col == origin.col))))
                .Distinct().ToList();
            var barriers = RoyalAves.Gameplay.ImpactBarrierSnapshot.Capture(origin != null ? origin.field : field);
            if (origin != null) line = barriers.Filter(origin, line);
            if (line.Count > 1)
            {
                var ordered = line.OrderBy(s => horrizontal ? s.transform.position.x : s.transform.position.y).ToList();
                var cells = line.Select(s => s.transform.position).ToList();
                // Register before Play: the origin cell's callback may run immediately.
                var fallHold = new GameObject("RocketImpactFallHold");
                if (!horrizontal) fallHold.AddComponent<GameBlocker>();
                var ownerData = levelData;
                var flight = RocketSplitEffect.Play(obj, horrizontal, ordered.First().transform.position,
                    ordered.Last().transform.position, cells, i =>
                    {
                        if(this!=null && levelData==ownerData && line[i]!=null)onPassed?.Invoke(line[i]);
                    },
                    barriers.IsBlocking(ordered.First().col, ordered.First().row),
                    barriers.IsBlocking(ordered.Last().col, ordered.Last().row),
                    origin != null ? origin.transform.position : (Vector3?)null,
                    !RoyalAves.Effects.PowerUpVfx.IsAvailable);      // com o prefab dos efeitos, a cauda de fogo vem do PlayLine abaixo
                if (flight > 0f)
                {
                    // Correio Magico: o feixe de energia (line cleaner) acompanha as duas metades do foguete.
                    var firstCell = ordered.First().transform.position; var lastCell = ordered.Last().transform.position;
                    var beamOrigin = origin != null ? origin.transform.position : obj.transform.position;
                    RoyalAves.Effects.PowerUpVfx.PlayLine(beamOrigin, horrizontal, firstCell, lastCell,
                        barriers.IsBlocking(ordered.First().col, ordered.First().row), barriers.IsBlocking(ordered.Last().col, ordered.Last().row), ordered);
                    Destroy(fallHold, flight + RocketImpactFallHold);
                    return flight;
                }
                Destroy(fallHold,RocketImpactFallHold);
            }

            if (onPassed != null)
                line.ForEach(onPassed);

            if (stripesEffect != null)
            {
                var effect = Instantiate(stripesEffect, origin != null ? origin.transform.position : obj.transform.position, Quaternion.identity);
                if (!horrizontal)
                    effect.transform.Rotate(Vector3.back, 90);
                Destroy(effect, 1);
            }
            return 0f;
        }

        // Correio Mágico: flecha (linha) e canhão (coluna) - reaproveita o efeito visual e as listas de
        // linha/coluna que os itens listrados (ItemStriped) já usam, só que disparado pelo toque no tabuleiro
        // em vez de um match.
        public void DestroyLine(Item target, bool horizontal) => DestroyLine(target.square, horizontal, target.gameObject);

        public void DestroyLine(Square square, bool horizontal, GameObject source = null)
        {
            DragBlocked = true;
            SoundBase.Instance?.PlayOneShot(SoundBase.Instance.strippedExplosion);
            var squares = RoyalAves.Gameplay.ImpactBarrierSnapshot.Capture(square.field).Filter(square,
                horizontal ? GetRowSquare(square.row) : GetColumnSquare(square.col));
            // Correio Mágico: cada peça só estoura quando a metade do foguete passa por ela (ver StripedShowPass).
            // Captura a peça de cada quadrado já aqui (antes do foguete voar) - ver o comentário equivalente em
            // ItemStriped.DestroyCor sobre a gravidade puxar peças pendentes pro buraco antes da vez delas.
            var itemsAtCell = squares.ToDictionary(sq => sq, sq => sq.Item);
            // Correio Magico: a flecha atravessa a linha (sempre horizontal) com aura, cauda e espiral magicas; cada peca
            // estoura quando a ponta passa, com a mesma destruicao de sempre (ativa bombas, foguetes etc. da linha).
            // Rompe Tormenta (machado de luz): substitui a flecha. Sem a arte dele, segue para a flecha antiga logo abaixo.
            if (horizontal)
            {
                var ordered = squares.OrderBy(sq => sq.transform.position.x).ToList();
                var axeWait = PowerUpVfx.PlayStormAxe(ordered.Select(sq => sq.transform.position).ToList(),
                    ordered.Select(sq => sq.Item != null ? PieceColors.Of(sq.Item) : Color.clear).ToList(), index =>
                {
                    var sq = ordered[index];
                    if (sq.type == SquareTypes.JellyBlock) levelData.GetTargetObject().CheckSquares(new[] { sq });
                    using (Square.LineCleanerScope())
                    {
                        if (itemsAtCell[sq] != null) itemsAtCell[sq].DestroyItem(true);
                        sq.DestroyBlock();
                    }
                });
                if (axeWait > 0f)
                {
                    ActivatedBoost = null;
                    StartCoroutine(FindMatchDelay(axeWait));
                    return;
                }
            }
            if (horizontal && RoyalAves.Effects.ArrowFlightEffect.IsAvailable)
            {
                var arrowWait = RoyalAves.Effects.ArrowFlightEffect.Play(squares.ToList(), sq =>
                {
                    if (sq.type == SquareTypes.JellyBlock) levelData.GetTargetObject().CheckSquares(new[] { sq });
                    using (Square.LineCleanerScope())
                    {
                        if (itemsAtCell[sq] != null) itemsAtCell[sq].DestroyItem(true);
                        sq.DestroyBlock();
                    }
                });
                ActivatedBoost = null;
                StartCoroutine(FindMatchDelay(arrowWait));
                return;
            }
            var wait = StripedShowPass(source != null ? source : square.gameObject, horizontal, squares, sq =>
            {
                if(sq.type==SquareTypes.JellyBlock)levelData.GetTargetObject().CheckSquares(new[]{sq});
                using (Square.LineCleanerScope())
                {
                    if (itemsAtCell[sq] != null) itemsAtCell[sq].DestroyItem(true);
                    sq.DestroyBlock();
                }
            });
            ActivatedBoost = null;
            StartCoroutine(FindMatchDelay(wait));
        }

        // Correio Mágico: canhão (boost ExplodeArea) - igual a DestroyLine(target, false), mas com visual próprio
        // (CannonFireEffect: aparece na base da coluna, queima o pavio, dispara com coice e a bala em chamas atravessa a
        // coluna) em vez do foguete partido ao meio. Cada peça estoura quando a bala chega nela; o som do tiro agora
        // toca no instante do disparo, dentro do efeito. Mesma destruição de peça de sempre.
        public void DestroyColumnWithCannon(Item target) => DestroyColumnWithCannon(target.square);

        public void DestroyColumnWithCannon(Square aimed)
        {
            DragBlocked = true;
            var barriers = RoyalAves.Gameplay.ImpactBarrierSnapshot.Capture(aimed.field);
            var squares = GetColumnSquare(aimed.col).Where(s =>
                barriers.CanReach(aimed.col, field.fieldData.maxRows, s.col, s.row)).ToList();
            var itemsAtCell = squares.ToDictionary(sq => sq, sq => sq.Item);
            // Cajado Arcano (coluna de magia): substitui o canhão. Sem a arte dele, o canhão antigo.
            var ordered = squares.OrderBy(sq => sq.transform.position.y).ToList();
            var wait = PowerUpVfx.PlayArcaneStaff(ordered.Select(sq => sq.transform.position).ToList(),
                ordered.Select(sq => sq.Item != null ? PieceColors.Of(sq.Item) : Color.clear).ToList(), index =>
            {
                var sq = ordered[index];
                using (Square.LineCleanerScope())
                {
                    if (itemsAtCell[sq] != null) itemsAtCell[sq].DestroyItem(true);
                    sq.DestroyBlock();
                }
            });
            // O som do cajado (o raio) toca dentro do efeito (BoosterSounds.StaffBeam); o do canhão, dentro do CannonFireEffect.
            if (wait <= 0f) wait = CannonFireEffect.Play(squares, sq =>
            {
                using (Square.LineCleanerScope())
                {
                    if (itemsAtCell[sq] != null) itemsAtCell[sq].DestroyItem(true);
                    sq.DestroyBlock();
                }
            });
            if (squares.Any(i => i.type == SquareTypes.JellyBlock))
                levelData.GetTargetObject().CheckSquares(squares.ToArray());
            ActivatedBoost = null;
            StartCoroutine(FindMatchDelay(wait));
        }

        // Correio Mágico: martelo (boost Bomb) - destrói só a peça tocada. Antes só encolhia uma arte parada em
        // cima dela (simple_explosion/BoostAnimation); agora o martelo aparece, gira pegando impulso e desce
        // golpeando (HammerSmashEffect), com a peça estourando no instante exato do impacto.
        public void DestroySquareWithHammer(Item target) => DestroySquareWithHammer(target.square, target);

        /// target = a peça tocada; null quando o toque foi numa casa sem peça (aí o golpe vai no bloqueio da casa).
        public void DestroySquareWithHammer(Square square, Item target)
        {
            DragBlocked = true;
            SoundBase.Instance?.PlayOneShot(SoundBase.Instance.boostColorReplace);
            var spreadTarget = levelData.TargetCounters.Any(i => i.collectingAction == CollectingTypes.Spread);
            // Correio Mágico: a marreta golpeia pra direita (ver spritesheet), então nasce uma casa à esquerda da
            // peça em vez de em cima dela - sobre a própria peça, o golpe pra direita não lia bem. Numa peça da
            // última coluna isso nasce fora do tabuleiro, o que não tem problema (a arte só precisa alcançar a peça).
            var hammerPos = square.transform.position + Vector3.left * squareWidth;
            void Smash()
            {
                SoundBase.Instance.PlayOneShot(SoundBase.Instance.destroyPackage);
                if (spreadTarget) square.SetType(SquareTypes.JellyBlock, 1, SquareTypes.NONE, 1);
                if (square.Item != null) square.Item.DestroyItem(true);
                else square.DestroyBlock();
            }
            // Martelo do Trovão (martelo eletrificado, raio do céu, rachadura na casa); sem a arte dele, o martelo antigo.
            var wait = PowerUpVfx.PlayThor(square.transform.position, PieceColors.Of(target), Smash);
            if (wait <= 0f) wait = HammerSmashEffect.Play(hammerPos, Smash);
            ActivatedBoost = null;
            StartCoroutine(FindMatchDelay(wait));
        }

        // Correio Mágico: chapéu - embaralha as peças já existentes no tabuleiro, trocando-as de lugar (de
        // verdade, com movimento) em vez de só trocar as cores em pé quieto. Não sorteia peça nova nenhuma, só
        // redistribui as que já estão lá.
        public void ShuffleBoard()
        {
            var items = field.GetItems(true).Where(i => i != null && !i.falling && !i.destroying).ToList();
            if (items.Count < 2) return;
            DragBlocked = true;
            StartCoroutine(ShuffleBoardCor(items));
        }

        // targets: para onde cada peça vai (o "sem jogadas" já escolheu uma arrumação com jogada). null = sorteia.
        private IEnumerator ShuffleBoardCor(List<Item> items, List<Square> targets = null)
        {
            var squares = items.Select(i => i.square).ToList();
            var shuffled = targets != null && targets.Count == items.Count ? new List<Square>(targets) : new List<Square>(squares);
            for (var i = shuffled.Count - 1; targets == null && i > 0; i--)
            {
                var j = Random.Range(0, i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            SoundBase.Instance?.PlayOneShot(SoundBase.Instance.noMatch);

            var startPositions = items.Select(i => i.transform.position).ToList();
            var targetPositions = shuffled.Select(s => s.transform.position + Vector3.back * 0.2f).ToList();

            // Chapéu de Mago: as peças trocam de lugar girando num redemoinho mágico (o roteiro vem do efeito). Sem o prefab
            // dos efeitos, vale o deslize simples de antes.
            RoyalAves.Effects.PowerUpVfxPlayer.HatShufflePlan hat = null;
            try
            {
                Vector3 lo = startPositions[0], hi = startPositions[0];
                foreach (var position in startPositions) { lo = Vector3.Min(lo, position); hi = Vector3.Max(hi, position); }
                hat = RoyalAves.Effects.PowerUpVfx.PlayHatShuffle(items.Select(i => i.transform).ToList(),
                    items.Select(i => RoyalAves.Effects.PieceColors.Of(i)).ToList(), (lo + hi) * 0.5f);
            }
            catch (Exception e) { Debug.LogException(e); }

            if (hat != null)
            {
                var baseScales = items.Select(i => i.transform.localScale).ToList();
                for (var t = 0f; t < hat.Seconds; )
                {
                    t += Time.deltaTime;
                    for (var i = 0; i < items.Count; i++)
                    {
                        if (items[i] == null) continue;
                        items[i].transform.position = hat.Pose(startPositions[i], targetPositions[i], t, out var scale);
                        items[i].transform.localScale = baseScales[i] * scale;
                    }
                    yield return null;
                }
                for (var i = 0; i < items.Count; i++) if (items[i] != null) items[i].transform.localScale = baseScales[i];
            }
            else
            {
                const float duration = 0.45f;
                var t = 0f;
                while (t < duration)
                {
                    t += Time.deltaTime;
                    var f = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / duration));
                    for (var i = 0; i < items.Count; i++)
                        items[i].transform.position = Vector3.Lerp(startPositions[i], targetPositions[i], f);
                    yield return null;
                }
            }

            for (var i = 0; i < items.Count; i++)
            {
                items[i].transform.position = targetPositions[i];
                items[i].square = shuffled[i];
                shuffled[i].Item = items[i];
            }

            // A Ferradura Magnética só embaralha: o cajado que trocava cores era do Chapéu de Mago.
            if (hat != null && !hat.IsMagnet) yield return HatRecolorCor(items);

            DragBlocked = false;
            StartCoroutine(FindMatchDelay());
        }

        // Chapéu de Mago, segunda parte: um cajado lança magias em algumas peças simples e cada uma ganha a cor de uma
        // vizinha (isso cria jogadas). A cor muda no instante em que a magia chega na peça.
        private IEnumerator HatRecolorCor(List<Item> items)
        {
            var player = RoyalAves.Effects.PowerUpVfx.Player;
            if (player == null || player.hat.recolorCount <= 0) yield break;
            var picks = new List<Item>(); var newColors = new List<int>(); var tints = new List<Color>();
            var candidates = items.Where(i => i != null && i.gameObject.activeSelf && !i.destroying && i.currentType == ItemsTypes.NONE &&
                                              i.Combinable && i.square != null && !i.square.IsItemLocked).OrderBy(_ => Random.value).ToList();
            foreach (var item in candidates)
            {
                if (picks.Count >= player.hat.recolorCount) break;
                var neighbour = item.square.GetAllNeghborsCross().Where(s => s != null && s.Item != null && s.Item != item && s.Item.Combinable &&
                        s.Item.currentType == ItemsTypes.NONE && s.Item.color != item.color && !picks.Contains(s.Item))
                    .OrderBy(_ => Random.value).Select(s => s.Item).FirstOrDefault();
                if (neighbour == null) continue;
                picks.Add(item); newColors.Add(neighbour.color); tints.Add(RoyalAves.Effects.PieceColors.Of(neighbour));
            }
            if (picks.Count == 0) yield break;

            Vector3 lo = items[0].transform.position, hi = lo;
            foreach (var item in items) if (item != null) { lo = Vector3.Min(lo, item.transform.position); hi = Vector3.Max(hi, item.transform.position); }
            var staffPosition = new Vector3((lo.x + hi.x) * 0.5f, lo.y - player.hat.staffBelowBoard * squareWidth, lo.z);
            RoyalAves.Effects.PowerUpVfxPlayer.StaffCastPlan cast = null;
            try { cast = RoyalAves.Effects.PowerUpVfx.PlayStaffCast(staffPosition, picks.Select(i => i.transform.position).ToList(), tints); }
            catch (Exception e) { Debug.LogException(e); }
            if (cast == null)
            {
                for (var i = 0; i < picks.Count; i++) if (picks[i] != null) picks[i].color = newColors[i];
                yield break;
            }
            var elapsed = 0f;
            for (var next = 0; next < picks.Count; )
            {
                while (next < picks.Count && cast.HitTime(next) <= elapsed)
                {
                    if (picks[next] != null && picks[next].gameObject.activeSelf && !picks[next].destroying) picks[next].color = newColors[next];
                    next++;
                }
                if (next >= picks.Count) break;
                yield return null;
                elapsed += Time.deltaTime;
            }
            yield return new WaitForSeconds(0.3f);
        }

        //popup score, to use - enable "Popup score" in editor
        public void ShowPopupScore(int value, Vector3 pos, int color)
        {
            if (showPopupScores)
            {
                if (canvasScoreTransform == null)
                    canvasScoreTransform = ReferenceRestorer.FindCanvasScoreTransform();
                
                if (canvasScoreTransform == null)
                    return;
                    
                var poptxt = Instantiate(popupScore, pos, Quaternion.identity);
                poptxt.transform.GetComponentInChildren<Text>().text = "" + value;
                if (color <= scoresColors.Length - 1)
                {
                    poptxt.transform.GetComponentInChildren<Text>().color = scoresColors[color];
                    poptxt.transform.GetComponentInChildren<Outline>().effectColor = scoresColorsOutline[color];
                }

                poptxt.transform.SetParent(canvasScoreTransform);
                //   poptxt.transform.position += Vector3.right * 1;
                poptxt.transform.localScale = Vector3.one / 1.5f;
                Destroy(poptxt, 0.3f);
            }
        }

        /// <summary>
        /// check gained stars
        /// </summary>
        public void CheckStars()
        {
            if (Score >= levelData.star1 && stars <= 0)
            {
                stars = 1;
            }

            if (Score >= levelData.star2 && stars <= 1)
            {
                stars = 2;
            }

            if (Score >= levelData.star3 && stars <= 2)
            {
                stars = 3;
            }
        }

        /// <summary>
        /// load level from 
        /// </summary>
        /// <param name="currentLevel"></param>
        public void LoadLevel(int currentLevel)
        {
            levelLoaded = false;
            levelData = LoadingManager.LoadForPlay(currentLevel);

            if (gameStatus != GameState.Map)
            {
                foreach (var fieldData in levelData.fields)
                {
                    var _field = Instantiate(FieldBoardPrefab);
                    var fboard = _field.GetComponent<FieldBoard>();
                    fboard.fieldData = fieldData;
                    fboard.squaresArray = new Square[fieldData.maxCols * fieldData.maxRows];
                    fieldBoards.Add(fboard);
                }
            }
        }
        
#if UNITY_EDITOR
        /// Editor de fases (Royal Aves): refaz o tabuleiro da fase atual no lugar, sem recarregar a cena. Relê a fase
        /// (LoadingManager), devolve as peças ao pool, recria as casas e avisa quem escuta OnLevelLoaded (borda, HUD
        /// de objetivos, jogadas). Só faz sentido com o jogo em Playing e o tabuleiro parado.
        public void EditorRebuildLevel()
        {
            foreach (var board in fieldBoards)
            {
                if (board == null) continue;
                foreach (var item in board.GetItems(false, null, false))
                    if (item != null) item.gameObject.SetActive(false);
                board.gameObject.SetActive(false);
                Destroy(board.gameObject);
            }
            foreach (var flying in animateItems)
                if (flying != null) Destroy(flying.gameObject);
            animateItems.Clear();
            fieldBoards = new List<FieldBoard>();
            Item.usedItem = null;
            Item.usedItemSecond = null;
            Score = 0;
            stars = 0;
            moveID = 0;
            thrivingBlockDestroyed = false;
            LoadLevel(currentLevel);
            CurrentSubLevel = 1;
            _colorGenerator = new ColorGenerator();
            GenerateLevel(_colorGenerator);
            levelLoaded = true;
            OnLevelLoaded?.Invoke();
        }
#endif

        public void delayedCall(float sec, Action action)
        {
            StartCoroutine(DelayedCallCor(sec, action));
        }

        IEnumerator DelayedCallCor(float sec, Action action)
        {
            yield return new WaitForSeconds(sec);
            action?.Invoke();
        }

        private IEnumerator WaitForIngredientsToSettle()
        {
            yield return new WaitForSeconds(ingredientCheckDelay);
            
            // Get items once to avoid multiple calls
            var items = field.GetItems();
            
            // Check if any ingredients are still falling without LINQ
            bool anyStillFalling = false;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item != null && 
                    item.currentType == ItemsTypes.INGREDIENT && 
                    (item.falling || item.transform.position.y > item.square.transform.position.y + 0.1f))
                {
                    anyStillFalling = true;
                    break;
                }
            }
            
            if (!anyStillFalling)
            {
                waitForIngredients = false;
                CheckWinLose(); // Recheck win/lose conditions after ingredients settle
            }
            else
            {
                StartCoroutine(WaitForIngredientsToSettle()); // Keep waiting if still falling
            }
        }

    }
}
