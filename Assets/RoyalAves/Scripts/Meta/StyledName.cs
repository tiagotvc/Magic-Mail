// Nome estilizado do jogador (aba "Nome" do editar perfil): cada estilo pinta o nome com degradê de cima para baixo (ou
// arco-íris, uma cor por letra), um contorno escuro grosso e um brilho que passa por dentro das letras de tempos em tempos.
// O estilo 0 é o clássico: o texto fica como foi montado na tela.
using TMPro;
using UnityEngine;

namespace RoyalAves.Meta
{
    public static class NameStyles
    {
        public struct Style
        {
            public string pt, en;
            public Color top, bottom, outline;
            public bool rainbow;
        }

        public static readonly Style[] All =
        {
            new Style { pt = "Clássico", en = "Classic" },
            new Style { pt = "Ouro", en = "Gold", top = new Color(1f, 0.95f, 0.42f), bottom = new Color(1f, 0.58f, 0.08f), outline = new Color(0.45f, 0.2f, 0.02f) },
            new Style { pt = "Rosa", en = "Pink", top = new Color(1f, 0.88f, 0.98f), bottom = new Color(0.95f, 0.3f, 0.78f), outline = new Color(0.42f, 0.08f, 0.42f) },
            new Style { pt = "Céu", en = "Sky", top = new Color(0.62f, 1f, 1f), bottom = new Color(0.12f, 0.52f, 1f), outline = new Color(0.04f, 0.14f, 0.45f) },
            new Style { pt = "Lilás", en = "Lilac", top = new Color(0.96f, 0.84f, 1f), bottom = new Color(0.66f, 0.34f, 1f), outline = new Color(0.25f, 0.07f, 0.45f) },
            new Style { pt = "Arco-íris", en = "Rainbow", outline = new Color(0.24f, 0.05f, 0.34f), rainbow = true },
        };

        public static int Clamp(int index) => index >= 0 && index < All.Length ? index : 0;
    }

    /// Aplica um estilo de NameStyles num TMP_Text e anima o brilho. Guarda o visual original para voltar ao clássico.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class StyledName : MonoBehaviour
    {
        /// Grossura do contorno (fração do tamanho da letra) e tempo entre um brilho e outro (segundos).
        public static float OutlineWidth = 0.55f, FaceDilate = 0.3f, ShineEvery = 2.6f, ShineSeconds = 0.7f;
        /// Largura da faixa de brilho (em letras) e o quanto ela clareia.
        public static float ShineWidth = 2.2f, ShineStrength = 0.75f;

        static readonly Color[] Rainbow =
        {
            new Color(1f, 0.35f, 0.35f), new Color(1f, 0.65f, 0.2f), new Color(1f, 0.92f, 0.3f),
            new Color(0.4f, 0.9f, 0.35f), new Color(0.3f, 0.75f, 1f), new Color(0.7f, 0.45f, 1f),
        };

        TMP_Text text;
        bool saved;
        Color baseColor;
        bool baseGradient;
        VertexGradient baseGradientColors;
        Material baseMaterial, styledMaterial;
        int style;
        float phase;

        public void Apply(int index)
        {
            if (text == null) text = GetComponent<TMP_Text>();
            if (!saved)
            {
                saved = true;
                baseColor = text.color; baseGradient = text.enableVertexGradient; baseGradientColors = text.colorGradient;
                baseMaterial = text.fontSharedMaterial;
            }
            style = NameStyles.Clamp(index);
            phase = Random.value * ShineEvery;
            if (style == 0)
            {
                text.color = baseColor; text.enableVertexGradient = baseGradient; text.colorGradient = baseGradientColors;
                text.fontSharedMaterial = baseMaterial;
                text.UpdateMeshPadding();
                text.ForceMeshUpdate();
                return;
            }
            var s = NameStyles.All[style];
            text.color = Color.white;
            text.enableVertexGradient = !s.rainbow;
            if (!s.rainbow) text.colorGradient = new VertexGradient(s.top, s.top, s.bottom, s.bottom);
            if (styledMaterial == null) styledMaterial = new Material(baseMaterial) { name = baseMaterial.name + " (nome estilizado)" };
            styledMaterial.EnableKeyword("OUTLINE_ON");
            styledMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
            styledMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, FaceDilate);       // o contorno cresce para dentro também: engorda a letra
            styledMaterial.SetColor(ShaderUtilities.ID_OutlineColor, s.outline);
            if (styledMaterial.HasProperty(ShaderUtilities.ID_UnderlayColor))
                styledMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, Color.Lerp(s.outline, Color.black, 0.4f));
            // sem isto o shader corta o contorno grosso (as proporções e a margem das letras são do material original)
            ShaderUtilities.UpdateShaderRatios(styledMaterial);
            text.fontSharedMaterial = styledMaterial;
            text.UpdateMeshPadding();
            text.ForceMeshUpdate();
            Paint(0f);
        }

        void OnDestroy()
        {
            if (styledMaterial == null) return;
            if (Application.isPlaying) Destroy(styledMaterial); else DestroyImmediate(styledMaterial);
        }

        void LateUpdate() => Paint(Time.unscaledDeltaTime);

        /// Pinta o arco-íris e a faixa de brilho por cima das cores do estilo (dt = tempo que passou desde a última vez).
        public void Paint(float dt)
        {
            if (style == 0 || text == null || !text.isActiveAndEnabled) return;
            // refaz a malha (volta às cores do estilo) e pinta por cima: arco-íris e a faixa de brilho
            text.ForceMeshUpdate();
            var info = text.textInfo;
            if (info.characterCount == 0) return;
            phase += dt;
            var t = phase % ShineEvery / ShineSeconds;              // 0..1 durante o brilho, depois espera
            var band = t <= 1f ? Mathf.Lerp(-ShineWidth, info.characterCount + ShineWidth, t) : -999f;
            var rainbow = NameStyles.All[style].rainbow;
            for (var i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                var colors = info.meshInfo[ch.materialReferenceIndex].colors32;
                var glow = Mathf.Clamp01(1f - Mathf.Abs(i - band) / ShineWidth) * ShineStrength;
                for (var v = 0; v < 4; v++)
                {
                    Color c = colors[ch.vertexIndex + v];
                    if (rainbow)
                    {
                        var top = v == 1 || v == 2;
                        var baseC = Rainbow[i % Rainbow.Length];
                        c = top ? Color.Lerp(baseC, Color.white, 0.45f) : baseC;
                    }
                    // o brilho entra inclinado: mais forte no topo das letras
                    var g = glow * (v == 1 || v == 2 ? 1f : 0.55f);
                    colors[ch.vertexIndex + v] = Color.Lerp(c, Color.white, g);
                }
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }
    }
}
