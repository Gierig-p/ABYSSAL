using UnityEngine;
using UnityEngine.AI;

namespace Abyssal
{
    /// <summary>Parado no posto, observando.</summary>
    public class IdleState : EnemyState
    {
        float nextTurn; Vector3 look;
        public IdleState(EnemyBrain b) : base(b) { }
        protected override void Enter() { M.Stop(); A.Aim = 0f; A.Crouch = false; look = b.transform.position + b.transform.forward * 3f; nextTurn = Random.Range(2f, 6f); }
        protected override void Tick(float dt)
        {
            if (S.Noticed) { b.Set(EnemyStateId.Alert); return; }
            if (t > nextTurn) { nextTurn = t + Random.Range(2.5f, 7f); look = b.transform.position + Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * b.transform.forward * 3f; if (Random.value < 0.4f) E.Voice("idle", 4f); }
            M.Face(look, 0.2f);
        }
    }

    public class PatrolState : EnemyState
    {
        int index; float waitUntil;
        public PatrolState(EnemyBrain b) : base(b) { }
        protected override void Enter() { A.Aim = 0f; A.Crouch = false; waitUntil = 0f; }
        protected override void Tick(float dt)
        {
            if (S.Noticed) { b.Set(EnemyStateId.Alert); return; }
            if (b.patrol == null || b.patrol.Length == 0) { b.Set(EnemyStateId.Idle); return; }
            var p = b.patrol[index % b.patrol.Length];
            if (Vector3.Distance(MathUtil.Flat(b.transform.position), MathUtil.Flat(p.position)) < 0.7f)
            {
                if (waitUntil <= 0f) { waitUntil = t + Random.Range(1f, 3.5f); M.Stop(); if (Random.value < 0.35f) E.Voice("idle", 4f); }
                else if (t > waitUntil) { waitUntil = 0f; index++; }
                return;
            }
            M.GoTo(p.position, D.patrolSpeed); M.FaceMovement();
        }
    }

    /// <summary>Vai até um ruído ou à última posição conhecida e vasculha os arredores.</summary>
    public class InvestigateState : EnemyState
    {
        Vector3 goal; int searches; float pause;
        public InvestigateState(EnemyBrain b) : base(b) { }
        protected override void Enter()
        {
            goal = S.Alerted ? S.LastKnown : b.NoisePoint; searches = 0; pause = S.Alerted ? 0f : Random.Range(0.25f, 0.7f);
            A.Crouch = false; A.Aim = b.IsRanged ? 0.45f : 0f; A.AimPoint = goal + Vector3.up * 1.2f; M.Stop();
            if (NavMesh.SamplePosition(goal, out var h, 4f, NavMesh.AllAreas)) goal = h.position;
        }
        protected override void Tick(float dt)
        {
            if (S.Noticed) { b.Set(EnemyStateId.Alert); return; }
            if (t < pause) { M.Face(goal, 0.6f); return; }
            A.AimPoint = goal + Vector3.up * 1.2f;
            float sp = S.Alerted ? Mathf.Min(D.chaseSpeed, 3.6f) : Mathf.Min(D.chaseSpeed, 2.6f);
            if (Vector3.Distance(b.transform.position, goal) > 1.1f && !(t > pause + 0.5f && M.Arrived(1f))) { M.GoTo(goal, sp); M.FaceMovement(); if (t < 14f) return; }
            // Chegou: olha em volta e tenta mais pontos antes de desistir.
            M.Stop(); searches++;
            if (searches > 3) { S.Alerted = false; b.Set(b.patrol != null && b.patrol.Length > 0 ? EnemyStateId.Patrol : EnemyStateId.Idle); return; }
            pause = Random.Range(0.8f, 1.8f); t = 0f;
            Vector2 r = Random.insideUnitCircle * 6f;
            if (NavMesh.SamplePosition(goal + new Vector3(r.x, 0f, r.y), out var hit, 3f, NavMesh.AllAreas)) goal = hit.position;
        }
    }

    /// <summary>Instante de reação ao ver o jogador: vira, grita e só então age.</summary>
    public class AlertState : EnemyState
    {
        float wait;
        public AlertState(EnemyBrain b) : base(b) { }
        protected override void Enter() { M.Stop(); bool was = S.Alerted; b.Engage(true); wait = was ? 0.1f : D.reactionTime * Random.Range(0.8f, 1.3f); A.Aim = b.IsRanged ? 0.7f : 0.4f; A.Crouch = false; }
        protected override void Tick(float dt)
        {
            A.AimPoint = S.LastKnown + Vector3.up * 1.2f; M.Face(S.LastKnown);
            if (t >= wait) b.Set(EnemyStateId.Chase);
        }
    }

    /// <summary>Atordoado, congelado, levitando ou morto: nenhuma decisão é tomada.</summary>
    public class HelplessState : EnemyState
    {
        public HelplessState(EnemyBrain b) : base(b) { }
        protected override void Enter() { M.Stop(); A.Aim = 0f; A.Crouch = false; A.CancelActions(); b.ReleaseCover(); }
        protected override void Tick(float dt) { M.Stop(); }
    }
}
