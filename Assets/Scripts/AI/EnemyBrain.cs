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

        [Tooltip("Dormindo: não enxerga e só acorda com barulho, dor ou grito.")]
        public bool asleep;

        /// <summary>Esperando numa sala trancada: não reage a nada até ser liberado.</summary>
        public bool Held { get; set; }
        /// <summary>Parado no próprio posto (não abre portas).</summary>
        public bool Posted => State == EnemyStateId.Idle && !Returning;
        public bool Returning { get; set; }
        public Quaternion HomeRotation { get; private set; }
        /// <summary>Intensidade do último ruído: tiros fazem correr, passos fazem andar.</summary>
        public float NoiseRadius { get; private set; }
        float peak;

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
            Home = transform.position; HomeRotation = transform.rotation;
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
            if (s != EnemyStateId.Idle) asleep = false;
            Returning = false;
            if (s != EnemyStateId.Attack) CombatDirector.Release(this);
            State = s; current = states[s]; current.Begin();
        }

        void Update()
        {
            if (!Enemy.Alive || current == null) return;
            Enemy.animator.Asleep = asleep;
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

        /// <summary>Posiciona o inimigo no lugar onde está agora (usado pelos testes).</summary>
        public void Post() { Home = transform.position; HomeRotation = transform.rotation; }

        /// <summary>A sala foi destrancada: sai para o combate sabendo onde o alarme tocou.</summary>
        public void Release()
        {
            Held = false; if (!Enemy.Alive) return;
            Senses.Alerted = true; Enemy.Voice("alert", 0f);
            if (PlayerRig.I != null) Senses.Inform(PlayerRig.I.transform.position);
            if (!Enemy.Incapacitated) Set(EnemyStateId.Chase);
        }

        /// <summary>Viu algo de relance: para, encara e, se perder de vista, vai conferir.</summary>
        public bool Suspicious()
        {
            if (Senses.SeesPlayer && Senses.Awareness > 0.35f) { peak = Mathf.Max(peak, Senses.Awareness); Enemy.move.Stop(); Enemy.move.Face(Senses.Glimpse, 0.4f); return true; }
            if (Senses.SeesPlayer) return false;
            bool check = peak > 0.55f; peak = 0f;
            if (check) { NoisePoint = Senses.Glimpse; NoiseRadius = 5f; Set(EnemyStateId.Investigate); }
            return check;
        }

        void Rouse() { Senses.Alerted = true; if (PlayerRig.I != null) Senses.Inform(Senses.SeesPlayer ? PlayerRig.I.transform.position : Senses.LastKnown == Vector3.zero ? PlayerRig.I.transform.position : Senses.LastKnown); }

        /// <summary>Entra em combate e avisa o esquadrão, com atraso para não reagirem em uníssono.</summary>
        public void Engage(bool shout)
        {
            if (!Senses.Alerted) { Senses.Alerted = true; Enemy.Voice("alert", 0.5f); }
            if (!shout) return;
            foreach (var o in all)
            {
                if (o == this || !o.Enemy.Alive || o.Held || o.Senses.Alerted) continue;
                bool same = squad != "" && o.squad == squad;
                // O grito só alcança quem está por perto; paredes o abafam pela metade.
                float reach = same ? 11f : 7f, d = Vector3.Distance(o.transform.position, transform.position);
                if (d > reach || (d > reach * 0.5f && Muffled(Enemy.HeadPosition, o.Enemy.HeadPosition))) continue;
                Vector2 e = Random.insideUnitCircle * 1.5f;
                o.StartCoroutine(o.HearShout(Senses.LastKnown + new Vector3(e.x, 0f, e.y), Random.Range(0.45f, 1.5f)));
            }
        }

        System.Collections.IEnumerator HearShout(Vector3 pos, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Enemy.Alive || Senses.Alerted || Enemy.Incapacitated) yield break;
            Senses.Alerted = true; Senses.Inform(pos); NextAttack = Mathf.Max(NextAttack, Time.time + Random.Range(0.5f, 1.1f));
            Set(EnemyStateId.Chase);
        }

        static bool Muffled(Vector3 a, Vector3 b) => Physics.Linecast(a, b, Layers.World, QueryTriggerInteraction.Ignore);

        void OnNoise(Vector3 pos, float radius, bool player)
        {
            if (!player || Held || !Enemy.Alive || Enemy.Incapacitated) return;
            float d = Vector3.Distance(pos, transform.position), r = radius * Enemy.data.hearingMultiplier * (asleep ? 0.8f : 1f);
            if (d > r) return;
            // Paredes abafam o som.
            if (d > r * 0.3f && Muffled(pos + Vector3.up, Enemy.HeadPosition)) return;
            float err = Mathf.Lerp(0.3f, 4f, d / r);
            Vector2 e = Random.insideUnitCircle * err;
            NoisePoint = pos + new Vector3(e.x, 0f, e.y); NoiseRadius = radius;
            if (asleep) Enemy.Voice("alert", 0f);
            if (Senses.Alerted) { if (!Senses.SeesPlayer) Senses.Hint(NoisePoint); if (State == EnemyStateId.Investigate) Set(EnemyStateId.Investigate); return; }
            if (State == EnemyStateId.Idle || State == EnemyStateId.Patrol || (State == EnemyStateId.Investigate && radius > 12f)) Set(EnemyStateId.Investigate);
        }

        public void OnHurt(in DamageInfo info, bool pain)
        {
            bool was = Senses.Alerted; Held = false;
            if (info.fromPlayer && PlayerRig.I != null)
            {
                // A dor diz de onde veio o tiro, com menos precisão quanto mais longe.
                Vector2 e = Senses.SeesPlayer ? Vector2.zero : Random.insideUnitCircle * Senses.DistanceToPlayer * 0.12f;
                Senses.Inform(PlayerRig.I.transform.position + new Vector3(e.x, 0f, e.y));
            }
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
