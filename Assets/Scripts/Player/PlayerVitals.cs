using System;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Vida e mana. Nenhuma das duas se regenera sozinha.</summary>
    public class PlayerVitals : MonoBehaviour
    {
        public PlayerData data;
        public float Health { get; private set; } = 100f;
        public float Mana { get; private set; } = 100f;
        public bool Alive { get; private set; } = true;
        public bool Invulnerable { get; set; }
        public event Action Healed, ManaRestored, ManaDenied;
        float heartbeat, breath;
        float lastPain = -9f;

        void Awake() { Health = data.maxHealth; Mana = data.maxMana; }

        void Update()
        {
            if (!Alive) return;
            float k = Health / data.maxHealth;
            if (k < 0.3f && Time.time > heartbeat) { heartbeat = Time.time + Mathf.Lerp(0.62f, 1.05f, k / 0.3f); AudioManager.Play2D("heartbeat", Mathf.Lerp(1f, 0.4f, k / 0.3f)); }
            if (Time.time > breath)
            {
                bool tired = PlayerRig.I != null && PlayerRig.I.motor.Running || k < 0.45f;
                breath = Time.time + (tired ? 1.7f : 4.6f);
                AudioManager.Play2D(tired ? "breath_hard" : "breath", tired ? 0.4f : 0.16f);
            }
        }

        public void Damage(float amount, Vector3 from, DamageType type)
        {
            if (!Alive || Invulnerable || amount <= 0f) return;
            Health = Mathf.Max(0f, Health - amount);
            GameEvents.RaisePlayerDamaged(amount, from);
            if (Time.time - lastPain > 0.25f) { lastPain = Time.time; AudioManager.Play2D("player_hurt", 0.8f); }
            if (Health > 0f) return;
            Alive = false;
            AudioManager.Play2D("player_death");
            GameEvents.RaisePlayerDied();
        }

        public bool Heal(float amount)
        {
            if (!Alive || Health >= data.maxHealth) return false;
            Health = Mathf.Min(data.maxHealth, Health + amount);
            Healed?.Invoke();
            return true;
        }

        public bool RestoreMana(float amount)
        {
            if (!Alive || Mana >= data.maxMana) return false;
            Mana = Mathf.Min(data.maxMana, Mana + amount);
            ManaRestored?.Invoke();
            return true;
        }

        public bool SpendMana(float cost)
        {
            if (Mana < cost) { ManaDenied?.Invoke(); return false; }
            Mana -= cost;
            return true;
        }

        public void Restore(float health, float mana) { Health = Mathf.Clamp(health, 1f, data.maxHealth); Mana = Mathf.Clamp(mana, 0f, data.maxMana); Alive = true; }
    }
}
