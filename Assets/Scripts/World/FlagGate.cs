using UnityEngine;

namespace Abyssal
{
    /// <summary>Marca um sinal quando todos os outros já foram cumpridos (ex.: duas travas).</summary>
    public class FlagGate : MonoBehaviour
    {
        public string[] needs = new string[0];
        public string sets = "", notice = "";
        float next;

        void Update()
        {
            var lm = LevelManager.I;
            if (lm == null || !lm.Ready || Time.time < next) return;
            next = Time.time + 0.2f;
            if (lm.HasFlag(sets)) { enabled = false; return; }
            foreach (var f in needs) if (!lm.HasFlag(f)) return;
            lm.SetFlag(sets);
            if (notice != "") GameEvents.RaiseNotify(notice);
            enabled = false;
        }
    }
}
