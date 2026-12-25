using System;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Preferências do jogador, persistidas em PlayerPrefs como JSON.</summary>
    [Serializable]
    public class GameSettings
    {
        // Controles
        public float sensitivity = 1f;
        public bool invertY;
        public float fov = 90f;
        public string bindings = "";
        // Conforto
        public bool headBob = true;
        public bool screenShake = true;
        public bool hitstop = true;
        public bool flashes = true;
        public bool hitmarkers = true;
        public float gore = 1f;
        // Vídeo
        public int internalRes = 1;      // 0=426x240 1=640x360 2=960x540
        public int quality = 2;          // 0=baixa 1=média 2=alta
        public bool vsync = true;
        public int fpsLimit = 0;
        public bool fullscreen = true;
        public bool dithering = true;
        public float brightness = 1f;
        // Áudio
        public float master = 0.9f, sfx = 1f, ambience = 0.8f, ui = 0.8f;

        public static readonly int[] InternalHeights = { 240, 360, 540 };
        public static readonly string[] InternalNames = { "426x240", "640x360", "960x540" };

        const string Key = "abyssal_settings_v1";
        static GameSettings current;
        public static event Action Changed;

        public static GameSettings I
        {
            get
            {
                if (current == null)
                {
                    current = new GameSettings();
                    string json = PlayerPrefs.GetString(Key, "");
                    if (!string.IsNullOrEmpty(json))
                    {
                        try { JsonUtility.FromJsonOverwrite(json, current); }
                        catch (Exception e) { Debug.LogWarning("Configurações inválidas, usando padrão: " + e.Message); current = new GameSettings(); }
                    }
                }
                return current;
            }
        }

        public static void Apply() => Changed?.Invoke();

        public static void Save()
        {
            if (AutoTestArgs.Active) return; // testes não alteram as preferências do jogador
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(I));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { current = null; Changed = null; }
    }
}
