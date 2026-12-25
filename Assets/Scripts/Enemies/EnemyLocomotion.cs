using UnityEngine;
using UnityEngine.AI;

namespace Abyssal
{
    /// <summary>Movimento pelo NavMesh, empurrões, levitação, arremesso e saltos balísticos.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyLocomotion : MonoBehaviour
    {
        public NavMeshAgent agent;
        public float bodyHeight = 1.8f, bodyRadius = 0.35f;
        Enemy enemy;
        enum Mode { Ground, Lifted, Falling, Leaping }
        Mode mode;
        Vector3 airVel, knock;
        float liftUntil, liftTarget, pendingFall, startY, leapTime;
        Vector3 lastPos;

        public bool Airborne => mode != Mode.Ground;
        public bool Leaping => mode == Mode.Leaping;
        public bool Levitating => mode == Mode.Lifted || mode == Mode.Falling;
        public Vector3 Velocity { get; private set; }
        public Vector3 LastVelocity => mode == Mode.Ground ? Vector3.ClampMagnitude(Velocity, 6f) : airVel;
        /// <summary>Resultado do último salto: aterrissou.</summary>
        public bool LeapDone { get; private set; }

        void Awake()
        {
            enemy = GetComponent<Enemy>();
            agent.updateRotation = false; agent.acceleration = enemy.data.acceleration; agent.angularSpeed = 0f; agent.autoBraking = true;
            agent.avoidancePriority = Random.Range(30, 70);
        }
        void OnEnable() { lastPos = transform.position; }
        // No prefab o agente vem desligado: criado junto com a cena, ele nasceria antes da malha de navegação.
        void Start() { if (mode == Mode.Ground && enemy.Alive) agent.enabled = true; }

        bool CanUse => mode == Mode.Ground && agent.enabled && agent.isOnNavMesh;

        public void GoTo(Vector3 pos, float speed)
        {
            if (!CanUse) return;
            agent.speed = speed; agent.isStopped = false;
            if ((agent.destination - pos).sqrMagnitude > 0.16f || !agent.hasPath) agent.SetDestination(pos);
        }
        public void Stop() { if (CanUse) { agent.isStopped = true; if (agent.hasPath) agent.ResetPath(); } }
        public bool Arrived(float tolerance = 0.5f) => !CanUse || (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= tolerance));
        public bool Reachable(Vector3 pos, NavMeshPath path) => CanUse && agent.CalculatePath(pos, path) && path.status == NavMeshPathStatus.PathComplete;

        public void Face(Vector3 worldPoint, float speedScale = 1f)
        {
            Vector3 d = MathUtil.Flat(worldPoint - transform.position);
            if (d.sqrMagnitude < 0.01f || mode != Mode.Ground) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), enemy.data.turnSpeed * speedScale * Time.deltaTime);
        }
        public void FaceMovement() { if (Velocity.sqrMagnitude > 0.2f) Face(transform.position + Velocity); }

        /// <summary>Velocidade adicionada por um impacto; no ar vira arremesso.</summary>
        public void Push(Vector3 deltaV)
        {
            if (mode == Mode.Ground) knock = Vector3.ClampMagnitude(knock + MathUtil.Flat(deltaV) * 1.6f, 7f);
            else airVel += deltaV * 2.6f;
        }

        public void Lift(float height, float seconds, float fallDamage)
        {
            if (agent.enabled) agent.enabled = false;
            if (mode != Mode.Lifted && mode != Mode.Falling) { startY = transform.position.y; airVel = MathUtil.Flat(Velocity) * 0.25f; }
            float room = height;
            // Respeita o teto: a cabeça nunca o atravessa.
            if (Physics.SphereCast(transform.position + Vector3.up * bodyHeight * 0.5f, bodyRadius * 0.8f, Vector3.up, out var hit, height + bodyHeight, Layers.World, QueryTriggerInteraction.Ignore))
                room = Mathf.Clamp(hit.distance + bodyRadius * 0.8f - bodyHeight * 0.5f - 0.1f, 0.05f, height);
            liftTarget = startY + room; liftUntil = Time.time + seconds; pendingFall = fallDamage; mode = Mode.Lifted;
        }

        public bool Leap(Vector3 target, float flightTime)
        {
            if (mode != Mode.Ground) return false;
            if (agent.enabled) agent.enabled = false;
            Vector3 d = target - transform.position;
            airVel = new Vector3(d.x / flightTime, d.y / flightTime + 0.5f * Gravity * flightTime, d.z / flightTime);
            mode = Mode.Leaping; leapTime = 0f; LeapDone = false;
            return true;
        }

        const float Gravity = 17f;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Velocity = Vector3.Lerp(Velocity, (transform.position - lastPos) / dt, 1f - Mathf.Exp(-18f * dt));
            lastPos = transform.position;
            if (mode == Mode.Ground)
            {
                if (knock.sqrMagnitude > 0.01f)
                {
                    if (CanUse) agent.Move(knock * dt);
                    knock = Vector3.MoveTowards(knock, Vector3.zero, 16f * dt);
                }
                // Mantém o corpo inclinado para a frente fora da câmera do jogador.
                var rig = PlayerRig.I;
                if (rig != null && CanUse && enemy.Alive)
                {
                    Vector3 away = transform.position - rig.transform.position; float dy = Mathf.Abs(away.y); away.y = 0f;
                    float gap = bodyRadius + 0.88f, dist = away.magnitude;
                    if (dy < 1.5f && dist < gap && dist > 0.01f) agent.Move(away / dist * Mathf.Min((gap - dist) * 9f, 6f) * dt);
                }
                return;
            }
            leapTime += dt;
            switch (mode)
            {
                case Mode.Lifted:
                    float wobble = Mathf.Sin(Time.time * 2.2f + transform.position.x) * 0.06f;
                    float want = (liftTarget + wobble - transform.position.y) * 5f;
                    airVel.y = MathUtil.Damp(airVel.y, want, 9f, dt);
                    airVel.x = MathUtil.Damp(airVel.x, 0f, 1.1f, dt); airVel.z = MathUtil.Damp(airVel.z, 0f, 1.1f, dt);
                    if (!enemy.Frozen) transform.Rotate(0f, 38f * dt, 0f);
                    if (Time.time > liftUntil) { mode = Mode.Falling; airVel.y = Mathf.Min(airVel.y, 0f); }
                    break;
                default: airVel.y -= Gravity * 1.2f * dt; break;
            }
            MoveAir(airVel * dt);
        }

        void MoveAir(Vector3 delta)
        {
            float len = delta.magnitude;
            if (len < 1e-5f) return;
            Vector3 p1 = transform.position + Vector3.up * (bodyRadius + 0.05f), p2 = transform.position + Vector3.up * Mathf.Max(bodyRadius + 0.06f, bodyHeight - bodyRadius);
            if (Physics.CapsuleCast(p1, p2, bodyRadius * 0.9f, delta / len, out var hit, len + 0.03f, Layers.Solid, QueryTriggerInteraction.Ignore))
            {
                transform.position += delta / len * Mathf.Max(0f, hit.distance - 0.03f);
                if (hit.normal.y > 0.5f && airVel.y <= 0f && mode != Mode.Lifted) { Land(); return; }
                float speed = airVel.magnitude;
                airVel = Vector3.ProjectOnPlane(airVel, hit.normal) * 0.7f;
                // Inimigo arremessado contra a parede.
                if (Levitating && speed > 5f) { AudioManager.Play("body_fall", hit.point, 0.7f); enemy.animator.Flinch(-1, -hit.normal, 1.5f); }
            }
            else transform.position += delta;
            if (leapTime > 6f) Land();
        }

        void Land()
        {
            bool leap = mode == Mode.Leaping;
            Vector3 v = airVel;
            mode = Mode.Ground; airVel = Vector3.zero; knock = MathUtil.Flat(v) * 0.4f; LeapDone = true;
            if (NavMesh.SamplePosition(transform.position, out var nh, 3f, agent.areaMask)) { transform.position = nh.position; lastPos = transform.position; }
            if (enemy.Alive) { agent.enabled = true; if (agent.isOnNavMesh) agent.ResetPath(); }
            if (!leap) enemy.OnLanded(pendingFall, v);
        }

        public void Shutdown() { if (agent.enabled) agent.enabled = false; enabled = false; }
    }
}
