using System.Collections;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Maré Gravitacional: onda no chão que ergue inimigos e objetos leves na área mirada.</summary>
    public class LevitateAbility : Ability
    {
        static readonly Collider[] buf = new Collider[48];

        protected override void Execute()
        {
            AudioManager.Play2D("levitate_cast");
            rig.cam.Shake(0.2f);
            // A onda parte do jogador e para no ponto mirado, sem atravessar paredes.
            Vector3 flat = MathUtil.Flat(Forward).normalized;
            if (flat == Vector3.zero) flat = rig.transform.forward;
            float dist = data.range;
            if (Physics.Raycast(Origin, Forward, out var aim, 40f, Layers.World, QueryTriggerInteraction.Ignore)) dist = Mathf.Min(dist, MathUtil.Flat(aim.point - Origin).magnitude);
            var focus = AimTarget(data.range + data.radius, 9f);
            if (focus != null) dist = Mathf.Min(data.range, MathUtil.Flat(focus.Center - Origin).magnitude);
            if (Physics.SphereCast(rig.transform.position + Vector3.up * 0.7f, 0.2f, flat, out var wall, dist, Layers.World, QueryTriggerInteraction.Ignore)) dist = Mathf.Max(0f, wall.distance - 0.3f);
            Vector3 center = rig.transform.position + flat * dist;
            if (Physics.Raycast(center + Vector3.up * 1.2f, Vector3.down, out var g, 6f, Layers.World, QueryTriggerInteraction.Ignore)) center = g.point;
            StartCoroutine(Wave(rig.transform.position, center));
        }

        IEnumerator Wave(Vector3 from, Vector3 center)
        {
            float travel = Vector3.Distance(from, center) / 32f;
            for (float t = 0f; t < travel; t += Time.deltaTime)
            {
                Vector3 p = Vector3.Lerp(from, center, t / travel);
                for (int i = 0; i < 3; i++) Vfx.Glow(p + Random.insideUnitSphere * 0.5f + Vector3.up * 0.1f, Vector3.up * Random.Range(0.8f, 2.4f), 0.06f, 0.5f, i == 0 ? data.secondaryColor : data.color);
                yield return null;
            }
            Vfx.Flash(center + Vector3.up * 0.6f, data.color, 7f, data.radius * 2f, 0.5f);
            AudioManager.Play("levitate_wave", center);
            Lift(center);
            for (float r = 0.4f; r < data.radius; r += Time.deltaTime * 20f)
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    Vfx.Glow(center + new Vector3(Mathf.Cos(a) * r, 0.08f, Mathf.Sin(a) * r), Vector3.up * Random.Range(0.8f, 2.8f), 0.07f, 0.65f, i % 3 == 0 ? data.secondaryColor : data.color);
                }
                yield return null;
            }
            for (float t = 0f; t < data.duration - 0.6f; t += Time.deltaTime)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Random.value) * data.radius;
                Vfx.Glow(center + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r), Vector3.up * Random.Range(0.6f, 1.6f), 0.04f, 1.1f, Random.value < 0.3f ? data.secondaryColor : data.color);
                yield return null;
            }
        }

        void Lift(Vector3 center)
        {
            DamageResult hit = default;
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                var e = Enemy.Active[i];
                if (!e.Alive || MathUtil.Flat(e.transform.position - center).magnitude > data.radius || Mathf.Abs(e.transform.position.y - center.y) > 2.6f) continue;
                if (Physics.Linecast(center + Vector3.up * 0.9f, e.Center, Layers.World, QueryTriggerInteraction.Ignore)) continue;
                e.Levitate(data.levitateHeight, data.duration, data.fallDamage);
                hit.applied = true;
            }
            if (hit.applied) GameEvents.RaiseHit(hit);
            int n = Physics.OverlapSphereNonAlloc(center, data.radius, buf, (1 << Layers.Prop) | (1 << Layers.Ragdoll) | (1 << Layers.Debris));
            for (int i = 0; i < n; i++)
            {
                var l = buf[i].GetComponentInParent<ILevitatable>();
                if (l != null) l.Levitate(data.levitateHeight * Random.Range(0.6f, 1.1f), data.duration);
                else if (buf[i].attachedRigidbody != null && !buf[i].attachedRigidbody.isKinematic) buf[i].attachedRigidbody.AddForce(Vector3.up * 5f + Random.insideUnitSphere, ForceMode.VelocityChange);
            }
        }
    }
}
