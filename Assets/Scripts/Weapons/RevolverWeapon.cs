using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Revólver de ação simples. Após o tiro o cão recua e gira o tambor 60°.
    /// Na recarga, a mão esquerda bate no extrator, busca as balas e as encaixa uma a uma.
    /// Usar um poder interrompe a mão na hora; a arma espera aberta e a recarga continua de onde parou.
    /// </summary>
    public class RevolverWeapon : Weapon
    {
        public Transform crane, cylinder, hammer, trigger, finger, ejector;
        public Transform[] rounds;      // cartuchos visíveis no tambor
        public Transform[] floating;    // cartuchos que voam até o tambor
        float fireT = 9f, reloadT;
        float cylinderAngle, cylinderTarget;
        bool dry;

        public override void OnEquip() { base.OnEquip(); ReloadVisual(0f); SyncRounds(Mag); foreach (var f in floating) f.gameObject.SetActive(false); }

        void SyncRounds(int live) { for (int i = 0; i < rounds.Length; i++) rounds[i].gameObject.SetActive(i < live); }

        protected override void OnFired()
        {
            fireT = 0f; dry = false;
            kickPos.Kick(new Vector3(Random.Range(-0.12f, 0.12f), 0.35f, -2.3f));
            kickRot.Kick(new Vector3(-260f, Random.Range(-45f, 45f), Random.Range(-70f, 70f)));
            AudioManager.Play2D("revolver_fire");
        }

        protected override void OnDryFire() { fireT = 0f; dry = true; }

        // Trechos da recarga, em segundos (escala com data.reloadTime; 2 s = ritmo normal).
        const float OpenT = 0.26f, EjectT = 0.36f, FetchT = 0.34f, RoundT = 0.21f, CloseT = 0.34f;
        enum Phase { None, Open, Eject, Fetch, Insert, Close }
        Phase phase;

        protected override void StartReload()
        {
            Reloading = true; reloadT = 0f; phase = Phase.Open; done = false;
            nextFire = Time.time + 0.1f;
            // Alinha a primeira câmara vazia com a mão.
            float want = 60f * Mag + 30f - LoadAngle;
            while (want < cylinderTarget - 30f) want += 360f;
            cylinderTarget = want;
            AudioManager.Play2D("revolver_open", 0.9f);
        }

        /// <summary>Atirar durante a recarga fecha o tambor e dispara o que já foi carregado.</summary>
        protected override bool TryInterruptReload()
        {
            if (Mag > 0 && phase != Phase.Close) { Go(Phase.Close); nextFire = Time.time + CloseT * Pace; }
            return false;
        }
        float Pace => data.reloadTime / 2f;
        void Go(Phase p) { phase = p; reloadT = 0f; done = false; }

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
            cylinderAngle = Mathf.MoveTowards(cylinderAngle, cylinderTarget, 620f * dt);
            cylinder.localRotation = Quaternion.Euler(0f, 0f, cylinderAngle);
            // Empunhadura baixa quando o jogador ergue a arma de volta do coice.
            SetPose(off, rot);
        }

        const float LoadAngle = -20f;   // posição, no tambor aberto, da câmara que recebe a bala
        bool done; float openK, dumpK;

        void AnimateReload(float dt, ref Vector3 off, ref Vector3 rot)
        {
            var hand = rig.leftHand;
            // O relógio só anda com a mão no lugar: usar um poder pausa a recarga sem perdê-la.
            bool needs = phase == Phase.Eject || phase == Phase.Fetch || phase == Phase.Insert;
            if (!needs || hand.Holding) reloadT += dt / Pace;
            openK = Mathf.MoveTowards(openK, phase == Phase.Close && reloadT > 0.1f ? 0f : 1f, dt / 0.16f);
            dumpK = MathUtil.Damp(dumpK, phase == Phase.Eject ? 1f : 0f, 13f, dt);
            float close = phase == Phase.Close ? MathUtil.Seg(reloadT, 0.12f, CloseT) : 0f;
            float hold = (phase == Phase.Open ? MathUtil.Seg(reloadT, 0f, 0.2f) : 1f) * (1f - close);
            float flick = phase == Phase.Close ? MathUtil.Pulse(reloadT, 0.06f, 0.24f) : 0f;
            off = Tune.V("ro", new Vector3(-0.05f, 0.03f, 0.07f)) * hold + new Vector3(0f, 0.03f * dumpK, 0f);
            { var g = Tune.V("rg", new Vector3(-10f, -20f, 20f)); rot = new Vector3(g.x * hold - 42f * dumpK + 10f * flick, g.y * hold, g.z * hold + 14f * dumpK - 30f * flick); }
            ReloadVisual(MathUtil.Smooth01(openK));

            Vector3 axis = InModel(cylinder.position); float d = LoadAngle * Mathf.Deg2Rad;
            Quaternion craneRot = Quaternion.Inverse(model.rotation) * crane.rotation;
            Vector3 chamber = axis + craneRot * new Vector3(Mathf.Sin(d), Mathf.Cos(d), 0f) * 0.0158f;
            Quaternion pinch = Seen("rl", HandLoad), slap = Seen("re", HandEject);
            bool carry = false; Vector3 at = chamber;
            switch (phase)
            {
                case Phase.Open:
                    if (reloadT >= OpenT) Go(Phase.Eject);
                    break;
                case Phase.Eject:
                    // A palma bate na vareta do extrator; as cápsulas caem.
                    float hit = MathUtil.Seg(reloadT, 0.02f, 0.14f) - MathUtil.Seg(reloadT, 0.2f, 0.34f);
                    hand.Follow(model, axis + new Vector3(-0.014f, 0f, 0.07f - 0.035f * hit), slap, HandGrip.Palm);
                    if (!done && reloadT > 0.13f)
                    {
                        done = true; SyncRounds(Mag); AudioManager.Play2D("revolver_eject", 0.9f);
                        for (int i = 0; i < data.magazine - Mag; i++) EjectCasing(GameAssets.I.revolverCasing, ejector.position, rig.cam.transform.forward * -0.4f + Vector3.down * 0.5f + Random.insideUnitSphere * 0.5f);
                        kickRot.Kick(new Vector3(-60f, 0f, 20f));
                    }
                    if (reloadT >= EjectT) Go(Phase.Fetch);
                    break;
                case Phase.Fetch:
                    // Desce até a bolsa e volta com a primeira bala entre os dedos.
                    Vector3 bag = InModel(hand.Pouch), back = chamber + Vector3.back * 0.075f;
                    float down = MathUtil.Seg(reloadT, 0f, 0.15f), up = MathUtil.Seg(reloadT, 0.17f, FetchT);
                    at = Vector3.Lerp(Vector3.Lerp(axis + Vector3.forward * 0.1f, bag, down), back, up);
                    hand.Follow(model, at + Vector3.back * Grip, Quaternion.Slerp(slap, pinch, down), HandGrip.Pinch);
                    carry = reloadT > 0.15f;
                    if (reloadT >= FetchT) Go(Phase.Insert);
                    break;
                case Phase.Insert:
                    // Encaixa, recua o bastante para rolar a próxima bala até a ponta dos dedos e repete.
                    float push = MathUtil.Seg(reloadT, 0f, 0.1f) - MathUtil.Seg(reloadT, 0.115f, RoundT);
                    at = chamber + Vector3.back * (0.075f * (1f - push));
                    hand.Follow(model, at + Vector3.back * Grip, pinch, HandGrip.Pinch);
                    if (!done && reloadT >= 0.105f)
                    {
                        done = true; rig.inventory.LoadRounds(data.kind, 1); SyncRounds(Mag);
                        AudioManager.Play2D("revolver_insert", 0.75f, 0.92f + Mag * 0.025f);
                        cylinderTarget += 60f; kickPos.Kick(new Vector3(0f, 0f, 0.12f));
                    }
                    bool more = Mag < data.magazine && Reserve > 0;
                    carry = !done || (more && reloadT > 0.15f);
                    if (reloadT >= RoundT) { if (more) Go(Phase.Insert); else Go(Phase.Close); }
                    break;
                case Phase.Close:
                    // A mão acompanha o tambor até travar, se estiver livre; senão o pulso fecha sozinho.
                    if (reloadT < 0.24f) hand.Follow(model, axis + craneRot * new Vector3(-0.01f, 0.05f, 0f), Seen("rc", HandClose), HandGrip.Palm);
                    if (!done && reloadT >= 0.22f) { done = true; AudioManager.Play2D("revolver_close"); cylinderTarget += 360f; kickRot.Kick(new Vector3(0f, 40f, -90f)); }
                    if (reloadT >= CloseT) { Reloading = false; phase = Phase.None; openK = 0f; ReloadVisual(0f); SyncRounds(Mag); }
                    break;
            }
            Carry(floating[0], at, Quaternion.identity, carry && Reloading);
        }
        // Orientações da mão no espaço da arma e folga entre os dedos e o centro da bala.
        const float Grip = 0.012f;
        static readonly Vector3 HandLoad = new Vector3(-30f, 45f, 60f), HandEject = new Vector3(-38f, 60f, 50f), HandClose = new Vector3(-15f, 65f, 60f);

        public override void OnHolster()
        {
            openK = dumpK = 0f; phase = Phase.None; ReloadVisual(0f);
            foreach (var f in floating) f.gameObject.SetActive(false);
            base.OnHolster();
        }
    }
}
