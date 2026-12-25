using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Reproduz sons por chave usando um conjunto fixo de AudioSources. Sons 3D atrás
    /// de paredes são abafados com filtro passa-baixa.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const int Voices = 36;
        class Voice { public AudioSource src; public AudioLowPassFilter lp; public float started; public Transform follow; }

        static AudioManager inst;
        readonly List<Voice> voices = new List<Voice>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        AudioSource ui;
        Transform listener;

        void Awake()
        {
            inst = this;
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject("Voz" + i);
                go.transform.SetParent(transform);
                var v = new Voice { src = go.AddComponent<AudioSource>(), lp = go.AddComponent<AudioLowPassFilter>() };
                v.src.playOnAwake = false; v.src.dopplerLevel = 0f; v.src.rolloffMode = AudioRolloffMode.Linear;
                v.lp.enabled = false;
                voices.Add(v);
            }
            ui = gameObject.AddComponent<AudioSource>();
            ui.playOnAwake = false; ui.spatialBlend = 0f; ui.ignoreListenerPause = true; ui.bypassReverbZones = true;
        }

        void OnEnable() { GameSettings.Changed += ApplyVolume; ApplyVolume(); }
        void OnDisable() { GameSettings.Changed -= ApplyVolume; }
        static void ApplyVolume() => AudioListener.volume = GameSettings.I.master;

        void LateUpdate()
        {
            foreach (var v in voices) if (v.follow != null && v.src.isPlaying) v.src.transform.position = v.follow.position;
        }

        Voice Next()
        {
            Voice best = voices[0];
            foreach (var v in voices)
            {
                if (!v.src.isPlaying) return v;
                if (v.started < best.started) best = v;
            }
            return best;
        }

        public static void Play(string key, Vector3 pos, float volume = 1f, float pitch = 1f, Transform follow = null)
        {
            if (inst != null) inst.PlayInternal(key, pos, true, volume, pitch, follow);
        }

        /// <summary>Som do próprio jogador (sem espacialização, mas com reverberação da sala).</summary>
        public static void Play2D(string key, float volume = 1f, float pitch = 1f)
        {
            if (inst != null) inst.PlayInternal(key, Vector3.zero, false, volume, pitch, null);
        }

        public static void PlayUI(string key, float volume = 1f)
        {
            if (inst == null) return;
            var e = GameAssets.I.Sound(key);
            if (e == null || e.clips.Length == 0) return;
            inst.ui.pitch = 1f;
            inst.ui.PlayOneShot(e.clips[Random.Range(0, e.clips.Length)], e.volume * volume * GameSettings.I.ui);
        }

        void PlayInternal(string key, Vector3 pos, bool spatial, float volume, float pitch, Transform follow)
        {
            var e = GameAssets.I.Sound(key);
            if (e == null || e.clips.Length == 0) { Debug.LogWarning("Som ausente: " + key); return; }
            // Evita empilhar o mesmo som várias vezes no mesmo quadro (10 chumbos, por exemplo).
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(key, out float t) && now - t < 0.025f && now >= t) volume *= 0.35f;
            lastPlayed[key] = now;

            if (spatial)
            {
                if (listener == null) { var l = FindAnyObjectByType<AudioListener>(); if (l != null) listener = l.transform; }
                if (listener != null && (listener.position - pos).sqrMagnitude > e.maxDistance * e.maxDistance) return;
            }
            var v = Next();
            v.started = now; v.follow = follow;
            var s = v.src;
            s.Stop();
            s.clip = e.clips[Random.Range(0, e.clips.Length)];
            s.volume = e.volume * volume * GameSettings.I.sfx;
            s.pitch = pitch * Random.Range(1f - e.pitchVariation, 1f + e.pitchVariation);
            s.spatialBlend = spatial ? 1f : 0f;
            s.minDistance = e.minDistance; s.maxDistance = e.maxDistance;
            s.reverbZoneMix = spatial ? 1f : 0.7f;
            s.transform.position = pos;
            bool blocked = spatial && listener != null && Physics.Linecast(pos + Vector3.up * 0.1f, listener.position, Layers.World);
            v.lp.enabled = blocked;
            if (blocked) { v.lp.cutoffFrequency = 1100f; s.volume *= 0.7f; }
            s.Play();
        }
    }
}
