using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Visão do jogador: mira, recuo com retorno suave, head bob, respiração,
    /// tremor por trauma e queda na morte.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        public Camera cam;
        PlayerRig rig;
        float yaw, pitch;
        Vector2 recoil, recoilTarget;
        float trauma, landDip, landVel, eye, deathT, fovKick, roll, flinchRoll;
        const float MouseScale = 0.055f;

        public float Pitch => pitch;
        public float Yaw => yaw;
        /// <summary>Deslocamento de mira deste quadro, usado pelo weapon sway.</summary>
        public Vector2 LookDelta { get; private set; }
        public float BobAmount { get; private set; }

        void Awake() { rig = GetComponentInParent<PlayerRig>(); yaw = rig.transform.eulerAngles.y; eye = 1.66f; }
        void OnEnable() { GameEvents.PlayerDamaged += OnDamaged; }
        void OnDisable() { GameEvents.PlayerDamaged -= OnDamaged; }

        public void SetLook(float newYaw, float newPitch) { yaw = newYaw; pitch = newPitch; recoil = recoilTarget = Vector2.zero; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            var s = GameSettings.I;
            Vector2 look = rig.CanAct ? GameInput.LookValue * (MouseScale * s.sensitivity) : Vector2.zero;
            if (GameInput.Bot.active) { look = rig.CanAct ? GameInput.Bot.look : Vector2.zero; GameInput.Bot.look = Vector2.zero; }
            if (s.invertY) look.y = -look.y;
            LookDelta = look;
            yaw += look.x;
            // Puxar o mouse para baixo compensa primeiro o recuo acumulado.
            if (look.y < 0f && recoilTarget.y > 0f)
            {
                float take = Mathf.Min(-look.y, recoilTarget.y);
                recoilTarget.y -= take; recoil.y = Mathf.Max(0f, recoil.y - take);
                look.y += take;
            }
            pitch = Mathf.Clamp(pitch - look.y, -88f, 88f);

            recoil = Vector2.Lerp(recoil, recoilTarget, 1f - Mathf.Exp(-38f * dt));
            recoilTarget = Vector2.Lerp(recoilTarget, Vector2.zero, 1f - Mathf.Exp(-recoveryRate * dt));

            var m = rig.motor;
            eye = MathUtil.Damp(eye, m.Height - m.data.eyeOffset, 18f, dt);
            landVel += (-170f * landDip - 20f * landVel) * Mathf.Min(dt, 0.03f);
            landDip += landVel * Mathf.Min(dt, 0.03f);

            float bobTarget = m.Grounded ? Mathf.Clamp01(m.PlanarSpeed / m.data.runSpeed) : 0f;
            BobAmount = MathUtil.Damp(BobAmount, bobTarget, 8f, dt);
            Vector3 bob = Vector3.zero;
            if (s.headBob)
            {
                float ph = m.StridePhase * Mathf.PI;
                bob = new Vector3(Mathf.Cos(ph) * 0.026f, -Mathf.Abs(Mathf.Sin(ph)) * 0.042f, 0f) * BobAmount;
                bob.y += Mathf.Sin(Time.time * 1.5f) * 0.006f * (1f - BobAmount);
            }

            trauma = Mathf.Max(0f, trauma - dt * 1.9f);
            float shake = s.screenShake ? trauma * trauma : 0f;
            float t = Time.time * 27f;
            Vector3 shakeRot = new Vector3(Noise(t, 0f) * 2.6f, Noise(t, 7f) * 2.2f, Noise(t, 13f) * 3.4f) * shake;

            roll = MathUtil.Damp(roll, -m.MoveInput.x * 0.9f, 9f, dt);
            flinchRoll = MathUtil.Damp(flinchRoll, 0f, 7f, dt);
            fovKick = MathUtil.Damp(fovKick, m.Running && m.PlanarSpeed > 5.4f ? 4f : 0f, 7f, dt);
            cam.fieldOfView = HorizontalToVertical(s.fov + fovKick, cam.aspect);

            if (!rig.vitals.Alive) deathT = Mathf.Min(1f, deathT + Time.unscaledDeltaTime * 1.7f); else deathT = 0f;
            float d = MathUtil.Smooth01(deathT);

            rig.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            transform.localPosition = new Vector3(0f, Mathf.Lerp(eye + landDip, 0.24f, d), 0f) + bob;
            transform.localRotation = Quaternion.Euler(Mathf.Clamp(pitch - recoil.y, -89.5f, 89.5f), recoil.x, roll + flinchRoll + 72f * d) * Quaternion.Euler(shakeRot);
        }

        float recoveryRate = 9f;
        static float Noise(float t, float o) => Mathf.PerlinNoise(t, o) * 2f - 1f;

        /// <summary>O FOV das opções é horizontal em 16:9, como em jogos de PC.</summary>
        public static float HorizontalToVertical(float h, float aspect)
            => 2f * Mathf.Atan(Mathf.Tan(h * 0.5f * Mathf.Deg2Rad) / Mathf.Max(aspect, 1.2f)) * Mathf.Rad2Deg;

        public void AddRecoil(float up, float side, float recovery)
        {
            recoilTarget += new Vector2(Random.Range(-side, side), up * Random.Range(0.92f, 1.08f));
            recoilTarget.y = Mathf.Min(recoilTarget.y, 16f);
            recoveryRate = recovery;
        }

        public void Shake(float amount) => trauma = Mathf.Clamp01(Mathf.Max(trauma, 0f) + amount);
        public void ShakeAt(Vector3 pos, float amount, float radius)
        {
            float k = 1f - Vector3.Distance(pos, transform.position) / radius;
            if (k > 0f) Shake(amount * k);
        }
        public void Land(float air) => landVel -= Mathf.Lerp(0.5f, 1.9f, air);

        void OnDamaged(float amount, Vector3 from)
        {
            Shake(Mathf.Clamp(amount / 45f, 0.12f, 0.6f));
            float side = Vector3.Dot(rig.transform.right, (from - rig.transform.position).normalized);
            if (GameSettings.I.screenShake) flinchRoll += side * Mathf.Clamp(amount * 0.22f, 1f, 6f);
        }
    }
}
