using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Visão e audição. Fora de combate o inimigo só enxerga um cone à frente e precisa de um tempo
    /// para ter certeza do que viu: cerca de meio segundo de perto, dois segundos no limite do alcance.
    /// Ele só conhece a posição do jogador enquanto o vê; depois guarda a última posição conhecida.
    /// </summary>
    public class EnemySenses : MonoBehaviour
    {
        Enemy enemy;
        float nextCheck, angle;
        public bool SeesPlayer { get; private set; }
        /// <summary>Quanto do corpo do jogador está visível (0 a 1).</summary>
        public float Visibility { get; private set; }
        /// <summary>Certeza de ter visto alguém: 1 = percebeu.</summary>
        public float Awareness { get; private set; }
        /// <summary>Onde algo foi visto de relance, antes da certeza.</summary>
        public Vector3 Glimpse { get; private set; }
        public Vector3 LastKnown { get; private set; }
        public float LastSeenTime { get; private set; } = -99f;
        public bool Alerted { get; set; }
        public bool HasTarget => Alerted && Time.time - LastSeenTime < enemy.data.loseSightTime;
        public float DistanceToPlayer => PlayerRig.I != null ? Vector3.Distance(transform.position, PlayerRig.I.transform.position) : 999f;
        /// <summary>Já viu por tempo suficiente para reagir.</summary>
        public bool Noticed => SeesPlayer && Awareness >= 1f;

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
            bool blind = enemy.brain.Held || enemy.brain.asleep || p == null || !p.vitals.Alive;
            Visibility = blind ? 0f : Look(p);
            SeesPlayer = Visibility > 0f;
            if (!SeesPlayer) { Awareness = Mathf.Max(0f, Awareness - step * 0.4f); return; }
            Glimpse = p.transform.position;
            Awareness = Alerted ? 1f : Mathf.Min(1f, Awareness + step / NoticeTime(p));
            if (Alerted || Noticed) Inform(p.transform.position);
        }

        /// <summary>Segundos seguidos à vista até ser percebido.</summary>
        float NoticeTime(PlayerRig p)
        {
            float s = Mathf.Lerp(0.5f, 2f, Mathf.InverseLerp(6f, enemy.data.sightRange, DistanceToPlayer)) * enemy.data.reactionTime / 0.45f;
            if (p.motor.Crouching) s *= 1.7f;
            if (angle > 35f) s *= 1.5f;
            if (Visibility < 0.5f) s *= 1.4f;
            return s;
        }

        float Look(PlayerRig p)
        {
            Vector3 eye = enemy.HeadPosition;
            Vector3 to = p.ChestPosition - eye;
            float d = to.magnitude;
            float range = enemy.data.sightRange * (Alerted ? 1.5f : p.motor.Crouching ? 0.7f : 1f);
            if (d > range) return 0f;
            angle = Vector3.Angle(transform.forward, MathUtil.Flat(to));
            float half = Alerted ? 110f : enemy.data.sightAngle * 0.5f;
            // Colado nas costas ele sente a presença; agachado, só encostando.
            if (angle > half && d > (Alerted ? 1.8f : p.motor.Crouching ? 0.8f : 1.3f)) return 0f;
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
