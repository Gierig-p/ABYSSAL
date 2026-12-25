using UnityEngine;

namespace Abyssal
{
    /// <summary>Emissor ambiental: gotas, jato de alta pressão, vapor, faíscas, fogo e bolhas.</summary>
    public class HazardEmitter : MonoBehaviour
    {
        public enum Kind { Drip, Jet, Steam, Sparks, Fire, Dust, Bubbles }
        public Kind kind;
        public float rate = 1f, power = 1f;
        [Tooltip("Explode uma vez quando o jogador entra no gatilho.")]
        public bool burstOnApproach;
        public float burstRange = 6f;
        bool burst; float next, damageAt;

        void Update()
        {
            var p = PlayerRig.I;
            if (p == null || Time.timeScale == 0f) return;
            float d = (p.EyePosition - transform.position).sqrMagnitude;
            if (d > 900f) return;
            if (burstOnApproach && !burst)
            {
                if (d > burstRange * burstRange) return;
                burst = true;
                AudioManager.Play("pipe_burst", transform.position); p.cam.ShakeAt(transform.position, 0.55f, 14f);
                Vfx.Sparks(transform.position, transform.forward, 26, 10f, new Color(1f, 0.6f, 0.25f)); Vfx.Dust(transform.position, transform.forward, new Color(0.7f, 0.75f, 0.75f, 0.5f), 16, 0.8f);
                var loop = GetComponent<LoopSound>(); if (loop != null) loop.enabled = true;
            }
            if (Time.time < next) return;
            switch (kind)
            {
                case Kind.Drip:
                    next = Time.time + Random.Range(0.5f, 1.6f) / rate; Vfx.WaterJet(transform.position, Vector3.zero);
                    if (Random.value < 0.35f) AudioManager.Play("drip", transform.position + Vector3.down * 2f, 0.5f);
                    break;
                case Kind.Jet:
                    next = Time.time + 0.022f / rate;
                    for (int i = 0; i < 2; i++) Vfx.WaterJet(transform.position, MathUtil.ConeDirection(transform.forward, 9f) * Random.Range(5f, 9f) * power);
                    if (Random.value < 0.2f) Vfx.Frost(transform.position + transform.forward * 0.5f, transform.forward * 2f * power, 0.5f, 0.7f, 0.14f);
                    break;
                case Kind.Steam:
                    next = Time.time + 0.06f / rate; Vfx.Smoke(transform.position, MathUtil.ConeDirection(transform.forward, 12f) * Random.Range(1.2f, 2.8f) * power, 0.55f * power, 1.3f, 0.2f);
                    if (burst && Time.time > damageAt && d < 1.7f && Vector3.Dot(transform.forward, (p.EyePosition - transform.position).normalized) > 0.4f) { damageAt = Time.time + 0.6f; p.vitals.Damage(3f, transform.position, DamageType.Environment); }
                    break;
                case Kind.Sparks:
                    next = Time.time + Random.Range(0.8f, 3.6f) / rate;
                    Vfx.Sparks(transform.position, transform.forward, 16, 5f * power, new Color(1f, 0.62f, 0.25f)); Vfx.Flash(transform.position + transform.forward * 0.2f, new Color(1f, 0.65f, 0.35f), 3f, 6f, 0.12f);
                    AudioManager.Play("spark", transform.position, 0.6f);
                    break;
                case Kind.Fire:
                    next = Time.time + 0.045f / rate; Vector3 o = Random.insideUnitSphere * 0.22f * power; o.y = 0f;
                    Vfx.Glow(transform.position + o, Vector3.up * Random.Range(0.6f, 1.5f), Random.Range(0.12f, 0.26f) * power, 0.45f, new Color(1f, Random.Range(0.3f, 0.6f), 0.1f));
                    if (Random.value < 0.18f) Vfx.Ember(transform.position + o, Vector3.up * Random.Range(1f, 2.4f) + Random.insideUnitSphere * 0.4f);
                    if (Random.value < 0.12f) Vfx.Smoke(transform.position + Vector3.up * 0.6f, Vector3.up * 0.9f, 0.6f, 1.6f, 0.2f);
                    break;
                case Kind.Dust:
                    next = Time.time + 0.4f / rate;
                    Vfx.Glow(p.EyePosition + new Vector3(Random.Range(-6f, 6f), Random.Range(-1f, 2f), Random.Range(-6f, 6f)), Random.insideUnitSphere * 0.08f, 0.012f, 4f, new Color(0.4f, 0.42f, 0.36f, 0.5f));
                    break;
                case Kind.Bubbles:
                    next = Time.time + 0.16f / rate; Vfx.Glow(transform.position + Random.insideUnitSphere * power, Vector3.up * Random.Range(0.4f, 1.1f), Random.Range(0.02f, 0.06f), 3.5f, new Color(0.25f, 0.6f, 0.65f, 0.6f));
                    break;
            }
        }
    }
}
