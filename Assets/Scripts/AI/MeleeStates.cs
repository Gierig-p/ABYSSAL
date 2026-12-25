using UnityEngine;
using UnityEngine.AI;

namespace Abyssal
{
    /// <summary>Deformado: corre para cima e, em grupo, abre em leque para cercar.</summary>
    public class MeleeChaseState : EnemyState
    {
        float repath;
        public MeleeChaseState(EnemyBrain b) : base(b) { }
        protected override void Enter() { A.Crouch = false; A.Aim = 0.5f; repath = 0f; }
        protected override void Tick(float dt)
        {
            if (!S.HasTarget && !S.SeesPlayer) { b.Set(EnemyStateId.Investigate); return; }
            Vector3 target = S.LastKnown; A.AimPoint = target + Vector3.up * 1.4f;
            float d = Vector3.Distance(b.transform.position, target);
            E.Voice("chase", 2.8f);
            if (d <= D.attackRange * 0.92f && S.SeesPlayer && Mathf.Abs(target.y - b.transform.position.y) < 1.4f)
            {
                if (Time.time >= b.NextAttack && CombatDirector.Request(b)) { b.Set(EnemyStateId.Attack); return; }
                M.Stop(); M.Face(target);
                return;
            }
            if (t >= repath)
            {
                repath = t + 0.16f;
                Vector3 goal = target;
                if (d > 3.2f)
                {
                    // Aproxima por um arco; o desvio some ao chegar perto.
                    Vector3 away = MathUtil.Flat(b.transform.position - target).normalized;
                    Vector3 off = Quaternion.Euler(0f, CombatDirector.FlankAngle(b), 0f) * away * Mathf.Min(3.4f, d * 0.45f);
                    if (NavMesh.SamplePosition(target + off, out var h, 1.6f, NavMesh.AllAreas) && !NavMesh.Raycast(h.position, target, out _, NavMesh.AllAreas)) goal = h.position;
                }
                M.GoTo(goal, D.chaseSpeed);
            }
            if (d < 3f) M.Face(target); else M.FaceMovement();
        }
    }

    public class MeleeAttackState : EnemyState
    {
        bool struck;
        public MeleeAttackState(EnemyBrain b) : base(b) { }
        float Length => D.attackWindup / 0.48f;
        protected override void Enter() { struck = false; M.Stop(); A.PlayAttack(Length); E.Voice("attack", 0.4f); b.NextAttack = Time.time + D.attackInterval; }
        protected override void Tick(float dt)
        {
            if (P == null) return;
            if (!struck) { M.Face(P.transform.position, 0.7f); if (Vector3.Distance(b.transform.position, P.transform.position) > D.attackRange * 0.75f && t < D.attackWindup * 0.8f) M.GoTo(P.transform.position, D.chaseSpeed * 0.45f); }
            if (!struck && t >= D.attackWindup)
            {
                struck = true; M.Stop();
                AudioManager.Play("melee_swing", E.Center);
                Strike(D.attackDamage, D.attackRange + 0.35f, 75f);
            }
            if (t >= Length) b.Set(EnemyStateId.Chase);
        }

        void Strike(float dmg, float range, float half)
        {
            Vector3 to = P.transform.position - b.transform.position;
            if (MathUtil.Flat(to).magnitude > range || Mathf.Abs(to.y) > 1.7f || Vector3.Angle(b.transform.forward, MathUtil.Flat(to)) > half) return;
            if (Physics.Linecast(E.Center, P.ChestPosition, Layers.Sight, QueryTriggerInteraction.Ignore)) return;
            P.vitals.Damage(dmg, b.transform.position, DamageType.Melee);
            AudioManager.Play("melee_hit", P.ChestPosition);
        }
    }

    /// <summary>Cão: ziguezague rápido, contorno lateral e salto quando há espaço livre.</summary>
    public class DogChaseState : EnemyState
    {
        float repath, side; float nextSide;
        public DogChaseState(EnemyBrain b) : base(b) { }
        protected override void Enter() { side = Random.value < 0.5f ? -1f : 1f; repath = 0f; nextSide = Random.Range(0.4f, 1f); ((DogAnimator)A).Charge = 0f; ((DogAnimator)A).Recover = 0f; A.Aim = 1f; }
        protected override void Tick(float dt)
        {
            if (!S.HasTarget && !S.SeesPlayer) { b.Set(EnemyStateId.Investigate); return; }
            Vector3 target = S.LastKnown, me = b.transform.position;
            float d = Vector3.Distance(me, target);
            E.Voice("chase", 1.7f);
            if (S.SeesPlayer && Time.time >= b.NextAttack && Mathf.Abs(target.y - me.y) < 1.8f)
            {
                bool bite = d < D.attackRange;
                bool leap = d > 2.4f && d < D.leapRange && Time.time >= b.NextLeap && Vector3.Angle(b.transform.forward, MathUtil.Flat(target - me)) < 40f;
                if ((bite || leap) && CombatDirector.Request(b)) { b.Set(EnemyStateId.Attack); return; }
            }
            if (t > nextSide) { nextSide = t + Random.Range(0.45f, 1.1f); side = -side; }
            if (t >= repath)
            {
                repath = t + 0.12f;
                Vector3 goal = target, dir = MathUtil.Flat(me - target).normalized;
                if (Time.time < b.NextAttack && d < 3.5f) goal = target + Quaternion.Euler(0f, side * 75f, 0f) * dir * 3.8f;
                else if (d > 2.5f) goal = target + Quaternion.Euler(0f, side * 55f, 0f) * dir * Mathf.Min(3f, d * 0.4f);
                if (!NavMesh.SamplePosition(goal, out var h, 1.5f, NavMesh.AllAreas)) h.position = target;
                M.GoTo(h.position, D.chaseSpeed);
            }
            if (d < 2.4f && Time.time >= b.NextAttack) M.Face(target); else M.FaceMovement();
        }
    }

    public class DogAttackState : EnemyState
    {
        enum Phase { Bite, Windup, Air, Recover }
        Phase step; bool hit; float mark;
        DogAnimator Dog => (DogAnimator)A;
        public DogAttackState(EnemyBrain b) : base(b) { }
        protected override void Enter()
        {
            hit = false; M.Stop(); mark = 0f;
            if (P != null && Vector3.Distance(b.transform.position, P.transform.position) < D.attackRange * 1.05f)
            { step = Phase.Bite; A.PlayAttack(0.5f); E.Voice("attack", 0.3f); b.NextAttack = Time.time + D.attackInterval; }
            else { step = Phase.Windup; Dog.Charge = 1f; E.Voice("leap", 0f); b.NextLeap = Time.time + D.leapCooldown + D.leapWindup; }
        }
        public override void Exit() { Dog.Charge = 0f; Dog.Recover = 0f; }
        protected override void Tick(float dt)
        {
            if (P == null) return;
            switch (step)
            {
                case Phase.Bite:
                    M.Face(P.transform.position, 0.8f);
                    if (!hit && t >= D.attackWindup) { hit = true; if (Touching(D.attackRange + 0.45f)) Hurt(D.attackDamage); }
                    if (t > 0.5f) b.Set(EnemyStateId.Chase);
                    break;
                case Phase.Windup:
                    if (t < D.leapWindup * 0.75f) M.Face(P.transform.position);
                    if (t < D.leapWindup) break;
                    // Mira onde o jogador estará se não mudar de direção: esquivar funciona.
                    float flight = Mathf.Clamp(Vector3.Distance(b.transform.position, P.transform.position) / 11.5f, 0.28f, 0.55f);
                    Vector3 aim = P.transform.position + MathUtil.Flat(P.motor.Velocity) * flight * 0.35f;
                    Vector3 d = Vector3.ClampMagnitude(MathUtil.Flat(aim - b.transform.position), D.leapRange);
                    M.Leap(b.transform.position + d + Vector3.up * Mathf.Clamp(aim.y - b.transform.position.y, -1f, 1f), flight);
                    Dog.Charge = 0f; step = Phase.Air; mark = t;
                    break;
                case Phase.Air:
                    if (!hit && Touching(1.15f)) { hit = true; Hurt(D.leapDamage); }
                    if (M.LeapDone || t - mark > 2.5f) { step = Phase.Recover; mark = t; Dog.Recover = hit ? 0f : 1f; b.NextAttack = Time.time + (hit ? 0.7f : D.leapRecovery); }
                    break;
                case Phase.Recover:
                    if (t - mark > (hit ? 0.3f : D.leapRecovery)) b.Set(EnemyStateId.Chase);
                    break;
            }
        }
        bool Touching(float r) => Vector3.Distance(E.Center, P.ChestPosition - Vector3.up * 0.25f) < r && !Physics.Linecast(E.Center, P.ChestPosition, Layers.World, QueryTriggerInteraction.Ignore);
        void Hurt(float dmg) { P.vitals.Damage(dmg, b.transform.position, DamageType.Melee); AudioManager.Play("dog_bite", P.ChestPosition); }
    }
}
