using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Revólver de ação simples. Após o tiro o cão recua e gira o tambor 60°.
    /// Na recarga, o tambor abre, as cápsulas caem e os cartuchos novos flutuam
    /// da mão mutante até as câmaras, deixando a mão esquerda livre para usar poderes.
    /// </summary>
    public class RevolverWeapon : Weapon
    {
        public Transform crane, cylinder, hammer, trigger, finger, ejector;
        public Transform[] rounds;      // cartuchos visíveis no tambor
        public Transform[] floating;    // cartuchos que voam até o tambor
        float fireT = 9f, reloadT, spinExtra, spinVel;
        float cylinderAngle, cylinderTarget;
        int stage, loadCount, inserted;
        bool dry;

        public override void OnEquip() { base.OnEquip(); stage = 0; ReloadVisual(0f); SyncRounds(Mag); foreach (var f in floating) f.gameObject.SetActive(false); }

        void SyncRounds(int live) { for (int i = 0; i < rounds.Length; i++) rounds[i].gameObject.SetActive(i < live); }

        protected override void OnFired()
        {
            fireT = 0f; dry = false;
            kickPos.Kick(new Vector3(Random.Range(-0.12f, 0.12f), 0.35f, -2.3f));
            kickRot.Kick(new Vector3(-260f, Random.Range(-45f, 45f), Random.Range(-70f, 70f)));
            AudioManager.Play2D("revolver_fire");
        }

        protected override void OnDryFire() { fireT = 0f; dry = true; }

        protected override void StartReload()
        {
            Reloading = true; reloadT = 0f; stage = 0; inserted = 0;
            loadCount = Mathf.Min(data.magazine - Mag, Reserve);
            nextFire = Time.time + 0.1f;
            AudioManager.Play2D("revolver_open", 0.9f);
        }

        void ReloadVisual(float open)
        {
            crane.localRotation = Quaternion.Euler(0f, 0f, 82f * open);
        }

        protected override void Animate(float dt)
        {
            fireT += dt;
            // Cão: cai no disparo e é armado de novo logo depois, girando o tambor.
            float cock = fireT < 0.05f ? Mathf.Lerp(1f, 0f, fireT / 0.03f) : MathUtil.Seg(fireT, 0.12f, 0.24f);
            hammer.localRotation = Quaternion.Euler(-38f * cock, 0f, 0f);
            float pull = 1f - MathUtil.Seg(fireT, 0.03f, 0.14f);
            trigger.localRotation = Quaternion.Euler(18f * pull, 0f, 0f);
            finger.localRotation = Quaternion.Euler(10f * pull, 0f, 0f);
            if (fireT - dt < 0.12f && fireT >= 0.12f && !Reloading) { cylinderTarget += 60f; AudioManager.Play2D("revolver_cock", 0.4f); if (!dry) kickRot.Kick(new Vector3(26f, 0f, 14f)); }

            Vector3 off = Vector3.zero, rot = Vector3.zero;
            if (Reloading) AnimateReload(dt, ref off, ref rot);
            spinVel = Mathf.MoveTowards(spinVel, 0f, 1500f * dt); spinExtra += spinVel * dt;
            cylinderAngle = Mathf.MoveTowards(cylinderAngle, cylinderTarget, 620f * dt);
            cylinder.localRotation = Quaternion.Euler(0f, 0f, cylinderAngle + spinExtra);
            // Empunhadura baixa quando o jogador ergue a arma de volta do coice.
            SetPose(off, rot);
        }

        void AnimateReload(float dt, ref Vector3 off, ref Vector3 rot)
        {
            reloadT += dt;
            float t = Mathf.Clamp01(reloadT / data.reloadTime);
            ReloadProgress = t;
            float open = MathUtil.Seg(t, 0.03f, 0.12f) * (1f - MathUtil.Seg(t, 0.86f, 0.92f));
            float dump = MathUtil.Pulse(t, 0.1f, 0.34f);
            float hold = MathUtil.Seg(t, 0f, 0.1f) * (1f - MathUtil.Seg(t, 0.88f, 1f));
            float flick = MathUtil.Pulse(t, 0.82f, 0.95f);
            off = new Vector3(-0.075f * hold, 0.035f * hold + 0.05f * dump, -0.035f * hold);
            rot = new Vector3(-14f * hold - 58f * dump + 12f * flick, -22f * hold, 24f * hold + 26f * dump - 34f * flick);
            ReloadVisual(open);

            if (stage == 0 && t > 0.2f)
            {
                stage = 1;
                AudioManager.Play2D("revolver_eject", 0.9f);
                // Só as câmaras vazias expulsam cápsulas.
                for (int i = 0; i < data.magazine - Mag; i++) EjectCasing(GameAssets.I.revolverCasing, ejector.position, rig.cam.transform.forward * -0.4f + Vector3.down * 0.5f + Random.insideUnitSphere * 0.5f);
                kickRot.Kick(new Vector3(-60f, 0f, 20f));
            }
            // Cartuchos flutuam em sequência da mão esquerda até o tambor.
            const float a = 0.34f, b = 0.8f;
            float slot = (b - a) / Mathf.Max(1, loadCount);
            for (int i = 0; i < floating.Length; i++)
            {
                bool used = i < loadCount;
                float s0 = a + slot * i - 0.05f, s1 = a + slot * (i + 1);
                float k = used ? Mathf.InverseLerp(s0, s1, t) : 0f;
                bool show = used && k > 0f && k < 1f;
                if (floating[i].gameObject.activeSelf != show) floating[i].gameObject.SetActive(show);
                if (!show) continue;
                Vector3 from = rig.leftHand.Palm.position, to = cylinder.position - cylinder.forward * 0.02f;
                float e = MathUtil.Smooth01(k);
                Vector3 mid = Vector3.Lerp(from, to, e) + rig.cam.transform.up * Mathf.Sin(e * Mathf.PI) * 0.09f - rig.cam.transform.forward * Mathf.Sin(e * Mathf.PI) * 0.05f;
                floating[i].position = mid;
                floating[i].rotation = Quaternion.Slerp(Random.rotation, cylinder.rotation, Mathf.Clamp01(e * 1.6f + 0.35f));
            }
            int should = Mathf.Clamp(Mathf.FloorToInt((t - a) / slot), 0, loadCount);
            while (inserted < should)
            {
                inserted++;
                AudioManager.Play2D("revolver_insert", 0.75f, 0.94f + inserted * 0.02f);
                cylinderTarget += 60f;
                kickPos.Kick(new Vector3(0f, 0f, 0.14f));
                SyncRounds(Mag + inserted);
            }
            if (stage == 1 && t >= 0.84f)
            {
                stage = 2;
                rig.inventory.LoadRounds(data.kind, loadCount);
                AudioManager.Play2D("revolver_close");
                spinVel = 900f;
                kickRot.Kick(new Vector3(0f, 40f, -90f));
            }
            if (t < 1f) return;
            Reloading = false; ReloadProgress = 0f; ReloadVisual(0f); SyncRounds(Mag);
        }

        public override void OnHolster()
        {
            ReloadVisual(0f);
            foreach (var f in floating) f.gameObject.SetActive(false);
            base.OnHolster();
        }
    }
}
