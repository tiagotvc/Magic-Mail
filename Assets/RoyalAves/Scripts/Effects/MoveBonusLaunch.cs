// Bônus do fim da fase: cada jogada que sobrou salta do contador de jogadas do HUD como um line cleaner, faz um arco e
// cai numa casa do tabuleiro. Quando pousa, quem chamou troca a peça pelo power-up de verdade.
// Só visual: desenha por cima do HUD (Canvas próprio) e sempre avisa que pousou, mesmo se algo falhar no voo.
using System;
using System.Collections;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI;
using SweetSugar.Scripts.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    public sealed class MoveBonusLaunch : MonoBehaviour
    {
        /// Intervalo entre um salto e o próximo (s). Com muitas jogadas sobrando ele encurta, até o mínimo, para caber em TotalSeconds.
        public static float Interval = 0.28f, MinInterval = 0.13f, TotalSeconds = 5f;
        /// Duração do salto (s), altura do arco acima do contador (em casas), voltas e quanto cresce no meio do caminho.
        public static float FlightSeconds = 0.95f, JumpHeight = 1.1f, Turns = 1f, Swell = 0.35f;
        /// Pausa com todos no tabuleiro antes de dispararem, e intervalo entre os disparos (com mínimo e total, como acima).
        public static float BeforeFire = 0.5f, FireInterval = 0.24f, MinFireInterval = 0.12f, FireTotal = 4f;
        const int Ghosts = 5;

        public static float IntervalFor(int moves) => Mathf.Clamp(TotalSeconds / Mathf.Max(1, moves), MinInterval, Interval);
        public static float FireIntervalFor(int count) => Mathf.Clamp(FireTotal / Mathf.Max(1, count), MinFireInterval, FireInterval);

        static MoveBonusLaunch current;
        RectTransform layer;
        TextMeshProUGUI counter;
        Canvas counterCanvas;
        Vector3 counterScale;
        float popAt = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { current = null; LevelManager.OnLevelLoaded -= Preload; LevelManager.OnLevelLoaded += Preload; }

        // As folhas do giro são grandes: carregadas no meio do bônus, davam um engasgo no primeiro salto.
        static void Preload()
        {
            try { CrimsonLine.Frame(true, 0.1f); CrimsonLine.Frame(false, 0.1f); RocketSplitEffect.Preload(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// Salta do contador até a casa de "target". "left" = jogadas que sobram depois deste salto. "landed" é chamado uma vez.
        public static void Fly(Item target, ItemsTypes type, int left, Action landed)
        {
            try
            {
                if (current == null)
                {
                    current = new GameObject("Bônus das jogadas").AddComponent<MoveBonusLaunch>();
                    current.Build();
                    var vfx = PowerUpVfx.Player;
                    if (vfx != null) vfx.StartCoroutine(vfx.Prewarm(Mathf.Min(1200, (left + 1) * 110), 12));
                    current.StartCoroutine(ReadColors(target.field));
                }
                current.ShowLeft(left);
                current.StartCoroutine(current.Jump(target, type == ItemsTypes.HORIZONTAL_STRIPED, landed));
            }
            catch (Exception e) { Debug.LogException(e); landed?.Invoke(); }
        }

        // A cor de cada peça é lida da placa de vídeo na primeira vez: aqui, uma peça por quadro, em vez de todas no disparo.
        static IEnumerator ReadColors(SweetSugar.Scripts.Level.FieldBoard field)
        {
            foreach (var item in field.GetItems())
            {
                if (item != null) PieceColors.Of(item);
                yield return null;
            }
        }

        /// Todos já caíram: remove a camada dos voos.
        public static void End()
        {
            if (current != null) Destroy(current.gameObject);
            current = null;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            layer = (RectTransform)transform;
            foreach (var found in FindObjectsByType<Counter_>(FindObjectsSortMode.None))
                if (found.name == "Limit" && found.isActiveAndEnabled) { counter = found.GetComponent<TextMeshProUGUI>(); break; }
            if (counter == null) return;
            counterCanvas = counter.canvas != null ? counter.canvas.rootCanvas : null;
            counterScale = counter.transform.localScale;
        }

        void ShowLeft(int left)
        {
            if (counter == null) return;
            counter.text = Mathf.Max(0, left).ToString();
            popAt = Time.time;
        }

        void LateUpdate()
        {
            if (counter == null) return;
            var u = Mathf.Clamp01((Time.time - popAt) / 0.2f);
            counter.transform.localScale = counterScale * (1f + 0.22f * Mathf.Sin(u * Mathf.PI));
        }

        void OnDestroy() { if (counter != null) counter.transform.localScale = counterScale; }

        Vector2 CounterPoint()
        {
            if (counter == null) return new Vector2(Screen.width * 0.5f, Screen.height * 0.9f);
            var at = counter.rectTransform.TransformPoint(counter.rectTransform.rect.center);
            return counterCanvas == null || counterCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? (Vector2)at
                : RectTransformUtility.WorldToScreenPoint(counterCanvas.worldCamera, at);
        }

        // Tamanho (em pixels por unidade do desenho) que o line cleaner tem parado no tabuleiro.
        static float PixelsPerUnit(Camera camera, Item target, ItemsTypes type)
        {
            var prefab = Resources.Load<GameObject>("Items/" + type);
            var view = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
            // desenho dentro do prefab (sem a escala da raiz, que o tabuleiro refaz) x escala de power-up x tabuleiro
            var inner = view != null ? Mathf.Abs(view.transform.lossyScale.x / Mathf.Max(0.0001f, Mathf.Abs(prefab.transform.localScale.x))) : 0.88f;
            var board = target.transform.parent != null ? Mathf.Abs(target.transform.parent.lossyScale.x) : 1f;
            var scale = inner * Item.BoardItemScale * Item.SpecialItemFactor * board;
            var at = target.square.transform.position;
            return Vector2.Distance(camera.WorldToScreenPoint(at), camera.WorldToScreenPoint(at + Vector3.right)) * scale;
        }

        Image Sprite(string label, Sprite sprite)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(layer, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false;
            return image;
        }

        IEnumerator Jump(Item target, bool across, Action landed)
        {
            var camera = Camera.main;
            var rest = CrimsonLine.Icon(across);
            if (camera == null || target == null || target.square == null || rest == null) { landed?.Invoke(); yield break; }
            var square = target.square.transform;
            var ppu = PixelsPerUnit(camera, target, across ? ItemsTypes.HORIZONTAL_STRIPED : ItemsTypes.VERTICAL_STRIPED);
            Vector2 size = rest.bounds.size * ppu;
            var cell = Vector2.Distance(camera.WorldToScreenPoint(square.position), camera.WorldToScreenPoint(square.position + Vector3.right * target.field.squareWidth * Mathf.Abs(target.field.transform.lossyScale.x)));

            var ghosts = new Image[Ghosts];
            for (var i = Ghosts - 1; i >= 0; i--) ghosts[i] = Sprite("Rastro", rest);
            var body = Sprite("Line cleaner", rest);
            var from = CounterPoint();
            var side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            for (var time = 0f; time < FlightSeconds; time += Time.deltaTime)
            {
                if (square == null) break;
                Vector2 to = camera.WorldToScreenPoint(square.position);
                for (var i = 0; i < Ghosts; i++)
                {
                    var late = time - (i + 1) * 0.022f;
                    Pose(ghosts[i], late, from, to, size * (1f - 0.1f * (i + 1)), cell, side, 0.3f * (1f - i / (float)Ghosts));
                }
                var frame = CrimsonLine.Frame(across, time);
                if (frame != null) body.sprite = frame;
                Pose(body, time, from, to, size, cell, side, 1f);
                yield return null;
            }
            foreach (var ghost in ghosts) Destroy(ghost.gameObject);
            Destroy(body.gameObject);
            landed?.Invoke();
        }

        // Sobe do contador, para um instante no alto e despenca na casa.
        static void Pose(Image image, float time, Vector2 from, Vector2 to, Vector2 size, float cell, float side, float alpha)
        {
            var t = Mathf.Clamp01(time / FlightSeconds);
            const float rise = 0.34f;
            var top = from.y + JumpHeight * cell;
            float y;
            if (t < rise) { var u = 1f - t / rise; y = Mathf.Lerp(top, from.y, u * u); }
            else { var u = (t - rise) / (1f - rise); y = Mathf.Lerp(top, to.y, Mathf.Pow(u, 1.5f)); }
            var x = Mathf.Lerp(from.x, to.x, Mathf.SmoothStep(0f, 1f, t));
            var grow = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(t / 0.22f)) * (1f + Swell * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)));
            var rect = image.rectTransform;
            rect.position = new Vector3(x, y, 0f);
            rect.sizeDelta = size;
            rect.localScale = new Vector3(grow, grow, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, side * 360f * Turns * (1f - Mathf.Pow(1f - t, 2f)));
            image.color = new Color(1f, 1f, 1f, time < 0f ? 0f : alpha);
        }
    }
}
