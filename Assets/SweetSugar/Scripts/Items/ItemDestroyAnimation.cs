// // Â©2015 - Present Candy Smith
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
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Effects;
using UnityEngine;

namespace SweetSugar.Scripts.Items
{
    /// <summary>
    /// Package destroy animation helper
    /// </summary>
    public class ItemDestroyAnimation : MonoBehaviour
    {
        // Alcance da explosão, em casas para cada lado a partir da bomba: 2 = área de 5x5, 3 = área de 7x7.
        // Duas bombas juntas só alcançam mais longe; quem limpa o tabuleiro inteiro é talismã + talismã.
        public const int BlastRadius = 2;
        public const int DoubleBlastRadius = 3;
        public const float ImpactPause = .28f;
        bool started;
        DynamiteFuseEffect fuse;
        BombPress press;
        static AudioClip clickSound;
        static bool clickSoundLoaded;
        // Bomba sozinha: cresce um pouco, a tampa clica nesta fração do tempo e ela incha acesa até estourar.
        const float SingleAnticipation = .3f, ClickAt = .38f;
        // Duas bombas: quanto o desenho pulsa durante a carga (fração do tamanho) e a velocidade do pulso (radianos por segundo).
        const float DoublePulse = .09f, DoublePulseSpeed = 38f;
        // Duas bombas: fração da carga em que a tampa clica.
        const float DoubleClickAt = .55f;
        SpriteRenderer mainVisual, incomingVisual;
        Vector3 mainScale, incomingScale, incomingPosition, mainPosition;
        int mainOrder, incomingOrder, mainLayer, incomingLayer;
        Item primary, absorbed;
        static AudioClip explosionSound;
#if UNITY_EDITOR
        public static event global::System.Action<Square,int,bool> BlastApplied;
#endif
        public void DestroyPackage(Item source) => Begin(source,null);
        public void DestroyCombined(Item source,Item other) => Begin(source,other);
        void Begin(Item source,Item other)
        {
            if(started || source==null || source.square==null)return;
            started=true;primary=source;absorbed=other;
            primary.destroying=true;if(absorbed!=null)absorbed.destroying=true;
            if(GetComponent<GameBlocker>()==null)gameObject.AddComponent<GameBlocker>();
            RoyalAves.Effects.PowerUpArrivalMotion.Stop(primary);RoyalAves.Effects.PowerUpArrivalMotion.Stop(absorbed);
            StartCoroutine(Sequence());
        }
        // Guarda a pose dos desenhos e acende o pavio (depois da junção, quando houver duas bombas).
        void Prepare(float anticipation)
        {
            mainVisual=primary.GetSpriteRenderer();mainScale=mainVisual.transform.localScale;mainOrder=mainVisual.sortingOrder;mainLayer=mainVisual.sortingLayerID;
            mainPosition=mainVisual.transform.position;
            mainVisual.sortingLayerName=PowerUpEffectOrder.SortingLayer;mainVisual.sortingOrder=PowerUpEffectOrder.Value+8;
            if(primary.anim!=null)primary.anim.enabled=false;
            if(absorbed!=null)
            {
                incomingVisual=absorbed.GetSpriteRenderer();incomingScale=incomingVisual.transform.localScale;
                incomingPosition=incomingVisual.transform.position;incomingOrder=incomingVisual.sortingOrder;incomingLayer=incomingVisual.sortingLayerID;
                incomingVisual.sortingOrder=PowerUpEffectOrder.Value+7;
                if(absorbed.anim!=null)absorbed.anim.enabled=false;
            }
            // (o pavio queimando era da arte antiga, a dinamite; o barril novo arma com o clique da tampa)
            press=BombPress.Begin(mainVisual);
            if(absorbed==null)PowerUpVfx.PlayBombArm(mainVisual.transform,anticipation,ClickAt);
        }
        IEnumerator Sequence()
        {
            var manager=LevelManager.THIS;var data=manager.levelData;var cell=primary.square;
            bool combined=absorbed!=null;
            // Duas bombas: as duas se unem no meio, a bomba unida cresce acesa e explode (sem giro no eixo).
            if(manager==null || manager.levelData!=data || cell==null || primary==null)yield break;
            var presence=RoyalAves.Effects.PowerUpVfx.Presence;
            float anticipation=combined ? presence.doubleChargeSeconds : SingleAnticipation;
            bool clicked=false;
            // Duas bombas: primeiro o giro da junção (as duas dentro do vento, em cima da casa da primeira)...
            if(combined)
            {
                yield return PowerUpMerge.Play(primary,absorbed);
                if(manager==null || manager.levelData!=data || cell==null || primary==null)yield break;
            }
            Prepare(anticipation);
            // ...e sobra uma bomba só, que cresce pulsando, clica a tampa e explode
            if(combined && incomingVisual!=null)
            {
                incomingVisual.enabled=false;
                RoyalAves.Effects.PowerUpVfx.PlayDoubleBombCharge(mainVisual.transform,mainVisual.transform,anticipation);
            }
            for(float time=0;time<anticipation;time+=Time.deltaTime)
            {
                if(manager==null || manager.levelData!=data || cell==null)yield break;
                float t=Mathf.Clamp01(time/anticipation);
                if(combined)
                {
                    // As duas vão para o meio e viram uma só; ela cresce (acesa pelo efeito) e treme no fim da carga.
                    float grow=Mathf.Clamp01(t/DoubleClickAt);
                    float scale=Mathf.Lerp(1,presence.doubleChargeScale,1-Mathf.Pow(1-grow,3));
                    scale*=1+DoublePulse*Mathf.Sin(time*DoublePulseSpeed)*Mathf.Clamp01(t/.2f);   // a bomba pulsa enquanto carrega
                    float click=Mathf.Clamp01((t-DoubleClickAt)/(1-DoubleClickAt));
                    float squeeze=Mathf.Sin(Mathf.PI*Mathf.Clamp01(click/.5f))*.12f;      // o barril acusa o estalo
                    var shake=Vector3.right*(presence.doubleShake*cell.field.squareWidth*t*t*Mathf.Sin(time*75f));
                    mainVisual.transform.position=mainPosition+shake;
                    mainVisual.transform.localScale=Vector3.Scale(mainScale,new Vector3(scale*(1+squeeze),scale*(1-squeeze),1));
                    if(press!=null)press.Set(click);
                    if(!clicked && t>=DoubleClickAt)
                    {
                        clicked=true;
                        SoundBase.Instance?.PlayOneShot(RoyalAves.Audio.GameSounds.BombClick);
                    }
                }
                else
                {
                    RoyalAves.Effects.TntBox.StepUse(mainVisual,time,anticipation,Time.deltaTime);      // caixa TNT: gira cada vez mais rápido até explodir
                    float grow=1-Mathf.Pow(1-Mathf.Clamp01(t/ClickAt),3);
                    float click=Mathf.Clamp01((t-ClickAt)/(1-ClickAt));
                    float swell=Mathf.Clamp01((t-.68f)/.32f);
                    float scale=1+.16f*grow+.16f*swell*swell;
                    float squash=.1f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(click/.5f));
                    mainVisual.transform.localScale=Vector3.Scale(mainScale,new Vector3(scale*(1+squash),scale*(1-squash),1));
                    if(press!=null)press.Set(click);
                    if(!clicked && t>=ClickAt)
                    {
                        clicked=true;
                        SoundBase.Instance?.PlayOneShot(RoyalAves.Audio.GameSounds.BombClick);
                    }
                }
                yield return null;
            }
            if(manager==null || manager.levelData!=data || cell==null)yield break;
            int radius=combined?DoubleBlastRadius:BlastRadius;
            var barriers=RoyalAves.Gameplay.ImpactBarrierSnapshot.Capture(cell.field);
            var blastAt=cell.transform.position;
            // (a explosão dupla nasce na casa da bomba que ficou: o giro já trouxe a outra para cima dela)
            var blast=DynamiteBlastEffect.Play(blastAt,cell.field.squareWidth,radius,combined);
            if(explosionSound==null)explosionSound=Resources.Load<AudioClip>("Audio/explosao-som");
            SoundBase.Instance?.PlayLimitSound(explosionSound);
            if(press!=null){press.End();press=null;}
            RoyalAves.Effects.TntBox.EndUse(mainVisual);
            primary.HideSprites(true);if(absorbed!=null)absorbed.HideSprites(true);
#if UNITY_EDITOR
            BlastApplied?.Invoke(cell,radius,combined);
#endif
            if(fuse!=null)Destroy(fuse.gameObject);
            var affected=manager.GetSquaresAroundSquare(cell,barriers,radius);
            if(affected.Any(square=>square.type==SquareTypes.JellyBlock))
                manager.levelData.GetTargetObject().CheckSquares(affected.ToArray());
            if(combined)
            {
                // Snapshot before activation: secondary specials may change the board.
                var items=affected.Select(s=>s.Item).Where(i=>i!=null && i!=primary && i!=absorbed).Distinct().ToArray();
                foreach(var item in items)
                    if(item!=null && (item.Combinable || item.Explodable))item.DestroyItem(true,true,primary);
                foreach(var square in affected)if(square!=null)square.DestroyBlock();
            }
            else cell.field.DestroyItemsAround(cell,primary,barriers,radius);
            if(absorbed!=null)manager.levelData.GetTargetObject().CheckItems(new[]{primary,absorbed});
            yield return new WaitForSeconds(ImpactPause);
            while(blast!=null && blast.IsEmphasizing)yield return null;
            if(manager==null || manager.levelData!=data)yield break;
            if(absorbed!=null)absorbed.DestroyBehaviour();
            primary.DestroyBehaviour();
        }
        void OnDisable()
        {
            if(mainVisual!=null){RoyalAves.Effects.TntBox.EndUse(mainVisual);mainVisual.transform.position=mainPosition;mainVisual.transform.localScale=mainScale;mainVisual.sortingOrder=mainOrder;mainVisual.sortingLayerID=mainLayer;}
            if(incomingVisual!=null)
            {
                incomingVisual.transform.localScale=incomingScale;incomingVisual.transform.position=incomingPosition;
                incomingVisual.sortingOrder=incomingOrder;incomingVisual.sortingLayerID=incomingLayer;
            }
            if(fuse!=null)Destroy(fuse.gameObject);
            if(press!=null){press.End();press=null;}
            started=false;primary=absorbed=null;mainVisual=incomingVisual=null;
        }
    }
}
