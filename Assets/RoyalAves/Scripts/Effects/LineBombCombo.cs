// Line cleaner + bomba, a preparação antes do estouro: o barril vai para o centro e se deforma como no bomba + bomba
// (estufa, pulsa, treme e tomba), com um giro de vento simples em volta; o line cleaner, de pé, orbita em volta dele
// (maior passando na frente, menor passando atrás). No fim o line cleaner é puxado para a bomba e quem chamou solta a
// explosão e as linhas de sempre. Sem brilho em raios, sem riscos de energia e sem som próprio.
// Uso: Begin(...) guarda como as duas peças estavam; Pose(t) a cada quadro (t em segundos, até Seconds); End() devolve
// tudo e apaga o que foi criado. Não decide regra de jogo.
using System;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class LineBombCombo
    {
        /// Duração da preparação (segundos). 0 = sem preparação (estoura direto, como antes).
        public static float Seconds = 0.8f;
        /// Quanto o barril cresce enquanto se deforma (1 = não cresce).
        public static float BombZoom = 1.12f;
        /// Line cleaner: tamanho em relação ao normal, voltas em torno da bomba, raio da órbita (casas) e achatamento
        /// da órbita (1 = círculo; menor = elipse deitada, que dá a profundidade).
        public static float RollScale = 0.72f, OrbitTurns = 1.75f, OrbitRadius = 1.12f, OrbitTilt = 0.34f;
        /// Profundidade da órbita: quanto o line cleaner cresce passando na frente e encolhe passando atrás.
        public static float OrbitDepth = 0.34f;
        /// Vento em volta do barril: tamanho (casas), força, giro (graus por segundo) e achatamento do círculo.
        public static float WindSize = 2.1f, WindAlpha = 0.6f, WindSpin = 820f, WindTilt = 0.5f;
        public static Color WindColor = Color.white;
        /// Parte final (0..1 do tempo) em que o line cleaner é puxado para a bomba.
        public static float PullPart = 0.16f;

        SpriteRenderer bomb, roll;
        Sprite rollSprite; Material rollMaterial;
        Vector3 bombPosition, rollPosition, rollScale; Quaternion rollRotation;
        int bombOrder, rollOrder, rollLayer, layer, front; bool bombShown, rollShown, rollIsArt;
        Vector3 centre; float cell; Func<Sprite, Material> materialFor;
        Transform root; SpriteRenderer windBack, windFront;
        bool ended; float startAngle;

        /// Bomba + power-up de linha: a órbita substitui o giro de junção comum (não tocam os dois em seguida).
        public static bool Replaces(SweetSugar.Scripts.Items.Item first, SweetSugar.Scripts.Items.Item second)
        {
            if (Seconds <= 0f || first == null || second == null) return false;
            return (first.currentType == SweetSugar.Scripts.Items.ItemsTypes.PACKAGE && Line(second)) || (second.currentType == SweetSugar.Scripts.Items.ItemsTypes.PACKAGE && Line(first));
        }

        static bool Line(SweetSugar.Scripts.Items.Item item) => item.currentType == SweetSugar.Scripts.Items.ItemsTypes.HORIZONTAL_STRIPED ||
            item.currentType == SweetSugar.Scripts.Items.ItemsTypes.VERTICAL_STRIPED || item.currentType == SweetSugar.Scripts.Items.ItemsTypes.CROSS_X;

        /// O objeto com o vento (para quem precisar apagar junto com o resto).
        public GameObject Root => root != null ? root.gameObject : null;

        /// centre: meio da casa da combinação. cell: tamanho da casa. materialFor e player: só na janela de preview.
        public static LineBombCombo Begin(SpriteRenderer bomb, SpriteRenderer roll, Vector3 centre, float cell, Func<Sprite, Material> materialFor = null, PowerUpVfxPlayer player = null)
        {
            if (bomb == null || roll == null || Seconds <= 0f) return null;
            var combo = new LineBombCombo { bomb = bomb, roll = roll, centre = centre, cell = Mathf.Max(0.01f, cell), materialFor = materialFor };
            combo.Capture(player != null ? player : PowerUpVfx.Player);
            combo.Build();
            combo.Pose(0f);
            return combo;
        }

        void Capture(PowerUpVfxPlayer player)
        {
            rollSprite = roll.sprite; rollMaterial = roll.sharedMaterial;
            bombPosition = bomb.transform.position; rollPosition = roll.transform.position;
            rollScale = roll.transform.localScale; rollRotation = roll.transform.localRotation;
            bombOrder = bomb.sortingOrder; rollOrder = roll.sortingOrder; rollLayer = roll.sortingLayerID;
            bombShown = bomb.enabled; rollShown = roll.enabled;
            // a órbita começa do lado em que o line cleaner está, para ele não pular
            startAngle = Mathf.Atan2(rollPosition.y - centre.y, rollPosition.x - centre.x);
            rollIsArt = CrimsonLine.IsArt(rollSprite);
            bomb.enabled = roll.enabled = true;
            layer = bomb.sortingLayerID; front = bombOrder;
            if (player != null)
            {
                // o barril passa a ser desenhado pela grade que estufa (a mesma do bomba + bomba), na camada dos efeitos
                layer = SortingLayer.NameToID(player.sortingLayer); front = player.MergeFrontOrder;
                player.PlayBarrelSwell(bomb.transform, Seconds, cell, BombZoom);
            }
            roll.sortingLayerID = layer;
        }

        void Build()
        {
            var holder = new GameObject("Line + bomba (vento)") { hideFlags = HideFlags.DontSave };
            root = holder.transform;
            // na janela de preview o efeito precisa morar na cena dela; no jogo fica solto, fora da peça (que some no fim)
            if (!Application.isPlaying && bomb.transform.parent != null) root.SetParent(bomb.transform.parent, false);
            root.position = new Vector3(centre.x, centre.y, bombPosition.z);
            root.rotation = Quaternion.identity;
            var parentScale = root.parent != null ? Mathf.Max(0.0001f, Mathf.Abs(root.parent.lossyScale.x)) : 1f;
            root.localScale = new Vector3(1f, Mathf.Clamp(WindTilt, 0.1f, 1f), 1f) / parentScale;      // círculo deitado
            windBack = Layer("Vento (atrás)", front - 2, 0.004f);
            windFront = Layer("Vento (frente)", front + 3, -0.004f);
        }

        SpriteRenderer Layer(string name, int order, float depth)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 0f, depth);
            var drawn = go.AddComponent<SpriteRenderer>();
            drawn.sprite = Wind;
            drawn.sharedMaterial = materialFor != null ? materialFor(Wind) : rollMaterial;
            drawn.sortingLayerID = layer; drawn.sortingOrder = order; drawn.maskInteraction = bomb.maskInteraction;
            drawn.color = Color.clear;
            return drawn;
        }

        void Show(SpriteRenderer view, Sprite sprite)
        {
            if (sprite == null || view.sprite == sprite) return;
            view.sprite = sprite;
            if (materialFor != null) view.sharedMaterial = materialFor(sprite);
        }

        /// A pose no instante t (segundos desde o começo). Depois de End() não faz nada.
        public void Pose(float t)
        {
            if (ended || bomb == null || roll == null || root == null) return;
            var seconds = Mathf.Max(0.05f, Seconds);
            var u = Mathf.Clamp01(t / seconds);
            var enter = Mathf.SmoothStep(0f, 1f, u / 0.16f);
            var pullPart = Mathf.Clamp(PullPart, 0.01f, 0.6f);
            var pull = Mathf.SmoothStep(0f, 1f, (u - (1f - pullPart)) / pullPart);

            // BOMBA: só vai para o centro; a deformação é da grade que estufa
            bomb.transform.position = Vector3.Lerp(bombPosition, new Vector3(centre.x, centre.y, bombPosition.z), enter);

            // LINE CLEANER de pé: órbita em elipse; embaixo da elipse = na frente (maior), em cima = atrás (menor)
            var angle = OrbitTurns * Mathf.PI * 2f * u * (0.6f + 0.4f * u) + startAngle;
            var radius = OrbitRadius * cell * (1f - pull);
            float side = Mathf.Cos(angle), depth = Mathf.Sin(angle);      // depth > 0 = atrás
            roll.transform.position = Vector3.Lerp(rollPosition, new Vector3(centre.x + side * radius, centre.y + depth * radius * OrbitTilt, rollPosition.z), enter);
            var near = 1f - OrbitDepth * depth;
            roll.transform.localScale = rollScale * (Mathf.Lerp(1f, RollScale, enter) * near * (1f - 0.55f * pull));
            roll.sortingOrder = depth > 0f ? front - 1 : front + 2;
            if (rollIsArt) Show(roll, CrimsonLine.Frame(false, Mathf.Repeat(t, 0.3f)));      // as tampas girando sem parar

            // VENTO: dois conjuntos de riscos curvos girando em volta do barril, um atrás e um na frente
            var size = WindSize * cell / Wind.bounds.size.x;
            var shown = WindAlpha * enter * (1f - pull);
            windBack.transform.localScale = new Vector3(size, size, 1f);
            windBack.transform.localRotation = Quaternion.Euler(0f, 0f, -t * WindSpin);
            windBack.color = With(WindColor, shown);
            windFront.transform.localScale = new Vector3(size * 0.82f, size * 0.82f, 1f);
            windFront.transform.localRotation = Quaternion.Euler(0f, 0f, -t * WindSpin * 1.25f + 150f);
            windFront.color = With(WindColor, shown * 0.55f);
        }

        static Color With(Color color, float alpha) => new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));

        /// Devolve as duas peças como estavam e apaga o vento.
        public void End()
        {
            if (ended) return;
            ended = true;
            if (bomb != null) { bomb.enabled = bombShown; bomb.transform.position = bombPosition; }
            if (roll != null)
            {
                roll.sprite = rollSprite; roll.sharedMaterial = rollMaterial; roll.sortingOrder = rollOrder; roll.sortingLayerID = rollLayer; roll.enabled = rollShown;
                roll.transform.position = rollPosition; roll.transform.localScale = rollScale; roll.transform.localRotation = rollRotation;
            }
            if (root != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(root.gameObject); else UnityEngine.Object.DestroyImmediate(root.gameObject);
                root = null;
            }
        }

        // ---- desenho (branco; a cor vem do SpriteRenderer)

        static Sprite wind;

        // Vento: três riscos curvos em raios diferentes, finos na cauda e mais cheios na frente.
        static Sprite Wind => wind != null ? wind : wind = Make(256, 256, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 1f) return 0f;
            var a = Mathf.Atan2(y, x);
            var best = 0f;
            for (var k = 0; k < 3; k++)
            {
                var along = Mathf.Repeat(a - k * 2.2f, Mathf.PI * 2f) / 1.9f;      // 0 = cauda, 1 = frente do risco
                if (along > 1f) continue;
                var thick = 0.012f + 0.04f * along;
                var across = Mathf.Clamp01(1f - Mathf.Abs(r - (0.62f + 0.14f * k)) / thick);
                best = Mathf.Max(best, Mathf.SmoothStep(0f, 1f, across) * Mathf.Sin(Mathf.PI * Mathf.Pow(along, 0.6f)));
            }
            return best;
        });

        // alpha(x, y) com x e y de -1 a 1.
        static Sprite Make(int width, int height, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[width * height];
            for (var j = 0; j < height; j++)
                for (var i = 0; i < width; i++)
                {
                    var a = Mathf.Clamp01(alpha((i + 0.5f) / width * 2f - 1f, (j + 0.5f) / height * 2f - 1f));
                    pixels[j * width + i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
