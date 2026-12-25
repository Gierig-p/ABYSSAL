using UnityEngine;

namespace Abyssal
{
    /// <summary>Quadrúpede: trote, galope, preparação do salto e mordida.</summary>
    public class DogAnimator : EnemyAnimator
    {
        public Transform chest, neck, head, jaw, tail;
        public Transform[] legUpper, legLower;   // FL, FR, BL, BR
        /// <summary>0 a 1: corpo abaixado carregando o salto.</summary>
        public float Charge { get; set; }
        public float Recover { get; set; }
        float chargeK, leapK, sleepK;

        static void Rot(Transform t, float x, float y = 0f, float z = 0f) => t.localRotation *= Quaternion.Euler(x, y, z);

        protected override void Pose(float dt)
        {
            float sp = speed01, gallop = Mathf.InverseLerp(3f, 7f, sp), move = Mathf.Clamp01(sp / 0.8f);
            phase += dt * Mathf.Lerp(5f, 17f, Mathf.InverseLerp(0.4f, 8.5f, sp)) * move;
            chargeK = MathUtil.Damp(chargeK, Charge, 16f, dt);
            leapK = MathUtil.Damp(leapK, enemy.move.Leaping ? 1f : 0f, 14f, dt);
            float breathe = Mathf.Sin(age * 5.5f + seed);

            if (enemy.move.Levitating)
            {
                float t = age * 3f + seed;
                Rot(root, Mathf.Sin(t * 0.6f) * 20f, 0f, 24f + Mathf.Sin(t * 0.5f) * 30f);
                for (int i = 0; i < 4; i++) { Rot(legUpper[i], Mathf.Sin(t * 1.9f + i * 1.7f) * 46f); Rot(legLower[i], 30f + Mathf.Sin(t * 2.3f + i) * 28f); }
                Rot(neck, -14f, Mathf.Sin(t) * 24f); Rot(jaw, 26f + Mathf.Sin(t * 4f) * 10f);
                return;
            }
            sleepK = Asleep && age < 0.5f ? 1f : MathUtil.Damp(sleepK, Asleep ? 1f : 0f, 5f, dt);
            if (sleepK > 0.01f)
            {
                // Deitado, com a cabeça no chão e respiração lenta.
                float slow = Mathf.Sin(age * 1.7f + seed), k = MathUtil.Smooth01(sleepK);
                root.localPosition = rootRest + new Vector3(0f, (-0.46f + slow * 0.008f) * k, 0f);
                Rot(root, 0f, 0f, 14f * k); Rot(chest, slow * 1.6f * k, 12f * k); Rot(neck, 50f * k, 30f * k); Rot(head, -26f * k, 10f * k, 8f * k); Rot(jaw, 4f * k); Rot(tail, 52f * k, 40f * k);
                for (int i = 0; i < 4; i++) { bool fr = i < 2; Rot(legUpper[i], (fr ? 52f : -58f) * k, 0f, (i % 2 == 0 ? -10f : 10f) * k); Rot(legLower[i], (fr ? -142f : 146f) * k); }
                return;
            }
            float bound = Mathf.Sin(phase);
            root.localPosition = rootRest + new Vector3(0f, (gallop * Mathf.Abs(bound) * 0.09f) - chargeK * 0.17f - Recover * 0.06f + breathe * 0.004f, -chargeK * 0.12f);
            Rot(root, gallop * bound * 9f - leapK * 14f + chargeK * 7f, 0f, Recover * Mathf.Sin(age * 24f) * 3f);
            Rot(chest, -gallop * bound * 15f + leapK * 10f, Mathf.Sin(age * 1.2f + seed) * 5f * (1f - move));
            Rot(neck, gallop * bound * 7f + chargeK * 18f - leapK * 14f - 6f * Aim, (Mathf.PerlinNoise(age * 1.6f, seed) - 0.5f) * 36f * (1f - gallop));
            Rot(head, 8f - chargeK * 14f, 0f, (Mathf.PerlinNoise(seed, age * 2.2f) - 0.5f) * 22f);
            float bite = AttackK < 1f ? MathUtil.Pulse(AttackK, 0f, 0.8f) : 0f;
            Rot(jaw, 9f + breathe * 4f + 34f * Mathf.Max(bite, leapK) + chargeK * 12f);
            Rot(neck, -26f * bite);
            Rot(tail, -20f - gallop * 24f, Mathf.Sin(age * 7f) * 13f);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                // Trote em diagonais; no galope os pares se juntam.
                float trot = phase + (i == 0 || i == 3 ? 0f : Mathf.PI), gal = phase + (front ? 0f : Mathf.PI * 0.9f) + (i % 2) * 0.42f;
                float p = Mathf.Lerp(trot, gal, gallop), a = Mathf.Lerp(22f, 48f, gallop) * move;
                float u = -Mathf.Sin(p) * a, l = Mathf.Max(0f, Mathf.Cos(p)) * (32f + 40f * gallop) * move;
                u = Mathf.Lerp(u, front ? -34f : 40f, chargeK); l = Mathf.Lerp(l, front ? 46f : -30f, chargeK);
                u = Mathf.Lerp(u, front ? -78f : 62f, leapK); l = Mathf.Lerp(l, front ? 20f : -14f, leapK);
                Rot(legUpper[i], u); Rot(legLower[i], front ? l : -l * 0.8f);
            }
        }
    }
}
