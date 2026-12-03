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

using SweetSugar.Scripts.System;
using UnityEngine;

namespace SweetSugar.Scripts.Level
{
    /// <summary>
    /// Loading level 
    /// </summary>
    public static class LoadingManager
    {
        public static LevelData LoadForPlay(int currentLevel)
        {
#if UNITY_EDITOR
            // Playground (Royal Aves > Playground): o tabuleiro montado à mão vem antes de tudo.
            if (RoyalAves.Gameplay.Playground.TryLoad(currentLevel, out var playground)) return playground;
            if (RoyalAves.Gameplay.PostalTapeLaboratory.TryLoad(currentLevel, out var tapes)) return tapes;
            if (RoyalAves.Gameplay.SortingSignalLaboratory.TryLoad(currentLevel, out var signals)) return signals;
            if (RoyalAves.Gameplay.InkwellLaboratory.TryLoad(currentLevel, out var inkwells)) return inkwells;
            if (RoyalAves.Gameplay.ExplosivePackageLaboratory.TryLoad(currentLevel, out var explosivePackage)) return explosivePackage;
            if (RoyalAves.Gameplay.LightBallLaboratory.TryLoad(currentLevel, out var lightBall)) return lightBall;
            if (RoyalAves.Gameplay.EnchantedStoneLaboratory.TryLoad(currentLevel, out var stones)) return stones;
            RoyalAves.Gameplay.MailbagLaboratory.ResetActive();
            if (RoyalAves.Gameplay.MailbagLaboratory.TryLoad(currentLevel, out var mailbags)) return mailbags;
            RoyalAves.Gameplay.RouteCentralLaboratory.ResetActive();
            if (RoyalAves.Gameplay.RouteCentralLaboratory.TryLoad(currentLevel, out var routeLab)) return routeLab;
            RoyalAves.Gameplay.FlyingLetterLaboratory.ResetActive();
            if (RoyalAves.Gameplay.FlyingLetterLaboratory.TryLoad(currentLevel, out var flyingLetters)) return flyingLetters;
            RoyalAves.Gameplay.FrankingMachineLaboratory.ResetActive();
            if (RoyalAves.Gameplay.FrankingMachineLaboratory.TryLoad(currentLevel, out var machineLaboratory)) return machineLaboratory;
            RoyalAves.Gameplay.MailCubbyLaboratory.ResetActive();
            RoyalAves.Gameplay.InkLaboratory.ResetActive();
            RoyalAves.Gameplay.ParcelStackLaboratory.ResetActive();
            if (RoyalAves.Gameplay.MailCubbyLaboratory.TryLoad(currentLevel, out var mailCubbyLaboratory))
                return mailCubbyLaboratory;
            if (RoyalAves.Gameplay.InkLaboratory.TryLoad(currentLevel, out var inkLaboratory))
                return inkLaboratory;
            if (RoyalAves.Gameplay.ParcelStackLaboratory.TryLoad(currentLevel, out var laboratory))
                return laboratory;
#endif
            var levelData = new LevelData(Application.isPlaying, currentLevel);
            levelData = LoadlLevel(currentLevel, "Levels/Level_").DeepCopyForPlay(currentLevel);
            levelData.LoadTargetObject();
            levelData.InitTargetObjects(true);
            return levelData;
        }

        public static LevelData LoadlLevel(int currentLevel, string path)
        {
            var levelData = ScriptableLevelManager.LoadLevel(currentLevel, path);
            levelData.CheckLayers();
            levelData.LoadTargetObject();

            return levelData;
        }


        public static int GetLastLevelNum()
        {
            return Resources.LoadAll<LevelContainer>("Levels").Length;
        }
    }
}

