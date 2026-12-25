using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyssal
{
    /// <summary>
    /// Aplica a resolução interna pixelada (renderScale + upscaling Point da URP),
    /// a qualidade gráfica e os limites de quadros.
    /// </summary>
    public class GraphicsController : MonoBehaviour
    {
        int lastHeight;
        static readonly int DitherId = Shader.PropertyToID("_AbyssDither");
        static readonly int BrightId = Shader.PropertyToID("_AbyssBrightness");

        public static int MaxShadowLights => GameSettings.I.quality switch { 0 => 1, 1 => 3, _ => 6 };
        public static float LightDistance => GameSettings.I.quality switch { 0 => 26f, 1 => 38f, _ => 55f };
        public static int MaxRagdolls => GameSettings.I.quality switch { 0 => 4, 1 => 8, _ => 12 };
        public static int MaxDecals => GameSettings.I.quality switch { 0 => 80, 1 => 180, _ => 320 };
        public static float ParticleScale => GameSettings.I.quality switch { 0 => 0.45f, 1 => 0.75f, _ => 1f };

        void OnEnable() { GameSettings.Changed += Apply; Apply(); }
        void OnDisable() { GameSettings.Changed -= Apply; }

        void Update() { if (Screen.height != lastHeight) Apply(); }

        void Apply()
        {
            var s = GameSettings.I;
            lastHeight = Mathf.Max(1, Screen.height);
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = Mathf.Clamp(GameSettings.InternalHeights[Mathf.Clamp(s.internalRes, 0, 2)] / (float)lastHeight, 0.1f, 1f);
                urp.upscalingFilter = UpscalingFilterSelection.Point;
                urp.shadowDistance = s.quality == 0 ? 18f : s.quality == 1 ? 28f : 40f;
            }
            QualitySettings.vSyncCount = s.vsync ? 1 : 0;
            Application.targetFrameRate = s.vsync ? -1 : (s.fpsLimit > 0 ? s.fpsLimit : -1);
            Shader.SetGlobalFloat(DitherId, s.dithering ? 1f : 0f);
            Shader.SetGlobalFloat(BrightId, s.brightness);
            if (!Application.isEditor && !AutoTestArgs.Active)
            {
                var mode = s.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                if (Screen.fullScreenMode != mode)
                {
                    if (s.fullscreen) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, mode);
                    else Screen.SetResolution(1280, 720, mode);
                }
            }
        }
    }

    /// <summary>Argumentos de linha de comando do modo de teste automático.</summary>
    public static class AutoTestArgs
    {
        static string mode; static bool read;
        public static string Mode
        {
            get
            {
                if (read) return mode;
                read = true;
                var a = System.Environment.GetCommandLineArgs();
                for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-autotest") mode = a[i + 1];
                return mode;
            }
            set { mode = value; read = true; }
        }
        public static bool Active => !string.IsNullOrEmpty(Mode);
        public static string Get(string name, string fallback)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return fallback;
        }
    }
}
