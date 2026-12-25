using UnityEngine;
using UnityEngine.AI;

namespace Abyssal
{
    /// <summary>Busca posição com linha de tiro dentro da distância preferencial.</summary>
    public class RangedChaseState : EnemyState
    {
        float repath; Vector3 goal; int strafe = 1;
        public RangedChaseState(EnemyBrain b) : base(b) { }
        bool Brute => D.kind == EnemyKind.Executor;
        protected override void Enter() { A.Crouch = false; repath = 0f; goal = b.transform.position; strafe = Random.value < 0.5f ? -1 : 1; }

        protected override void Tick(float dt)
        {
            if (!S.HasTarget && !S.SeesPlayer) { b.Set(EnemyStateId.Investigate); return; }
            if (b.Gun.Ammo <= 0) { b.Set(Brute ? EnemyStateId.Reload : EnemyStateId.TakeCover); return; }
            Vector3 me = b.transform.position, target = S.LastKnown;
            float d = Vector3.Distance(me, target);
            A.AimPoint = (S.SeesPlayer && P != null ? P.ChestPosition : target + Vector3.up * 1.2f);
            A.Aim = S.SeesPlayer ? 1f : 0.6f;
            bool inRange = d >= D.preferredMin * 0.55f && d <= D.preferredMax * 1.15f;
            if (S.SeesPlayer && inRange && Time.time >= b.NextAttack && CombatDirector.Request(b)) { b.Set(EnemyStateId.Attack); return; }

            if (t >= repath) { repath = t + Random.Range(0.5f, 0.9f); goal = Choose(me, target, d); }
            float speed = D.chaseSpeed * (S.SeesPlayer && inRange ? 0.65f : 1f);
            if (Vector3.Distance(me, goal) > 0.4f) M.GoTo(goal, speed); else M.Stop();
            if (S.SeesPlayer || d < 6f) M.Face(target); else M.FaceMovement();
        }

        Vector3 Choose(Vector3 me, Vector3 target, float d)
        {
            Vector3 away = MathUtil.Flat(me - target).normalized;
            if (away == Vector3.zero) away = -b.transform.forward;
            float want = Mathf.Lerp(D.preferredMin, D.preferredMax, 0.45f);
            // Perto demais: recua; longe ou sem visão: aproxima; na faixa: desloca-se de lado.
            float ang = S.SeesPlayer ? strafe * Random.Range(12f, 34f) : strafe * Random.Range(0f, 50f);
            if (Random.value < 0.3f) strafe = -strafe;
            float r = S.SeesPlayer ? (d < D.preferredMin ? want : Mathf.Min(d, want)) : Mathf.Max(1f, Mathf.Min(d * 0.55f, want));
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = target + Quaternion.Euler(0f, ang + i * 28f * (i % 2 == 0 ? 1 : -1), 0f) * away * r;
                if (!NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas)) continue;
                if (Physics.Linecast(h.position + Vector3.up * 1.4f, target + Vector3.up * 1.3f, Layers.Sight, QueryTriggerInteraction.Ignore)) continue;
                return h.position;
            }
            return target;
        }
    }

    /// <summary>Mira, dispara em rajadas curtas e decide entre reposicionar, cobrir-se ou recarregar.</summary>
    public class RangedAttackState : EnemyState
    {
        float fireAt; bool warned;
        public RangedAttackState(EnemyBrain b) : base(b) { }
        bool Brute => D.kind == EnemyKind.Executor;
        protected override void Enter()
        {
            M.Stop(); A.Crouch = false; A.Aim = 1f; warned = false;
            if (b.BurstLeft <= 0) b.BurstLeft = Brute ? 1 : Random.Range(2, 4);
            fireAt = D.attackWindup * (Brute ? 1f : Random.Range(0.9f, 1.5f));
            if (Brute) { A.PlayAttack(D.attackWindup * 1.4f); AudioManager.Play("brute_ready", E.Center); }
        }

        protected override void Tick(float dt)
        {
            if (P == null || !P.vitals.Alive) { b.Set(EnemyStateId.Chase); return; }
            if (S.SeesPlayer) A.AimPoint = P.ChestPosition;
            M.Face(S.LastKnown);
            float d = S.DistanceToPlayer;
            if (Brute && t < fireAt && d > D.preferredMin) M.GoTo(P.transform.position, D.chaseSpeed * 0.4f); else M.Stop();
            if (!warned && !Brute && t > fireAt - 0.2f) { warned = true; AudioManager.Play("revolver_cock", E.Center, 0.8f); }
            if (t < fireAt) return;
            // Nunca dispara sem ver o alvo.
            if (!S.SeesPlayer || !EnemySenses.ShotClear(b.Gun.muzzle.position, P))
            {
                if (t > fireAt + 0.5f) { b.NextAttack = Time.time + 0.3f; b.Set(EnemyStateId.Chase); }
                return;
            }
            b.Gun.Fire(P, S.Visibility);
            b.BurstLeft--;
            if (Brute) { ((HumanoidAnimator)A).PlayLever(); AudioManager.Play("enemy_lever", E.Center, 0.9f); }
            if (b.Gun.Ammo <= 0) { b.BurstLeft = 0; b.NextAttack = Time.time + 0.4f; b.Set(Brute ? EnemyStateId.Reload : EnemyStateId.TakeCover); return; }
            if (b.BurstLeft > 0) { t = 0f; fireAt = D.attackInterval * Random.Range(0.85f, 1.25f); warned = false; return; }
            b.NextAttack = Time.time + (Brute ? D.attackInterval - D.attackWindup : D.attackInterval * Random.Range(1.4f, 2.4f));
            bool threatened = d < D.preferredMin * 0.8f || E.Health < D.health * 0.5f;
            b.Set(!Brute && (threatened || Random.value < 0.45f) ? EnemyStateId.TakeCover : EnemyStateId.Chase);
        }
    }

    /// <summary>Corre até uma cobertura, permanece abaixado e recarrega se necessário.</summary>
    public class TakeCoverState : EnemyState
    {
        bool arrived; float stay;
        public TakeCoverState(EnemyBrain b) : base(b) { }
        protected override void Enter()
        {
            arrived = false; A.Aim = 0.2f; A.Crouch = false; b.ReleaseCover();
            var c = CoverPoint.Find(b, S.LastKnown, D.preferredMin, D.preferredMax);
            if (c == null) { b.Set(b.Gun.Ammo <= 0 ? EnemyStateId.Reload : EnemyStateId.Chase); return; }
            b.Cover = c; c.User = b; stay = Random.Range(0.7f, 1.9f);
        }
        protected override void Tick(float dt)
        {
            if (b.Cover == null) { b.Set(EnemyStateId.Chase); return; }
            Vector3 p = b.Cover.transform.position;
            if (!arrived)
            {
                M.GoTo(p, D.chaseSpeed * 1.15f); M.FaceMovement();
                if (Vector3.Distance(b.transform.position, p) < 0.6f || (t > 0.6f && M.Arrived(0.6f))) { arrived = true; t = 0f; M.Stop(); }
                else if (t > 5f) b.Set(EnemyStateId.Chase);
                return;
            }
            A.Crouch = b.Cover.low; M.Face(S.LastKnown);
            if (b.Gun.Ammo <= 0) { b.Set(EnemyStateId.Reload); return; }
            // Flanqueado: abandona a cobertura.
            if (S.SeesPlayer && S.DistanceToPlayer < 5f) { b.ReleaseCover(); b.Set(EnemyStateId.Chase); return; }
            if (t > stay) { b.ReleaseCover(); b.Set(EnemyStateId.Chase); }
        }
    }

    public class ReloadState : EnemyState
    {
        public ReloadState(EnemyBrain b) : base(b) { }
        protected override void Enter() { M.Stop(); A.Aim = 0f; A.Crouch = b.Cover != null && b.Cover.low; A.PlayReload(D.reloadTime); AudioManager.Play("enemy_reload", E.Center); }
        protected override void Tick(float dt)
        {
            M.Face(S.LastKnown);
            if (t < D.reloadTime) return;
            b.Gun.Refill(); b.ReleaseCover(); A.Crouch = false; b.Set(EnemyStateId.Chase);
        }
    }
}
