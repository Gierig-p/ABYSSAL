using UnityEngine;

namespace Abyssal
{
    /// <summary>Disparo dos inimigos armados. A chance de acerto depende de distância, movimento e visibilidade.</summary>
    public class EnemyGun : MonoBehaviour
    {
        public Transform muzzle;
        public MeshRenderer flash;
        public bool shotgun;
        Enemy enemy;
        float flashEnd;
        public int Ammo { get; private set; }

        void Awake() { enemy = GetComponent<Enemy>(); Ammo = enemy.data.magazine; if (flash != null) flash.enabled = false; }
        void Update() { if (flash != null && flash.enabled && Time.time > flashEnd) flash.enabled = false; }
        public void Refill() => Ammo = enemy.data.magazine;

        /// <summary>Chance de acerto do Atirador contra o estado atual do jogador.</summary>
        public float HitChance(PlayerRig p, float visibility)
        {
            float d = Vector3.Distance(muzzle.position, p.ChestPosition);
            float dist = d < 10f ? 1.18f : d < 20f ? Mathf.Lerp(1.18f, 0.82f, (d - 10f) / 10f) : Mathf.Lerp(0.82f, 0.35f, (d - 20f) / 15f);
            float mv = Mathf.Lerp(1.12f, 0.62f, p.SpeedFactor) * (p.motor.Grounded ? 1f : 0.75f) * (p.motor.Crouching ? 0.88f : 1f);
            return Mathf.Clamp(enemy.data.accuracy * dist * mv * visibility, 0.04f, 0.92f);
        }

        public void Fire(PlayerRig p, float visibility)
        {
            Ammo = Mathf.Max(0, Ammo - 1);
            enemy.animator.FireKick = 1f;
            Vector3 from = muzzle.position, aim = p.ChestPosition;
            Vector3 dir = (aim - from).normalized;
            AudioManager.Play(shotgun ? "enemy_shotgun" : "enemy_revolver", from);
            Vfx.Flash(from + dir * 0.2f, new Color(1f, 0.7f, 0.35f), shotgun ? 6f : 4f, shotgun ? 11f : 8f, 0.08f);
            for (int i = 0; i < (shotgun ? 5 : 2); i++) Vfx.Smoke(from, dir * Random.Range(0.4f, 1.8f), 0.3f, 0.8f, 0.3f);
            if (flash != null) { flash.enabled = true; flashEnd = Time.time + 0.05f; flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)); }
            GameEvents.RaiseNoise(from, 24f, false);
            if (shotgun) FireShell(p, from, dir); else FireBullet(p, from, dir, visibility);
        }

        void FireBullet(PlayerRig p, Vector3 from, Vector3 dir, float visibility)
        {
            bool hit = Random.value < HitChance(p, visibility);
            Vector3 target = p.ChestPosition;
            if (!hit)
            {
                // O erro passa perto o bastante para ser ouvido, nunca pelo centro do corpo.
                Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
                float a = Random.Range(0f, Mathf.PI * 2f);
                target += (side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * Random.Range(0.75f, 1.7f);
            }
            Trace(p, from, (target - from).normalized, hit ? enemy.data.attackDamage : 0f, true);
        }

        void FireShell(PlayerRig p, Vector3 from, Vector3 dir)
        {
            float d = Vector3.Distance(from, p.ChestPosition);
            float falloff = Mathf.Lerp(1f, 0.12f, Mathf.InverseLerp(4f, 14f, d));
            float connect = Mathf.Lerp(1f, 0.6f, p.SpeedFactor) * Random.Range(0.72f, 1.05f);
            float dmg = Mathf.Min(enemy.data.attackDamage, enemy.data.attackDamage * falloff * connect);
            Trace(p, from, dir, dmg, true);
            for (int i = 0; i < 6; i++) Trace(p, from, MathUtil.ConeDirection(dir, 6f), 0f, i % 2 == 0);
        }

        void Trace(PlayerRig p, Vector3 from, Vector3 dir, float damage, bool tracer)
        {
            const float max = 60f;
            Vector3 start = enemy.Center; // evita que o cano atravesse uma parede fina
            if (Physics.Linecast(start, from, out var block, Layers.World, QueryTriggerInteraction.Ignore)) { ImpactFx.Surface(block, dir, false); return; }
            Vector3 end = from + dir * max;
            int mask = damage > 0f ? Layers.EnemyShot : Layers.Solid;
            if (Physics.Raycast(from, dir, out var hit, max, mask, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                if (hit.collider.gameObject.layer == Layers.Player) p.vitals.Damage(damage, enemy.transform.position, DamageType.Bullet);
                else
                {
                    ImpactFx.Surface(hit, dir, shotgun);
                    hit.collider.GetComponentInParent<Destructible>()?.TakeDamage(new DamageInfo { amount = shotgun ? 6f : 14f, point = hit.point, direction = dir, type = DamageType.Bullet, headMultiplier = 1f });
                }
            }
            if (tracer) BeamFx.Tracer(from, end, new Color(1f, 0.65f, 0.35f, 0.7f));
            if (damage <= 0f && !shotgun)
            {
                Vector3 ear = p.EyePosition;
                float t = Mathf.Clamp(Vector3.Dot(ear - from, dir), 0f, max);
                if (Vector3.Distance(from + dir * t, ear) < 2.2f) AudioManager.Play("bullet_whiz", from + dir * t, 0.8f);
            }
        }
    }
}
