using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Grupo de inimigos de uma área. Todos existem desde o carregamento da fase, cada um no seu posto.
    /// Nas defesas (elevador e cápsula) eles esperam em salas trancadas e saem em grupos quando o alarme toca.
    /// </summary>
    public class EncounterZone : MonoBehaviour
    {
        [System.Serializable]
        public class Wave
        {
            public List<Enemy> enemies = new List<Enemy>();
            [Tooltip("Defesas: sai quando restarem no máximo estes inimigos vivos dos grupos anteriores.")]
            public int whenRemaining = 1;
            public float delay = 0.8f;
            [Tooltip("Tempo máximo de espera antes de sair mesmo assim (0 = nunca).")]
            public float timeout;
        }

        public string areaName = "";
        public List<Wave> waves = new List<Wave>();
        [Tooltip("Preenchido nas defesas: o grupo espera trancado até este sinalizador.")]
        public string requiredFlag = "";
        [Tooltip("Sinalizador ativado quando todos morrerem.")]
        public string clearedFlag = "";
        public string reinforcementSound = "";
        public bool Released { get; private set; }
        public bool Cleared { get; private set; }
        /// <summary>Há combate de verdade: alguém deste grupo sabe do jogador.</summary>
        public bool Fighting
        {
            get
            {
                if (requiredFlag != "") return Released && !Cleared;
                foreach (var e in All) if (e.Alive && e.brain.Senses.Alerted) return true;
                return false;
            }
        }
        bool touched;

        public IEnumerable<Enemy> All { get { foreach (var w in waves) foreach (var e in w.enemies) if (e != null) yield return e; } }
        public int Remaining { get { int n = 0; foreach (var e in All) if (e.Alive) n++; return n; } }

        void Awake() { foreach (var e in All) { e.brain.squad = name; e.brain.Held = requiredFlag != ""; } }

        void OnTriggerEnter(Collider c)
        {
            if (c.gameObject.layer != Layers.Player) return;
            if (areaName != "" && !touched) GameEvents.RaiseArea(areaName);
            touched = true;
        }

        IEnumerator Start()
        {
            while (LevelManager.I == null || !LevelManager.I.Ready) yield return null;
            if (requiredFlag != "")
            {
                while (!LevelManager.I.HasFlag(requiredFlag)) yield return null;
                Released = true;
                yield return Defence();
            }
            while (Remaining > 0) yield return new WaitForSeconds(0.25f);
            Cleared = true;
            if (clearedFlag != "") LevelManager.I.SetFlag(clearedFlag);
        }

        IEnumerator Defence()
        {
            for (int i = 0; i < waves.Count; i++)
            {
                var w = waves[i];
                if (i > 0)
                {
                    float limit = w.timeout > 0f ? Time.time + w.timeout : float.MaxValue;
                    while (AliveBefore(i) > w.whenRemaining && Time.time < limit) yield return new WaitForSeconds(0.25f);
                    yield return new WaitForSeconds(w.delay);
                    if (reinforcementSound != "" && First(w) != null) AudioManager.Play(reinforcementSound, First(w).transform.position);
                }
                foreach (var e in w.enemies)
                {
                    if (e == null || !e.Alive) continue;
                    e.brain.Release();
                    yield return new WaitForSeconds(Random.Range(0.15f, 0.55f));
                }
            }
        }

        int AliveBefore(int wave) { int n = 0; for (int i = 0; i < wave; i++) foreach (var e in waves[i].enemies) if (e != null && e.Alive) n++; return n; }
        static Enemy First(Wave w) { foreach (var e in w.enemies) if (e != null && e.Alive) return e; return null; }
    }
}
