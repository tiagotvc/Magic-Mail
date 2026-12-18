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

using System.Collections;
using System.Linq;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.System.Pool;
using SweetSugar.Scripts.System.Utils;
using UnityEngine;

namespace SweetSugar.Scripts.System
{
    public class ItemMonoBehaviour : MonoBehaviour
    {
        protected virtual void Start()
        {
        }

        public void DestroyBehaviour()
        {
            var item = GetComponent<Item>();
            if (item == null || !gameObject.activeSelf) return;
            if (item.IsMulticolorReserved) return;
            StartCoroutine(DestroyDelay(item));
        }

        public static int finishBonusCounter;

        IEnumerator DestroyDelay(Item item)
        {
            bool changeTypeFinished=false;
            if (item.NextType != ItemsTypes.NONE)
            {
                if(item.currentType != ItemsTypes.PACKAGE)
                    yield return new WaitWhile(() => item.falling);
                bool limitLegacyBonus = LevelManager.THIS.gameStatus == GameState.PreWinAnimations &&
                    !LevelManager.CampaignFlow;
                if(limitLegacyBonus)
                {
                    finishBonusCounter++;
                    if (finishBonusCounter >= 5) item.NextType = ItemsTypes.NONE;
                }
                if(!limitLegacyBonus || finishBonusCounter < 5)
                {
                    item.ChangeType((x) => { changeTypeFinished = true; });
                    yield return new WaitUntil(() => changeTypeFinished);
                }
            }

            if (LevelManager.THIS.DebugSettings.DestroyLog)
                DebugLogKeeper.Log(name + " dontDestroyOnThisMove " + item.dontDestroyOnThisMove + " dontDestroyForThisCombine " + gameObject.GetComponent<Item>()
                                       .dontDestroyForThisCombine,  DebugLogKeeper.LogType.Destroying);
            // Correio Mágico: quem chega aqui já disparou e tem que sair do tabuleiro, mesmo recém-nascido. Antes a proteção
            // de recém-nascido cancelava a saída: a bomba ficava invisível na casa, com o GameBlocker dela segurando a
            // queda do tabuleiro para sempre.
            item.dontDestroyOnThisMove = false;
            item.dontDestroyForThisCombine = false;
            if (LevelManager.THIS.DebugSettings.DestroyLog)
                DebugLogKeeper.Log(gameObject.GetObjectId() + " destroyed " + item.name + " " + item.GetObjectId(), DebugLogKeeper.LogType.Destroying);
            OnDestroyItem(item);
            ObjectPooler.Instance.PutBack(gameObject);
            yield return new WaitForSeconds(0);
        }

        private void OnDestroyItem(Item item)
        {
            item.square = null;
            item.field.squaresArray.Where(i => i.Item == item).ForEachY(i => i.Item = null);
            item.previousSquare = null;
            item.tutorialItem = false;
            item.NextType = ItemsTypes.NONE;
            if(transform.childCount>0)
            {
                item.RestoreBoardScale();
                transform.GetChild(0).transform.localPosition = Vector3.zero;
            }
        }
    }
}
