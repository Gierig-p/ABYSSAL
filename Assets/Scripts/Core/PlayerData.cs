using UnityEngine;

namespace Abyssal
{
    [CreateAssetMenu(menuName = "Abyssal/Jogador")]
    public class PlayerData : ScriptableObject
    {
        public float maxHealth = 100f, maxMana = 100f;
        public float walkSpeed = 5f, runSpeed = 7f, crouchSpeed = 2.5f;
        public float jumpHeight = 1f, gravity = 19f;
        public float groundAcceleration = 70f, groundFriction = 60f, airAcceleration = 22f;
        public float standHeight = 1.8f, crouchHeight = 1.05f, eyeOffset = 0.14f;
        public int startReserve = 24, startMedkits = 1, startPotions = 1;
        public float useMedkitTime = 0.6f;
    }
}
