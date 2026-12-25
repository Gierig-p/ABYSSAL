using UnityEngine;

namespace Abyssal
{
    [CreateAssetMenu(menuName = "Abyssal/Inimigo")]
    public class EnemyData : ScriptableObject
    {
        public EnemyKind kind;
        public string displayName;
        public float health = 45f;
        public float patrolSpeed = 1.4f;
        public float chaseSpeed = 8f;
        public float acceleration = 28f;
        public float turnSpeed = 540f;
        [Header("Percepção")]
        public float sightRange = 24f;
        public float sightAngle = 110f;
        [Tooltip("Tempo entre ver o jogador e reagir.")]
        public float reactionTime = 0.35f;
        public float loseSightTime = 5f;
        public float hearingMultiplier = 1f;
        [Header("Ataque")]
        public float attackDamage = 12f;
        public float attackInterval = 1.2f;
        public float attackRange = 1.5f;
        public float attackWindup = 0.32f;
        public float preferredMin = 0f;
        public float preferredMax = 1.4f;
        [Range(0f, 1f)] public float accuracy = 0.55f;
        public int magazine = 6;
        public float reloadTime = 2.4f;
        [Header("Salto (cão)")]
        public float leapDamage = 15f;
        public float leapRange = 6f;
        public float leapCooldown = 3f;
        public float leapWindup = 0.45f;
        public float leapRecovery = 0.9f;
        [Header("Reação")]
        [Tooltip("Dano acumulado necessário para uma reação de dor completa.")]
        public float painThreshold = 25f;
        public float mass = 70f;
        [Header("Drop")]
        public ItemKind dropItem = ItemKind.RevolverAmmo;
        public int dropMin, dropMax;
    }
}
