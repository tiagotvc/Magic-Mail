// Fundo da partida para fases difíceis. Fica no mesmo objeto do "Background" do Sweet Sugar (que escolhe o fundo
// por faixa de fases) e, quando a fase aberta está marcada como Hard ou SuperHard no arquivo da fase
// (Resources/Levels/Level_N, campo difficulty), troca o sprite pelo fundo difícil. Fase normal mantém o fundo do template.
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("Royal Aves/Fundo de fase difícil")]
    public sealed class HardLevelBackground : MonoBehaviour
    {
        [Tooltip("Fundo das fases Hard.")]
        [SerializeField] private Sprite hardBackground;
        [Tooltip("Fundo das fases SuperHard. Vazio usa o mesmo das Hard.")]
        [SerializeField] private Sprite superHardBackground;

        Image image;
        Sprite normalSprite;
        int checkedLevel = -1;
        LevelDifficulty difficulty;

        void OnEnable()
        {
            image = GetComponent<Image>();
            // O fundo da partida fica nítido: o material da cena desfocava a arte (e custava caro no celular).
            image.material = null;
            checkedLevel = -1;
            normalSprite = null;
        }

        // Depois do Background do template: ele só escolhe o sprite ao ativar, então aqui só aplicamos por cima.
        void LateUpdate()
        {
            if (image == null || LevelManager.THIS == null) return;

            var level = LevelManager.THIS.currentLevel > 0 ? LevelManager.THIS.currentLevel : PlayerPrefs.GetInt("OpenLevel");
            if (level != checkedLevel)
            {
                checkedLevel = level;
                difficulty = HomeScreen.DifficultyOf(level);
            }

            // Guarda o sprite do template (o que não é nosso) para devolver quando a fase for normal.
            if (image.sprite != hardBackground && image.sprite != superHardBackground) normalSprite = image.sprite;

            var wanted = normalSprite;
            if (difficulty == LevelDifficulty.SuperHard && superHardBackground != null) wanted = superHardBackground;
            else if (difficulty != LevelDifficulty.Normal && hardBackground != null) wanted = hardBackground;
            if (wanted != null && image.sprite != wanted) image.sprite = wanted;
        }
    }
}
