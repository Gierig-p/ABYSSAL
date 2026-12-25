using UnityEngine;

namespace Abyssal
{
    [CreateAssetMenu(menuName = "Abyssal/Poder")]
    public class AbilityData : ScriptableObject
    {
        public AbilityKind kind;
        public string displayName;
        public Color color = Color.cyan;
        public Color secondaryColor = Color.white;
        public float manaCost = 15f;
        public float damage = 25f;
        [Tooltip("Duração do atordoamento, congelamento ou levitação.")]
        public float duration = 2f;
        public float range = 18f;
        [Tooltip("Raio da área (levitação) ou da propagação (eletricidade).")]
        public float radius = 5f;
        public float cooldown = 0.8f;
        public int maxTargets = 3;
        public float levitateHeight = 1.8f;
        public float fallDamage = 20f;
        public float castDelay = 0.08f;
        public float noiseRadius = 16f;
    }
}
