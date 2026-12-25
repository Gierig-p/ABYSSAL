using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Dano em área para todos: inimigos, jogador, barris e objetos. A força cai com a distância
    /// e paredes ou coberturas protegem quem está atrás delas.
    /// </summary>
    public static class Explosion
    {
        static readonly Collider[] found = new Collider[96];

        /// <param name="wet">Explosão orgânica (Inchado) em vez de fogo.</param>
        public static void Detonate(Vector3 pos, float radius, float enemyDamage, float playerDamage, bool fromPlayer, bool wet = false)
        {
            Effects(pos, radius, wet);

            DamageResult total = default;
            foreach (var e in Enemy.Active.ToArray())
            {
                if (e == null || !e.Alive) continue;
                float k = Power(pos, radius, e.Center, e.HeadPosition, e.transform.position + Vector3.up * 0.25f);
                if (k <= 0f) continue;
                Vector3 dir = Away(pos, e.Center);
                var r = e.TakeDamage(new DamageInfo { amount = enemyDamage * k, type = DamageType.Explosion, headMultiplier = 1f, point = e.Center, direction = dir, normal = -dir, force = 150f * k, fromPlayer = fromPlayer }, null);
                total.applied |= r.applied; total.killed |= r.killed; total.dealt += r.dealt;
            }
            if (fromPlayer && total.applied) GameEvents.RaiseHit(total);

            var p = PlayerRig.I;
            if (p != null && p.vitals.Alive)
            {
                float k = Power(pos, radius, p.ChestPosition, p.EyePosition, p.transform.position + Vector3.up * 0.25f);
                if (k > 0f)
                {
                    p.vitals.Damage(playerDamage * k, pos, DamageType.Explosion);
                    if (!p.vitals.Invulnerable) p.motor.AddImpulse(MathUtil.Flat(Away(pos, p.ChestPosition)) * 5f * k);
                }
                p.cam.ShakeAt(pos, 0.75f, radius * 4f);
            }

            // Barris, caixas, objetos soltos e corpos.
            var done = new HashSet<IDamageable>();
            int n = Physics.OverlapSphereNonAlloc(pos, radius, found, Layers.Solid | (1 << Layers.Ragdoll) | (1 << Layers.Debris), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = found[i];
                Vector3 at = c.bounds.center;
                var d = c.GetComponentInParent<IDamageable>();
                if (d != null && !(d is Hitbox))
                {
                    if (!done.Add(d) || Blocked(pos, at, c)) continue;
                    Vector3 dir = Away(pos, at);
                    d.TakeDamage(new DamageInfo { amount = enemyDamage * Falloff(pos, at, radius), type = DamageType.Explosion, headMultiplier = 1f, point = c.bounds.ClosestPoint(pos), direction = dir, normal = -dir, force = 60f, fromPlayer = fromPlayer });
                }
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) c.attachedRigidbody.AddExplosionForce(5.5f, pos, radius, 0.6f, ForceMode.VelocityChange);
            }
            GameEvents.RaiseNoise(pos, wet ? 30f : 45f, true);
        }

        static Vector3 Away(Vector3 pos, Vector3 to) { Vector3 d = to - pos; return (d.sqrMagnitude < 0.01f ? Vector3.up : d.normalized + Vector3.up * 0.35f).normalized; }

        static float Falloff(Vector3 pos, Vector3 to, float radius)
        {
            float d = Vector3.Distance(pos, to);
            return d > radius ? 0f : Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(radius, radius * 0.4f, d));
        }

        /// <summary>Força no alvo: distância até o centro do corpo vezes a parte dele que não está protegida.</summary>
        static float Power(Vector3 pos, float radius, Vector3 center, Vector3 head, Vector3 feet)
        {
            float k = Falloff(pos, center, radius);
            if (k <= 0f) return 0f;
            float open = (Clear(pos, center) ? 0.5f : 0f) + (Clear(pos, head) ? 0.3f : 0f) + (Clear(pos, feet) ? 0.2f : 0f);
            return k * open;
        }
        static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, Layers.World, QueryTriggerInteraction.Ignore);
        static bool Blocked(Vector3 a, Vector3 b, Collider self) => Physics.Linecast(a, b, out var h, Layers.World, QueryTriggerInteraction.Ignore) && h.collider != self && h.collider.GetComponentInParent<IDamageable>() == null;

        static void Effects(Vector3 pos, float radius, bool wet)
        {
            Color hot = wet ? new Color(0.75f, 1f, 0.3f) : new Color(1f, 0.6f, 0.2f);
            Vfx.Flash(pos + Vector3.up * 0.3f, hot, wet ? 7f : 12f, radius * 3.2f, wet ? 0.3f : 0.45f);
            if (wet)
            {
                AudioManager.Play("explosion_wet", pos);
                Vfx.Blood(pos, Vector3.up, 4f); Vfx.Chunks(pos, Vector3.up, 26, 8f);
                for (int i = 0; i < 26; i++) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Vfx.Glow(pos + d * 0.3f, d * Random.Range(2f, 6f), Random.Range(0.05f, 0.18f), Random.Range(0.25f, 0.6f), new Color(0.6f, 1f, 0.25f, 0.6f)); }
                for (int i = 0; i < 6; i++) DecalManager.BloodSpray(pos, (Random.onUnitSphere + Vector3.down * 0.2f).normalized, 3, radius);
            }
            else
            {
                AudioManager.Play("explosion", pos);
                Vfx.Sparks(pos, Vector3.up, 34, 15f, hot);
                for (int i = 0; i < 22; i++) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Vfx.Glow(pos + d * 0.4f, d * Random.Range(1.5f, 6f), Random.Range(0.5f, 1.3f), Random.Range(0.16f, 0.42f), Color.Lerp(new Color(1f, 0.32f, 0.06f), new Color(1f, 0.85f, 0.4f), Random.value)); }
                for (int i = 0; i < 24; i++) Vfx.Ember(pos + Random.insideUnitSphere * 0.4f, Random.onUnitSphere * Random.Range(2f, 7f) + Vector3.up * 2f);
                Vfx.Dust(pos, Vector3.up, new Color(0.16f, 0.15f, 0.14f, 0.6f), 12, 0.8f);
            }
            for (int i = 0; i < 12; i++) { Vector3 d = Random.insideUnitSphere; Vfx.Smoke(pos + d * 0.6f, d * 1.8f + Vector3.up * 1.1f, Random.Range(0.7f, 1.5f), Random.Range(0.9f, 2.2f), wet ? 0.18f : 0.38f); }
            if (Physics.Raycast(pos, Vector3.down, out var g, 2.5f, Layers.World, QueryTriggerInteraction.Ignore)) DecalManager.Scorch(g.point, g.normal, radius * (wet ? 0.45f : 0.65f));
        }
    }
}
