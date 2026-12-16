using UnityEngine;

namespace MagicMail.Ruby
{
    /// Visual control only. Call Activate to latch the button and Release to reset.
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class RubyCapsule : MonoBehaviour
    {
        static readonly int Press = Shader.PropertyToID("_Press");
        static readonly int Charge = Shader.PropertyToID("_Charge");
        static readonly int Seconds = Shader.PropertyToID("_Seconds");
        SpriteRenderer view;
        MaterialPropertyBlock values;
        float age;
        bool active;

        public void Activate()
        {
            active = true;
            age = 0f;
            Pose(0f, -1f);
        }

        public void Release()
        {
            active = false;
            Set(0f, 0f, -1f);
        }

        void Update()
        {
            if (!active) return;
            age += Time.deltaTime;
            Pose(age,-1f);
        }

        void OnDisable() => Release();

        public void Pose(float elapsed, float clock = -1f)
        {
            var t = Mathf.Clamp01(elapsed / .1f);
            float press = Mathf.SmoothStep(0f, 1f, t);
            if (elapsed > .1f)
                press -= .11f * Mathf.Exp(-10f*(elapsed-.1f)) * Mathf.Sin((elapsed-.1f)*37f);
            var pulse = .81f + .19f*Mathf.Cos(Mathf.Max(0f,elapsed-.1f)*18f);
            Set(Mathf.Clamp01(press), pulse*t, clock);
        }

        void Set(float press, float charge, float clock)
        {
            if (view == null) view = GetComponent<SpriteRenderer>();
            if (view == null) return;
            if (values == null) values = new MaterialPropertyBlock();
            view.GetPropertyBlock(values);
            values.SetFloat(Press,press);
            values.SetFloat(Charge,charge);
            values.SetFloat(Seconds,clock);
            view.SetPropertyBlock(values);
        }

        [ContextMenu("Teste/Pressionar")] void TestPress() { Pose(.1f); }
        [ContextMenu("Teste/Soltar")] void TestRelease() { Release(); }
    }
}
