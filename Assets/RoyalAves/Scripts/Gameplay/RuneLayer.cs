// Runa (tipo "só power-up", 1 casa, 1 golpe): ocupa a casa sem peça embaixo. Combinação ao lado não faz nada; só power-up
// (ou booster) quebra. A letra brilha pulsando e solta fumaça mágica.
//
// A regra "só power-up" é a que o motor já aplica a quem tem o componente EnchantedStone (a antiga pedra rúnica), então o
// bloco leva os dois componentes: EnchantedStone recebe o golpe e este cuida do visual. O fogo de artifício também já
// mira nesse componente. Nada muda no motor.
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [AddComponentMenu("Royal Aves/Runa")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer), typeof(EnchantedStone))]
    public sealed class RuneLayer : MonoBehaviour
    {
        /// Tipo do bloco: 38, um valor ainda sem nome em SquareTypes (por isso o prefab se chama "38").
        public const SquareTypes BlockType = (SquareTypes)38;

        Square cell;
        Transform art;
        SpriteRenderer body, core, halo;
        SpriteRenderer[] puffs;
        readonly RuneSmoke smoke = new RuneSmoke();
        MaterialPropertyBlock light;
        Material lightMaterial, glowMaterial, plainMaterial;
        float unit, phase, flare;
        bool built, gone;

        void Start()
        {
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
            BlockerGoals.Sync();
        }

        void Build()
        {
            built = true;
            var marker = GetComponent<SpriteRenderer>();
            marker.enabled = false;      // o desenho é montado aqui, no tamanho da casa
            var field = cell.field;
            unit = field.squareWidth * Mathf.Abs(field.transform.lossyScale.x);
            phase = Random.value;        // cada runa pulsa no seu tempo
            var holder = new GameObject("Runa") { layer = gameObject.layer };
            art = holder.transform;
            art.SetParent(transform, false);
            art.position = cell.transform.position + new Vector3(0f, 0f, -0.02f);
            body = Piece("Arte", RuneArt.Whole, marker, 0);
            core = Piece("Letra acesa", RuneArt.Core, marker, 1);
            halo = Piece("Brilho", RuneArt.Halo, marker, 2);
            lightMaterial = RuneArt.LightMaterial();
            glowMaterial = RuneArt.GlowMaterial();
            core.sharedMaterial = glowMaterial;
            plainMaterial = marker.sharedMaterial;
            halo.sharedMaterial = lightMaterial;
            light = new MaterialPropertyBlock();
            SoftShadow.Under(body, body.sortingOrder - 1);
            puffs = new SpriteRenderer[28];
            for (var i = 0; i < puffs.Length; i++)
            {
                puffs[i] = Piece("Fumaça", RuneArt.SmokeSprite, marker, 3);
                puffs[i].enabled = false;
            }
            // começa já com fumaça no ar
            for (var i = 0; i < 30; i++) smoke.Tick(0.05f, RuneArt.SmokeRate);
        }

        SpriteRenderer Piece(string name, Sprite sprite, SpriteRenderer marker, int above)
        {
            var holder = new GameObject(name) { layer = gameObject.layer };
            holder.transform.SetParent(art, false);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            drawn.sharedMaterial = marker.sharedMaterial;
            drawn.sortingLayerID = marker.sortingLayerID; drawn.sortingOrder = marker.sortingOrder + above;
            Size(drawn.transform, sprite, unit * RuneArt.Fit);
            return drawn;
        }

        // largura (e altura) em unidades do mundo, qualquer que seja a escala dos pais
        static void Size(Transform at, Sprite sprite, float width, float height = -1f)
        {
            if (sprite == null) return;
            var parent = at.parent.lossyScale;
            var kx = width / Mathf.Max(0.0001f, sprite.bounds.size.x);
            var ky = height < 0f ? kx : height / Mathf.Max(0.0001f, sprite.bounds.size.y);
            at.localScale = new Vector3(kx / Mathf.Max(0.0001f, Mathf.Abs(parent.x)), ky / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
        }

        void Update()
        {
            if (cell == null || cell.field == null || gone) return;
            if (!built) Build();
            flare = Mathf.Max(0f, flare - Time.deltaTime / Mathf.Max(0.05f, RuneArt.FlareSeconds));
            var pulse = RuneArt.Pulse(Time.time, phase);
            core.GetPropertyBlock(light);
            light.SetColor("_Color", RuneArt.Glow); light.SetColor("_Hot", RuneArt.Hot);
            light.SetVector("_Glow", RuneArt.GlowValues(pulse, flare, Time.time, phase));
            core.SetPropertyBlock(light);
            halo.GetPropertyBlock(light);
            light.SetColor("_Color", RuneArt.HaloColor(pulse, flare));
            halo.SetPropertyBlock(light);

            smoke.Tick(Time.deltaTime, RuneArt.SmokeRate);
            for (var i = 0; i < puffs.Length; i++)
            {
                var drawn = puffs[i];
                drawn.enabled = i < smoke.Puffs.Count;
                if (!drawn.enabled) continue;
                var puff = smoke.Puffs[i];
                RuneSmoke.Pose(puff, out var at, out var size, out var alpha, out var turn);
                var lit = RuneSmoke.Lit(puff.kind);
                drawn.sprite = puff.kind == 2 ? RuneArt.SparkSprite : RuneArt.SmokeSprite;
                drawn.sharedMaterial = lit ? lightMaterial : plainMaterial;
                drawn.transform.position = art.position + new Vector3(at.x * unit, at.y * unit, -0.01f);
                drawn.transform.rotation = Quaternion.Euler(0f, 0f, turn);
                Size(drawn.transform, drawn.sprite, size.x * unit, size.y * unit);
                // a luz recebe a cor pelo material; a névoa, pelo próprio desenho
                var tint = RuneSmoke.Tint(puff.kind, alpha);
                drawn.color = lit ? Color.white : tint;
                drawn.GetPropertyBlock(light);
                light.SetColor("_Color", lit ? tint : Color.white);
                drawn.SetPropertyBlock(light);
            }
        }

        /// Mexeram na runa (dedo por cima): a letra acende e solta umas baforadas, sem dano.
        public void Touch()
        {
            if (gone || !built || flare > 0.2f) return;
            flare = 1f;
            for (var i = 0; i < 4; i++) smoke.Add(1.1f);
            BlockerSounds.Play(BlockerSounds.RuneTouch, 0.7f, 0.15f);
        }

        /// Chamado pelo EnchantedStone quando um power-up acerta: toca a quebra e esconde o desenho.
        public void Shatter()
        {
            if (gone) return;
            gone = true;
            BlockerSounds.Play(BlockerSounds.RuneBreak);
            if (built && cell != null) RuneBurst.Play(cell.field, body, unit);
            if (cell != null) BlockerGoals.Collect(BlockerGoals.Runes, cell.transform.position, RuneArt.Whole);
            if (art != null) art.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (lightMaterial != null) Destroy(lightMaterial);
            if (glowMaterial != null) Destroy(glowMaterial);
        }
    }
}
