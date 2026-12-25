using UnityEngine;

namespace Abyssal
{
    /// <summary>Região de dano ligada a um osso. Aplica o multiplicador antes de repassar ao inimigo.</summary>
    public class Hitbox : MonoBehaviour, IDamageable
    {
        public Enemy owner;
        public BodyPart part;
        public bool armored;
        public int boneIndex;

        public static float Multiplier(BodyPart p, float headMultiplier) => p switch
        {
            BodyPart.Head => headMultiplier > 0f ? headMultiplier : 1f,
            BodyPart.Arm => 0.75f,
            BodyPart.Leg => 0.8f,
            _ => 1f
        };

        public DamageResult TakeDamage(in DamageInfo info)
        {
            var i = info;
            i.part = part;
            i.amount *= Multiplier(part, info.headMultiplier);
            return owner.TakeDamage(i, this);
        }
    }
}
