// Colmeia (tipo "gerador", 1 casa): nosso primeiro gerador. Ocupa a casa sem peça embaixo e NÃO sai do tabuleiro: a cada
// golpe (combinação numa casa vizinha ou power-up) uma abelha sai pela porta e voa rápido até o objetivo, batendo as
// asas. Geradores só produzem a coleta; quem encerra é a contagem do objetivo.
// Mexer nela (dedo passando por cima): a colmeia balança como gelatina, pinga mel e uma abelhinha sai, dá uma volta em
// torno dela zumbindo (passa por trás e pela frente) e entra de novo.
//
// Como o golpe é percebido (igual ao Arbusto e ao Vaso, sem mexer no motor): a camada é "não destrutível" e a colmeia
// observa o marcador de golpe da casa (Square.destroyIteration).
using System.Collections;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [AddComponentMenu("Royal Aves/Colmeia")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class HiveLayer : MonoBehaviour
    {
        /// Tipo do bloco. Provisório: vale 27, um valor ainda sem nome em SquareTypes (22 folhagem, 23 slime, 24 arbusto,
        /// 25 bambu, 26 vaso). Por isso o prefab se chama "27" (o motor carrega o bloco pelo nome do tipo).
        public const SquareTypes BlockType = (SquareTypes)27;
        /// Altura da colmeia em relação à casa, e o quanto ela desce do centro (fração da casa).
        public static float Fit = 0.9f, Drop = 0f;
        /// A porta, em fração da arte (x para a direita, y para cima): é de onde a abelha sai.
        public static Vector2 Door = new Vector2(0.52f, 0.23f);
        /// Golpe: tempo (segundos) e o quanto a colmeia amassa como gelatina.
        public static float HitSeconds = 0.42f, HitSquash = 0.16f;
        /// Toque: tempo do balanço (segundos), o quanto amassa e o ângulo (graus).
        public static float TouchSeconds = 0.6f, TouchSquash = 0.08f, TouchAngle = 5f;
        /// Golpes mais próximos que isto contam como um só (segundos).
        public static float HitWindow = 0.08f;
        /// Abelha coletada: tamanho (largura do corpo, em casas), tempo saindo da porta e tempo do voo até o objetivo.
        public static float BeeSize = 0.72f, LeaveSeconds = 0.18f, FlySeconds = 0.75f;
        /// O voo: quanto ela recua antes de arrancar e quanto a curva abre na chegada (casas), o balanço de cima a baixo
        /// (casas, vezes por voo) e o intervalo entre os brilhinhos do rastro (segundos, 0 = sem rastro).
        public static float FlyBack = 0.9f, FlyBend = 1.4f, FlyBob = 0.07f, FlyBobs = 2f, TrailEvery = 0.035f;

        /// O voo da abelha em u (0 a 1), em casas, y para cima: sai um pouco para trás e para cima, faz a volta e arranca
        /// em curva até o objetivo, chegando mais rápido. facing = lado para onde ela vai (1 direita, -1 esquerda).
        public static Vector2 Flight(Vector2 start, Vector2 end, float facing, float u)
        {
            var e = u * u * (2.2f - 1.2f * u) * 0.75f + u * 0.25f;
            var first = start + new Vector2(-facing * FlyBack, FlyBack);
            var second = end + new Vector2(-facing * FlyBend, -FlyBend * 1.3f);
            var rest = 1f - e;
            var point = rest * rest * rest * start + 3f * rest * rest * e * first + 3f * rest * e * e * second + e * e * e * end;
            point.y += Mathf.Sin(u * Mathf.PI * 2f * FlyBobs) * FlyBob * (1f - u);
            return point;
        }
        /// Abelhinha do toque: tamanho (casas), voltas, tempo (segundos) e o tamanho da volta (largura, altura, em casas).
        public static float VisitSize = 0.34f, VisitTurns = 2f, VisitSeconds = 1.5f;
        public static Vector2 VisitOrbit = new Vector2(0.62f, 0.30f);
        /// Gotas de mel no golpe e no toque.
        public static int HitDrops = 5, TouchDrops = 2;
        static readonly Color HoneyLight = new Color(1f, 0.80f, 0.20f), HoneyDark = new Color(0.98f, 0.55f, 0.06f);

        [Tooltip("A colmeia.")]
        [SerializeField] private Sprite hive;
        [Tooltip("Abelha: corpo e as duas asas (a de trás e a da frente), artes separadas.")]
        [SerializeField] private Sprite beeBody;
        [SerializeField] private Sprite beeBackWing;
        [SerializeField] private Sprite beeFrontWing;

        Square layer, cell;
        Transform foot;                 // pivô no pé da colmeia
        SpriteRenderer view;
        Vector3 footScale;
        float unit, lastHit = -10f;
        bool marked, built, visiting;
        HiveBee visitor;
        Coroutine wobble;

        public Sprite Hive { get => hive; set => hive = value; }
        public Sprite BeeBody { get => beeBody; set => beeBody = value; }
        public Sprite BeeBackWing { get => beeBackWing; set => beeBackWing = value; }
        public Sprite BeeFrontWing { get => beeFrontWing; set => beeFrontWing = value; }
        /// Abelhas que esta colmeia já soltou.
        public int Released { get; private set; }

        void Start()
        {
            layer = GetComponent<Square>();
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
        }

        void Build()
        {
            built = true;
            var marker = GetComponent<SpriteRenderer>();
            marker.enabled = false;      // quem desenha é o filho, preso pelo pé
            var field = cell.field;
            unit = field.squareWidth * Mathf.Abs(field.transform.lossyScale.x);
            var holder = new GameObject("Colmeia") { layer = gameObject.layer };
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
            view.sprite = hive != null ? hive : marker.sprite;
            if (view.sprite != null)
            {
                var k = height / Mathf.Max(0.0001f, view.sprite.bounds.size.y);
                drawn.transform.localScale = new Vector3(k, k, 1f);
            }
            SoftShadow.Under(view, view.sortingOrder - 1);
        }

        void Update()
        {
            if (cell == null || cell.field == null) return;
            if (!built) Build();
            var hit = cell.destroyIteration != 0;
            // só conta quando o marcador liga, e só se a colmeia é o que está no topo da casa (cobertura por cima leva antes)
            if (hit && !marked && cell.GetSubSquare() == layer) TakeHit();
            marked = hit;
        }

        /// A porta, no mundo.
        Vector3 DoorPoint()
        {
            var centre = cell.transform.position + new Vector3(0f, -unit * Drop, -0.06f);
            var art = view != null ? view.sprite : null;
            float tall = unit * Fit, wide = art != null ? tall * art.bounds.size.x / Mathf.Max(0.0001f, art.bounds.size.y) : tall;
            return centre + new Vector3((Door.x - 0.5f) * wide, (Door.y - 0.5f) * tall, 0f);
        }

        void TakeHit()
        {
            if (Time.time - lastHit < HitWindow) return;
            lastHit = Time.time;
            Released++;
            BlockerSounds.Play(BlockerSounds.HiveBee);
            Wobble(HitSeconds, HitSquash, 0f);
            var field = cell.field;
            Honey(field, HitDrops, 1f);
            if (beeBody == null || field == null) return;
            // a abelha corre no tabuleiro: continua voando mesmo se a fase trocar a colmeia
            var bee = HiveBee.Create(field.transform, beeBody, beeBackWing, beeFrontWing, unit * BeeSize, gameObject.layer,
                PowerUpEffectOrder.SortingLayer, PowerUpEffectOrder.Value + 6);
            if (bee != null) field.StartCoroutine(Collect(bee, DoorPoint(), unit, beeBody));
        }

        /// Mexeram na colmeia (dedo por cima): balança, pinga mel e uma abelhinha dá uma volta.
        public void Touch()
        {
            if (!built || wobble != null) return;
            Wobble(TouchSeconds, TouchSquash, TouchAngle * (Random.value < 0.5f ? -1f : 1f));
            Honey(cell.field, TouchDrops, 0.5f);
            if (visiting || beeBody == null) return;
            BlockerSounds.Play(BlockerSounds.HiveVisit, 0.8f, 0.3f);
            var bee = HiveBee.Create(cell.field.transform, beeBody, beeBackWing, beeFrontWing, unit * VisitSize, gameObject.layer,
                view.sortingLayerName, view.sortingOrder + 3);
            if (bee != null) { visitor = bee; StartCoroutine(Visit(bee)); }
        }

        void Honey(FieldBoard field, int count, float force)
        {
            if (field == null || count <= 0) return;
            var bits = new System.Collections.Generic.List<BlockerBits.Bit>();
            var door = DoorPoint();
            for (var i = 0; i < count; i++)
            {
                var bit = BlockerBits.New(field, BlockerBits.DustSprite, Color.Lerp(HoneyDark, HoneyLight, Random.value),
                    door + (Vector3)(Random.insideUnitCircle * 0.12f * unit), gameObject.layer, 4);
                bit.speed = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(1.2f, 3.2f)) * force;
                bit.gravity = -11f; bit.life = Random.Range(0.4f, 0.7f); bit.size = Random.Range(0.09f, 0.16f); bit.aspect = 1.25f;
                bit.age = -Random.Range(0f, 0.05f);
                bits.Add(bit);
            }
            BlockerBits.Fly(field, bits, unit);
        }

        // ---- balanço de gelatina

        void Wobble(float seconds, float squash, float angle)
        {
            if (wobble != null) StopCoroutine(wobble);
            wobble = StartCoroutine(Wobbling(seconds, squash, angle));
        }

        /// Pose do balanço em u (0 a 1): amassada e inclinação, as duas de -1 a 1, morrendo no fim.
        public static void WobblePose(float u, out float press, out float lean)
        {
            var fade = (1f - u) * (1f - u);
            press = Mathf.Sin(u * Mathf.PI * 5f) * fade;
            lean = Mathf.Sin(u * Mathf.PI * 4f) * fade;
        }

        IEnumerator Wobbling(float seconds, float squash, float angle)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (foot == null) yield break;
                WobblePose(t / seconds, out var press, out var lean);
                foot.localScale = Vector3.Scale(footScale, new Vector3(1f + press * squash, 1f - press * squash, 1f));
                foot.localRotation = Quaternion.Euler(0f, 0f, lean * angle);
                yield return null;
            }
            Rest();
            wobble = null;
        }

        void Rest()
        {
            if (foot == null) return;
            foot.localRotation = Quaternion.identity; foot.localScale = footScale;
        }

        // ---- abelha coletada

        // Sai da porta crescendo e voa em curva até o objetivo; chegando, conta e some.
        static IEnumerator Collect(HiveBee bee, Vector3 door, float unit, Sprite icon)
        {
            var manager = LevelManager.THIS;
            var data = manager != null ? manager.levelData : null;
            var counter = data != null && data.TargetCounters != null
                ? data.TargetCounters.FirstOrDefault(c => c != null && c.extraObjects != null && c.extraObjects.Contains(icon)) : null;
            var gui = counter == null ? null
                : FindObjectsByType<TargetGUI>(FindObjectsSortMode.None).FirstOrDefault(g => g.subTargetContainer == counter && g.image != null);
            var end = Destination(gui, door, unit);
            var left = end.x < door.x;
            var at = bee.transform;
            at.position = door;
            bee.Face(left);
            // saindo da porta: cresce com um pulinho para a frente
            for (var t = 0f; t < LeaveSeconds; t += Time.deltaTime)
            {
                if (at == null) yield break;
                var u = t / LeaveSeconds;
                var size = Mathf.Lerp(0.2f, 1f, u * (2f - u));
                at.localScale = new Vector3((left ? -1f : 1f) * size, size, 1f);
                at.position = door + new Vector3(0f, unit * 0.18f * u, 0f);
                yield return null;
            }
            var start = door + new Vector3(0f, unit * 0.18f, 0f);
            // o lado para onde ela olha é decidido uma vez: virar no meio do voo parece um pulo
            var facing = left ? -1f : 1f;
            var goal = (Vector2)(end - start) / unit;
            var previous = Vector2.zero; var tilt = 0f; var trail = 0f;
            var field = at.parent != null ? at.parent.GetComponent<FieldBoard>() : null;
            for (var t = 0f; t < FlySeconds; t += Time.deltaTime)
            {
                if (at == null) yield break;
                var u = t / FlySeconds;
                var point = Flight(Vector2.zero, goal, facing, u);
                at.position = start + (Vector3)(point * unit);
                // inclina de leve para o rumo, sem tremer
                var going = point - previous; previous = point;
                if (going.sqrMagnitude > 0.000001f)
                {
                    var aim = Mathf.Clamp(Mathf.Atan2(going.y, Mathf.Abs(going.x) + 0.02f) * Mathf.Rad2Deg, -40f, 40f) * 0.45f;
                    tilt = Mathf.Lerp(tilt, aim, 1f - Mathf.Exp(-14f * Time.deltaTime));
                }
                at.rotation = Quaternion.Euler(0f, 0f, tilt * facing);
                var size = Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((u - 0.6f) / 0.4f));
                at.localScale = new Vector3(facing * size, size, 1f);
                bee.Fade(1f - Mathf.Clamp01((u - 0.92f) / 0.08f));
                trail += Time.deltaTime;
                if (TrailEvery > 0f && trail >= TrailEvery && field != null)
                {
                    trail = 0f;
                    var spark = BlockerBits.New(field, BlockerBits.DustSprite, Color.Lerp(HoneyLight, Color.white, Random.value * 0.6f),
                        at.position + (Vector3)(Random.insideUnitCircle * 0.1f * unit), at.gameObject.layer, 3);
                    spark.speed = Random.insideUnitCircle * 0.4f; spark.gravity = -0.8f; spark.life = Random.Range(0.22f, 0.38f);
                    spark.size = Random.Range(0.07f, 0.14f) * size;
                    BlockerBits.Fly(field, new System.Collections.Generic.List<BlockerBits.Bit> { spark }, unit);
                }
                yield return null;
            }
            if (at != null) Destroy(at.gameObject);
            BlockerSounds.Play(BlockerSounds.HiveArrive, 0.7f);
            if (gui != null) gui.PlayCollectionArrival();
            if (counter != null && manager != null && manager.levelData == data && counter.count > 0) counter.changeCount(-1);
        }

        // Onde fica o objetivo no mundo. Sem objetivo de abelha na fase, ela sobe para o painel no alto da tela.
        static Vector3 Destination(TargetGUI gui, Vector3 from, float unit)
        {
            var camera = Camera.main;
            if (camera == null) return from + Vector3.up * unit * 5f;
            var depth = Mathf.Abs(camera.transform.position.z - from.z);
            Vector3 world;
            if (gui != null)
            {
                var canvas = gui.GetComponentInParent<Canvas>();
                world = gui.image.rectTransform.TransformPoint(gui.image.rectTransform.rect.center);
                if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
                {
                    var screen = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, world);
                    world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
                }
            }
            else world = camera.ViewportToWorldPoint(new Vector3(0.5f, 0.93f, depth));
            world.z = from.z;
            return world;
        }

        // ---- abelhinha do toque

        // Sai da porta, dá voltas em torno da colmeia (por trás na metade de cima da volta, pela frente na de baixo) e
        // entra de novo.
        IEnumerator Visit(HiveBee bee)
        {
            visiting = true;
            var at = bee.transform;
            var door = DoorPoint();
            var centre = cell.transform.position + new Vector3(0f, unit * (0.05f - Drop), -0.06f);
            var way = Random.value < 0.5f ? -1f : 1f;
            for (var t = 0f; t < VisitSeconds; t += Time.deltaTime)
            {
                if (at == null) break;
                var u = t / VisitSeconds;
                // 0 = na porta; abre até a volta inteira e fecha de novo no fim
                var open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.18f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.18f));
                var angle = -Mathf.PI * 0.5f + way * u * Mathf.PI * 2f * VisitTurns;
                var orbit = centre + new Vector3(Mathf.Cos(angle) * VisitOrbit.x, Mathf.Sin(angle) * VisitOrbit.y, 0f) * unit;
                orbit.y += Mathf.Sin(u * Mathf.PI * 9f) * unit * 0.03f;
                at.position = Vector3.Lerp(door, orbit, open);
                // atrás da colmeia na metade de cima da volta
                var behind = Mathf.Sin(angle) > 0.15f && open > 0.6f;
                bee.Order(view.sortingLayerName, view.sortingOrder + (behind ? -2 : 3));
                var left = -Mathf.Sin(angle) * way < 0f;
                var size = Mathf.Lerp(0.25f, 1f, open) * (behind ? 0.88f : 1f);
                at.localScale = new Vector3((left ? -1f : 1f) * size, size, 1f);
                at.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI * 7f) * 8f);
                yield return null;
            }
            if (at != null) Destroy(at.gameObject);
            visiting = false;
        }

        void OnDisable()
        {
            // corrotinas paradas no meio: devolve a pose e tira a abelhinha do toque
            wobble = null; visiting = false; Rest();
            if (visitor != null) Destroy(visitor.gameObject);
        }
    }
}
