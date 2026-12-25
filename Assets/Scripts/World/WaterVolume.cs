using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Poça ou área alagada. Conduz eletricidade para tudo que estiver dentro.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WaterVolume : MonoBehaviour, IElectrifiable
    {
        public Renderer surface;
        readonly HashSet<Enemy> inside = new HashSet<Enemy>();
        bool playerIn, byPlayer; float until, nextTick, nextArc, level;
        BoxCollider box; MaterialPropertyBlock mpb;
        static readonly int ElecId = Shader.PropertyToID("_Electrify");
        const float TickDamage = 9f, TickTime = 0.4f;
        public bool Charged => Time.time < until;

        void Awake() { box = GetComponent<BoxCollider>(); mpb = new MaterialPropertyBlock(); }

        void OnTriggerEnter(Collider c)
        {
            if (c.gameObject.layer == Layers.Player) { playerIn = true; PlayerRig.I.motor.WaterContact(1); return; }
            var hb = c.GetComponent<Hitbox>();
            if (hb != null && inside.Add(hb.owner)) { hb.owner.CurrentWater = this; Vfx.Splash(hb.owner.transform.position + Vector3.up * 0.1f, 1f); }
        }
        void OnTriggerExit(Collider c)
        {
            if (c.gameObject.layer != Layers.Player) return;
            playerIn = false; if (PlayerRig.I != null) PlayerRig.I.motor.WaterContact(-1);
        }

        public void Electrify(float duration, bool fromPlayer)
        {
            if (!Charged) { nextTick = Time.time; AudioManager.Play("water_electric", box.bounds.ClosestPoint(PlayerRig.I != null ? PlayerRig.I.transform.position : transform.position)); }
            until = Mathf.Max(until, Time.time + duration); byPlayer = fromPlayer;
            foreach (var c in Physics.OverlapBox(box.bounds.center, box.bounds.extents + Vector3.up * 0.3f, Quaternion.identity, Layers.Solid, QueryTriggerInteraction.Ignore)) c.GetComponentInParent<ExplosiveBarrel>()?.Electrify(duration, fromPlayer);
        }

        void Update()
        {
            float target = Charged ? 1f : 0f;
            if (level != target)
            {
                level = Mathf.MoveTowards(level, target, Time.deltaTime * 4f);
                mpb.SetFloat(ElecId, level); surface.SetPropertyBlock(mpb);
            }
            // Hitboxes desativadas não geram OnTriggerExit: confere pela posição.
            inside.RemoveWhere(e => { bool gone = e == null || !e.Alive || !Contains(e.transform.position); if (gone && e != null && e.CurrentWater == this) e.CurrentWater = null; return gone; });
            if (!Charged) return;
            if (Time.time >= nextArc)
            {
                nextArc = Time.time + 0.05f;
                var b = box.bounds;
                Vector3 p = new Vector3(Random.Range(b.min.x, b.max.x), b.max.y + 0.03f, Random.Range(b.min.z, b.max.z));
                BeamFx.Lightning(p, p + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0f, 0.25f), Random.Range(-1.2f, 1.2f)), GameAssets.I.shock.color, 0.022f, 0.1f);
                if (Random.value < 0.25f) Vfx.Flash(p + Vector3.up * 0.4f, GameAssets.I.shock.color, 2.5f, 6f, 0.12f);
            }
            if (Time.time < nextTick) return;
            nextTick = Time.time + TickTime;
            DamageResult total = default;
            foreach (var e in new List<Enemy>(inside))
            {
                if (e.move.Airborne) continue;
                var r = e.TakeDamage(new DamageInfo { amount = TickDamage, type = DamageType.Shock, headMultiplier = 1f, point = e.Center, direction = Vector3.up, normal = Vector3.up, fromPlayer = byPlayer }, null);
                e.Stun(0.7f); total.applied |= r.applied; total.killed |= r.killed;
            }
            if (byPlayer && total.applied) GameEvents.RaiseHit(total);
            if (playerIn && PlayerRig.I != null && PlayerRig.I.motor.Grounded) PlayerRig.I.vitals.Damage(3f, PlayerRig.I.transform.position, DamageType.Shock);
        }

        bool Contains(Vector3 p) { var b = box.bounds; return p.x > b.min.x - 0.2f && p.x < b.max.x + 0.2f && p.z > b.min.z - 0.2f && p.z < b.max.z + 0.2f && p.y < b.max.y + 0.3f && p.y > b.min.y - 1f; }
    }
}
