using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Abyssal
{
    public enum EnemyStateId { Idle, Patrol, Investigate, Alert, Chase, Attack, TakeCover, Reload, Stunned, Frozen, Levitating, Death }

    /// <summary>Estado da máquina: cada comportamento é uma classe pequena e independente.</summary>
    public abstract class EnemyState
    {
        protected readonly EnemyBrain b;
        protected float t;
        protected EnemyState(EnemyBrain brain) { b = brain; }
        protected Enemy E => b.Enemy;
        protected EnemyData D => b.Enemy.data;
        protected EnemySenses S => b.Senses;
        protected EnemyLocomotion M => b.Enemy.move;
        protected EnemyAnimator A => b.Enemy.animator;
        protected PlayerRig P => PlayerRig.I;
        public void Begin() { t = 0f; Enter(); }
        public void Step(float dt) { t += dt; Tick(dt); }
        protected virtual void Enter() { }
        protected virtual void Tick(float dt) { }
        public virtual void Exit() { }
    }

    /// <summary>Máquina de estados do inimigo. Efeitos de poder têm prioridade sobre qualquer decisão.</summary>
    public class EnemyBrain : MonoBehaviour
    {
        public Transform[] patrol;
        [Tooltip("Identifica o grupo que compartilha alertas.")]
        public string squad = "";
        [Tooltip("Já entra em cena sabendo que o jogador está por perto.")]
        public bool startAlerted;

        public Enemy Enemy { get; private set; }
        public EnemySenses Senses { get; private set; }
        public EnemyGun Gun { get; private set; }
        public EnemyStateId State { get; private set; }
        public Vector3 Home { get; private set; }
        public Vector3 NoisePoint { get; private set; }
        public bool IsRanged => Enemy.data.kind == EnemyKind.Atirador || Enemy.data.kind == EnemyKind.Executor;
        public CoverPoint Cover { get; set; }
        public float NextAttack { get; set; }
        public float NextLeap { get; set; }
        public int BurstLeft { get; set; }
        float staggerUntil, nextThink;
        Dictionary<EnemyStateId, EnemyState> states;
        EnemyState current;
        static readonly List<EnemyBrain> all = new List<EnemyBrain>();

        void Awake()
        {
            Enemy = GetComponent<Enemy>(); Senses = GetComponent<EnemySenses>(); Gun = GetComponent<EnemyGun>();
            Home = transform.position;
            states = new Dictionary<EnemyStateId, EnemyState>
            {
                { EnemyStateId.Idle, new IdleState(this) }, { EnemyStateId.Patrol, new PatrolState(this) },
                { EnemyStateId.Investigate, new InvestigateState(this) }, { EnemyStateId.Alert, new AlertState(this) },
                { EnemyStateId.TakeCover, new TakeCoverState(this) }, { EnemyStateId.Reload, new ReloadState(this) },
                { EnemyStateId.Stunned, new HelplessState(this) }, { EnemyStateId.Frozen, new HelplessState(this) },
                { EnemyStateId.Levitating, new HelplessState(this) }, { EnemyStateId.Death, new HelplessState(this) },
            };
            switch (Enemy.data.kind)
            {
                case EnemyKind.Deformado: states[EnemyStateId.Chase] = new MeleeChaseState(this); states[EnemyStateId.Attack] = new MeleeAttackState(this); break;
                case EnemyKind.Cao: states[EnemyStateId.Chase] = new DogChaseState(this); states[EnemyStateId.Attack] = new DogAttackState(this); break;
                case EnemyKind.Inchado: states[EnemyStateId.Chase] = new BloaterChaseState(this); states[EnemyStateId.Attack] = new BloaterFuseState(this); break;
                default: states[EnemyStateId.Chase] = new RangedChaseState(this); states[EnemyStateId.Attack] = new RangedAttackState(this); break;
            }
        }

        void OnEnable() { all.Add(this); GameEvents.Noise += OnNoise; }
        void OnDisable() { all.Remove(this); GameEvents.Noise -= OnNoise; CombatDirector.Release(this); ReleaseCover(); }

        void Start()
        {
            if (startAlerted && PlayerRig.I != null) { Senses.Alerted = true; Senses.Inform(PlayerRig.I.transform.position); Set(EnemyStateId.Chase); }
            else Set(patrol != null && patrol.Length > 0 ? EnemyStateId.Patrol : EnemyStateId.Idle);
        }

        public void Set(EnemyStateId s)
        {
            current?.Exit();
            if (s != EnemyStateId.Attack) CombatDirector.Release(this);
            State = s; current = states[s]; current.Begin();
        }

        void Update()
        {
            if (!Enemy.Alive || current == null) return;
            // Efeitos de poder: Congelado > Levitando > Atordoado.
            EnemyStateId? forced = Enemy.Frozen ? EnemyStateId.Frozen : Enemy.move.Levitating ? EnemyStateId.Levitating : Enemy.Stunned ? EnemyStateId.Stunned : (EnemyStateId?)null;
            if (forced.HasValue) { if (State != forced.Value) Set(forced.Value); }
            else if (State == EnemyStateId.Frozen || State == EnemyStateId.Levitating || State == EnemyStateId.Stunned) { Rouse(); Set(EnemyStateId.Chase); }
            if (Time.time < staggerUntil && !Enemy.move.Airborne) { Enemy.move.Stop(); return; }
            current.Step(Time.deltaTime);
        }

        /// <summary>IA suspensa quando o jogador está muito longe e o inimigo não foi alertado.</summary>
        void LateUpdate()
        {
            if (Time.time < nextThink) return;
            nextThink = Time.time + 0.5f;
            if (Enemy.Alive && Enemy.move.agent.enabled && Enemy.move.agent.isOnNavMesh)
                Enemy.move.agent.obstacleAvoidanceType = Senses.DistanceToPlayer < 22f ? ObstacleAvoidanceType.MedQualityObstacleAvoidance : ObstacleAvoidanceType.NoObstacleAvoidance;
        }

        void Rouse() { Senses.Alerted = true; if (PlayerRig.I != null) Senses.Inform(Senses.SeesPlayer ? PlayerRig.I.transform.position : Senses.LastKnown == Vector3.zero ? PlayerRig.I.transform.position : Senses.LastKnown); }

        /// <summary>Entra em combate e avisa o esquadrão, com atraso para não reagirem em uníssono.</summary>
        public void Engage(bool shout)
        {
            if (!Senses.Alerted) { Senses.Alerted = true; Enemy.Voice("alert", 0.5f); }
            if (!shout) return;
            foreach (var o in all)
            {
                if (o == this || !o.Enemy.Alive || o.Senses.Alerted) continue;
                bool same = squad != "" && o.squad == squad;
                if (Vector3.Distance(o.transform.position, transform.position) < (same ? 20f : 9f) && Mathf.Abs(o.transform.position.y - transform.position.y) < 5f)
                    o.StartCoroutine(o.HearShout(Senses.LastKnown, Random.Range(0.35f, 1.3f)));
            }
        }

        System.Collections.IEnumerator HearShout(Vector3 pos, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Enemy.Alive || Senses.Alerted || Enemy.Incapacitated) yield break;
            Senses.Alerted = true; Senses.Inform(pos);
            Set(EnemyStateId.Chase);
        }

        void OnNoise(Vector3 pos, float radius, bool player)
        {
            if (!player || !Enemy.Alive || Enemy.Incapacitated) return;
            float d = Vector3.Distance(pos, transform.position), r = radius * Enemy.data.hearingMultiplier;
            if (d > r) return;
            // Paredes abafam o som.
            if (d > r * 0.55f && Physics.Linecast(pos + Vector3.up, Enemy.HeadPosition, Layers.World, QueryTriggerInteraction.Ignore)) return;
            float err = Mathf.Lerp(0.3f, 4f, d / r);
            Vector2 e = Random.insideUnitCircle * err;
            NoisePoint = pos + new Vector3(e.x, 0f, e.y);
            if (Senses.Alerted) { if (!Senses.SeesPlayer) Senses.Hint(NoisePoint); if (State == EnemyStateId.Investigate) Set(EnemyStateId.Investigate); return; }
            if (State == EnemyStateId.Idle || State == EnemyStateId.Patrol || (State == EnemyStateId.Investigate && radius > 12f)) Set(EnemyStateId.Investigate);
        }

        public void OnHurt(in DamageInfo info, bool pain)
        {
            bool was = Senses.Alerted;
            if (info.fromPlayer && PlayerRig.I != null) Senses.Inform(PlayerRig.I.transform.position);
            Engage(!was);
            if (!was && !Enemy.Incapacitated) Set(EnemyStateId.Chase);
            if (!pain) return;
            // Dor intensa interrompe o ataque em andamento.
            float len = Enemy.data.kind == EnemyKind.Executor ? 0.38f : 0.55f;
            staggerUntil = Time.time + len;
            Interrupt();
        }

        public void Interrupt()
        {
            Enemy.animator.CancelActions();
            Enemy.animator.Aim = 0f;
            NextAttack = Mathf.Max(NextAttack, Time.time + 0.5f);
            CombatDirector.Release(this);
            if (Enemy.Alive && State == EnemyStateId.Attack) Set(EnemyStateId.Chase);
        }

        public void ReleaseCover() { if (Cover != null && Cover.User == this) Cover.User = null; Cover = null; }

        public void OnDeath() { StopAllCoroutines(); Set(EnemyStateId.Death); ReleaseCover(); CombatDirector.Release(this); enabled = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
