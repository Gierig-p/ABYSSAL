using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Visão e audição. O inimigo só conhece a posição do jogador enquanto o vê
    /// (ou por um instante após ouvi-lo); depois guarda apenas a última posição conhecida.
    /// </summary>
    public class EnemySenses : MonoBehaviour
    {
        Enemy enemy;
        float nextCheck, seenFor;
        public bool SeesPlayer { get; private set; }
        /// <summary>Quanto do corpo do jogador está visível (0 a 1).</summary>
        public float Visibility { get; private set; }
        public Vector3 LastKnown { get; private set; }
        public float LastSeenTime { get; private set; } = -99f;
        public bool Alerted { get; set; }
        public bool HasTarget => Alerted && Time.time - LastSeenTime < enemy.data.loseSightTime;
        public float DistanceToPlayer => PlayerRig.I != null ? Vector3.Distance(transform.position, PlayerRig.I.transform.position) : 999f;
        /// <summary>Já viu por tempo suficiente para reagir.</summary>
        public bool Noticed => SeesPlayer && seenFor >= enemy.data.reactionTime;

        void Awake() { enemy = GetComponent<Enemy>(); }
        void OnEnable() { nextCheck = Time.time + Random.value * 0.15f; }

        public void Inform(Vector3 pos) { LastKnown = pos; LastSeenTime = Time.time; }
        /// <summary>Atualiza a posição sem renovar o tempo de contato visual.</summary>
        public void Hint(Vector3 pos) => LastKnown = pos;

        void Update()
        {
            if (Time.time < nextCheck) return;
            const float step = 0.11f;
            nextCheck = Time.time + step;
            var p = PlayerRig.I;
            Visibility = p != null && p.vitals.Alive ? Look(p) : 0f;
            SeesPlayer = Visibility > 0f;
            if (!SeesPlayer) { seenFor = Mathf.Max(0f, seenFor - step * 0.7f); return; }
            // Quem está longe ou agachado demora mais a ser notado.
            float d = DistanceToPlayer;
            float rate = Alerted ? 2f : Mathf.Lerp(1.5f, 0.45f, Mathf.InverseLerp(5f, enemy.data.sightRange, d)) * (p.motor.Crouching ? 0.55f : 1f);
            seenFor = Mathf.Min(3f, seenFor + step * rate);
            if (Alerted || Noticed) Inform(p.transform.position);
        }

        float Look(PlayerRig p)
        {
            Vector3 eye = enemy.HeadPosition;
            Vector3 to = p.ChestPosition - eye;
            float d = to.magnitude;
            float range = enemy.data.sightRange * (Alerted ? 1.5f : p.motor.Crouching ? 0.7f : 1f);
            if (d > range) return 0f;
            float half = Alerted ? 110f : enemy.data.sightAngle * 0.5f;
            if (d > 1.8f && Vector3.Angle(transform.forward, MathUtil.Flat(to)) > half) return 0f;
            float v = 0f;
            if (Clear(eye, p.EyePosition)) v += 0.4f;
            if (Clear(eye, p.ChestPosition)) v += 0.4f;
            if (Clear(eye, p.transform.position + Vector3.up * 0.25f)) v += 0.2f;
            return v;
        }

        static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, Layers.Sight, QueryTriggerInteraction.Ignore);

        /// <summary>Linha de tiro desimpedida a partir de um ponto.</summary>
        public static bool ShotClear(Vector3 from, PlayerRig p) => p != null && (Clear(from, p.ChestPosition) || Clear(from, p.EyePosition));
    }
}
