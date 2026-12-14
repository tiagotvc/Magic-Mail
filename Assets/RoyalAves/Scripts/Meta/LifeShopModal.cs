// Liga a modal de "mais vidas" do motor (LiveShop) ao desenho novo: usa o mesmo prefab da modal de compra de power-up
// (Resources/UI/BoostShopModal: janela roxa, faixa, figura com raios, botão verde de compra e azul de vídeo).
// A LiveShop continua mandando na regra (preço, compra, vídeo premiado, tempo da próxima vida, fechar): aqui só se
// esconde o desenho antigo e se mostra o novo, repassando os toques.
using System;
using System.Linq;
using SweetSugar.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class LifeShopModal : MonoBehaviour
    {
        /// Tamanho do coração dentro do quadro escuro, em pixels da arte da janela.
        public static float IconSize = 330f;

        BoostShopModalView view;
        Graphic[] old = new Graphic[0];
        Button oldBuy, oldVideo, oldClose;
        TMP_Text oldPrice, oldTimer;
        Vector2 buyRest;
        Sprite heart;

        // Vigia: assim que a LiveShop do motor existe na cena, a modal nova assume o desenho dela.
        sealed class Watcher : MonoBehaviour
        {
            GameObject seen;
            void Update()
            {
                var menus = SweetSugar.Scripts.System.MenuReference.THIS;
                var menu = menus != null ? menus.LiveShop : null;
                if (menu == null || menu == seen) return;
                if (Install(menu)) seen = menu;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            var go = new GameObject("Modal de mais vidas (vigia)") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        /// true = a modal nova assumiu esta LiveShop (ou já tinha assumido). false = o prefab não existe.
        public static bool Install(GameObject menu)
        {
            if (menu == null) return false;
            if (menu.GetComponent<LifeShopModal>() != null) return true;
            var prefab = Resources.Load<GameObject>(BoostShopModalView.ResourcePath);
            if (prefab == null || prefab.GetComponent<BoostShopModalView>() == null) return false;
            menu.AddComponent<LifeShopModal>().Build(prefab);
            return true;
        }

        void Build(GameObject prefab)
        {
            var baked = BakedModal.In<BoostShopModalView>(this);
            var buttons = BakedModal.Old<Button>(this, baked);
            oldBuy = buttons.FirstOrDefault(b => b.name == "BuyLife");
            oldVideo = buttons.FirstOrDefault(b => b.name == "Video");
            oldClose = buttons.FirstOrDefault(b => b.name == "Close");
            if (oldBuy != null)
                oldPrice = oldBuy.GetComponentsInChildren<TMP_Text>(true).Where(t => t.name == "Price").OrderByDescending(t => t.gameObject.activeSelf).FirstOrDefault();
            oldTimer = BakedModal.Old<TMP_Text>(this, baked).FirstOrDefault(t => t.name == "Timer");
            var heartImage = BakedModal.Old<Image>(this, baked).FirstOrDefault(i => i.sprite != null && i.sprite.name.StartsWith("heart", StringComparison.OrdinalIgnoreCase));
            heart = heartImage != null ? heartImage.sprite : null;
            // O desenho antigo some; os botões e a animação dele continuam vivos por baixo.
            old = BakedModal.Old<Graphic>(this, baked);
            HideOld();

            view = baked != null ? baked : Instantiate(prefab, transform, false).GetComponent<BoostShopModalView>();
            view.name = "LifeShopModal";
            foreach (var child in view.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = gameObject.layer;

            if (view.buy != null) view.buy.onClick.AddListener(() => { if (oldBuy != null) oldBuy.onClick.Invoke(); });
            if (view.watch != null) view.watch.onClick.AddListener(() => { if (oldVideo != null) oldVideo.onClick.Invoke(); });
            UnityEngine.Events.UnityAction closeIt = () => { if (oldClose != null) oldClose.onClick.Invoke(); else gameObject.SetActive(false); };
            if (view.dim != null) view.dim.onClick.AddListener(closeIt);
            if (view.close != null) view.close.onClick.AddListener(closeIt);
            if (view.count != null) view.count.gameObject.SetActive(false);
            if (view.buy != null) buyRest = ((RectTransform)view.buy.transform).anchoredPosition;
            Sync();
        }

        void HideOld()
        {
            foreach (var graphic in old) if (graphic != null && graphic.enabled) graphic.enabled = false;
        }

        void LateUpdate()
        {
            if (view == null) return;
            HideOld();
            Sync();
        }

        static string NextLifeText(bool pt)
        {
            var game = InitScript.Instance;
            if (game != null && InitScript.lifes >= game.CapOfLife) return pt ? "Suas vidas estão cheias" : "Your lives are full";
            var left = Mathf.Max(0f, InitScript.RestLifeTimer);
            var hours = Mathf.FloorToInt(left / 3600f);
            var minutes = Mathf.FloorToInt((left - hours * 3600f) / 60f);
            var seconds = Mathf.FloorToInt(left - hours * 3600f - minutes * 60f);
            var clock = hours > 0 ? $"{hours:00}:{minutes:00}:{seconds:00}" : $"{minutes:00}:{seconds:00}";
            return pt ? $"Faltam {clock} para a próxima vida" : $"{clock} until the next life";
        }

        void Sync()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            if (view.title != null) view.title.text = pt ? "Mais vidas!" : "More lives!";
            if (view.icon != null)
            {
                view.icon.sprite = heart;
                view.icon.enabled = heart != null;
                view.icon.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);
            }
            // quanto falta para a próxima vida, pelo relógio do jogo (o mesmo do contador do topo)
            if (view.description != null) view.description.text = NextLifeText(pt);
            if (view.price != null && oldPrice != null) view.price.text = oldPrice.text;
            if (view.buy != null && oldBuy != null) view.buy.interactable = oldBuy.interactable;

            // vídeo: um a cada 3h (LifeAdCooldown); bloqueado, o botão apaga e mostra o tempo que falta
            var left = LifeAdCooldown.Remaining;
            var locked = left > TimeSpan.Zero;
            var offered = oldVideo != null && oldVideo.gameObject.activeSelf;
            if (view.watch != null)
            {
                if (view.watch.gameObject.activeSelf != offered) view.watch.gameObject.SetActive(offered);
                view.watch.interactable = !locked && oldVideo != null && oldVideo.interactable;
            }
            // sem o botão de vídeo, o de comprar vai para o meio
            if (view.buy != null)
                ((RectTransform)view.buy.transform).anchoredPosition = offered ? buyRest : new Vector2(BoostShopModalView.PanelWidth * 0.5f, buyRest.y);
            if (view.watchLabel != null)
                view.watchLabel.text = locked ? $"{(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}" : pt ? "Assistir" : "Watch";
            var tint = locked ? new Color(0.6f, 0.6f, 0.6f, 1f) : Color.white;
            if (view.watchCenter != null) view.watchCenter.color = tint;
            if (view.watchIcon != null) view.watchIcon.color = tint;
        }
    }
}
