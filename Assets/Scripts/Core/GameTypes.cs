using UnityEngine;

namespace Abyssal
{
    public enum DamageType { Bullet, Shell, Shock, Frost, Fall, Melee, Environment, Explosion }
    public enum BodyPart { Torso, Head, Arm, Leg }
    public enum WeaponKind { Revolver, Shotgun, Rifle }
    public enum AbilityKind { Shock, Levitate, Freeze }
    public enum EnemyKind { Deformado, Atirador, Executor, Cao, Inchado }
    public enum ItemKind { Medkit, ManaPotion, RevolverAmmo, ShotgunAmmo, ShotgunPickup, LevitatePower, FreezePower, RifleAmmo, RiflePickup }
    public enum SurfaceKind { Concrete, Metal, Glass, Wood, Flesh, Water }

    public static class ItemKinds
    {
        /// <summary>Arma ou poder novo.</summary>
        public static bool IsMajor(this ItemKind k) => k == ItemKind.ShotgunPickup || k == ItemKind.RiflePickup || k == ItemKind.LevitatePower || k == ItemKind.FreezePower;
        public static bool IsAmmo(this ItemKind k) => k == ItemKind.RevolverAmmo || k == ItemKind.ShotgunAmmo || k == ItemKind.RifleAmmo;
    }

    /// <summary>Descreve um golpe. Passado por referência de quem ataca até quem recebe.</summary>
    public struct DamageInfo
    {
        public float amount;
        /// <summary>Multiplicador aplicado quando a hitbox é a cabeça.</summary>
        public float headMultiplier;
        public DamageType type;
        public BodyPart part;
        public Vector3 point;
        public Vector3 direction;
        public Vector3 normal;
        /// <summary>Impulso físico aplicado ao corpo (N·s).</summary>
        public float force;
        public bool fromPlayer;
        public Transform source;
    }

    public struct DamageResult
    {
        public bool applied;
        public bool killed;
        public bool headshot;
        public float dealt;
    }

    public interface IDamageable
    {
        DamageResult TakeDamage(in DamageInfo info);
    }

    /// <summary>Objetos que o jogador aciona com a tecla de interação.</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(PlayerRig player);
    }

    /// <summary>Superfície ou objeto condutor (poças) que reage à eletricidade.</summary>
    public interface IElectrifiable
    {
        void Electrify(float duration, bool fromPlayer);
    }

    /// <summary>Objeto leve que pode ser erguido pela Maré Gravitacional.</summary>
    public interface ILevitatable
    {
        void Levitate(float height, float duration);
    }

    public static class Layers
    {
        public const int Default = 0, Water = 4;
        public const int Player = 6, Enemy = 7, Hitbox = 8, Ragdoll = 9, Prop = 10, ViewModel = 11, Debris = 12, Interact = 13;

        public static readonly int World = 1 << Default;
        public static readonly int Solid = (1 << Default) | (1 << Prop);
        public static readonly int Shot = (1 << Default) | (1 << Prop) | (1 << Hitbox) | (1 << Ragdoll);
        public static readonly int EnemyShot = (1 << Default) | (1 << Prop) | (1 << Player);
        /// <summary>O que bloqueia a linha de visão.</summary>
        public static readonly int Sight = (1 << Default) | (1 << Prop);
        public static readonly int InteractMask = (1 << Interact) | (1 << Default) | (1 << Prop);

        public static void SetRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetRecursive(t.gameObject, layer);
        }
    }

    public static class MathUtil
    {
        /// <summary>Aproximação exponencial independente da taxa de quadros.</summary>
        public static float Damp(float a, float b, float lambda, float dt) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-lambda * dt));
        public static Vector3 Damp(Vector3 a, Vector3 b, float lambda, float dt) => Vector3.Lerp(a, b, 1f - Mathf.Exp(-lambda * dt));
        public static Quaternion Damp(Quaternion a, Quaternion b, float lambda, float dt) => Quaternion.Slerp(a, b, 1f - Mathf.Exp(-lambda * dt));
        public static float Smooth01(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        /// <summary>0→1→0 entre a e b; usado para encadear trechos de animação.</summary>
        public static float Pulse(float t, float a, float b) => t <= a || t >= b ? 0f : Mathf.Sin((t - a) / (b - a) * Mathf.PI);
        public static float Seg(float t, float a, float b) => Smooth01(Mathf.InverseLerp(a, b, t));
        public static Vector3 ConeDirection(Vector3 fwd, float degrees)
        {
            Vector2 r = Random.insideUnitCircle * Mathf.Tan(degrees * Mathf.Deg2Rad);
            Quaternion q = Quaternion.LookRotation(fwd);
            return (q * new Vector3(r.x, r.y, 1f)).normalized;
        }
        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }

    /// <summary>Mola amortecida para recuo, balanço e reações a tiros.</summary>
    [System.Serializable]
    public struct Spring3
    {
        public Vector3 value, velocity;
        public void Update(float stiffness, float damping, float dt)
        {
            // Subpassos evitam explosão numérica em quadros longos.
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 12);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                velocity += (-stiffness * value - damping * velocity) * h;
                value += velocity * h;
            }
        }
        public void Kick(Vector3 impulse) => velocity += impulse;
    }
}
