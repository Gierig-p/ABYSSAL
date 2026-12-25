using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Grupo de inimigos de uma área. Mantém todos desativados até o jogador se aproximar
    /// (economia de CPU) e libera reforços em ondas, em vez de tudo de uma vez.
    /// </summary>
    public class EncounterZone : MonoBehaviour
    {
        [System.Serializable]
        public class Wave
        {
            public List<Enemy> enemies = new List<Enemy>();
            [Tooltip("Entra quando restarem no máximo estes inimigos vivos das ondas anteriores.")]
            public int whenRemaining = 1;
            public float delay = 0.8f;
            [Tooltip("Tempo máximo de espera antes de entrar mesmo assim (0 = nunca).")]
            public float timeout;
        }

        public string areaName = "";
        public List<Wave> waves = new List<Wave>();
        [Tooltip("Ativa só após este sinalizador, além do gatilho.")]
        public string requiredFlag = "";
        public bool startByFlagOnly;
        [Tooltip("Sinalizador ativado quando todos morrerem.")]
        public string clearedFlag = "";
        public string reinforcementSound = "";
        public bool Triggered { get; private set; }
        public bool Cleared { get; private set; }
        public bool Fighting => Triggered && !Cleared;
        bool touched, running;

        public IEnumerable<Enemy> All { get { foreach (var w in waves) foreach (var e in w.enemies) if (e != null) yield return e; } }
        public int Remaining { get { int n = 0; foreach (var e in All) if (e.Alive) n++; return n; } }

        void Awake() { foreach (var e in All) { e.gameObject.SetActive(false); e.brain.squad = name; } }

        void OnTriggerEnter(Collider c)
        {
            if (c.gameObject.layer != Layers.Player) return;
            if (areaName != "" && !touched) GameEvents.RaiseArea(areaName);
            touched = true;
        }

        void Update()
        {
            if (Triggered || LevelManager.I == null || !LevelManager.I.Ready) return;
            bool flag = requiredFlag == "" || LevelManager.I.HasFlag(requiredFlag);
            if (flag && (touched || startByFlagOnly)) { Triggered = true; StartCoroutine(Run()); }
        }

        IEnumerator Run()
        {
            for (int i = 0; i < waves.Count; i++)
            {
                var w = waves[i];
                if (i > 0)
                {
                    float limit = w.timeout > 0f ? Time.time + w.timeout : float.MaxValue;
                    while (AliveBefore(i) > w.whenRemaining && Time.time < limit) yield return new WaitForSeconds(0.25f);
                    yield return new WaitForSeconds(w.delay);
                    if (reinforcementSound != "" && AnyIn(w)) AudioManager.Play(reinforcementSound, First(w).transform.position);
                }
                foreach (var e in w.enemies)
                {
                    if (e == null || !e.Alive) continue;
                    e.gameObject.SetActive(true);
                    if (i > 0) yield return new WaitForSeconds(Random.Range(0.15f, 0.55f));
                }
            }
            while (Remaining > 0) yield return new WaitForSeconds(0.25f);
            Cleared = true;
            if (clearedFlag != "") LevelManager.I.SetFlag(clearedFlag);
        }

        int AliveBefore(int wave) { int n = 0; for (int i = 0; i < wave; i++) foreach (var e in waves[i].enemies) if (e != null && e.Alive) n++; return n; }
        static bool AnyIn(Wave w) => First(w) != null;
        static Enemy First(Wave w) { foreach (var e in w.enemies) if (e != null && e.Alive) return e; return null; }
    }
}
