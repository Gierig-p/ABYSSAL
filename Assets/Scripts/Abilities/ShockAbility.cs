using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Descarga Abissal: raio que atordoa, salta para até três alvos e eletrifica poças.</summary>
    public class ShockAbility : Ability
    {
        readonly List<Enemy> chain = new List<Enemy>();

        protected override void Execute()
        {
            AudioManager.Play2D("shock_cast");
            Vector3 hand = HandPoint(2);
            Vfx.Flash(hand + Forward * 0.3f, data.color, 5f, 10f, 0.22f);
            rig.cam.Shake(0.12f);

            var target = AimTarget(data.range, 5f);
            if (target == null)
            {
                Vector3 end = Origin + Forward * data.range;
                float limit = data.range;
                if (Physics.Raycast(Origin, Forward, out var hit, data.range, Layers.Solid, QueryTriggerInteraction.Ignore)) { end = hit.point; limit = hit.distance; }
                if (Physics.Raycast(Origin, Forward, out var wh, limit + 0.3f, 1 << Layers.Water, QueryTriggerInteraction.Collide))
                {
                    end = wh.point;
                    wh.collider.GetComponentInParent<IElectrifiable>()?.Electrify(data.duration * 1.5f, true);
                }
                else if (hit.collider != null)
                {
                    DecalManager.Scorch(hit.point, hit.normal, 0.5f);
                    hit.collider.GetComponentInParent<IElectrifiable>()?.Electrify(data.duration, true);
                }
                Bolts(end);
                Vfx.Sparks(end, -Forward, 14, 7f, data.color);
                AudioManager.Play("shock_hit", end, 0.7f);
                return;
            }

            chain.Clear(); chain.Add(target);
            while (chain.Count < data.maxTargets)
            {
                var from = chain[chain.Count - 1];
                Enemy next = null; float best = data.radius;
                foreach (var e in Enemy.Active)
                {
                    if (!e.Alive || chain.Contains(e)) continue;
                    float d = Vector3.Distance(e.Center, from.Center);
                    if (d < best && Visible(from.Center, e)) { best = d; next = e; }
                }
                if (next == null) break;
                chain.Add(next);
            }

            DamageResult result = default;
            Vector3 prev = hand;
            for (int i = 0; i < chain.Count; i++)
            {
                var e = chain[i];
                Vector3 c = e.Center;
                if (i == 0) Bolts(c); else BeamFx.Lightning(prev, c, data.color, 0.05f, 0.25f);
                Vfx.Sparks(c, (prev - c).normalized, 12, 6f, data.color);
                Vfx.Flash(c, data.color, 3f, 6f, 0.25f);
                var r = e.TakeDamage(Info(data.damage, DamageType.Shock, e, (c - prev).normalized, 1.5f), null);
                e.Stun(data.duration);
                result.applied |= r.applied; result.killed |= r.killed; result.dealt += r.dealt;
                e.CurrentWater?.Electrify(data.duration * 1.5f, true);
                prev = c;
            }
            AudioManager.Play("shock_hit", target.Center);
            if (result.applied) GameEvents.RaiseHit(result);
        }

        void Bolts(Vector3 end)
        {
            for (int f = 1; f < 5; f += 1) BeamFx.Lightning(HandPoint(f), end + Random.insideUnitSphere * 0.12f, data.color, 0.035f, 0.24f);
        }
    }
}
