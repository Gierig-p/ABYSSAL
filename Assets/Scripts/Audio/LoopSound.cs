using UnityEngine;

namespace Abyssal
{
    /// <summary>Som contínuo ligado a um objeto do cenário (gerador, vazamento, alarme).</summary>
    [RequireComponent(typeof(AudioSource))]
    public class LoopSound : MonoBehaviour
    {
        public string key;
        public float volume = 1f;
        public bool ambience = true;
        AudioSource src;

        void OnEnable()
        {
            src = GetComponent<AudioSource>();
            var e = GameAssets.I.Sound(key);
            if (e == null || e.clips.Length == 0) { enabled = false; return; }
            src.clip = e.clips[0]; src.loop = true; src.spatialBlend = src.spatialBlend;
            src.rolloffMode = AudioRolloffMode.Linear; src.dopplerLevel = 0f;
            src.minDistance = e.minDistance; src.maxDistance = e.maxDistance;
            GameSettings.Changed += Apply; Apply();
            src.time = Random.Range(0f, src.clip.length * 0.9f);
            src.Play();
        }
        void OnDisable() { GameSettings.Changed -= Apply; if (src != null) src.Stop(); }
        void Apply()
        {
            var e = GameAssets.I.Sound(key);
            src.volume = (e != null ? e.volume : 1f) * volume * (ambience ? GameSettings.I.ambience : GameSettings.I.sfx);
        }
        public void SetVolume(float v) { volume = v; if (src != null) Apply(); }
    }
}
