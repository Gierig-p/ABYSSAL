using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Move as mãos em conjunto: weapon sway, inércia, balanço do passo e respiração.
    /// Também publica a projeção própria do view model para o shader (evita atravessar paredes).
    /// </summary>
    public class ViewModelRig : MonoBehaviour
    {
        public Transform right, left;
        public float viewFov = 54f;
        PlayerRig rig;
        Vector3 rightBase, leftBase;
        Vector2 sway;
        Spring3 inertia;
        Vector3 lastVel;
        float vertical, runBlend, crouchBlend;
        static readonly int VmProj = Shader.PropertyToID("_AbyssVMScale");
        static readonly int VmOn = Shader.PropertyToID("_AbyssVMOn");

        void Awake() { rig = GetComponentInParent<PlayerRig>(); rightBase = right.localPosition; leftBase = left.localPosition; }
        void OnDisable() { Shader.SetGlobalFloat(VmOn, 0f); }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            var cam = rig.cam.cam;
            float f = 1f / Mathf.Tan(viewFov * 0.5f * Mathf.Deg2Rad);
            Shader.SetGlobalVector(VmProj, new Vector4(f / cam.aspect, f, 0f, 0f));
            Shader.SetGlobalFloat(VmOn, 1f);
            if (dt <= 0f) return;

            var m = rig.motor;
            Vector2 look = rig.cam.LookDelta / Mathf.Max(dt, 0.001f);
            Vector2 target = Vector2.ClampMagnitude(look * 0.011f, 5.5f);
            sway = Vector2.Lerp(sway, target, 1f - Mathf.Exp(-13f * dt));

            Vector3 local = rig.transform.InverseTransformDirection(m.Velocity);
            Vector3 acc = local - lastVel; lastVel = local;
            inertia.Kick(new Vector3(-acc.x, -acc.y * 0.6f, -acc.z) * 0.045f);
            inertia.Update(130f, 15f, dt);
            vertical = MathUtil.Damp(vertical, m.Grounded ? 0f : Mathf.Clamp(-m.Velocity.y * 0.007f, -0.045f, 0.045f), 9f, dt);
            runBlend = MathUtil.Damp(runBlend, m.Running && m.PlanarSpeed > 5.3f ? 1f : 0f, 8f, dt);
            crouchBlend = MathUtil.Damp(crouchBlend, m.Crouching ? 1f : 0f, 8f, dt);

            float bob = rig.cam.BobAmount * (GameSettings.I.headBob ? 1f : 0.25f);
            float ph = m.StridePhase * Mathf.PI;
            Vector3 b = new Vector3(Mathf.Cos(ph) * 0.013f, -Mathf.Abs(Mathf.Sin(ph)) * 0.013f, 0f) * bob * (1f + runBlend * 0.9f);
            float breathe = Mathf.Sin(Time.time * 1.5f);
            Vector3 idle = new Vector3(Mathf.Sin(Time.time * 0.75f) * 0.0015f, breathe * 0.0028f, 0f);

            Vector3 shared = b + idle + inertia.value + new Vector3(-sway.x * 0.0038f, -sway.y * 0.0034f + vertical, 0f);
            right.localPosition = rightBase + shared + new Vector3(0f, -0.018f, -0.03f) * runBlend + new Vector3(-0.012f, 0.008f, 0f) * crouchBlend;
            right.localRotation = Quaternion.Euler(sway.y * 1.1f + inertia.value.y * 60f - vertical * 90f + runBlend * 4f, -sway.x * 1.25f, sway.x * -1.4f + inertia.value.x * 90f + crouchBlend * 4f + Mathf.Cos(ph) * bob * 1.2f);
            // A mão esquerda responde um pouco depois da direita, o que separa as duas silhuetas.
            left.localPosition = leftBase + shared * 1.15f + new Vector3(0f, Mathf.Sin(Time.time * 1.5f + 0.9f) * 0.003f, 0f) + new Vector3(0f, -0.03f, -0.02f) * runBlend;
            left.localRotation = Quaternion.Euler(sway.y * 1.3f - vertical * 70f + runBlend * 6f, -sway.x * 1.4f, sway.x * -1.1f - inertia.value.x * 80f - Mathf.Cos(ph) * bob * 1.4f);
        }

        /// <summary>
        /// Converte um ponto do view model (FOV próprio) para onde ele aparece na câmera do mundo,
        /// para que balas, fumaça e raios saiam visualmente do lugar certo.
        /// </summary>
        public Vector3 ToWorldView(Vector3 worldPoint)
        {
            Transform c = rig.cam.cam.transform;
            Vector3 l = c.InverseTransformPoint(worldPoint);
            float k = Mathf.Tan(rig.cam.cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(viewFov * 0.5f * Mathf.Deg2Rad);
            l.x *= k; l.y *= k;
            return c.TransformPoint(l);
        }
    }
}
