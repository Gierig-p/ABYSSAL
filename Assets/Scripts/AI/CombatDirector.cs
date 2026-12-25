using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Limita quantos inimigos atacam ao mesmo tempo. Quem não tem permissão
    /// se reposiciona, o que evita dano simultâneo injusto e cria flanqueamento.
    /// </summary>
    public static class CombatDirector
    {
        const int MaxMelee = 2, MaxRanged = 2;
        static readonly List<EnemyBrain> melee = new List<EnemyBrain>(), ranged = new List<EnemyBrain>();

        static List<EnemyBrain> Bag(EnemyBrain b) => b.IsRanged ? ranged : melee;

        public static bool Request(EnemyBrain b)
        {
            var bag = Bag(b);
            bag.RemoveAll(x => x == null || !x.enabled || !x.Enemy.Alive);
            if (bag.Contains(b)) return true;
            if (bag.Count >= (b.IsRanged ? MaxRanged : MaxMelee)) return false;
            bag.Add(b);
            return true;
        }
        public static void Release(EnemyBrain b) => Bag(b).Remove(b);

        /// <summary>Ângulo de aproximação distribuído em leque para cercar o jogador.</summary>
        public static float FlankAngle(EnemyBrain b)
        {
            int index = 0, count = 0;
            foreach (var e in Enemy.Active)
            {
                if (e.brain == null || e.brain.IsRanged || e.data.kind == EnemyKind.Inchado || !e.brain.Senses.Alerted) continue;
                if (e.brain == b) index = count;
                count++;
            }
            if (count <= 1) return 0f;
            float k = index / (count - 1f) * 2f - 1f;
            return k * Mathf.Min(100f, 32f * count);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { melee.Clear(); ranged.Clear(); }
    }

}
