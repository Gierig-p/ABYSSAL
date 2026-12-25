using UnityEngine;

namespace Abyssal
{
    /// <summary>Movimentação em primeira pessoa: aceleração alta no chão, controle moderado no ar.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        public PlayerData data;
        CharacterController cc;
        PlayerRig rig;
        Vector3 velocity;
        float lastGrounded = -1f, jumpQueued = -1f, stepDistance, airTime;
        bool wasGrounded = true;
        int waterContacts;

        public float Height { get; private set; }
        public bool Crouching { get; private set; }
        public bool Running { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool InWater => waterContacts > 0;
        public Vector3 Velocity => velocity;
        public float PlanarSpeed => new Vector2(velocity.x, velocity.z).magnitude;
        public Vector2 MoveInput { get; private set; }
        /// <summary>Fase do passo, compartilhada com o head bob e o balanço da arma.</summary>
        public float StridePhase { get; private set; }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            rig = GetComponent<PlayerRig>();
            Height = data.standHeight;
            ApplyHeight();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool act = rig.CanAct;
            MoveInput = act ? Vector2.ClampMagnitude(GameInput.MoveValue, 1f) : Vector2.zero;
            UpdateCrouch(act && GameInput.CrouchHeld, dt);
            Running = act && GameInput.RunHeld && !Crouching && MoveInput.y > 0.1f;

            float target = Crouching ? data.crouchSpeed : Running ? data.runSpeed : data.walkSpeed;
            if (InWater) target *= 0.82f;
            Vector3 wish = transform.TransformDirection(new Vector3(MoveInput.x, 0f, MoveInput.y)) * target;
            Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);
            float rate = Grounded ? (wish.sqrMagnitude > 0.01f ? data.groundAcceleration : data.groundFriction) : data.airAcceleration * (wish.sqrMagnitude > 0.01f ? 1f : 0.15f);
            planar = Vector3.MoveTowards(planar, wish, rate * dt);

            if (Grounded) lastGrounded = Time.time;
            if (act && GameInput.Down(GameInput.Jump)) jumpQueued = Time.time;
            float vy = velocity.y;
            // Coyote time e buffer de pulo de 0,12 s deixam o comando confiável.
            if (Time.time - jumpQueued < 0.12f && Time.time - lastGrounded < 0.12f && CanStand())
            {
                vy = Mathf.Sqrt(2f * data.gravity * data.jumpHeight);
                jumpQueued = -1f; lastGrounded = -1f; Grounded = false;
                AudioManager.Play2D("jump", 0.6f);
            }
            else if (Grounded && vy <= 0f) vy = -3.5f;
            else vy -= data.gravity * dt;

            velocity = new Vector3(planar.x, vy, planar.z);
            Vector3 before = transform.position;
            CollisionFlags flags = cc.Move(velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
            Vector3 real = (transform.position - before) / dt;
            // Usa a velocidade real para não "acumular" força contra paredes.
            Vector3 realPlanar = MathUtil.Flat(real);
            if (realPlanar.magnitude < planar.magnitude * 0.6f) { velocity.x = realPlanar.x; velocity.z = realPlanar.z; }

            wasGrounded = Grounded;
            Grounded = cc.isGrounded;
            if (!Grounded) airTime += dt;
            else
            {
                if (!wasGrounded && airTime > 0.25f)
                {
                    rig.cam.Land(Mathf.Clamp01(airTime));
                    Footstep(1.3f);
                    GameEvents.RaiseNoise(transform.position, 7f, true);
                }
                airTime = 0f;
                UpdateSteps(dt);
            }
            if (transform.position.y < -60f) rig.vitals.Damage(9999f, transform.position, DamageType.Environment);
        }

        void UpdateSteps(float dt)
        {
            float speed = PlanarSpeed;
            if (speed < 0.5f) { StridePhase = Mathf.MoveTowards(StridePhase, Mathf.Round(StridePhase), dt * 2f); return; }
            float stride = Crouching ? 1.35f : Running ? 2.35f : 1.9f;
            stepDistance += speed * dt;
            StridePhase += speed * dt / stride;
            if (stepDistance < stride) return;
            stepDistance -= stride;
            Footstep(Crouching ? 0.35f : Running ? 1f : 0.7f);
            GameEvents.RaiseNoise(transform.position, Crouching ? 1.5f : Running ? 9f : 5f, true);
        }

        void Footstep(float vol)
        {
            string key = "step_concrete";
            if (InWater) key = "step_water";
            else if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, Layers.Solid))
            {
                key = SurfaceTag.Of(hit.collider) switch { SurfaceKind.Metal => "step_metal", SurfaceKind.Wood => "step_wood", _ => "step_concrete" };
            }
            AudioManager.Play2D(key, vol * 0.55f);
        }

        void UpdateCrouch(bool want, float dt)
        {
            if (Crouching && !want && !CanStand()) want = true;
            Crouching = want;
            float target = want ? data.crouchHeight : data.standHeight;
            if (Mathf.Approximately(target, Height)) return;
            Height = Mathf.MoveTowards(Height, target, 6.5f * dt);
            ApplyHeight();
        }

        void ApplyHeight() { cc.height = Height; cc.center = Vector3.up * (Height * 0.5f); }

        bool CanStand()
        {
            float r = cc.radius * 0.92f;
            Vector3 from = transform.position + Vector3.up * (r + 0.05f);
            float dist = data.standHeight - 2f * r - 0.05f;
            return !Physics.SphereCast(from, r, Vector3.up, out _, dist, Layers.Solid, QueryTriggerInteraction.Ignore);
        }

        public void AddImpulse(Vector3 v) { velocity += v; if (v.y > 0f) Grounded = false; }

        public void Teleport(Vector3 pos)
        {
            cc.enabled = false; transform.position = pos; cc.enabled = true;
            velocity = Vector3.zero; airTime = 0f;
        }

        public void WaterContact(int delta) => waterContacts = Mathf.Max(0, waterContacts + delta);

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic || hit.moveDirection.y < -0.3f) return;
            rb.AddForce(MathUtil.Flat(hit.moveDirection) * 1.4f, ForceMode.Impulse);
        }
    }
}
