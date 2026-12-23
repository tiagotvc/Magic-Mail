// Brilho que passa pela borda de um card. Fica numa Image esticada sobre o card cujo sprite é só o desenho da
// moldura (card-locked-frame) e cujo material usa o shader "Royal Magic/UI/Border Shine": o shader acende uma
// banda diagonal suave que este componente faz andar da esquerda para a direita, somando luz só onde a moldura
// tem alpha. Não depende de Mask/stencil. Fora do Play nada aparece (_Pos fica fora da imagem).
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Border Shine")]
    [RequireComponent(typeof(Image))]
    public class BorderShine : MonoBehaviour
    {
        public const string ShaderName = "Royal Magic/UI/Border Shine";

        [Tooltip("Largura da banda em fração da largura da moldura.")]
        [Range(0.05f, 1f)] [SerializeField] float width = 0.22f;
        [Tooltip("Quanto tempo a banda leva para cruzar a moldura, em segundos.")]
        [Min(0.1f)] [SerializeField] float travel = 1.6f;
        [Tooltip("Pausa entre uma passada e a seguinte, em segundos.")]
        [Min(0f)] [SerializeField] float pause = 2.8f;
        [Tooltip("Inclinação: quanto a banda se desloca em x ao longo da altura (0 = vertical).")]
        [SerializeField] float tilt = 0.32f;
        [Tooltip("Força da luz. 1 já é bem visível; acima de 1.5 começa a estourar.")]
        [Range(0f, 3f)] [SerializeField] float intensity = 0.9f;
        [Tooltip("Cor da luz (levemente quente fica mais natural sobre dourado).")]
        [SerializeField] Color color = new Color(1f, 0.96f, 0.86f, 1f);

        static readonly int PosId = Shader.PropertyToID("_Pos");
        static readonly int WidthId = Shader.PropertyToID("_Width");
        static readonly int TiltId = Shader.PropertyToID("_Tilt");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int RectId = Shader.PropertyToID("_Rect");

        Image image;
        Material shared;
        Material instance;
        float time;

        void OnEnable()
        {
            image = GetComponent<Image>();
            shared = image.material;
            if (shared == null || shared.shader == null || shared.shader.name != ShaderName)
            {
                var shader = Shader.Find(ShaderName);
                if (shader == null) { enabled = false; return; }
                shared = new Material(shader);
            }
            instance = new Material(shared) { hideFlags = HideFlags.HideAndDontSave };
            image.material = instance;
            time = 0f;
            Apply();
        }

        void OnDisable()
        {
            if (image != null && instance != null)
            {
                image.material = shared != null && shared.shader != null && shared.shader.name == ShaderName ? shared : null;
                Destroy(instance);
            }
            instance = null;
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;
            var cycle = travel + pause;
            if (time >= cycle) time -= cycle;
            Apply();
        }

        void Apply()
        {
            if (instance == null) return;
            var rt = (RectTransform)transform;
            var r = rt.rect;
            instance.SetVector(RectId, new Vector4(r.xMin, r.yMin, r.width, r.height));
            instance.SetFloat(WidthId, width);
            instance.SetFloat(TiltId, tilt);
            instance.SetFloat(IntensityId, intensity);
            instance.SetColor(ColorId, color);
            // Durante a pausa a banda fica fora da imagem (nada é desenhado).
            var pos = time < travel ? time / travel : -9f;
            instance.SetFloat(PosId, pos);
        }
    }
}
