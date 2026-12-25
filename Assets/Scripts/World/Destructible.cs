using UnityEngine;

namespace Abyssal
{
    /// <summary>Objeto quebrável; pode esconder um item.</summary>
    public class Destructible : MonoBehaviour, IDamageable
    {
        public float health = 25f;
        public SurfaceKind debris = SurfaceKind.Wood;
        public GameObject reveal;
        public string id = "";
        [Tooltip("Causa choque elétrico ao redor quando destruído.")]
        public bool electric;
        protected bool broken;

        void Start() { if (reveal != null) reveal.SetActive(false); }

        public virtual DamageResult TakeDamage(in DamageInfo info)
        {
            if (broken) return default;
            health -= info.amount;
            if (health <= 0f) Break(info.direction);
            return default; // objetos não geram hitmarker
        }

        void Break(Vector3 dir)
        {
            broken = true;
            Vector3 c = GetComponentInChildren<Renderer>().bounds.center;
            Color col = debris == SurfaceKind.Wood ? new Color(0.4f, 0.27f, 0.15f, 0.5f) : debris == SurfaceKind.Glass ? new Color(0.6f, 0.8f, 0.85f, 0.5f) : new Color(0.4f, 0.42f, 0.42f, 0.5f);
            Vfx.Dust(c, Vector3.up, col, 14, 0.7f);
            for (int i = 0; i < 3; i++) Vfx.Dust(c + Random.insideUnitSphere * 0.3f, (dir + Random.insideUnitSphere).normalized, col, 8, 0.4f);
            if (debris == SurfaceKind.Glass) Vfx.IceBurst(c, 24, 4f);
            AudioManager.Play(debris == SurfaceKind.Wood ? "break_wood" : debris == SurfaceKind.Glass ? "break_glass" : "break_metal", c);
            if (reveal != null) { reveal.SetActive(true); reveal.transform.SetParent(null, true); }
            if (electric)
            {
                Vfx.Flash(c, GameAssets.I.shock.color, 7f, 12f, 0.4f); AudioManager.Play("shock_hit", c);
                foreach (var e in Enemy.Active.ToArray())
                    if (e.Alive && Vector3.Distance(e.Center, c) < 4.5f) { BeamFx.Lightning(c, e.Center, GameAssets.I.shock.color); e.TakeDamage(new DamageInfo { amount = 20f, type = DamageType.Shock, headMultiplier = 1f, point = e.Center, direction = (e.Center - c).normalized, normal = Vector3.up, fromPlayer = true }, null); e.Stun(1.5f); }
                foreach (var h in Physics.OverlapSphere(c, 2.5f, 1 << Layers.Water, QueryTriggerInteraction.Collide)) h.GetComponent<IElectrifiable>()?.Electrify(3f, true);
            }
            GameEvents.RaiseNoise(c, 9f, true);
            if (LevelManager.I != null) LevelManager.I.Consume(id);
            Destroy(gameObject);
        }
    }
}
