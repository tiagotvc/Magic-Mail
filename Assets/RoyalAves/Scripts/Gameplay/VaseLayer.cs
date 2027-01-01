// Bússola (no código ainda "Vase", nome de quando era um vaso; tipo "em camadas", 1 casa, 2 golpes): ocupa a casa sem peça embaixo. O primeiro golpe (combinação numa casa
// vizinha ou power-up) RACHA a bússola; o segundo QUEBRA: a própria arte rachada se parte (aro em pedaços, vidro em
// cacos), o ponteiro salta girando e despenca, e a casa fica livre. Mexer nela (dedo passando por cima) faz balançar.
//
// Como o golpe é percebido (igual ao Arbusto, sem mexer no motor): a camada é "não destrutível" para o motor não aplicar
// a remoção genérica dele, e o vaso observa o marcador de golpe da casa (Square.destroyIteration).
using System.Collections;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [AddComponentMenu("Royal Aves/Bússola")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class VaseLayer : MonoBehaviour
    {
        /// Tipo do bloco. Provisório: vale 26, um valor ainda sem nome em SquareTypes (22 folhagem, 23 slime, 24 arbusto,
        /// 25 bambu). Por isso o prefab se chama "26" (o motor carrega o bloco pelo nome do tipo).
        public const SquareTypes BlockType = (SquareTypes)26;
        /// Golpes para remover: o primeiro racha, o segundo quebra.
        public const int Hits = 2;
        /// Altura do vaso em relação à casa, e o quanto ele desce do centro (fração da casa).
        public static float Fit = 0.88f, Drop = 0f;
        /// Largura em relação à arte (1 = proporção original).
        public static float Wide = 1f;
        /// Golpe que racha: tempo do balanço (segundos), ângulo (graus) e o quanto amassa.
        public static float HitSeconds = 0.5f, HitAngle = 9f, HitSquash = 0.10f;
        /// Toque: tempo do balanço (segundos) e ângulo (graus).
        public static float TouchSeconds = 0.6f, TouchAngle = 6f;
        /// Idas e voltas do balanço.
        public static float Swings = 2.5f;
        /// Golpes mais próximos que isto contam como um só (segundos).
        public static float HitWindow = 0.08f;
        /// Farelos ao rachar e ao quebrar.
        public static int CrackCrumbs = 7, BreakCrumbs = 16;
        /// Cores dos farelos: aro rosado claro e escuro, vidro lilás e dourado do pino.
        public static readonly Color[] Ceramic =
        {
            new Color(0.93f, 0.58f, 0.54f), new Color(0.72f, 0.33f, 0.30f), new Color(0.93f, 0.90f, 1.00f), new Color(1.00f, 0.74f, 0.13f),
        };

        [Tooltip("Bússola inteira.")]
        [SerializeField] private Sprite whole;
        [Tooltip("Bússola rachada (depois do primeiro golpe). É esta arte que se parte em cacos.")]
        [SerializeField] private Sprite cracked;

        Square layer, cell;
        Transform foot;                 // pivô no pé do vaso: o balanço gira aqui
        SpriteRenderer view;
        Vector3 footScale;
        float unit, lastHit = -10f;
        int hits;
        bool marked, removed, built;
        Coroutine rock;

        public Sprite Whole { get => whole; set => whole = value; }
        public Sprite Cracked { get => cracked; set => cracked = value; }
        public int HitsTaken => hits;

        void Start()
        {
            layer = GetComponent<Square>();
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
            BlockerGoals.Sync();
        }

        void Build()
        {
            built = true;
            var marker = GetComponent<SpriteRenderer>();
            marker.enabled = false;      // quem desenha é o filho, preso pelo pé
            var field = cell.field;
            unit = field.squareWidth * Mathf.Abs(field.transform.lossyScale.x);
            var holder = new GameObject("Bussola") { layer = gameObject.layer };
            foot = holder.transform;
            foot.SetParent(transform, false);
            var own = transform.lossyScale;
            footScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(own.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(own.y)), 1f);
            foot.localScale = footScale;
            var height = unit * Fit;
            foot.position = cell.transform.position + new Vector3(0f, -height * 0.5f - unit * Drop, -0.02f);
            var drawn = new GameObject("Arte") { layer = gameObject.layer };
            drawn.transform.SetParent(foot, false);
            drawn.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            view = drawn.AddComponent<SpriteRenderer>();
            view.sharedMaterial = marker.sharedMaterial;
            view.sortingLayerID = marker.sortingLayerID; view.sortingOrder = marker.sortingOrder;
            Show(whole != null ? whole : marker.sprite);
            SoftShadow.Under(view, view.sortingOrder - 1);
        }

        // As duas artes têm o mesmo quadro: a altura da imagem ocupa a casa.
        void Show(Sprite sprite)
        {
            if (view == null || sprite == null) return;
            view.sprite = sprite;
            var k = unit * Fit / Mathf.Max(0.0001f, sprite.bounds.size.y);
            view.transform.localScale = new Vector3(k * Wide, k, 1f);
        }

        void Update()
        {
            if (cell == null || cell.field == null || removed) return;
            if (!built) Build();
            var hit = cell.destroyIteration != 0;
            // só conta quando o marcador liga, e só se o vaso é o que está no topo da casa (cobertura por cima leva antes)
            if (hit && !marked && cell.hitLayer == layer) TakeHit();
            marked = hit;
        }

        void TakeHit()
        {
            if (removed || Time.time - lastHit < HitWindow) return;
            lastHit = Time.time;
            hits++;
            if (hits >= Hits) { Break(); return; }
            Show(cracked);
            BlockerSounds.Play(BlockerSounds.VaseCrack);
            if (view != null)
                BlockerBits.Crumbs(cell.field, view.bounds.center, unit, 0.30f, CrackCrumbs, 0.8f, gameObject.layer, Ceramic, false);
            Rock(HitAngle, HitSeconds, HitSquash);
        }

        /// Mexeram no vaso (dedo por cima): balança no pé, sem dano.
        public void Touch()
        {
            if (removed || !built || rock != null) return;
            BlockerSounds.Play(BlockerSounds.VaseTouch, 0.8f, 0.15f);
            Rock(TouchAngle, TouchSeconds, 0f);
        }

        void Rock(float angle, float seconds, float squash)
        {
            if (rock != null) StopCoroutine(rock);
            rock = StartCoroutine(Rocking(angle * (Random.value < 0.5f ? -1f : 1f), seconds, squash));
        }

        /// Pose do balanço em u (0 a 1): inclinação (fração do ângulo) e amassada (fração).
        public static void RockPose(float u, out float lean, out float press)
        {
            var fade = (1f - u) * (1f - u);
            lean = Mathf.Sin(u * Mathf.PI * 2f * Swings) * fade;
            press = Mathf.Sin(Mathf.Clamp01(u * 4f) * Mathf.PI) * (1f - u);
        }

        IEnumerator Rocking(float angle, float seconds, float squash)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (foot == null) yield break;
                RockPose(t / seconds, out var lean, out var press);
                foot.localRotation = Quaternion.Euler(0f, 0f, lean * angle);
                foot.localScale = Vector3.Scale(footScale, new Vector3(1f + press * squash, 1f - press * squash, 1f));
                yield return null;
            }
            Rest();
            rock = null;
        }

        void Rest()
        {
            if (foot == null) return;
            foot.localRotation = Quaternion.identity; foot.localScale = footScale;
        }

        // Segundo golpe: cacos grandes da arte rachada, farelos e poeira; a casa fica livre na hora.
        void Break()
        {
            removed = true;
            if (rock != null) { StopCoroutine(rock); rock = null; }
            Rest();
            BlockerSounds.Play(BlockerSounds.VaseBreak);
            var field = cell.field;
            if (view != null && field != null)
            {
                var art = cracked != null ? cracked : view.sprite;
                Show(art);
                VaseShards.Burst(field, view, art, unit);
                BlockerBits.Crumbs(field, view.bounds.center, unit, 0.34f, BreakCrumbs, 1.15f, gameObject.layer, Ceramic, true);
                BreakAccent.Play(field, view.bounds.center, unit, gameObject.layer, Ceramic);
                view.enabled = false;
            }
            BlockerGoals.Collect(BlockerGoals.Vases);
            cell.CompleteLayerRemoval(layer);
        }

        void OnDisable()
        {
            // corrotina parada no meio do balanço: devolve a pose
            rock = null; Rest();
        }
    }
}
