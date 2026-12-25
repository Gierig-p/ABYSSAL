using UnityEngine;

namespace Abyssal
{
    /// <summary>Único responsável por Time.timeScale: pausa e hitstop.</summary>
    public class TimeController : MonoBehaviour
    {
        static float hitstopUntil;
        public static bool Paused { get; private set; }
        /// <summary>Aceleração usada apenas pelos testes automáticos.</summary>
        public static float TestScale = 1f;

        public static void SetPaused(bool p) { Paused = p; AudioListener.pause = p; Refresh(); }

        /// <summary>Congela a ação por 30 a 50 ms em eliminações de alto impacto.</summary>
        public static void Hitstop(float seconds)
        {
            if (!GameSettings.I.hitstop || Paused) return;
            hitstopUntil = Mathf.Max(hitstopUntil, Time.unscaledTime + Mathf.Clamp(seconds, 0.03f, 0.05f));
            Refresh();
        }

        void Update() => Refresh();
        static void Refresh() => Time.timeScale = Paused ? 0f : Time.unscaledTime < hitstopUntil ? 0.04f : TestScale;
        void OnDestroy() { Paused = false; AudioListener.pause = false; Time.timeScale = 1f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { hitstopUntil = 0f; Paused = false; TestScale = 1f; }
    }
}
