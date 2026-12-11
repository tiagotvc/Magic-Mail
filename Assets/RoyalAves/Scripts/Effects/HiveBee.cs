// Abelha da colmeia: o corpo e as duas asas são artes separadas, montadas como na arte de referência: a asa de trás sai
// por trás da cabeça e a da frente fica POR CIMA das listras, com a raiz encostada na cabeça. Cada asa bate em volta da
// própria raiz (gira um pouco e encurta, como quem bate para perto e longe da gente). A janela Royal Magic/Blockers monta
// a abelha com as mesmas medidas (HiveBee.Rig).
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Abelha da colmeia")]
    public sealed class HiveBee : MonoBehaviour
    {
        /// Medidas da montagem, em fração de cada arte (x para a direita, y para cima) e em graus (anti-horário).
        public static class Rig
        {
            /// Onde cada asa prende, em fração da arte do corpo.
            public static Vector2 BackAnchor = new Vector2(0.546f, 0.517f), FrontAnchor = new Vector2(0.383f, 0.589f);
            /// A raiz (onde prende) de cada asa, na arte dela.
            public static Vector2 BackTip = new Vector2(0.8653f, 0.0091f), FrontTip = new Vector2(0.991f, 0.1934f);
            /// Giro de cada asa em repouso, tamanho das asas e a direção do comprimento de cada uma na arte (da raiz para o lóbulo).
            public static float BackTurn = 0f, FrontTurn = 0f, WingSize = 0.95f, BackAxis = 121.5f, FrontAxis = 156.6f;
            /// Batida: vezes por segundo, giro (graus) e o quanto a asa encurta (0 = nada).
            public static float FlapHz = 10f, FlapAngle = 12f, FlapShorten = 0.22f;
            /// Transparência das asas.
            public static float WingAlpha = 0.9f;

            /// Pose da batida no tempo "time": giro (graus), comprimento e largura da asa (1 = como na arte).
            public static void Flap(float time, float phase, out float angle, out float length, out float width)
            {
                var turn = (time * FlapHz + phase) * Mathf.PI * 2f;
                angle = Mathf.Sin(turn) * FlapAngle;
                var folded = 0.5f + 0.5f * Mathf.Cos(turn);
                length = 1f - FlapShorten * folded;
                width = 1f - FlapShorten * 0.35f * folded;
            }
        }

        Transform backSwing, backFold, frontSwing, frontFold;
        SpriteRenderer body, back, front;
        float clock;

        /// Largura do corpo no mundo, em unidades do pai (ver Create).
        public float Width { get; private set; }

        /// Cria a abelha em "parent". width = largura do corpo no mundo; order = ordem de desenho do corpo (uma asa logo atrás, a outra logo à frente).
        public static HiveBee Create(Transform parent, Sprite bodyArt, Sprite backWing, Sprite frontWing, float width, int layer, string sortingLayer, int order)
        {
            if (bodyArt == null) return null;
            var holder = new GameObject("Abelha") { layer = layer };
            holder.transform.SetParent(parent, true);
            holder.transform.localScale = Vector3.one;
            var world = holder.transform.lossyScale;
            var k = width / Mathf.Max(0.0001f, bodyArt.bounds.size.x);
            var bee = holder.AddComponent<HiveBee>();
            bee.Width = width;
            // "Montagem" guarda a escala da arte; a raiz fica livre para quem anima (tamanho 1 = abelha inteira)
            var rig = new GameObject("Montagem") { layer = layer }.transform;
            rig.SetParent(holder.transform, false);
            rig.localScale = new Vector3(k / Mathf.Max(0.0001f, Mathf.Abs(world.x)), k / Mathf.Max(0.0001f, Mathf.Abs(world.y)), 1f);
            bee.back = Wing(rig, "Asa de trás", backWing, Rig.BackTip, Rig.BackAxis, Local(bodyArt, Rig.BackAnchor), layer, sortingLayer, order - 1, out bee.backSwing, out bee.backFold);
            bee.front = Wing(rig, "Asa da frente", frontWing, Rig.FrontTip, Rig.FrontAxis, Local(bodyArt, Rig.FrontAnchor), layer, sortingLayer, order + 1, out bee.frontSwing, out bee.frontFold);
            var drawn = new GameObject("Corpo") { layer = layer };
            drawn.transform.SetParent(rig, false);
            bee.body = drawn.AddComponent<SpriteRenderer>();
            bee.body.sprite = bodyArt; bee.body.sortingLayerName = sortingLayer; bee.body.sortingOrder = order;
            bee.Pose();
            return bee;
        }

        // Asa: gira em volta da ponta (swing), fecha na largura dela (fold, alinhado ao comprimento da asa) e a arte
        // fica deslocada para a ponta cair no pivô.
        static SpriteRenderer Wing(Transform rig, string label, Sprite art, Vector2 tip, float axis, Vector3 anchor, int layer, string sortingLayer, int order,
            out Transform swing, out Transform fold)
        {
            swing = new GameObject(label) { layer = layer }.transform;
            swing.SetParent(rig, false); swing.localPosition = anchor;
            swing.localScale = new Vector3(Rig.WingSize, Rig.WingSize, 1f);
            fold = new GameObject("Fecha") { layer = layer }.transform;
            fold.SetParent(swing, false);
            var drawn = new GameObject("Arte") { layer = layer };
            drawn.transform.SetParent(fold, false);
            drawn.transform.localRotation = Quaternion.Euler(0f, 0f, -axis);
            var view = drawn.AddComponent<SpriteRenderer>();
            view.sprite = art; view.sortingLayerName = sortingLayer; view.sortingOrder = order;
            view.color = new Color(1f, 1f, 1f, Rig.WingAlpha);
            if (art != null) drawn.transform.localPosition = Quaternion.Euler(0f, 0f, -axis) * -Local(art, tip);
            return view;
        }

        static Vector3 Local(Sprite sprite, Vector2 point) => new Vector3(
            (point.x * sprite.rect.width - sprite.pivot.x) / sprite.pixelsPerUnit,
            (point.y * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit);

        void Update()
        {
            clock += Time.deltaTime;
            Pose();
        }

        void Pose()
        {
            Rig.Flap(clock, 0f, out var angle, out var length, out var width);
            Set(frontSwing, frontFold, Rig.FrontTurn + angle, Rig.FrontAxis, length, width);
            Rig.Flap(clock, 0.12f, out angle, out length, out width);
            Set(backSwing, backFold, Rig.BackTurn + angle * 0.8f, Rig.BackAxis, length, width);
        }

        static void Set(Transform swing, Transform fold, float turn, float axis, float length, float width)
        {
            if (swing == null) return;
            swing.localRotation = Quaternion.Euler(0f, 0f, turn + axis);
            fold.localScale = new Vector3(length, width, 1f);
        }

        /// Posa as asas num instante da batida (para desenhar fora do Play).
        public void PoseAt(float time) { clock = time; Pose(); }

        /// Transparência da abelha inteira (0 a 1).
        public void Fade(float alpha)
        {
            if (body != null) body.color = new Color(1f, 1f, 1f, alpha);
            if (back != null) back.color = new Color(1f, 1f, 1f, alpha * Rig.WingAlpha);
            if (front != null) front.color = new Color(1f, 1f, 1f, alpha * Rig.WingAlpha);
        }

        /// Ordem de desenho do corpo (uma asa logo atrás, a outra logo à frente), na camada dada.
        public void Order(string sortingLayer, int order)
        {
            if (body != null) { body.sortingLayerName = sortingLayer; body.sortingOrder = order; }
            if (back != null) { back.sortingLayerName = sortingLayer; back.sortingOrder = order - 1; }
            if (front != null) { front.sortingLayerName = sortingLayer; front.sortingOrder = order + 1; }
        }

        /// Olha para a esquerda (a arte olha para a direita).
        public void Face(bool left)
        {
            var scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (left ? -1f : 1f);
            transform.localScale = scale;
        }
    }
}
