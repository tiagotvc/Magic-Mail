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
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Items._Interfaces;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.System.Combiner;
using SweetSugar.Scripts.System.Utils;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SweetSugar.Scripts.Level
 {
     /// <summary>
     /// Field object
     /// </summary>
     public class FieldBoard : MonoBehaviour
     {
         // public SquareBlocks[] fieldData.levelSquares = new SquareBlocks[81];
         public GameObject squarePrefab;
         public Sprite squareSprite1;
         public GameObject outline1;
         public GameObject outline2;
         public GameObject outline3;

         // public int fieldData.maxRows = 9;
         // public int fieldData.maxCols = 9;
         public float squareWidth = 1.2f;
         public float squareHeight = 1.2f;
         public Vector2 firstSquarePosition;
         public Square[] squaresArray;
         public Transform GameField;
         public Hashtable countedSquares = new Hashtable();
         public FieldData fieldData;
         private GameObject pivot;

         public int enterPoints;
         public bool IngredientsByEditor;
         private IColorGenerator colorGenerator;

         
         private void OnEnable()
         {
             GameField = transform;
         }

         /// <summary>
         /// Initialize field
         /// </summary>
         public void CreateField(IColorGenerator generator)
         {
             RoyalAves.Gameplay.FrankingMachineCell.RestoreGridPlacements(fieldData);
             colorGenerator = generator;
             var chessColor = false;

             for (var row = 0; row < fieldData.maxRows; row++)
             {
                 if (fieldData.maxCols % 2 == 0)
                     chessColor = !chessColor;
                 for (var col = 0; col < fieldData.maxCols; col++)
                 {
                     CreateSquare(col, row, chessColor);
                     chessColor = !chessColor;
                 }
             }

             for (var row = 0; row < fieldData.maxRows; row++)
             {
                 for (var col = 0; col < fieldData.maxCols; col++)
                 {
                     var squareBlock = fieldData.levelSquares[row * fieldData.maxCols + col];
                     if(squareBlock.blocks.LastOrDefault().squareType != SquareTypes.EmptySquare && squareBlock.blocks.LastOrDefault().squareType != SquareTypes.NONE || squareBlock.block != SquareTypes.EmptySquare && squareBlock.block != SquareTypes.NONE)
                         GetSquare(col,row).SetType(squareBlock);
                 }
             }
             
             foreach (var i in squaresArray.ToList())
             { 
                 i.SetBorderDirection();
                 i.SetTeleports();  
                 if(!i.IsNone())
                     i.SetOutline();
                 i.SetSeparators();
             }
             foreach (var i in squaresArray.ToList())
                 i.enterSquare = GetEnterPoint(i);
             enterPoints = squaresArray.Count(i => i.isEnterPoint);
             foreach (var i in squaresArray.ToList())
             {
                 i.SetDirection(); 
                 i.SetMask(); 
             }
             SetOrderInSequence();
             foreach (var i in squaresArray.ToList())
             {
                 i.sequenceBeforeThisSquare = i.GetSeqBeforeFromThis();
                 if (i.sequence.All(x => !x.IsNone() && !x.undestroyable) && i.sequence.Any() && i.sequence.Any(x=>x.isEnterPoint))
                     i.linkedEnterSquare = true;
             }
             
             DirectionCloudEffect.SetGroupSquares(squaresArray);
             SetPivot();
             SetPosY(0);
             GenerateNewItems(false);
             StartCoroutine(WatchEnterPoints());

             StartCoroutine(DeleteMatches());

             if (LevelManager.THIS.enableMarmalade)
                 CreateMarmalade();
         }

         /// <summary>
         /// Set order for the squares sequience 
         /// </summary>
         // Royal Aves: as fases geradas põem a entrada de peças logo abaixo dos bloqueadores do topo da coluna (assim a
         // coluna recebe peças mesmo com eles lá). Quando o bloqueador some, as casas liberadas em cima ficavam sem
         // entrada e nunca mais recebiam peça. Aqui a entrada sobe para a casa liberada do topo, e a de baixo deixa de
         // ser entrada (senão ela brotaria peças no meio da coluna).
         IEnumerator WatchEnterPoints()
         {
             var wait = new WaitForSeconds(0.35f);
             while (true)
             {
                 yield return wait;
                 if (LevelManager.THIS != null && LevelManager.THIS.field == this && LevelManager.GetGameStatus() == GameState.Playing)
                 {
                     RefreshEnterPoints();
                     HealCells();
                     HealMatches();
                 }
                 else suspects.Clear();
             }
         }

         // Correio Mágico: casa presa por duas verificações seguidas. Ou ela aponta para uma peça que já saiu do tabuleiro
         // (parece vazia, mas nada cai nela), ou é uma entrada vazia que parou de gerar peças, ou a peça dela está parada
         // fora do lugar (longe da casa ela não cai, ver Square.CheckFallOut, e segura a coluna inteira).
         readonly HashSet<Square> suspects = new HashSet<Square>();
         void HealCells()
         {
             foreach (var cell in squaresArray)
             {
                 if (cell == null) continue;
                 var piece = cell.Item;
                 var ghost = piece != null && (!piece.gameObject.activeSelf || piece.square != cell);
                 var stopped = piece == null && cell.isEnterPoint && !LevelManager.THIS.StopFall && OpenForFlow(cell);
                 var idle = !LevelManager.THIS.DragBlocked && !LevelManager.THIS.findMatchesStarted && !LevelManager.THIS.StopFall;
                 var astray = piece != null && !ghost && idle && !piece.falling && !piece.destroying && !piece.IsMulticolorReserved && !piece.dragThis &&
                              Vector2.Distance(cell.transform.position, piece.transform.position) > 0.3f;
                 // casa vazia (não é entrada) com a peça de cima parada, sem cair nela
                 var above = piece == null && idle && !cell.isEnterPoint && !cell.RefillHeld && OpenForFlow(cell) ? cell.GetPreviousSquare() : null;
                 var hungry = above != null && above.Item != null && above.CanGoOut() && Resting(above.Item, above);
                 // peça parada e invisível: era de uma combinação que virou power-up e não foi quebrada
                 var hidden = piece != null && !ghost && idle && piece.powerUpFormationMatch && Resting(piece, cell);
                 if (!ghost && !stopped && !astray && !hungry && !hidden) { suspects.Remove(cell); continue; }
                 if (suspects.Add(cell)) continue;
                 suspects.Remove(cell);
#if UNITY_EDITOR
                 Debug.LogWarning($"[Tabuleiro] casa ({cell.col},{cell.row}) presa: {(ghost ? "apontava para uma peça que já saiu" : hidden ? "peça invisível (sobra de power-up formado)" : astray ? "peça parada fora do lugar" : hungry ? $"vazia e a peça de cima ({above.col},{above.row}) não caía{(Item.usedItem == above.Item || Item.usedItemSecond == above.Item ? ", marcada como peça da troca" : "")}" : "entrada sem gerar peças")}. Liberada.");
#endif
                 if (ghost) cell.Item = null;      // a própria casa volta a gerar, se for entrada
                 else if (hidden) { piece.powerUpFormationMatch = false; piece.HideSprites(false); }
                 else if (hungry)
                 {
                     // peça marcada como a da troca não olha a casa de baixo (Item.Update)
                     if (Item.usedItem == above.Item || Item.usedItemSecond == above.Item) Item.usedItem = Item.usedItemSecond = null;
                     above.Item.CheckSquareBelow();
                 }
                 else if (astray)
                 {
                     piece.needFall = false;
                     piece.transform.position = cell.transform.position + Vector3.back * 0.2f;
                 }
                 else cell.KickSpawn();
             }
         }

         // Correio Mágico: o motor só procura match em volta de uma peça quando ela termina de cair ou é trocada. Se três
         // peças ficam alinhadas sem isso (a peça vizinha ainda caía na hora da conferência, a folhagem saiu...), o match
         // ficava parado no tabuleiro. Com tudo parado por duas verificações seguidas, o vigia resolve esse match.
         Item matchSuspect;
         int matchRetries;
         void HealMatches()
         {
             var manager = LevelManager.THIS;
             if (manager.DragBlocked || manager.findMatchesStarted || manager.StopFall || manager.animateItems.Any())
             { matchSuspect = null; return; }
             var pieces = GetItems(false, null, false);
             if (pieces.Any(i => i != null && (i.falling || i.needFall || i.destroying || i.IsMulticolorReserved || i.dragThis || i.NextType != ItemsTypes.NONE)))
             { matchSuspect = null; return; }
             Item found = null;
             foreach (var cell in squaresArray)
             {
                 if (cell == null || cell.Item == null || !Resting(cell.Item, cell) || !cell.Item.CanMatchByColor) continue;
                 if (cell.FindMatchesAround().Count >= 3) { found = cell.Item; break; }
             }
             if (found == null) { matchSuspect = null; matchRetries = 0; return; }
             if (found != matchSuspect) { matchSuspect = found; return; }      // espera mais uma verificação
             matchSuspect = null;
             if (++matchRetries > 3) return;      // o motor recusa este match (não insistir para sempre)
#if UNITY_EDITOR
             Debug.LogWarning($"[Tabuleiro] match parado em ({found.square.col},{found.square.row}) com a cor {found.color}. Resolvido.");
#endif
             found.StartCoroutine(found.ResolveMatchesAround());
         }

         static bool Resting(Item piece, Square cell) =>
             piece.gameObject.activeSelf && piece.square == cell && !piece.falling && !piece.needFall && !piece.destroying &&
             !piece.IsMulticolorReserved && !piece.dragThis && piece.NextType == ItemsTypes.NONE;

         static bool OpenForFlow(Square square) =>
             square != null && !square.IsNone() && !square.IsUndestroyable() && square.GetSubSquare().CanGoInto() && square.GetSubSquare().CanGoOut() && !square.HasSolidLayer();

         /// A casa está no topo da coluna (nada acima, ou só buracos do formato do tabuleiro)?
         static bool IsColumnTop(Square square)
         {
             for (var above = square.GetPreviousSquare(); above != null; above = above.GetPreviousSquare())
                 if (!above.IsNone() || above.teleportOrigin != null) return false;
             return true;
         }

         public void RefreshEnterPoints()
         {
             var changed = false;
             foreach (var top in squaresArray)
             {
                 if (top == null || top.isEnterPoint || top.teleportOrigin != null || !OpenForFlow(top) || !IsColumnTop(top)) continue;
                 // a entrada antiga desse trecho, se o caminho até ela já está livre
                 Square old = null;
                 var guard = 0;
                 for (var below = top.GetNextSquare(); below != null && !below.IsNone() && guard++ < 64; below = below.GetNextSquare())
                 {
                     if (below.isEnterPoint) { old = below; break; }
                     if (!OpenForFlow(below)) break;
                 }
                 if (old != null) old.isEnterPoint = false;
                 top.isEnterPoint = true;
                 changed = true;
             }
             if (!changed) return;
             foreach (var i in squaresArray.ToList())
                 if (i != null) i.enterSquare = GetEnterPoint(i);
             enterPoints = squaresArray.Count(i => i != null && i.isEnterPoint);
             SetOrderInSequence();
             foreach (var i in squaresArray.ToList())
             {
                 if (i == null) continue;
                 i.sequenceBeforeThisSquare = i.GetSeqBeforeFromThis();
                 i.linkedEnterSquare = i.sequence.All(x => !x.IsNone() && !x.undestroyable) && i.sequence.Any() && i.sequence.Any(x => x.isEnterPoint);
             }
             foreach (var i in squaresArray)
                 if (i != null && i.isEnterPoint) i.KickSpawn();
         }

         private void SetOrderInSequence()
         {
             var list = GetSquareSequence();
             foreach (var seq in list)
             {
                 var order = 0;
                 foreach (var sq in seq)
                 {
                     sq.orderInSequence = order;
                     sq.sequence = seq;
                     order++;
                 }
             }

         }

         /// <summary>
         /// Creates marmalades on the field
         /// </summary>
         private void CreateMarmalade()
         {
             var items = GetItems(true);
             items = items.Where(i => !i.tutorialItem).ToList();
             items[Random.Range(0, items.Count())].SetType(ItemsTypes.MARMALADE, null);
             var itemsFiltered = items.Where(i => i.currentType != ItemsTypes.MARMALADE && !i.tutorialItem).ToArray();
             itemsFiltered[Random.Range(0, itemsFiltered.Count())].SetType(ItemsTypes.MARMALADE, null);

         }

         private void SetPosY(int y)
         {
             transform.position = new Vector2(transform.position.x, transform.position.y + (y - GetPosition().y));
         }

         private void SetPivot()
         {
             // transform.position = GetCenter();
             pivot = new GameObject();
             pivot.name = "Pivot";
             pivot.transform.SetParent(transform);
             pivot.transform.position = GetCenter();
         }

         private Vector2 GetCenter()
         {
             var minX = squaresArray.Min(x => x.transform.position.x);
             var minY = squaresArray.Min(x => x.transform.position.y);
             var maxX = squaresArray.Max(x => x.transform.position.x);
             var maxY = squaresArray.Max(x => x.transform.position.y);
             var pivotPosMin = new Vector2(minX, minY);
             var pivotPosMax = new Vector2(maxX, maxY);
             var pivotPos = pivotPosMin + (pivotPosMax - pivotPosMin) * 0.5f;
             return pivotPos;
         }

         public Vector2 GetPosition()
         {
             return pivot?.transform.position ?? Vector2.zero;
         }

         public IEnumerator DeleteMatches(bool excludeTutorialItems = false)
         {
             List<Combine> combs = new List<Combine>();
             List<Combine> allFoundCombines = new List<Combine>();
             List<Combine> bonusCombines = new List<Combine>();
             do
             {
                 combs = LevelManager.THIS.CombineManager.GetCombines(this, out allFoundCombines);
                 ChangeFoundCombines(combs);
                 ChangeFoundCombines(allFoundCombines);
                 combs = LevelManager.THIS.CombineManager.GetCombines(this, out allFoundCombines);
                 bonusCombines.Clear();
                 bonusCombines.Add( AI.THIS.GetMarmaladeCombines());
                 bonusCombines = bonusCombines.WhereNotNull().ToList();
                 ChangeFoundCombines(bonusCombines);
                 if(excludeTutorialItems && combs.All(i => i.items.All(x => x.tutorialItem)))
                     break;
                 // Color cleanup only needs the next update, not a rendered Game View.
                 // EndOfFrame stalls editor previews when the Game tab is not rendering.
                 yield return null;
             } while (combs.Count > 0 || allFoundCombines.SelectMany(i=>i.items).Any() || bonusCombines.Any());
             GetItems().ForEach(i => i.Hide(false));
             yield return new WaitWhileFall(false);
             LevelManager.THIS.gameStatus = GameState.WaitForPopup;
         }

         public void ChangeFoundCombines(List<Combine> allFoundCombines)
         {
             ChangeFoundCombines(allFoundCombines.Select(i=>i.items).ToList());
         }
         public void ChangeFoundCombines(List<List<Item>> allFoundCombines)
         {
             foreach (var comb in allFoundCombines)
             {
                 if(comb==null) continue;
                 var colorOffset = 0;
                 foreach (var item in comb)
                 {
                     if (item.tutorialItem) continue;
                     item.GetComponent<IColorableComponent>().RandomizeColor(colorGenerator);
                     colorOffset++;
                 }
             }
         }

         public void GenerateNewItems(bool falling = true)
         {
             var prepareLevel = !falling;
             var squares = squaresArray;
             if(fieldData.levelSquares.Any(i => i.item?.ItemType == ItemsTypes.INGREDIENT || LevelData.THIS.target.name.Contains("Ingredients") || !LevelData.THIS.SpawnerExits)) IngredientsByEditor = true;
             foreach (var square in squares)
             {
                 if (square.IsNone() || !square.CanGoInto()) continue;
                 var squareBlock = fieldData.levelSquares[square.row * fieldData.maxCols + square.col];
                 if (prepareLevel && squareBlock.startWithoutItem) continue;
                 if (!square.IsHaveSolidAbove() || prepareLevel)
                 {
                     if (square.Item == null) //|| !falling && square.item?.currentType != ItemsTypes.SPIRAL)
                     {
                         if (!falling && squareBlock.item != null && (squareBlock.item.Tex != null || squareBlock.item.ItemType != ItemsTypes.NONE))
                         {
                             var item = square.GenItem(false, squareBlock.item.ItemType, squareBlock.item.Color, squareBlock.item);
                             if (square.IsNone()) return;
                             item.tutorialItem = true; // not destroy this on regen
                             item.itemForEditor = squareBlock.item;
                             square.Item = item;
                         }
                         if (square.Item == null) 
                             GenSimpleItem(falling, square);
                     }
                 }
             }
         }
    
         public void RegenItems(bool falling = true)
         {
             var squares = squaresArray;
             foreach (var square in squares)
             {
                 if (square.IsNone() || !square.CanGoInto()) continue;
                 if (!square.IsHaveSolidAbove())
                 {
                     if (square.Item != null && square.Item.currentType == ItemsTypes.NONE) //|| !falling && square.item?.currentType != ItemsTypes.SPIRAL)
                     {
                         square.Item.colorableComponent.RandomizeColor(colorGenerator);
                     }
                 }
             }
         }

         private static void GenSimpleItem(bool falling, Square square)
         {
             square.GenItem(falling);
         }

         public List<Item.Waypoint> GetWaypoints(Square startSquare, Square destSquare, List<Square> list = null)
         {
             if (destSquare.Equals(startSquare) || startSquare == null)
                 return list.Select(i => new Item.Waypoint(i.transform.position, i)).ToList();
             var nextSquare = startSquare.GetNextSquare();
             list = list ?? new List<Square>();
             if (!list.Any()) list.Add(startSquare);
            if (nextSquare != null && !nextSquare.IsNone() && (nextSquare.IsFree() || nextSquare.CanGoInto()))
             {
                 list.Add(nextSquare);
                 GetWaypoints(nextSquare, destSquare, list);
             }

             return list.Select(i => new Item.Waypoint(i.transform.position, i)).ToList();

         }

         public Square GetEnterPoint(Square square)
         {
             var enterSquare = square.GetPreviousSquare();
             if (enterSquare == null) return square;
             if (!enterSquare.isEnterPoint)
                 enterSquare = GetEnterPoint(enterSquare);
             if (enterSquare.isEnterPoint && enterSquare.IsNone())
                 enterSquare = GetEnterPoint(enterSquare);
             return enterSquare;
         }


         /// <summary>
         /// Get squares sequence from first to end
         /// </summary>
         /// <returns></returns>
         public List<List<Square>> GetSquareSequence()
         {
             var enterSquares = squaresArray.Where(i => i.isEnterPoint);
             var listofSequences = ListofSequences(enterSquares);
             var l = listofSequences.SelectMany(i => i);
             var squaresNotJoinEnter = squaresArray.Where(i => !l.Contains(i));
             var topSquares = new List<Square>();
             foreach (Square square in squaresNotJoinEnter)
             {
                 var sq = square;
                 Square prevSquare;
                 do
                 {
                     prevSquare = sq.GetPreviousSquare();
                     if (prevSquare != null && prevSquare.IsNone()) prevSquare = null;
                     if(prevSquare == null) topSquares.Add(sq);
                     sq = prevSquare;
                 } while (prevSquare != null);
             }
        
             listofSequences.AddRange( ListofSequences(topSquares));
             return listofSequences;
         }

         /// <summary>
         /// Get list of all squares sequences
         /// </summary>
         /// <param name="enterSquares"></param>
         /// <returns></returns>
         private List<List<Square>> ListofSequences(IEnumerable<Square> enterSquares)
         {
             var listofSequences = new List<List<Square>>();
             foreach (var enterSquare in enterSquares)
             {
                 var sequence = new List<Square>();
                 sequence.Add(enterSquare);
                 sequence = GetSquareSequenceStep(sequence);
                 sequence.Reverse();
                 listofSequences.Add(sequence);
             }

             return listofSequences;
         }

         /// <summary>
         /// Get square sequece
         /// </summary>
         /// <param name="sequence"></param>
         /// <returns></returns>
         private List<Square> GetSquareSequenceStep(List<Square> sequence)
         {
             var nextSquare = sequence.LastOrDefault().GetNextSquare();
             if (nextSquare != null && !nextSquare.IsNone())
             {
                 sequence.Add(nextSquare);
                 sequence = GetSquareSequenceStep(sequence);
             }
             return sequence;
         }

         /// <summary>
         /// Create a square
         /// </summary>
         /// <param name="col">column</param>
         /// <param name="row">row</param>
         /// <param name="chessColor">color switch</param>
         private void CreateSquare(int col, int row, bool chessColor = false)
         {
             GameObject squareObject = null;
             var squareBlock = fieldData.levelSquares[row * fieldData.maxCols + col];
             
             //Add_feature
             SingleSpawn Spawner = null;
             if (squareBlock.spawners.Count>0)
                 Spawner = squareBlock.spawners[0];
             
             
             squareObject = Instantiate(squarePrefab, firstSquarePosition + new Vector2(col * squareWidth, -row * squareHeight), Quaternion.identity);
             bool HasCell(int c, int r)
             {
                 if (c < 0 || r < 0 || c >= fieldData.maxCols || r >= fieldData.maxRows) return false;
                 var data = fieldData.levelSquares[r * fieldData.maxCols + c];
                 return data.block != SquareTypes.NONE && !(data.blocks.Count > 0 && data.blocks.Last().squareType == SquareTypes.NONE);
             }
             int corners = 0;
             if (!HasCell(col - 1, row) && !HasCell(col, row - 1)) corners |= 1;
             if (!HasCell(col + 1, row) && !HasCell(col, row - 1)) corners |= 2;
             if (!HasCell(col - 1, row) && !HasCell(col, row + 1)) corners |= 4;
             if (!HasCell(col + 1, row) && !HasCell(col, row + 1)) corners |= 8;
             RoyalAves.Meta.BoardCellVisual.Apply(squareObject.GetComponent<SpriteRenderer>(), corners, col, row);
             squareObject.transform.SetParent(GameField);//set parent later
             squareObject.transform.localPosition = firstSquarePosition + new Vector2(col * squareWidth, -row * squareHeight);
             var square = squareObject.GetComponent<Square>();
             square.colorGenerator = colorGenerator;
             squaresArray[row * fieldData.maxCols + col] = square;
             square.field = this;
             square.row = row;
             square.col = col;
             square.type = SquareTypes.EmptySquare;
             square.direction = squareBlock.direction;
             if (square.teleportOrigin == null)
             {
                 square.isEnterPoint = squareBlock.enterSquare;
               
                 if (Spawner != null)
                 {
                     square.isSpawnerPoint = (Spawner.SpawnersType != Spawners.None) ? true : false;
                     square.SpawnerType = Spawner;

                 }
                 else
                 {
                     square.isSpawnerPoint = false;
                     square.SpawnerType.SpawnersType = Spawners.None;
                     square.SpawnPersentage = 0;
                 }
             }
             square.teleportDestinationCoord = squareBlock.teleportCoordinatesLinked;
              if (squareBlock.blocks.Count > 0 && squareBlock.blocks.LastOrDefault().squareType == SquareTypes.NONE || squareBlock.block == SquareTypes.NONE)
             {
                 squareObject.GetComponent<SpriteRenderer>().enabled = false;
                 square.type = SquareTypes.NONE;

             }
         }

         /// <summary>
         /// Get bottom row
         /// </summary>
         /// <returns>returns list of squares</returns>
         public List<Square> GetBottomRow()
         {
             var itemsList = squaresArray.Where(i => i.bottomRow).ToList();//GetSquareSequence().Select(i => i.FirstOrDefault()).Where(i => i.type != SquareTypes.NONE).ToList();
             return itemsList;
         }

         /// <summary>
         /// Get field rect
         /// </summary>
         /// <returns>rect</returns>
         public Rect GetFieldRect()
         {
             var square = GetSquare(0, 0);
             var squareRightBottom = GetSquare(fieldData.maxCols - 1, fieldData.maxRows - 1);
             return new Rect(square.transform.position.x, square.transform.position.y, squareRightBottom.transform.position.x - square.transform.position.x, square.transform.position.y - squareRightBottom.transform.position.y);
         }

         /// <summary>
         /// Get squares from a rect
         /// </summary>
         /// <param name="rect">rect</param>
         public List<Square> GetFieldSeqment(RectInt rect)
         {
             List<Square> squares = new List<Square>();
             for (int row = rect.yMin; row <= rect.yMax; row++)
             {
                 for (int col = rect.xMin; col <= rect.xMax; col++)
                 {
                     squares.Add(GetSquare(col, row));
                 }
             }
             return squares;
         }

         public List<Square> GetSquares(bool withUndestroyble = false)
         {
             var list = new List<Square>();
             foreach (var item in squaresArray)
             {
                 if (withUndestroyble && item.GetSubSquare().IsObstacle() && item.GetSubSquare().undestroyable)
                     list.Add(item);
                 else
                     list.Add(item);

             }
             return list;
         }

         public Square GetSquare(Vector2 vector)
         {
             return GetSquare(Mathf.RoundToInt(vector.x), Mathf.RoundToInt(vector.y));
         }

         public Square GetSquare(int col, int row, bool safe = false)
         {
             if (!safe)
             {
                 if (row >= fieldData.maxRows || col >= fieldData.maxCols || row < 0 || col < 0)
                     return null;
                 return squaresArray[row * fieldData.maxCols + col];
             }

             row = Mathf.Clamp(row, 0, fieldData.maxRows - 1);
             col = Mathf.Clamp(col, 0, fieldData.maxCols - 1);
             return squaresArray[row * fieldData.maxCols + col];
         }

         /// <summary>
         /// Destroy items around the square
         /// </summary>
         /// <param name="square"></param>
         /// <param name="item1"></param>
         public void DestroyItemsAround(Square square, Item item1, RoyalAves.Gameplay.ImpactBarrierSnapshot barriers = null, int radius = 1)
         {
             var cells = LevelManager.THIS.GetSquaresAroundSquare(square, barriers, radius);
             var itemsList = cells.Select(s => s.Item).Where(i => i != null).Distinct().ToArray();

             foreach (var item in itemsList)
             {
                 if (item != null)
                 {
                     if (item.Combinable || item.Explodable)
                         item.DestroyItem(true, true, item1);
                 }
             }
             cells.ForEach(i => i.DestroyBlock());

         }

         /// <summary>
         /// Get random items for win animation and boosts
         /// </summary>
         /// <param name="count">count of items</param>
         /// <returns>list of items</returns>
         public List<Item> GetRandomItems(int count)
         {
             var list = GetItems(true);

             var list2 = new List<Item>();
             while (list2.Count < Mathf.Clamp(count, 0, GetItems(true).Count()))
             {
                 if (!list.Any()) return list;
                 var newItem = list[Random.Range(0, list.Count)];
                 if (list2.IndexOf(newItem) < 0)
                 {
                     list2.Add(newItem);
                 }
             }
             return list2;
         }

         /// <summary>
         /// Get items by parameters (non-allocating version)
         /// </summary>
         /// <param name="results">List to store the results</param>
         /// <param name="onlySimple">only simple items</param>
         /// <param name="exceptItems">except items</param>
         /// <param name="nonDestroying">only items currently shouldn't be destroy</param>
         public void GetItemsNonAlloc(List<Item> results, bool onlySimple = false, Item[] exceptItems = null, bool nonDestroying = true)
         {
             if (results == null)
                 return;

             results.Clear();

             foreach (var square in squaresArray)
             {
                 if (square == null || square.Item == null)
                     continue;

                 Item item = square.Item;

                 // Check if item is in except list
                 bool isExcepted = false;
                 if (exceptItems != null)
                 {
                     for (int i = 0; i < exceptItems.Length; i++)
                     {
                         if (exceptItems[i] == item)
                         {
                             isExcepted = true;
                             break;
                         }
                     }
                 }

                 if (isExcepted)
                     continue;

                 // Check onlySimple flag
                 if (onlySimple && (item.currentType != ItemsTypes.NONE || item.NextType != ItemsTypes.NONE))
                     continue;

                 // Check nonDestroying flag
                 if (nonDestroying && item.destroying)
                     continue;

                 // Item passed all checks, add to results
                 results.Add(item);
             }
         }

         public List<Item> GetItems(bool onlySimple = false, Item[] exceptItems = null, bool nonDestroying = true)
         {
             var results = new List<Item>();
             GetItemsNonAlloc(results, onlySimple, exceptItems, nonDestroying);
             return results;
         }

         /// <summary>
         /// Get all target components associated with this field
         /// </summary>
         /// <returns>Array of TargetComponent objects linked to this field</returns>
         public TargetComponent[] GetTargetObjects()
         {
             HashSet<TargetComponent> targetComponents = new HashSet<TargetComponent>();
             var list = ComponentCache.GetAllComponentsOfType<TargetComponent>();
             foreach (var square in squaresArray)
             {
                 if (square == null) continue;

                 // Check square's component
                 var squareComponent = square.GetCachedComponent<TargetComponent>();
                 if (squareComponent != null)
                     targetComponents.Add(squareComponent);

                 // Check item's component directly in the same loop
                 if (square.Item != null)
                 {
                     var itemComponent = square.Item?.GetCachedComponent<TargetComponent>();
                     if (itemComponent != null)
                         targetComponents.Add(itemComponent);
                 }
             }

             return targetComponents.ToArray();
         }

         /// <summary>
         /// Get all bonus items like striped, package
         /// </summary>
         /// <returns></returns>
         public List<Item> GetAllExtaItems()
         {
             var list = new List<Item>();
             foreach (var square in squaresArray)
             {
                 if (square.Item != null && square.Item.currentType != ItemsTypes.NONE && square.Item.Combinable)
                 {
                     list.Add(square.Item);
                 }
             }

             return list;
         }

         /// <summary>
         /// Get squares of particular type
         /// </summary>
         /// <param name="type"></param>
         /// <returns></returns>
         public int CountSquaresByType(string type)
         {
             var squareType = (SquareTypes)Enum.Parse(typeof(SquareTypes), type.Replace("SweetSugar.Scripts.TargetScripts.",""));

             return squaresArray.WhereNotNull().SelectMany(i => i.subSquares).Count(item => item.type == squareType);
         }

         /// <summary>
         /// Get items by color
         /// </summary>
         /// <param name="color"></param>
         /// <returns></returns>
         public Item[] GetItemsByColor(int color)
         {
             return GetItems()?.Where(i => i.color == color).ToArray();
         }


         /// <summary>
         /// Get items without a neighbour
         /// </summary>
         /// <returns></returns>
         public Item[] GetLonelyItemsOrCage()
         {
             return squaresArray.Where(i => i.Item != null).Where(i => !i.GetAllNeghborsCross().Any() || !i.CanGoOut()).Select(i => i.Item).ToArray();
         }
     }
 }

