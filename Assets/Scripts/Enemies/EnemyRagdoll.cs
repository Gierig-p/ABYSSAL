using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Converte as peças rígidas do modelo em ragdoll, separa membros e controla
    /// quantos corpos continuam simulados.
    /// </summary>
    public class EnemyRagdoll : MonoBehaviour
    {
        [System.Serializable]
        public class Part
        {
            public Transform bone;
            public Hitbox box;
            public float mass = 4f;
            public int parent = -1;
            [Tooltip("Pode ser arrancada do corpo.")]
            public bool severable;
            public GameObject stumpOnBody, stumpOnLimb;
            [HideInInspector] public Rigidbody body;
            [HideInInspector] public CharacterJoint joint;
            [HideInInspector] public bool severed;
        }

        public Part[] parts;
        public GameObject[] headPieces;      // malhas ocultadas quando a cabeça é destruída
        public GameObject headStump;
        public GameObject heldWeapon;
        Enemy enemy;
        bool active, headGone;
        float settleAt;
        static readonly List<EnemyRagdoll> live = new List<EnemyRagdoll>();

        void Awake() { enemy = GetComponent<Enemy>(); }
        void OnDestroy() { live.Remove(this); }

        public void Activate(DamageInfo info, Hitbox hit, bool headshot, bool highImpact)
        {
            active = true;
            if (TryGetComponent<CapsuleCollider>(out var body)) body.enabled = false;
            live.Add(this);
            settleAt = Time.time + 7f;
            Vector3 baseVel = enemy.move.LastVelocity;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                p.bone.gameObject.layer = Layers.Ragdoll;
                if (p.box != null) p.box.gameObject.layer = Layers.Ragdoll;
                p.body = p.bone.gameObject.AddComponent<Rigidbody>();
                p.body.mass = p.mass; p.body.linearDamping = 0.15f; p.body.angularDamping = 0.9f;
                p.body.interpolation = RigidbodyInterpolation.Interpolate;
                p.body.maxDepenetrationVelocity = 3f; p.body.solverIterations = 10;
                p.body.collisionDetectionMode = i == 0 ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.Discrete;
                p.body.linearVelocity = baseVel; p.body.angularVelocity = Random.insideUnitSphere * 1.5f;
            }
            foreach (var p in parts)
            {
                if (p.parent < 0) continue;
                var j = p.bone.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = parts[p.parent].body; j.anchor = Vector3.zero; j.axis = Vector3.right; j.swingAxis = Vector3.forward;
                j.enablePreprocessing = false; j.enableProjection = true; j.projectionDistance = 0.08f;
                bool leg = p.box != null && p.box.part == BodyPart.Leg;
                j.lowTwistLimit = new SoftJointLimit { limit = leg ? -70f : -60f }; j.highTwistLimit = new SoftJointLimit { limit = leg ? 55f : 60f };
                j.swing1Limit = new SoftJointLimit { limit = leg ? 25f : 50f }; j.swing2Limit = new SoftJointLimit { limit = 25f };
                p.joint = j;
            }
            DropWeapon(info.direction);
            if (headshot) DestroyHead(info.direction);

            // Impulso principal no ponto atingido e parte dele no tronco: o corpo inteiro acompanha.
            float force = info.force;
            var target = Find(hit) ?? parts[0];
            Vector3 dir = (info.direction + Vector3.up * (highImpact ? 0.32f : 0.12f)).normalized;
            if (target.body != null) target.body.AddForceAtPosition(dir * force * 0.55f, info.point, ForceMode.Impulse);
            foreach (var p in parts) if (p.body != null) p.body.AddForce(dir * force * 0.45f * (p.mass / 60f) * (highImpact ? 2.4f : 1f), ForceMode.Impulse);
            if (highImpact) TrySever(target, info.direction, 0.85f);
            DecalManager.BloodSpray(info.point, info.direction, highImpact ? 9 : 4, 6f);
            Invoke(nameof(Pool), 1.1f);
            Enforce();
        }

        void Pool() { if (parts[0].bone != null) DecalManager.BloodPool(parts[0].bone.position, Random.Range(1.1f, 1.9f)); }

        Part Find(Hitbox h) { if (h != null) foreach (var p in parts) if (p.box == h) return p; return null; }

        /// <summary>Projéteis que atingem o corpo depois da morte.</summary>
        public void HitCorpse(DamageInfo info, Hitbox hit, float burst)
        {
            var p = Find(hit);
            if (p == null) return;
            if (p.body != null) p.body.AddForceAtPosition(info.direction * info.force * 0.5f, info.point, ForceMode.Impulse);
            if (info.type == DamageType.Shell) { if (burst > 45f) TrySever(p, info.direction, 0.4f); }
            if (hit.part == BodyPart.Head && !headGone && info.amount > 20f) DestroyHead(info.direction);
        }

        void TrySever(Part p, Vector3 dir, float chance)
        {
            if (GameSettings.I.gore <= 0f) return;
            if (p.box != null && p.box.part == BodyPart.Head) { if (!headGone) DestroyHead(dir); return; }
            // Tiro no tronco à queima-roupa arranca um membro aleatório.
            if (!p.severable)
            {
                int start = Random.Range(0, parts.Length);
                for (int i = 0; i < parts.Length; i++) { var c = parts[(start + i) % parts.Length]; if (c.severable && !c.severed && c.box.part != BodyPart.Head) { p = c; break; } }
            }
            if (!p.severable || p.severed || Random.value > chance || p.joint == null) return;
            p.severed = true;
            Destroy(p.joint);
            p.bone.SetParent(transform, true);
            if (p.stumpOnBody != null) p.stumpOnBody.SetActive(true);
            if (p.stumpOnLimb != null) p.stumpOnLimb.SetActive(true);
            p.body.AddForce((dir + Vector3.up * 0.8f + Random.insideUnitSphere * 0.5f) * p.mass * 4.5f, ForceMode.Impulse);
            p.body.AddTorque(Random.insideUnitSphere * 4f, ForceMode.Impulse);
            Vfx.Blood(p.bone.position, dir, 2.2f); Vfx.Chunks(p.bone.position, dir, 7, 4.5f);
            AudioManager.Play("gore_tear", p.bone.position);
            if (p.parent >= 0) Bleed(p.stumpOnBody != null ? p.stumpOnBody.transform : parts[p.parent].bone);
        }

        /// <summary>Explosão forte: arranca vários membros de quem estava perto.</summary>
        public void Dismember(Vector3 dir, float overkill)
        {
            int n = overkill > 1.6f ? 3 : overkill > 0.9f ? 1 : 0;
            for (int i = 0; i < n; i++) TrySever(parts[0], dir, 0.85f);
        }

        /// <summary>O corpo inteiro vira pedaços (Inchado).</summary>
        public void Burst()
        {
            foreach (var r in enemy.renderers) if (r != null) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (GameSettings.I.gore > 0f) SpawnGibs(enemy.Center, Vector3.up, 12);
            Destroy(gameObject, 0.3f);
        }

        void DestroyHead(Vector3 dir)
        {
            if (headGone || GameSettings.I.gore <= 0f) return;
            headGone = true;
            Vector3 pos = enemy.head.position + Vector3.up * 0.1f;
            foreach (var g in headPieces) g.SetActive(false);
            foreach (var p in parts) if (p.box != null && p.box.part == BodyPart.Head) p.box.GetComponent<Collider>().enabled = false;
            if (headStump != null) { headStump.SetActive(true); Bleed(headStump.transform); }
            Vfx.Blood(pos, dir, 3.2f); Vfx.Blood(pos, Vector3.up, 1.6f); Vfx.Chunks(pos, dir, 14, 5.5f);
            DecalManager.BloodSpray(pos, dir, 8, 6f);
            SpawnGibs(pos, dir, 5);
            AudioManager.Play("head_burst", pos);
        }

        static void SpawnGibs(Vector3 pos, Vector3 dir, int count)
        {
            var a = GameAssets.I;
            for (int i = 0; i < count && a.gibMeshes.Length > 0; i++) Gib.Spawn(a.gibMeshes[Random.Range(0, a.gibMeshes.Length)], a.gibMaterial, pos + Random.insideUnitSphere * 0.08f, (dir * 2.6f + Random.insideUnitSphere * 2.4f + Vector3.up * 2f), Random.Range(0.8f, 1.25f), true);
        }

        void Bleed(Transform t) { var b = t.gameObject.AddComponent<Bleeder>(); b.until = Time.time + 2.6f; }

        public void Shatter(Vector3 dir)
        {
            var a = GameAssets.I;
            foreach (var p in parts)
            {
                if (a.iceMeshes.Length == 0) break;
                int n = p.mass > 8f ? 3 : 1;
                for (int i = 0; i < n; i++) Gib.Spawn(a.iceMeshes[Random.Range(0, a.iceMeshes.Length)], a.ice, p.bone.position + Random.insideUnitSphere * 0.15f, dir * 2f + Random.insideUnitSphere * 3f + Vector3.up * 1.5f, p.mass > 8f ? 1.5f : 1f, false);
            }
            Destroy(gameObject, 0.05f);
            foreach (var r in enemy.renderers) if (r != null) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        void DropWeapon(Vector3 dir)
        {
            if (heldWeapon == null) return;
            heldWeapon.transform.SetParent(transform, true);
            Layers.SetRecursive(heldWeapon, Layers.Debris);
            var c = heldWeapon.AddComponent<BoxCollider>(); c.size = new Vector3(0.05f, 0.13f, 0.4f); c.center = new Vector3(0f, 0f, 0.1f);
            var rb = heldWeapon.AddComponent<Rigidbody>(); rb.mass = 2f;
            rb.linearVelocity = dir * 1.6f + Vector3.up * 1.8f; rb.angularVelocity = Random.insideUnitSphere * 7f;
        }

        static void Enforce()
        {
            live.RemoveAll(r => r == null);
            while (live.Count > GraphicsController.MaxRagdolls) live[0].Settle();
        }

        void Update()
        {
            if (!active) return;
            if (Time.time > settleAt) Settle();
            // O disparo de alta velocidade pode tirar peças do mapa: remove em vez de simular para sempre.
            else if (parts[0].bone.position.y < -80f) Destroy(gameObject);
        }

        /// <summary>Encerra a simulação e funde o corpo em uma única malha (uma draw call).</summary>
        public void Settle()
        {
            if (!active) return;
            active = false;
            live.Remove(this);
            foreach (var p in parts) if (p.bone != null) { foreach (var j in p.bone.GetComponents<Joint>()) DestroyImmediate(j); }
            foreach (var rb in GetComponentsInChildren<Rigidbody>()) Destroy(rb);
            foreach (var c in GetComponentsInChildren<Collider>()) Destroy(c);
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var used = new List<GameObject>();
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                if (!groups.TryGetValue(r.sharedMaterial, out var list)) groups[r.sharedMaterial] = list = new List<CombineInstance>();
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = transform.worldToLocalMatrix * mf.transform.localToWorldMatrix });
                used.Add(mf.gameObject);
            }
            foreach (var kv in groups)
            {
                var go = new GameObject("Corpo"); go.transform.SetParent(transform, false);
                var m = new Mesh { name = "CorpoFundido" }; m.CombineMeshes(kv.Value.ToArray(), true, true);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
            }
            foreach (var g in used) { g.GetComponent<MeshRenderer>().enabled = false; }
            enemy.enabled = false; enabled = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => live.Clear();
    }

    /// <summary>Jato de sangue curto em um membro arrancado.</summary>
    public class Bleeder : MonoBehaviour
    {
        public float until; float next;
        void Update()
        {
            if (Time.time > until) { Destroy(this); return; }
            if (Time.time < next) return;
            next = Time.time + 0.09f;
            Vfx.Blood(transform.position, transform.up, 0.22f * Mathf.Clamp01((until - Time.time) / 1.5f) + 0.08f);
        }
    }

    /// <summary>Fragmento físico reciclável (carne ou gelo).</summary>
    public class Gib : MonoBehaviour
    {
        static readonly Queue<Gib> pool = new Queue<Gib>();
        const int Cap = 70;
        MeshFilter mf; MeshRenderer mr; Rigidbody rb; float shrinkAt, size; bool bloody, splat;

        public static void Spawn(Mesh mesh, Material mat, Vector3 pos, Vector3 vel, float size, bool bloody)
        {
            Gib g = null;
            while (pool.Count > 0 && g == null && (pool.Count >= Cap || pool.Peek() == null || !pool.Peek().gameObject.activeSelf)) g = pool.Dequeue();
            if (g == null)
            {
                var go = new GameObject("Fragmento") { layer = Layers.Debris };
                g = go.AddComponent<Gib>();
                g.mf = go.AddComponent<MeshFilter>(); g.mr = go.AddComponent<MeshRenderer>();
                var c = go.AddComponent<SphereCollider>(); c.radius = 0.045f;
                g.rb = go.AddComponent<Rigidbody>(); g.rb.mass = 0.3f; g.rb.angularDamping = 1.5f;
            }
            g.mf.sharedMesh = mesh; g.mr.sharedMaterial = mat; g.size = size; g.bloody = bloody; g.splat = false;
            g.transform.SetPositionAndRotation(pos, Random.rotation); g.transform.localScale = Vector3.one * size;
            g.gameObject.SetActive(true);
            g.rb.linearVelocity = vel; g.rb.angularVelocity = Random.insideUnitSphere * 16f;
            g.shrinkAt = Time.time + (bloody ? 14f : 4f) + Random.value * 2f;
            pool.Enqueue(g);
        }

        void Update()
        {
            float k = Time.time - shrinkAt;
            if (k <= 0f) return;
            if (k > 1f) { gameObject.SetActive(false); return; }
            transform.localScale = Vector3.one * size * (1f - k);
        }

        void OnCollisionEnter(Collision c)
        {
            if (splat || !bloody || c.contactCount == 0 || c.relativeVelocity.sqrMagnitude < 4f) return;
            splat = true;
            DecalManager.BloodSpray(transform.position, -c.GetContact(0).normal, 1, 0.6f);
            AudioManager.Play("gib_land", transform.position, 0.5f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => pool.Clear();
    }
}
