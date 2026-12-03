// Giro de um objeto 3D pré-renderizado em sprites (uma volta inteira dividida em quadros iguais).
// Guarda o ângulo e a velocidade angular e devolve o quadro da vez; não desenha nada e não conhece nenhum efeito,
// então serve para qualquer peça com quadros de giro (Light Ball, pião...).
//  - Spin: acelera ou freia até uma velocidade, com aceleração e desaceleração próprias
//  - PlayTurns: dá um número de voltas num tempo fixo, seguindo uma curva, e termina exatamente no quadro de repouso
//  - Rest: para no quadro de repouso
// Tick(dt) usa o tempo passado, então o giro não depende da taxa de quadros do aparelho.
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class SpriteTurntable
    {
        public Sprite[] sprites;
        /// Quadro em que o objeto fica parado (o da frente).
        public int restFrame;
        /// 1 = ordem dos quadros, -1 = ao contrário.
        public float direction = 1f;
        /// Graus por segundo ao quadrado, para acelerar e para frear.
        public float acceleration = 3600f, deceleration = 3600f;

        public float Angle { get; private set; }
        /// Velocidade angular atual, em graus por segundo.
        public float Velocity { get; private set; }
        public float TargetVelocity { get; private set; }
        public bool IsScripted { get; private set; }

        float scriptAge, scriptSeconds, scriptFrom, scriptTotal;
        AnimationCurve scriptCurve;

        int Count => sprites != null ? sprites.Length : 0;
        float RestAngle => Count > 0 ? restFrame * 360f / Count : 0f;

        public int Frame
        {
            get
            {
                var count = Count;
                if (count == 0) return 0;
                // meio quadro de folga: o ângulo de repouso cai no meio do quadro de repouso, não na borda dele
                return Mathf.FloorToInt(Mathf.Repeat(Angle + 180f / count, 360f) / 360f * count) % count;
            }
        }

        public Sprite Sprite => Count > 0 ? sprites[Frame] : null;

        /// Distância do quadro atual até o de repouso, em quadros (0 = de frente).
        public int FramesFromRest
        {
            get
            {
                var count = Count;
                if (count == 0) return 0;
                var away = Mathf.Abs(Frame - restFrame) % count;
                return Mathf.Min(away, count - away);
            }
        }

        /// Gira livre: vai acelerando (ou freando) até "degreesPerSecond".
        public void Spin(float degreesPerSecond)
        {
            IsScripted = false;
            TargetVelocity = Mathf.Max(0f, degreesPerSecond);
        }

        /// Dá "turns" voltas em "seconds" seguindo a curva (0..1 no tempo, 0..1 do caminho) e para no quadro de repouso.
        public void PlayTurns(int turns, float seconds, AnimationCurve curve)
        {
            IsScripted = true;
            scriptAge = 0f; scriptSeconds = Mathf.Max(0.05f, seconds); scriptCurve = curve;
            scriptFrom = Angle;
            scriptTotal = Mathf.Max(1, turns) * 360f + Mathf.Repeat(RestAngle - Angle, 360f);
        }

        /// Para na hora, no quadro de repouso.
        public void Rest()
        {
            IsScripted = false;
            Velocity = 0f; TargetVelocity = 0f;
            Angle = RestAngle;
        }

        public void Tick(float dt)
        {
            if (IsScripted)
            {
                scriptAge += dt;
                var u = Mathf.Clamp01(scriptAge / scriptSeconds);
                var path = scriptCurve != null ? Mathf.Clamp01(scriptCurve.Evaluate(u)) : u;
                var before = Angle;
                Angle = scriptFrom + scriptTotal * (u >= 1f ? 1f : path);
                Velocity = dt > 0f ? Mathf.Abs(Angle - before) / dt : 0f;
                if (u >= 1f) Rest();
                return;
            }
            var rate = TargetVelocity > Velocity ? acceleration : deceleration;
            Velocity = Mathf.MoveTowards(Velocity, TargetVelocity, rate * dt);
            Angle = Mathf.Repeat(Angle + direction * Velocity * dt, 360f);
        }
    }
}
