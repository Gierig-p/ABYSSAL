using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Abyssal
{
    /// <summary>Posição atrás de um obstáculo. Criada pelas ferramentas de montagem de cena.</summary>
    public class CoverPoint : MonoBehaviour
    {
        public static readonly List<CoverPoint> All = new List<CoverPoint>();
        [Tooltip("Cobertura baixa: o inimigo precisa se agachar.")]
        public bool low = true;
        public EnemyBrain User { get; set; }
        static NavMeshPath path;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Melhor cobertura que esconde do jogador e respeita a distância preferencial.</summary>
        public static CoverPoint Find(EnemyBrain b, Vector3 threat, float minDist, float maxDist, float search = 16f)
        {
            path ??= new NavMeshPath();
            CoverPoint best = null; float bestScore = float.MaxValue;
            Vector3 me = b.transform.position, eye = threat + Vector3.up * 1.5f;
            foreach (var c in All)
            {
                if (c.User != null && c.User != b && c.User.Enemy.Alive) continue;
                Vector3 p = c.transform.position;
                float d = Vector3.Distance(p, me);
                if (d > search || Mathf.Abs(p.y - me.y) > 3.5f) continue;
                float td = Vector3.Distance(p, threat);
                if (td < minDist * 0.6f || td > maxDist * 1.5f) continue;
                if (!Physics.Linecast(p + Vector3.up * (c.low ? 0.6f : 1.2f), eye, Layers.Sight, QueryTriggerInteraction.Ignore)) continue;
                float score = d + Mathf.Abs(td - (minDist + maxDist) * 0.5f) * 0.5f;
                if (score >= bestScore || !b.Enemy.move.Reachable(p, path)) continue;
                bestScore = score; best = c;
            }
            return best;
        }

        void OnDrawGizmos() { Gizmos.color = low ? Color.yellow : Color.green; Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.3f, 0.25f); }
    }
}
