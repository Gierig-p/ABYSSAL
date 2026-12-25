using UnityEngine;

namespace Abyssal
{
    [CreateAssetMenu(menuName = "Abyssal/Arma")]
    public class WeaponData : ScriptableObject
    {
        public WeaponKind kind;
        public string displayName;
        [Header("Dano")]
        public float damage = 35f;
        public int pellets = 1;
        public float headshotMultiplier = 3f;
        public float impactForce = 6f;
        [Tooltip("Fração do dano que resta depois de atravessar um corpo.")]
        [Range(0f, 1f)] public float pierce = 0.5f;
        [Header("Cadência e munição")]
        public int magazine = 6;
        public int maxReserve = 72;
        public float fireInterval = 0.333f;
        [Tooltip("Revólver: recarga completa. Escopeta: tempo por cartucho.")]
        public float reloadTime = 2f;
        [Header("Alcance")]
        public float effectiveRange = 40f;
        public float maxRange = 90f;
        [Range(0f, 1f)] public float minDamageFraction = 0.5f;
        [Header("Dispersão (graus)")]
        public float spread = 0.15f;
        public float moveSpread = 0.7f;
        [Header("Recuo")]
        public float recoilPitch = 3.2f;
        public float recoilYaw = 0.7f;
        public float recoilRecovery = 9f;
        public float cameraShake = 0.25f;
        [Header("IA")]
        public float noiseRadius = 32f;

        /// <summary>Fração do dano conforme a distância.</summary>
        public float Falloff(float distance)
        {
            if (distance <= effectiveRange) return 1f;
            return Mathf.Lerp(1f, minDamageFraction, Mathf.InverseLerp(effectiveRange, maxRange, distance));
        }
    }
}
