using UnityEngine;

namespace Abyssal
{
    /// <summary>Objeto pequeno que reage a tiros e à Maré Gravitacional.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PhysicsProp : MonoBehaviour, ILevitatable, IDamageable
    {
        Rigidbody rb; float until, targetY; bool floating; float lastSound;
        void Awake() { rb = GetComponent<Rigidbody>(); }

        public void Levitate(float height, float duration)
        {
            float room = height;
            if (Physics.Raycast(transform.position, Vector3.up, out var h, height + 0.6f, Layers.World)) room = Mathf.Max(0f, h.distance - 0.6f);
            targetY = transform.position.y + room; until = Time.time + duration; floating = true; rb.WakeUp();
            rb.AddTorque(Random.insideUnitSphere * 0.6f, ForceMode.VelocityChange);
        }

        void FixedUpdate()
        {
            if (!floating) return;
            if (Time.time > until) { floating = false; return; }
            rb.AddForce(-Physics.gravity, ForceMode.Acceleration);
            rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, Vector3.up * Mathf.Clamp((targetY - transform.position.y) * 3f, -2f, 4f), 0.12f);
        }

        public DamageResult TakeDamage(in DamageInfo info)
        {
            rb.AddForceAtPosition(info.direction * Mathf.Min(info.force, 30f) * 0.12f, info.point, ForceMode.Impulse);
            return default;
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.relativeVelocity.sqrMagnitude < 6f || Time.time - lastSound < 0.2f || Time.timeSinceLevelLoad < 2f) return;
            lastSound = Time.time;
            AudioManager.Play("prop_hit", transform.position, Mathf.Clamp01(c.relativeVelocity.magnitude / 8f));
        }
    }
}
