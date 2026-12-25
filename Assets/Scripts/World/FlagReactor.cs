using UnityEngine;

namespace Abyssal
{
    /// <summary>Liga e desliga objetos quando um sinalizador da fase é ativado.</summary>
    public class FlagReactor : MonoBehaviour
    {
        public string flag;
        public GameObject[] enableOn, disableOn;
        [Tooltip("Som tocado no momento da ativação.")]
        public string sound = "";
        bool applied; bool first = true;

        void Start() => Apply(LevelManager.I != null && LevelManager.I.HasFlag(flag));
        void Update()
        {
            if (applied || LevelManager.I == null || !LevelManager.I.HasFlag(flag)) return;
            Apply(true);
            if (sound != "") AudioManager.Play(sound, transform.position);
        }
        void Apply(bool on)
        {
            if (applied == on && !first) return;
            first = false; applied = on;
            foreach (var g in enableOn) if (g != null) g.SetActive(on);
            foreach (var g in disableOn) if (g != null) g.SetActive(!on);
        }
    }
}
