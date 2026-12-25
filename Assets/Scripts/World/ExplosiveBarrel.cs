using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Barril vermelho: explode com tiros do jogador, eletricidade ou outras explosões.
    /// Os tiros dos inimigos não o detonam, para que ninguém morra sem ter provocado a explosão.
    /// </summary>
    public class ExplosiveBarrel : Destructible, IElectrifiable
    {
        public float radius = 5f, enemyDamage = 170f, playerDamage = 55f;
        float fuse = -1f; bool byPlayer;

        public override DamageResult TakeDamage(in DamageInfo info)
        {
            if (broken || (!info.fromPlayer && info.type != DamageType.Explosion && info.type != DamageType.Shock)) return default;
            health -= info.amount;
            // Em cadeia há um pequeno atraso: dá para ver a explosão correr de um barril para o outro.
            if (health <= 0f) Light(info.type == DamageType.Explosion ? Random.Range(0.12f, 0.26f) : 0f, info.fromPlayer);
            return default;
        }

        public void Electrify(float duration, bool fromPlayer) => Light(0.15f, fromPlayer);

        void Light(float delay, bool fromPlayer)
        {
            if (broken || fuse >= 0f) return;
            byPlayer = fromPlayer; fuse = Time.time + delay;
            if (delay <= 0f) Explode();
        }

        void Update() { if (fuse >= 0f && !broken && Time.time >= fuse) Explode(); }

        void Explode()
        {
            broken = true;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            if (LevelManager.I != null) LevelManager.I.Consume(id);
            AudioManager.Play("break_metal", transform.position, 0.7f);
            Explosion.Detonate(transform.position + Vector3.up * 0.55f, radius, enemyDamage, playerDamage, byPlayer);
            Destroy(gameObject);
        }
    }
}
