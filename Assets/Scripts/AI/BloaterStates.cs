using UnityEngine;

namespace Abyssal
{
    /// <summary>Inchado: corre em linha reta para o jogador, sem esperar a vez.</summary>
    public class BloaterChaseState : EnemyState
    {
        float repath;
        public BloaterChaseState(EnemyBrain b) : base(b) { }
        protected override void Enter() { A.Aim = 1f; repath = 0f; E.Swell = 0f; }
        protected override void Tick(float dt)
        {
            if (!S.HasTarget && !S.SeesPlayer) { b.Set(EnemyStateId.Investigate); return; }
            Vector3 target = S.LastKnown; A.AimPoint = target + Vector3.up * 1.4f;
            float d = Vector3.Distance(b.transform.position, target);
            E.Voice("chase", 1.3f);
            if (S.SeesPlayer && d <= D.attackRange && Mathf.Abs(target.y - b.transform.position.y) < 1.8f) { b.Set(EnemyStateId.Attack); return; }
            if (t >= repath) { repath = t + 0.14f; M.GoTo(target, D.chaseSpeed); }
            if (d < 3f) M.Face(target); else M.FaceMovement();
        }
    }

    /// <summary>Para, incha piscando e explode: há tempo para fugir ou atirar antes.</summary>
    public class BloaterFuseState : EnemyState
    {
        public BloaterFuseState(EnemyBrain b) : base(b) { }
        protected override void Enter() { M.Stop(); A.Aim = 0f; AudioManager.Play("bloater_swell", E.Center, 1f, 1f, b.transform); }
        public override void Exit() { E.Swell = 0f; }
        protected override void Tick(float dt)
        {
            if (P != null) M.Face(P.transform.position, 0.4f);
            E.Swell = Mathf.Clamp01(t / D.attackWindup);
            if (t >= D.attackWindup) E.Burst();
        }
    }
}
