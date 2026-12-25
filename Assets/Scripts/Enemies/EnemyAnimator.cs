using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Animação procedural sobre peças rígidas. As subclasses calculam a pose;
    /// esta classe soma reações a tiros, espasmos e congelamento.
    /// </summary>
    public abstract class EnemyAnimator : MonoBehaviour
    {
        public Transform root;      // quadril: tudo pende dele
        public Transform[] bones;   // índice compartilhado com Hitbox.boneIndex
        protected Enemy enemy;
        protected Quaternion[] rest; protected Vector3 rootRest;
        Spring3[] flinch; Spring3 bodyKick;
        Quaternion[] frozenPose; bool wasFrozen; Vector3 frozenRoot;
        protected float phase, speed01, seed, age;
        protected Vector3 localVel;
        float skipTimer;

        /// <summary>Peso da mira (0 relaxado, 1 apontando).</summary>
        public float Aim { get; set; }
        public Vector3 AimPoint { get; set; }
        public bool Crouch { get; set; }
        public bool Asleep { get; set; }
        /// <summary>Tempo desde o início do ataque; negativo quando inativo.</summary>
        public float AttackTime { get; private set; } = 99f;
        public float AttackLength { get; private set; } = 1f;
        public float ReloadTime { get; private set; } = 99f; float reloadLength = 1f;
        protected float ReloadK => ReloadTime / reloadLength;
        protected float AttackK => AttackTime / AttackLength;
        public float FireKick { get; set; }

        protected virtual void Awake()
        {
            enemy = GetComponent<Enemy>();
            rest = new Quaternion[bones.Length]; frozenPose = new Quaternion[bones.Length]; flinch = new Spring3[bones.Length];
            for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation;
            rootRest = root.localPosition; seed = Random.value * 100f;
        }

        public void PlayAttack(float length) { AttackTime = 0f; AttackLength = length; }
        public void PlayReload(float length) { ReloadTime = 0f; reloadLength = length; }
        public void CancelActions() { AttackTime = ReloadTime = 99f; }

        /// <summary>Impulso rotacional no osso atingido, no sentido do disparo, propagado ao tronco.</summary>
        public void Flinch(int bone, Vector3 dir, float strength)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, MathUtil.Flat(dir).normalized);
            if (axis.sqrMagnitude < 0.01f) axis = transform.right;
            if (bone >= 0 && bone < flinch.Length) flinch[bone].Kick(axis * 620f * strength);
            if (flinch.Length > 1) flinch[1].Kick(axis * 300f * strength + Vector3.up * Random.Range(-160f, 160f) * strength);
            bodyKick.Kick(MathUtil.Flat(dir).normalized * 1.5f * strength + Vector3.down * 0.5f * strength);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt; AttackTime += dt; ReloadTime += dt;
            FireKick = Mathf.MoveTowards(FireKick, 0f, dt * 5f);
            if (enemy.Frozen)
            {
                if (!wasFrozen) { for (int i = 0; i < bones.Length; i++) frozenPose[i] = bones[i].localRotation; frozenRoot = root.localPosition; wasFrozen = true; }
                for (int i = 0; i < bones.Length; i++) bones[i].localRotation = frozenPose[i];
                root.localPosition = frozenRoot;
                return;
            }
            wasFrozen = false;
            // Longe da câmera, a pose é atualizada a ~20 Hz.
            if (PlayerRig.I != null && (PlayerRig.I.transform.position - transform.position).sqrMagnitude > 900f) { skipTimer += dt; if (skipTimer < 0.05f) return; dt = skipTimer; skipTimer = 0f; }

            localVel = transform.InverseTransformDirection(enemy.move.Velocity);
            speed01 = MathUtil.Damp(speed01, new Vector2(localVel.x, localVel.z).magnitude, 12f, dt);
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i];
            root.localPosition = rootRest;
            Pose(dt);

            if (enemy.Stunned)
                for (int i = 1; i < bones.Length; i++)
                    bones[i].localRotation *= Quaternion.Euler((Mathf.PerlinNoise(Time.time * 21f + i * 7f, seed) - 0.5f) * 46f, 0f, (Mathf.PerlinNoise(seed, Time.time * 24f + i * 5f) - 0.5f) * 36f);

            bodyKick.Update(120f, 13f, dt);
            root.position += bodyKick.value;
            for (int i = 0; i < bones.Length; i++)
            {
                if (flinch[i].value.sqrMagnitude < 0.01f && flinch[i].velocity.sqrMagnitude < 0.01f) continue;
                flinch[i].Update(150f, 13f, dt);
                Vector3 v = Vector3.ClampMagnitude(flinch[i].value, 70f);
                bones[i].rotation = Quaternion.AngleAxis(v.magnitude, v.normalized) * bones[i].rotation;
            }
        }

        protected abstract void Pose(float dt);

        /// <summary>Orienta um membro que, em repouso, aponta para -Y local.</summary>
        protected static Quaternion LimbTo(Vector3 dir, Vector3 forwardRef)
        {
            Vector3 f = Vector3.ProjectOnPlane(forwardRef, dir);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(Vector3.up, dir);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(Vector3.right, dir);
            return Quaternion.LookRotation(f, -dir);
        }

        /// <summary>IK analítica de dois ossos, com dica de direção para o cotovelo.</summary>
        protected static void TwoBone(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 hint, float weight)
        {
            if (weight <= 0.001f) return;
            float a = lower.localPosition.magnitude, b = end.localPosition.magnitude;
            Vector3 s = upper.position, d = target - s;
            float len = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.995f);
            Vector3 n = d.normalized;
            float x = (a * a - b * b + len * len) / (2f * len), h = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            Vector3 pole = Vector3.ProjectOnPlane(hint, n).normalized;
            Vector3 elbow = s + n * x + pole * h, tip = s + n * len;
            Quaternion q1 = LimbTo((elbow - s).normalized, -pole), q2 = LimbTo((tip - elbow).normalized, -pole);
            upper.rotation = Quaternion.Slerp(upper.rotation, q1, weight);
            lower.rotation = Quaternion.Slerp(lower.rotation, q2, weight);
        }
    }
}
