// O atlas guarda apenas o recorte do botÃ£o. O vidro continua animado durante o clique.
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class BombPress
    {
        static readonly int Press = Shader.PropertyToID("_Press");
        static readonly int Charge = Shader.PropertyToID("_Charge");
        static Material ruby;
        // o barril de madeira não leva o vidro rubi: sem material, tudo o que usa o vidro fica de fora
        public static Material RubyMaterial => TntBox.Barrel ? null : ruby != null ? ruby : ruby = Resources.Load<Material>("Boosters/RubyBomb/Ruby");

        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        SpriteRenderer main, back;

        // O prefab da bomba ainda vem com o material do vidro rubi: no barril ele sai (senão o brilho antigo fica por cima).
        static Material plain;
        static void Unbind(SpriteRenderer view)
        {
            if (view == null || view.sharedMaterial == null || view.sharedMaterial.shader == null || view.sharedMaterial.shader.name != "RoyalAves/RubyBomb") return;
            if (plain == null)
            {
                var probe = new GameObject("material padrão") { hideFlags = HideFlags.HideAndDontSave };
                plain = probe.AddComponent<SpriteRenderer>().sharedMaterial;
                if (Application.isPlaying) Object.Destroy(probe); else Object.DestroyImmediate(probe);
            }
            if (plain != null) view.sharedMaterial = plain;
            view.SetPropertyBlock(null);
        }

        public static void Bind(SpriteRenderer view)
        {
            if (TntBox.Barrel && view != null)
            {
                Unbind(view);
                var inner = view.transform.Find("Sprite");
                if (inner != null) Unbind(inner.GetComponent<SpriteRenderer>());
                return;
            }
            if (view == null || !TntBox.IsRest(view.sprite) || RubyMaterial == null) return;
            if (view.sharedMaterial != ruby) view.sharedMaterial = ruby;
            var rear = Rear(view);
            if (rear != null && rear.sharedMaterial != ruby) rear.sharedMaterial = ruby;
        }

        // O Animator do PACKAGE desenha o mesmo sprite em Sprite e Sprite/Sprite.
        static SpriteRenderer Rear(SpriteRenderer view)
        {
            var child = view.transform.Find("Sprite");
            var rear = child != null ? child.GetComponent<SpriteRenderer>() : null;
            return rear != null && rear.sprite == view.sprite ? rear : null;
        }

        public static BombPress Begin(SpriteRenderer view)
        {
            if (view == null || !TntBox.IsRest(view.sprite) || RubyMaterial == null) return null;
            Bind(view);
            var press = new BombPress { main = view, back = Rear(view) };
            press.Set(0f);
            return press;
        }

        // Chega ao fim do curso junto com o som do clique. MantÃ©m a posiÃ§Ã£o atÃ© a explosÃ£o.
        public void Set(float amount)
        {
            var t = Mathf.Clamp01(amount);
            float travel = Mathf.SmoothStep(0f, 1f, t);
            Apply(main, travel, t);
            Apply(back, travel, t);
        }

        void Apply(SpriteRenderer view, float travel, float glow)
        {
            if (view == null) return;
            view.GetPropertyBlock(block);
            block.SetFloat(Press, travel);
            block.SetFloat(Charge, glow);
            view.SetPropertyBlock(block);
        }

        public void End()
        {
            Set(0f);
            main = back = null;
        }
    }
}
