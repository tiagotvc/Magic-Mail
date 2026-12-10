// Tela de álbuns (aba "Collection" do menu inferior), dentro de CanvasGlobal/Home/Content.
//
// Por enquanto é a versão "em breve" da arte de Assets/Royal Postman Art/Screens/Albuns: fundo de papel com
// estrelas, barra roxa com o título "Album" (imagem por idioma), fita rosa com cadeado + "Coming Soon!",
// o quadro da ilustração e a tarja de baixo com a chamada.
//
// - Quem liga e desliga é a HomeScreen: o campo "screen" da aba Collection aponta para este objeto, e o
//   Select() da aba faz SetActive. O objeto fica por cima do mapa, do TopHud e do Play, e embaixo do BottomBar.
// - Os dois textos têm versão em português e em inglês; o título é imagem (LocalizedImage, PT/EN).
// - Quando o álbum de verdade existir, troque o miolo (Ribbon/Frame/Footer) e mantenha fundo e barra.
//
// Montagem: menu Royal Aves > Tela de álbuns > Criar no CanvasGlobal (AlbumScreenBuilder).
using TMPro;
using UnityEngine;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Album Screen")]
    public class AlbumScreen : MonoBehaviour
    {
        public const string ObjectName = "Album";

        [Header("Fita (\"Coming Soon!\")")]
        [SerializeField] TMP_Text ribbonText;
        [SerializeField] string ribbonPt = "Em breve!";
        [SerializeField] string ribbonEn = "Coming Soon!";

        [Header("Tarja de baixo")]
        [SerializeField] TMP_Text footerText;
        [SerializeField] string footerPt = "Colecione selos e ganhe muitas recompensas!";
        [SerializeField] string footerEn = "Collect stamps and earn lots of rewards!";

        GameLanguage shownLanguage;
        bool shown;

        public bool IsOpen => gameObject.activeSelf;

        void OnEnable() => ApplyTexts();

        void Update()
        {
            if (!shown || LocalizedImage.Current != shownLanguage) ApplyTexts();
        }

#if UNITY_EDITOR
        // Mudou um texto no Inspector: mostra na hora, fora do Play também.
        void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) ApplyTexts(); };
        }
#endif

        /// Reaplica os textos no idioma atual do jogo.
        public void ApplyTexts()
        {
            shown = true;
            shownLanguage = LocalizedImage.Current;
            var pt = shownLanguage == GameLanguage.Portuguese;
            if (ribbonText != null) ribbonText.text = pt ? ribbonPt : ribbonEn;
            if (footerText != null) footerText.text = pt ? footerPt : footerEn;
        }
    }
}
