using UnityEngine;

namespace Abyssal
{
    /// <summary>Pose de bípedes: corcunda agressiva do Deformado, mira do Atirador e postura pesada do Executor.</summary>
    public class HumanoidAnimator : EnemyAnimator
    {
        public enum Style { Brawler, Pistol, Shotgun }
        public Style style;
        public Transform spine, head, upperArmL, foreArmL, handL, upperArmR, foreArmR, handR, thighL, shinL, thighR, shinR, footL, footR, jaw;
        public Transform weapon, weaponLever, foreGrip, sac;
        float legLength, crouchK, aimK, legYaw;

        protected override void Awake()
        {
            base.Awake();
            legLength = shinL.localPosition.magnitude + footL.localPosition.magnitude;
        }

        static void Rot(Transform t, float x, float y = 0f, float z = 0f) => t.localRotation *= Quaternion.Euler(x, y, z);

        protected override void Pose(float dt)
        {
            bool air = enemy.move.Airborne;
            float sp = speed01;
            float run = Mathf.InverseLerp(2f, 6.5f, sp);
            float amp = Mathf.Lerp(0f, 28f, Mathf.Clamp01(sp / 1.6f)) + run * 22f;
            float stride = Mathf.Lerp(1.25f, 2.9f, Mathf.InverseLerp(0.5f, 8f, sp));
            phase += sp / stride * Mathf.PI * 2f * dt * 0.5f * (localVel.z < -0.3f ? -1f : 1f);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            crouchK = MathUtil.Damp(crouchK, Crouch && !air ? 1f : 0f, 9f, dt);
            aimK = MathUtil.Damp(aimK, Aim, 11f, dt);

            // Pernas seguem a direção do movimento; o tronco continua voltado para o alvo.
            float yaw = sp > 0.4f ? Mathf.Atan2(localVel.x, Mathf.Abs(localVel.z) + 0.01f) * Mathf.Rad2Deg * (localVel.z < -0.3f ? -1f : 1f) : 0f;
            legYaw = MathUtil.Damp(legYaw, Mathf.Clamp(yaw, -65f, 65f), 10f, dt);

            if (air) { Airborne(dt); return; }

            float knee = 44f + run * 42f;
            float ck = crouchK * 58f;
            float bobDrop = (1f - Mathf.Cos(amp * Mathf.Abs(s) * Mathf.Deg2Rad)) * legLength * 0.8f;
            float crouchDrop = (1f - Mathf.Cos(ck * Mathf.Deg2Rad)) * legLength;
            float stand = style == Style.Brawler ? 9f : 4f;
            float standDrop = (1f - Mathf.Cos(stand * Mathf.Deg2Rad)) * legLength;
            float breathe = Mathf.Sin(age * 1.9f + seed);
            root.localPosition = rootRest + new Vector3(c * 0.018f * Mathf.Clamp01(sp), -bobDrop - crouchDrop - standDrop + run * 0.05f * Mathf.Abs(c), 0f);
            Rot(root, run * 9f, legYaw, s * 2.5f * Mathf.Clamp01(sp));
            float sway = Mathf.Clamp01(sp / 0.6f);
            Rot(thighL, -s * amp - stand - ck, 0f, -3f); Rot(shinL, Mathf.Max(0f, c) * knee * sway + stand * 2f + ck * 2f);
            Rot(thighR, s * amp - stand - ck, 0f, 3f); Rot(shinR, Mathf.Max(0f, -c) * knee * sway + stand * 2f + ck * 2f);
            Rot(footL, -stand - ck + s * amp * 0.35f); Rot(footR, -stand - ck - s * amp * 0.35f);

            Vector3 aimLocal = transform.InverseTransformPoint(AimPoint) - Vector3.up * 1.4f;
            float aimPitch = -Mathf.Atan2(aimLocal.y, Mathf.Max(0.5f, aimLocal.z)) * Mathf.Rad2Deg * Mathf.Clamp01(aimK);
            float hunch = style == Style.Brawler ? 24f + run * 10f : style == Style.Shotgun ? 8f : 5f;
            Rot(spine, hunch + breathe * 1.3f + aimPitch * 0.5f + crouchK * 12f, -legYaw * 0.9f + s * 7f * sway * (1f - aimK), 0f);
            float twitch = style == Style.Brawler ? (Mathf.PerlinNoise(age * 3.2f, seed) - 0.5f) * 46f : (Mathf.PerlinNoise(age * 0.8f, seed) - 0.5f) * 16f * (1f - aimK);
            Rot(head, -hunch * 0.85f - run * 9f + aimPitch * 0.5f, twitch * 0.7f, twitch * 0.5f);
            if (jaw != null) Rot(jaw, 6f + breathe * 3f + (AttackK < 1f ? 24f : 0f) + (enemy.Stunned ? 20f : 0f));

            if (sac != null)
            {
                // Bolsa explosiva: pulsa sempre e incha antes de estourar.
                float k = enemy.Swell, pulse = Mathf.Sin(age * (3.2f + k * 40f)) * (0.025f + k * 0.05f);
                sac.localScale = Vector3.one * (1f + pulse + k * 0.55f);
                if (k > 0f) { Rot(spine, -26f * k); Rot(head, -30f * k); Rot(upperArmL, -20f * k, 0f, -62f * k); Rot(upperArmR, -20f * k, 0f, 62f * k); return; }
            }
            if (enemy.Stunned) { ArmsLimp(); return; }
            switch (style)
            {
                case Style.Brawler: Brawler(s, run, sway); break;
                case Style.Pistol: Pistol(s, sway); break;
                case Style.Shotgun: Shotgun(); break;
            }
        }

        void ArmsLimp()
        {
            Rot(upperArmL, -22f, 0f, -24f); Rot(foreArmL, -58f); Rot(upperArmR, -22f, 0f, 24f); Rot(foreArmR, -58f);
        }

        void Airborne(float dt)
        {
            float t = age * 2.3f + seed;
            if (enemy.move.Levitating)
            {
                Rot(root, -16f + Mathf.Sin(t * 0.7f) * 12f, 0f, Mathf.Sin(t * 0.5f) * 14f);
                Rot(spine, -14f + Mathf.Sin(t) * 9f, 0f, 0f); Rot(head, -20f + Mathf.Sin(t * 1.3f) * 14f, Mathf.Sin(t * 0.9f) * 24f);
                Rot(upperArmL, -34f + Mathf.Sin(t * 1.7f) * 26f, 0f, -72f); Rot(foreArmL, -30f + Mathf.Sin(t * 2.1f) * 20f);
                Rot(upperArmR, -34f + Mathf.Cos(t * 1.6f) * 26f, 0f, 72f); Rot(foreArmR, -30f + Mathf.Cos(t * 1.9f) * 20f);
                Rot(thighL, -20f + Mathf.Sin(t * 1.5f) * 24f); Rot(shinL, 34f + Mathf.Sin(t * 1.9f) * 18f);
                Rot(thighR, -20f - Mathf.Sin(t * 1.4f) * 24f); Rot(shinR, 34f + Mathf.Cos(t * 1.8f) * 18f);
            }
        }

        void Brawler(float s, float run, float sway)
        {
            float reach = Aim * 0.7f;
            float k = AttackK;
            Rot(upperArmL, s * (22f + run * 26f) * sway - 24f - reach * 38f, 0f, -13f); Rot(foreArmL, -44f - run * 26f);
            float x = -s * (22f + run * 26f) * sway - 30f - reach * 26f, z = 14f, f = -58f - run * 14f;
            if (k < 1f)
            {
                // Antecipação lenta acima da cabeça e golpe em ~0,1 s.
                float up = MathUtil.Seg(k, 0f, 0.38f), down = MathUtil.Seg(k, 0.42f, 0.56f), back = MathUtil.Seg(k, 0.68f, 1f);
                float swing = Mathf.Lerp(Mathf.Lerp(0f, -165f, up), -28f, down);
                x = Mathf.Lerp(Mathf.Lerp(x, swing, up), x, back); f = Mathf.Lerp(Mathf.Lerp(f, Mathf.Lerp(-70f, -8f, down), up), f, back); z = Mathf.Lerp(26f, -16f, down);
                Rot(spine, Mathf.Lerp(-22f * up, 26f, down) * (1f - back), Mathf.Lerp(26f * up, -34f, down) * (1f - back));
            }
            Rot(upperArmR, x, 0f, z); Rot(foreArmR, f); Rot(handR, -30f);
        }

        void Pistol(float s, float sway)
        {
            Vector3 fwd = transform.forward, right = transform.right, up = Vector3.up;
            Rot(upperArmL, s * 24f * sway - 8f, 0f, -9f); Rot(foreArmL, -26f);
            Rot(upperArmR, -s * 20f * sway - 14f, 0f, 9f); Rot(foreArmR, -52f);
            float w = Mathf.Clamp01(aimK);
            Vector3 dir = (AimPoint - upperArmR.position).normalized;
            if (ReloadK < 1f)
            {
                Vector3 mid = spine.position + fwd * 0.34f + up * 0.24f + right * 0.05f;
                TwoBone(upperArmR, foreArmR, handR, mid, right - up * 0.6f, 1f);
                handR.rotation = Quaternion.LookRotation(up, -(fwd - right * 0.5f + up * 0.6f).normalized);
                TwoBone(upperArmL, foreArmL, handL, mid + new Vector3(0f, -0.04f - 0.05f * Mathf.Abs(Mathf.Sin(ReloadK * 16f)), 0f) - right * 0.07f, -right - up, 1f);
                return;
            }
            if (w <= 0.01f) return;
            Vector3 target = upperArmR.position + dir * 0.6f - right * 0.09f + up * (0.03f + FireKick * 0.13f) - dir * FireKick * 0.12f;
            TwoBone(upperArmR, foreArmR, handR, target, right - up * 0.7f, w);
            Vector3 aimDir = (AimPoint - handR.position).normalized + up * FireKick * 0.55f;
            handR.rotation = Quaternion.Slerp(handR.rotation, LimbTo(aimDir.normalized, up), w);
        }

        void Shotgun()
        {
            Vector3 fwd = transform.forward, right = transform.right, up = Vector3.up;
            float w = Mathf.Clamp01(aimK);
            Vector3 dir = Vector3.Slerp((fwd - right * 0.75f - up * 0.35f).normalized, (AimPoint - spine.position).normalized, w);
            // Preparação telegrafada: encolhe a arma e firma o corpo antes de atirar.
            float brace = AttackK < 1f ? MathUtil.Seg(AttackK, 0f, 0.35f) : 0f;
            Vector3 grip = spine.position + right * 0.17f + up * Mathf.Lerp(0.06f, 0.2f, w) + dir * (0.22f - 0.07f * brace - FireKick * 0.13f);
            if (ReloadK < 1f) dir = (dir + up * 0.7f - right * 0.35f).normalized;
            Rot(spine, brace * 7f - FireKick * 14f, w * 18f, 0f);
            TwoBone(upperArmR, foreArmR, handR, grip, right - up * 0.8f, 1f);
            handR.rotation = LimbTo((dir + up * FireKick * 0.6f).normalized, up);
            float lever = MathUtil.Pulse(LeverTime, 0.35f, 0.85f);
            if (weaponLever != null) weaponLever.localRotation = Quaternion.Euler(-58f * lever, 0f, 0f);
            Rot(handR, -14f * lever);
            Vector3 lh = foreGrip != null ? foreGrip.position : grip + dir * 0.36f;
            if (ReloadK < 1f) lh = Vector3.Lerp(lh, grip + dir * 0.1f - up * 0.1f, 0.5f + 0.5f * Mathf.Sin(ReloadK * 30f));
            TwoBone(upperArmL, foreArmL, handL, lh, -right - up * 0.8f, 1f);
        }

        /// <summary>Tempo desde o último disparo do Executor, para acionar a alavanca.</summary>
        public float LeverTime { get; private set; } = 99f;
        public void PlayLever() => LeverTime = 0f;
        void Update() { LeverTime += Time.deltaTime; }
    }
}
