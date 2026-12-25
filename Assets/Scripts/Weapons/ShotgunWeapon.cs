using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Escopeta de alavanca acionada com uma mão só: a arma gira em torno do laço
    /// da alavanca (spin-cock), ejeta o cartucho no topo do giro e fecha com um tranco.
    /// </summary>
    public class ShotgunWeapon : Weapon
    {
        public Transform spin, lever, hand, gate, ejector, shell;
        float leverT = 9f, reloadT;
        enum Phase { None, Raise, Insert, Lower }
        Phase phase;
        bool ejected, closed, needsRack, stopRequested, opened;

        public override bool Busy => base.Busy || leverT < LeverEnd;
        const float LeverStart = 0.13f, LeverEnd = 0.74f;

        public override void OnEquip() { base.OnEquip(); leverT = 9f; phase = Phase.None; shell.gameObject.SetActive(false); }

        protected override void OnFired()
        {
            leverT = 0f; ejected = closed = opened = false;
            kickPos.Kick(new Vector3(Random.Range(-0.2f, 0.2f), 0.75f, -4.4f));
            kickRot.Kick(new Vector3(-330f, Random.Range(-60f, 60f), Random.Range(-90f, 90f)));
            AudioManager.Play2D("shotgun_fire");
        }

        protected override void StartReload()
        {
            Reloading = true; phase = Phase.Raise; reloadT = 0f; stopRequested = false;
            needsRack = Mag == 0;
            nextFire = Time.time + 0.15f;
        }

        /// <summary>Atirar durante a recarga a interrompe e dispara assim que a arma volta.</summary>
        protected override bool TryInterruptReload()
        {
            if (Mag <= 0) return false;
            if (phase != Phase.Lower) { stopRequested = true; needsRack = false; phase = Phase.Lower; reloadT = 0f; shell.gameObject.SetActive(false); nextFire = Time.time + 0.16f; }
            return false;
        }

        protected override void Animate(float dt)
        {
            Vector3 off = Vector3.zero, rot = Vector3.zero;
            float angle = 0f, open = 0f, wrist = 0f;
            leverT += dt;
            if (leverT < LeverEnd + 0.2f)
            {
                float t = Mathf.InverseLerp(LeverStart, LeverEnd, leverT);
                // Giro com arranque rápido e parada seca: é isso que dá o "clack" visual.
                float s = t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2.6f) / 2f;
                angle = -360f * s;
                open = Mathf.Sin(Mathf.Clamp01(t * 1.12f) * Mathf.PI) * 62f;
                float arc = Mathf.Sin(t * Mathf.PI);
                off = new Vector3(0.05f * arc, 0.02f * arc, 0.075f * arc);
                rot = new Vector3(0f, 6f * arc, -13f * arc);
                wrist = arc;
                if (!opened && t > 0.12f) { opened = true; AudioManager.Play2D("shotgun_lever_open"); }
                if (!ejected && t > 0.36f)
                {
                    ejected = true;
                    EjectCasing(GameAssets.I.shotgunCasing, ejector.position, rig.cam.transform.right * 1.9f + Vector3.up * 2.4f + Random.insideUnitSphere * 0.4f);
                }
                if (!closed && t > 0.93f)
                {
                    closed = true;
                    AudioManager.Play2D("shotgun_lever_close");
                    kickPos.Kick(new Vector3(0f, -0.55f, 0.5f)); kickRot.Kick(new Vector3(120f, 0f, -45f));
                    rig.cam.Shake(0.07f);
                }
            }
            if (Reloading) AnimateReload(dt, ref off, ref rot);
            spin.localRotation = Quaternion.Euler(angle, 0f, 0f);
            lever.localRotation = Quaternion.Euler(-open, 0f, 0f);
            hand.localRotation = Quaternion.Euler(-26f * wrist, 0f, 10f * wrist);
            SetPose(off, rot);
        }

        void AnimateReload(float dt, ref Vector3 off, ref Vector3 rot)
        {
            reloadT += dt;
            float raise = 1f;
            switch (phase)
            {
                case Phase.Raise:
                    raise = MathUtil.Smooth01(reloadT / 0.22f);
                    if (reloadT >= 0.22f) { phase = Phase.Insert; reloadT = 0f; }
                    break;
                case Phase.Insert:
                    float k = Mathf.Clamp01(reloadT / data.reloadTime);
                    ReloadProgress = (Mag + k) / data.magazine;
                    bool show = k < 0.8f;
                    if (shell.gameObject.activeSelf != show) shell.gameObject.SetActive(show);
                    float fly = MathUtil.Smooth01(k / 0.62f), push = MathUtil.Seg(k, 0.62f, 0.8f);
                    Vector3 from = rig.leftHand.Palm.position, to = gate.position - gate.forward * 0.045f;
                    shell.position = Vector3.Lerp(from, to, fly) + rig.cam.transform.up * Mathf.Sin(fly * Mathf.PI) * 0.06f + gate.forward * (0.07f * push);
                    shell.rotation = Quaternion.Slerp(rig.leftHand.Palm.rotation, gate.rotation, fly);
                    // Executa uma única vez, no quadro em que o cartucho entra.
                    float insertAt = data.reloadTime * 0.78f;
                    if (reloadT >= insertAt && reloadT - dt < insertAt)
                    {
                        rig.inventory.LoadRounds(data.kind, 1);
                        AudioManager.Play2D("shotgun_insert");
                        kickPos.Kick(new Vector3(0f, 0.12f, 0.35f)); kickRot.Kick(new Vector3(-24f, 0f, 16f));
                    }
                    if (k >= 1f)
                    {
                        reloadT = 0f;
                        if (Mag >= data.magazine || Reserve <= 0 || stopRequested) { phase = Phase.Lower; shell.gameObject.SetActive(false); }
                    }
                    break;
                case Phase.Lower:
                    raise = 1f - MathUtil.Smooth01(reloadT / 0.16f);
                    if (reloadT >= 0.16f)
                    {
                        Reloading = false; ReloadProgress = 0f; phase = Phase.None;
                        // Arma vazia precisa levar o primeiro cartucho à câmara.
                        if (needsRack) { leverT = LeverStart; ejected = true; closed = opened = false; nextFire = Time.time + (LeverEnd - LeverStart); }
                    }
                    break;
            }
            off += new Vector3(-0.07f, 0.045f, -0.05f) * raise;
            rot += new Vector3(-16f, -16f, 38f) * raise;
        }

        public override void OnHolster() { shell.gameObject.SetActive(false); phase = Phase.None; base.OnHolster(); }
    }
}
