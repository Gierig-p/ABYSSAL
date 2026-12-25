using UnityEngine;

namespace Abyssal
{
    /// <summary>Zero Abissal: rajada curta em cone que imobiliza por completo.</summary>
    public class FreezeAbility : Ability
    {
        public float coneAngle = 13f;

        protected override void Execute()
        {
            AudioManager.Play2D("freeze_cast");
            rig.cam.Shake(0.14f);
            Vector3 hand = rig.viewModel.ToWorldView(rig.leftHand.Palm.position);
            Vfx.Flash(hand + Forward * 0.5f, data.color, 4f, 9f, 0.3f);
            float reach = data.range;
            if (Physics.Raycast(Origin, Forward, out var wall, data.range, Layers.World, QueryTriggerInteraction.Ignore))
            {
                reach = wall.distance;
                for (int i = 0; i < 4; i++)
                    if (Physics.Raycast(Origin, MathUtil.ConeDirection(Forward, coneAngle * 0.6f), out var h, data.range, Layers.World, QueryTriggerInteraction.Ignore)) DecalManager.Frost(h.point, h.normal, Random.Range(0.6f, 1.3f));
            }
            for (int i = 0; i < 26; i++)
            {
                Vector3 d = MathUtil.ConeDirection(Forward, coneAngle);
                float sp = Random.Range(9f, 24f);
                Vfx.Frost(hand, d * sp, 0.42f, Mathf.Min(0.5f, reach / sp), 0.2f);
                if (i % 2 == 0) Vfx.Sparks(hand, d, 1, 18f, data.color);
            }
            DamageResult result = default;
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                var e = Enemy.Active[i];
                if (!e.Alive) continue;
                Vector3 to = e.Center - Origin; float dist = to.magnitude;
                float slack = Mathf.Atan2(0.5f, dist) * Mathf.Rad2Deg;
                if (dist > data.range || Vector3.Angle(Forward, to) > coneAngle + slack || !Visible(Origin, e)) continue;
                // O dano inicial vem antes do congelamento para não receber o bônus de 50%.
                var r = e.TakeDamage(Info(data.damage, DamageType.Frost, e, to.normalized, 1f), null);
                if (e.Alive) e.Freeze(data.duration);
                result.applied |= r.applied; result.killed |= r.killed; result.dealt += r.dealt;
                AudioManager.Play("freeze_hit", e.Center);
            }
            if (result.applied) GameEvents.RaiseHit(result);
        }
    }
}
