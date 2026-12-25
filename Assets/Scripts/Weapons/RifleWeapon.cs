using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Fuzil de ferrolho: um tiro no tronco ou na cabeça mata qualquer inimigo.
    /// A mão direita aciona o ferrolho após cada tiro; a esquerda só apoia o fuzil se estiver livre
    /// e, na recarga, empurra os cartuchos um a um pela janela.
    /// </summary>
    public class RifleWeapon : Weapon
    {
        public Transform bolt, knob, hand, finger, port, foreGrip, ejector, topRound, round;
        float boltT = 9f, reloadT, openK, holdK;
        bool opened, ejected, closed, done;
        enum Phase { None, Open, Insert, Close }
        Phase phase;
        Vector3 boltRest, handRest; Quaternion handRestRot;

        const float BoltStart = 0.3f, BoltLength = 0.86f, OpenT = 0.42f, CloseT = 0.44f;
        static readonly Vector3 HandLoad = new Vector3(-30f, 45f, 60f), HandHold = new Vector3(-22f, 34f, 104f);
        public override bool Busy => base.Busy || boltT < BoltStart + BoltLength;

        protected override void Awake()
        {
            base.Awake();
            boltRest = bolt.localPosition; handRest = hand.localPosition; handRestRot = hand.localRotation;
        }

        public override void OnEquip() { base.OnEquip(); boltT = 9f; phase = Phase.None; openK = holdK = 0f; round.gameObject.SetActive(false); }
        public override void OnHolster() { phase = Phase.None; openK = 0f; round.gameObject.SetActive(false); base.OnHolster(); }

        protected override void OnFired()
        {
            boltT = 0f; opened = ejected = closed = false;
            kickPos.Kick(new Vector3(Random.Range(-0.15f, 0.15f), 0.6f, -5.2f));
            kickRot.Kick(new Vector3(-300f, Random.Range(-50f, 50f), Random.Range(-70f, 70f)));
            AudioManager.Play2D("rifle_fire");
        }

        protected override void StartReload()
        {
            Reloading = true; Go(Phase.Open);
            nextFire = Time.time + 0.15f;
            AudioManager.Play2D("rifle_bolt_open");
        }

        /// <summary>Atirar durante a recarga fecha o ferrolho e dispara com o que já entrou.</summary>
        protected override bool TryInterruptReload()
        {
            if (Mag > 0 && phase != Phase.Close) { Go(Phase.Close); nextFire = Time.time + CloseT; }
            return false;
        }

        void Go(Phase p) { phase = p; reloadT = 0f; done = false; }

        protected override void Animate(float dt)
        {
            Vector3 off = Vector3.zero, rot = Vector3.zero;
            float turn = 0f, slide = 0f, grab = 0f;
            boltT += dt;
            float t = (boltT - BoltStart) / BoltLength;
            if (t > -0.2f && t < 1.15f)
            {
                // Levanta, puxa, empurra e trava: a mão sai da empunhadura e volta.
                grab = MathUtil.Seg(t, -0.18f, 0.05f) - MathUtil.Seg(t, 0.94f, 1.14f);
                turn = MathUtil.Seg(t, 0.06f, 0.22f) - MathUtil.Seg(t, 0.8f, 0.93f);
                slide = MathUtil.Seg(t, 0.22f, 0.44f) - MathUtil.Seg(t, 0.56f, 0.8f);
                float arc = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                off = new Vector3(-0.075f, 0.03f, 0.03f - 0.012f * slide) * arc; rot = new Vector3(-5f - 4f * slide, -9f, 14f) * arc;
                if (!opened && t > 0.1f) { opened = true; AudioManager.Play2D("rifle_bolt_open"); }
                if (!ejected && t > 0.4f)
                {
                    ejected = true; kickRot.Kick(new Vector3(-30f, 0f, 24f));
                    EjectCasing(GameAssets.I.rifleCasing, ejector.position, rig.cam.transform.right * 1.7f + Vector3.up * 2.1f + Random.insideUnitSphere * 0.3f);
                }
                if (!closed && t > 0.74f) { closed = true; AudioManager.Play2D("rifle_bolt_close"); kickPos.Kick(new Vector3(0f, -0.2f, 0.4f)); kickRot.Kick(new Vector3(50f, 0f, -40f)); }
                if (t < 1f) rig.leftHand.Follow(model, InModel(foreGrip.position), Seen(HandHold), HandGrip.Support);
            }
            if (Reloading) AnimateReload(dt, ref off, ref rot, ref turn, ref slide, ref grab);
            else holdK = MathUtil.Damp(holdK, 0f, 14f, dt);

            bolt.localRotation = Quaternion.Euler(0f, 0f, 68f * turn);
            bolt.localPosition = boltRest + new Vector3(0f, 0f, -0.082f * slide);
            topRound.gameObject.SetActive(Mag > 0 && slide > 0.3f);
            // A mão direita segue a bolinha do ferrolho.
            Vector3 k = hand.parent.InverseTransformPoint(knob.position) + new Vector3(0.012f, 0.03f, -0.03f);
            hand.localPosition = Vector3.Lerp(handRest, k, grab);
            hand.localRotation = Quaternion.Slerp(handRestRot, Quaternion.Euler(-18f, -30f, -34f), grab);
            finger.localRotation = Quaternion.Euler(14f * grab, 0f, 0f);
            SetPose(off, rot);
        }

        void AnimateReload(float dt, ref Vector3 off, ref Vector3 rot, ref float turn, ref float slide, ref float grab)
        {
            var left = rig.leftHand;
            // Sem a mão mutante (poder em uso) a recarga espera com o ferrolho aberto.
            if (phase != Phase.Insert || left.Holding) reloadT += dt;
            bool carry = false; Vector3 at = InModel(port.position);
            Quaternion along = Quaternion.Inverse(model.rotation) * port.rotation;
            holdK = MathUtil.Damp(holdK, phase == Phase.Close && reloadT > 0.2f ? 0f : 1f, 12f, dt);
            switch (phase)
            {
                case Phase.Open:
                    turn = MathUtil.Seg(reloadT, 0.1f, 0.2f); slide = MathUtil.Seg(reloadT, 0.2f, 0.34f); grab = MathUtil.Seg(reloadT, 0f, 0.1f) - MathUtil.Seg(reloadT, 0.34f, OpenT);
                    if (reloadT >= OpenT) Go(Phase.Insert);
                    break;
                case Phase.Insert:
                    turn = slide = 1f;
                    float k = Mathf.Clamp01(reloadT / data.reloadTime);
                    Vector3 bag = InModel(left.Pouch), above = at + along * new Vector3(-0.012f, 0.045f, 0f);
                    // Bolsa → acima da janela → o polegar empurra para baixo → volta.
                    float fly = MathUtil.Seg(k, 0.04f, 0.46f), push = MathUtil.Seg(k, 0.5f, 0.68f), back = MathUtil.Seg(k, 0.74f, 1f);
                    at = Vector3.Lerp(Vector3.Lerp(bag, above, fly) + Vector3.up * Mathf.Sin(fly * Mathf.PI) * 0.03f, at, push);
                    Quaternion hr = Seen(HandLoad);
                    bool last = Mag + (done ? 0 : 1) >= data.magazine || Reserve <= (done ? 0 : 1);
                    left.Follow(model, Vector3.Lerp(at + along * new Vector3(-0.004f, 0.01f, -0.008f), bag, back * (last ? 0.5f : 1f)), hr, HandGrip.Pinch);
                    Carry(round, at, Quaternion.Slerp(hr, along, fly), k > 0.02f && !done);
                    carry = true;
                    if (!done && k >= 0.68f)
                    {
                        done = true; rig.inventory.LoadRounds(data.kind, 1); AudioManager.Play2D("rifle_insert");
                        kickPos.Kick(new Vector3(0f, -0.22f, 0f)); kickRot.Kick(new Vector3(20f, 0f, 10f));
                    }
                    if (k >= 1f) Go(Mag >= data.magazine || Reserve <= 0 ? Phase.Close : Phase.Insert);
                    break;
                case Phase.Close:
                    grab = MathUtil.Seg(reloadT, 0f, 0.1f) - MathUtil.Seg(reloadT, 0.34f, CloseT); slide = 1f - MathUtil.Seg(reloadT, 0.1f, 0.24f); turn = 1f - MathUtil.Seg(reloadT, 0.24f, 0.34f);
                    if (!done && reloadT > 0.2f) { done = true; AudioManager.Play2D("rifle_bolt_close"); kickRot.Kick(new Vector3(40f, 0f, -50f)); }
                    if (reloadT >= CloseT) { Reloading = false; phase = Phase.None; }
                    break;
            }
            if (!carry && round.gameObject.activeSelf) round.gameObject.SetActive(false);
            off += new Vector3(-0.07f, 0.03f, 0.03f) * holdK; rot += new Vector3(-10f, -22f, 24f) * holdK;
        }
    }
}
