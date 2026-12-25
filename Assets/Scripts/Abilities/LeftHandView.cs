using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Mão esquerda mutante. Cada poder tem pose de repouso, gesto de uso e efeitos próprios,
    /// independentes da animação da arma.
    /// </summary>
    public class LeftHandView : MonoBehaviour
    {
        public Transform model, palm;
        public Transform[] fingerA, fingerB;   // polegar, indicador, médio, anelar, mínimo
        public Transform[] tips;
        public GameObject iceCrystals;
        public Renderer[] skin;
        public Light glow;
        PlayerRig rig;
        AbilityKind kind;
        float castT = 9f, switchT = 1f, denyT = 9f, useT = 9f;
        float nextArc, nextMote;
        Vector3 basePos; Quaternion baseRot;
        MaterialPropertyBlock mpb;
        readonly float[] curlA = new float[5], curlB = new float[5];
        static readonly int VeinId = Shader.PropertyToID("_EmissionColor"), FrostId = Shader.PropertyToID("_Frost");
        float frost; Color vein = Color.cyan;

        public Transform Palm => palm;

        // Curvatura dos dedos por poder (graus, base e ponta).
        static readonly float[][] RestA = {
            new[] { 12f, 16f, 24f, 30f, 34f },   // eletricidade: garra semiaberta
            new[] { 20f, 6f, 8f, 12f, 18f },     // levitação: palma aberta
            new[] { 26f, 38f, 44f, 48f, 50f } }; // gelo: dedos enrijecidos
        static readonly float[][] RestB = {
            new[] { 18f, 34f, 40f, 44f, 46f }, new[] { 12f, 12f, 14f, 18f, 24f }, new[] { 30f, 30f, 32f, 34f, 38f } };
        static readonly Vector3[] RestRot = { new Vector3(-8f, 8f, 6f), new Vector3(-24f, 10f, 48f), new Vector3(-6f, 6f, -14f) };

        void Awake()
        {
            rig = GetComponentInParent<PlayerRig>();
            mpb = new MaterialPropertyBlock();
            basePos = model.localPosition; baseRot = model.localRotation;
        }

        public void SetPower(AbilityKind k, bool instant) { if (k == kind && !instant) return; kind = k; switchT = instant ? 1f : 0f; }
        public void PlayCast() => castT = 0f;
        public void PlayDeny() { if (denyT > 0.4f) denyT = 0f; }
        public void PlayUse() => useT = 0f;

        void Update()
        {
            float dt = Time.deltaTime;
            castT += dt; denyT += dt; useT += dt;
            switchT = Mathf.Min(1f, switchT + dt / 0.35f);
            int i = (int)kind;
            var data = GameAssets.I.Ability(kind);

            // Gestos: antecipação curta, extensão rápida, retorno suave.
            float thrust = castT < 0.07f ? MathUtil.Smooth01(castT / 0.07f) : 1f - MathUtil.Seg(castT, 0.2f, 0.5f);
            if (castT > 0.5f) thrust = 0f;
            Vector3 pos = Vector3.zero, rot = RestRot[i];
            float spread = 0f, fist = 0f;
            switch (kind)
            {
                case AbilityKind.Shock:
                    pos = new Vector3(0.05f, 0.05f, 0.15f) * thrust; rot += new Vector3(-22f, 6f, -6f) * thrust; spread = thrust;
                    if (castT < 0.35f) pos += Random.insideUnitSphere * 0.004f;
                    break;
                case AbilityKind.Levitate:
                    // Movimento ascendente, com a palma voltada para cima.
                    float up = castT < 0.62f ? Mathf.Sin(Mathf.Clamp01(castT / 0.62f) * Mathf.PI) : 0f;
                    float dip = MathUtil.Pulse(castT, 0f, 0.14f);
                    pos = new Vector3(0.04f, 0.17f, 0.08f) * up + new Vector3(0f, -0.06f, 0f) * dip; rot += new Vector3(-38f, 0f, 58f) * up; fist = up * 0.35f;
                    break;
                case AbilityKind.Freeze:
                    pos = new Vector3(0.06f, 0.04f, 0.13f) * thrust; rot += new Vector3(-46f, 4f, 22f) * thrust; spread = thrust * 1.1f;
                    break;
            }
            float swap = Mathf.Sin(switchT * Mathf.PI);
            pos += new Vector3(-0.02f, -0.1f, -0.03f) * swap; rot += new Vector3(24f, 0f, 30f) * swap; fist = Mathf.Max(fist, swap);
            if (denyT < 0.3f) { rot.z += Mathf.Sin(denyT * 60f) * 7f * (1f - denyT / 0.3f); fist = 0.7f; }
            // Recarga: a mão se volta para a arma e conduz a munição pelo ar.
            bool feeding = rig.weapons.Active != null && rig.weapons.Active.Reloading && castT > 0.5f;
            feed = MathUtil.Damp(feed, feeding ? 1f : 0f, 9f, dt);
            pos += new Vector3(0.05f, 0.03f, -0.01f) * feed; rot += new Vector3(-10f, 16f, -34f) * feed; spread = Mathf.Max(spread, feed * 0.5f);
            // Uso de consumível: mão recolhe com o punho fechado.
            float use = MathUtil.Pulse(useT, 0f, 0.55f);
            pos += new Vector3(0.05f, 0.06f, -0.09f) * use; rot += new Vector3(-30f, 30f, 20f) * use; fist = Mathf.Max(fist, use);

            model.localPosition = basePos + pos;
            model.localRotation = baseRot * Quaternion.Euler(rot);
            for (int f = 0; f < 5; f++)
            {
                float wave = Mathf.Sin(Time.time * (1.2f + f * 0.17f) + f * 1.3f) * 3.5f;
                float a = Mathf.Lerp(Mathf.Lerp(RestA[i][f], -4f, Mathf.Clamp01(spread)), 78f, fist) + wave;
                float b = Mathf.Lerp(Mathf.Lerp(RestB[i][f], 6f, Mathf.Clamp01(spread)), 82f, fist) + wave;
                curlA[f] = MathUtil.Damp(curlA[f], a, 24f, dt); curlB[f] = MathUtil.Damp(curlB[f], b, 24f, dt);
                if (f == 0) { fingerA[0].localRotation = Quaternion.Euler(curlA[0] * 0.6f, -curlA[0] * 0.5f, 0f); fingerB[0].localRotation = Quaternion.Euler(curlB[0] * 0.5f, -curlB[0] * 0.5f, 0f); continue; }
                float fan = (2.5f - f) * (3f + 5f * Mathf.Clamp01(spread));
                fingerA[f].localRotation = Quaternion.Euler(curlA[f], fan, 0f);
                fingerB[f].localRotation = Quaternion.Euler(curlB[f], 0f, 0f);
            }
            UpdateFx(data, dt);
        }
        float feed;

        void UpdateFx(AbilityData data, float dt)
        {
            bool ready = rig.vitals.Mana >= data.manaCost && rig.abilities.CooldownFraction(kind) <= 0f;
            float pulse = ready ? 1f + 0.25f * Mathf.Sin(Time.time * 3f) : 0.35f;
            float cast = Mathf.Clamp01(1f - castT / 0.4f);
            vein = Color.Lerp(vein, data.color, 1f - Mathf.Exp(-9f * dt));
            frost = MathUtil.Damp(frost, kind == AbilityKind.Freeze ? 0.85f : 0f, 5f, dt);
            mpb.SetColor(VeinId, vein * (pulse * 0.6f + cast * 2.4f));
            mpb.SetFloat(FrostId, frost);
            foreach (var r in skin) r.SetPropertyBlock(mpb);
            if (iceCrystals.activeSelf != frost > 0.3f) iceCrystals.SetActive(frost > 0.3f);
            if (iceCrystals.activeSelf) iceCrystals.transform.localScale = Vector3.one * Mathf.InverseLerp(0.3f, 0.8f, frost);
            glow.color = vein; glow.intensity = (0.22f * pulse + cast * 2f) * (GameSettings.I.flashes ? 1f : 0.5f);

            Vector3 W(Transform t) => rig.viewModel.ToWorldView(t.position);
            switch (kind)
            {
                case AbilityKind.Shock when ready && Time.time > nextArc:
                    // Pequenos arcos saltam entre os dedos e sobem pelo braço.
                    nextArc = Time.time + (castT < 0.4f ? 0.03f : Random.Range(0.06f, 0.3f));
                    int a = Random.Range(0, 5), b = (a + Random.Range(1, 4)) % 5;
                    BeamFx.Lightning(W(tips[a]), Random.value < 0.35f ? W(palm) - rig.cam.transform.forward * 0.16f : W(tips[b]), data.color, 0.006f, 0.08f);
                    break;
                case AbilityKind.Levitate when ready && Time.time > nextMote:
                    nextMote = Time.time + 0.05f;
                    float ang = Time.time * 4f;
                    Vector3 c = W(palm) + rig.cam.transform.up * 0.06f;
                    Vector3 o = (rig.cam.transform.right * Mathf.Cos(ang) + rig.cam.transform.forward * Mathf.Sin(ang)) * 0.06f;
                    Vfx.Glow(c + o, rig.motor.Velocity + Vector3.up * 0.12f, 0.014f, 0.5f, Random.value < 0.5f ? data.color : data.secondaryColor);
                    break;
                case AbilityKind.Freeze when Time.time > nextMote:
                    nextMote = Time.time + 0.09f;
                    Vfx.Frost(W(tips[Random.Range(0, 5)]), rig.motor.Velocity + Vector3.down * 0.12f + Random.insideUnitSphere * 0.05f, 0.05f, 0.7f, 0.22f);
                    break;
            }
        }
    }
}
