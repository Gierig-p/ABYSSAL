using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyssal.EditorTools
{
    /// <summary>Camadas, colisões, URP pixelada, qualidade e dados do executável.</summary>
    public static class ProjectSetup
    {
        const string Dir = "Assets/Settings";

        [MenuItem("Abyssal/1. Configurar projeto")]
        public static void Run()
        {
            Tags(); Physic(); Pipeline(); Player();
            AssetDatabase.SaveAssets();
        }

        static void Tags()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var l = so.FindProperty("layers");
            string[] names = { "Player", "Enemy", "Hitbox", "Ragdoll", "Prop", "ViewModel", "Debris", "Interact" };
            for (int i = 0; i < names.Length; i++) l.GetArrayElementAtIndex(6 + i).stringValue = names[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Physic()
        {
            for (int a = 0; a < 32; a++) for (int b = a; b < 32; b++) Physics.IgnoreLayerCollision(a, b, true);
            void On(int a, params int[] bs) { foreach (int b in bs) Physics.IgnoreLayerCollision(a, b, false); }
            On(Layers.Default, Layers.Default, 2, Layers.Player, Layers.Ragdoll, Layers.Prop, Layers.Debris);
            // Camada 2 (Ignore Raycast): guarda-corpos e gatilhos de encontro.
            On(2, Layers.Player, Layers.Prop, Layers.Ragdoll);
            On(Layers.Player, Layers.Prop, Layers.Enemy, Layers.Interact, Layers.Water);
            On(Layers.Water, Layers.Hitbox);
            On(Layers.Prop, Layers.Prop, Layers.Ragdoll, Layers.Debris);
            Physics.gravity = new Vector3(0f, -15f, 0f);
            var dyn = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0]);
            dyn.FindProperty("m_AutoSyncTransforms").boolValue = false;
            var rc = dyn.FindProperty("m_ReuseCollisionCallbacks"); if (rc != null) rc.boolValue = true;
            dyn.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Pipeline()
        {
            Directory.CreateDirectory(Dir);
            string rp = Dir + "/AbyssalRenderer.asset", ap = Dir + "/AbyssalURP.asset", mp = Dir + "/PixelPost.mat", vp = Dir + "/AbyssalVolume.asset";
            AssetDatabase.DeleteAsset(rp); AssetDatabase.DeleteAsset(ap);
            var post = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (post == null) { post = new Material(Shader.Find("Hidden/Abyssal/PixelPost")); AssetDatabase.CreateAsset(post, mp); }

            var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rd, rp);
            rd.renderingMode = RenderingMode.ForwardPlus;
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            var fs = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            fs.name = "PixelPost"; fs.passMaterial = post; fs.passIndex = 0; fs.fetchColorBuffer = true;
            fs.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
            AssetDatabase.AddObjectToAsset(fs, rd);
            rd.rendererFeatures.Add(fs);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(fs, out _, out long id);
            var rso = new SerializedObject(rd);
            var map = rso.FindProperty("m_RendererFeatureMap"); map.arraySize = 1; map.GetArrayElementAtIndex(0).longValue = id;
            rso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rd);

            var urp = UniversalRenderPipelineAsset.Create(rd);
            AssetDatabase.CreateAsset(urp, ap);
            var so = new SerializedObject(urp);
            void I(string n, int v) { var p = so.FindProperty(n); if (p == null) { Debug.LogWarning("URP sem " + n); return; } if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; }
            void F(string n, float v) { var p = so.FindProperty(n); if (p == null) { Debug.LogWarning("URP sem " + n); return; } p.floatValue = v; }
            I("m_SupportsHDR", 1); I("m_MSAA", 1); F("m_RenderScale", 0.5f); I("m_UpscalingFilter", (int)UpscalingFilterSelection.Point);
            I("m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel); I("m_MainLightShadowsSupported", 0);
            I("m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel); I("m_AdditionalLightsPerObjectLimit", 8); I("m_AdditionalLightShadowsSupported", 1);
            I("m_AdditionalLightsShadowmapResolution", 2048); I("m_AdditionalLightsShadowResolutionTierLow", 256); I("m_AdditionalLightsShadowResolutionTierMedium", 512); I("m_AdditionalLightsShadowResolutionTierHigh", 512);
            F("m_ShadowDistance", 40f); I("m_SoftShadowsSupported", 0); I("m_UseSRPBatcher", 1); I("m_RequireDepthTexture", 0); I("m_RequireOpaqueTexture", 0); F("m_ShadowDepthBias", 1.2f); F("m_ShadowNormalBias", 0.6f);
            so.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = urp;

            // Um único nível de qualidade: as opções do jogo cuidam do restante.
            var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = q.FindProperty("m_QualitySettings");
            while (levels.arraySize > 1) levels.DeleteArrayElementAtIndex(levels.arraySize - 1);
            var l0 = levels.GetArrayElementAtIndex(0);
            l0.FindPropertyRelative("name").stringValue = "Abyssal";
            l0.FindPropertyRelative("customRenderPipeline").objectReferenceValue = urp;
            l0.FindPropertyRelative("vSyncCount").intValue = 0;
            var an = l0.FindPropertyRelative("anisotropicTextures"); if (an != null) an.intValue = 0;
            var gm = l0.FindPropertyRelative("globalTextureMipmapLimit"); if (gm != null) gm.intValue = 0;
            var lb = l0.FindPropertyRelative("lodBias"); if (lb != null) lb.floatValue = 2f;
            q.FindProperty("m_CurrentQuality").intValue = 0;
            var per = q.FindProperty("m_PerPlatformDefaultQuality"); if (per != null) per.ClearArray();
            q.ApplyModifiedPropertiesWithoutUndo();

            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(vp) == null)
            {
                var v = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(v, vp);
                var b = v.Add<Bloom>(true); b.threshold.Override(1.05f); b.intensity.Override(0.55f); b.scatter.Override(0.55f); b.highQualityFiltering.Override(false); b.maxIterations.Override(4);
                var t = v.Add<Tonemapping>(true); t.mode.Override(TonemappingMode.Neutral);
                var c = v.Add<ColorAdjustments>(true); c.postExposure.Override(0.35f); c.contrast.Override(8f); c.saturation.Override(4f);
                foreach (var comp in v.components) AssetDatabase.AddObjectToAsset(comp, v);
                EditorUtility.SetDirty(v);
            }

            // Efeitos criados por código só existem no executável se entrarem na lista fixa.
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var inc = gs.FindProperty("m_AlwaysIncludedShaders");
            foreach (var n in new[] { "Abyssal/RetroLit", "Abyssal/RetroParticle", "Abyssal/RetroWater", "Hidden/Abyssal/PixelPost" })
            {
                var sh = Shader.Find(n);
                if (sh == null) { Debug.LogError("Shader ausente: " + n); continue; }
                bool has = false; for (int i = 0; i < inc.arraySize; i++) has |= inc.GetArrayElementAtIndex(i).objectReferenceValue == sh;
                // RetroLit fica fora: suas variantes vêm dos materiais e incluir tudo alonga a compilação.
                if (!has && n == "Hidden/Abyssal/PixelPost") { inc.arraySize++; inc.GetArrayElementAtIndex(inc.arraySize - 1).objectReferenceValue = sh; }
            }
            var fg = gs.FindProperty("m_FogStripping"); if (fg != null) fg.intValue = 1;
            foreach (var n in new[] { "m_FogKeepLinear", "m_FogKeepExp" }) { var p = gs.FindProperty(n); if (p != null) p.boolValue = false; }
            var f2 = gs.FindProperty("m_FogKeepExp2"); if (f2 != null) f2.boolValue = true;
            gs.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Player()
        {
            PlayerSettings.companyName = "Abyssal"; PlayerSettings.productName = "ABYSSAL"; PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = false; PlayerSettings.resizableWindow = true; PlayerSettings.usePlayerLog = true;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.01f, 0.03f, 0.04f);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            EditorSettings.serializationMode = SerializationMode.ForceText;
            PlayerSettings.gcIncremental = true;
            Time.fixedDeltaTime = 1f / 60f;
        }
    }

    /// <summary>Regras de importação: texturas sem filtro e áudio leve.</summary>
    public class ImportRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/Textures/")) return;
            var t = (TextureImporter)assetImporter;
            bool ui = assetPath.Contains("/UI/"), env = assetPath.Contains("/Environment/");
            t.filterMode = FilterMode.Point; t.textureCompression = TextureImporterCompression.Uncompressed; t.npotScale = TextureImporterNPOTScale.None;
            t.alphaIsTransparency = true; t.wrapMode = env ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.mipmapEnabled = !ui && !assetPath.Contains("/FX/"); t.mipMapBias = -0.6f; t.sRGBTexture = !assetPath.EndsWith("waves.png");
            if (!ui) return;
            t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.spritePixelsPerUnit = 100f;
            int b = assetPath.Contains("ui_panel") ? 8 : assetPath.Contains("ui_button") ? 6 : assetPath.Contains("ui_bar") ? 5 : assetPath.Contains("ui_socket") ? 5 : 0;
            t.spriteBorder = new Vector4(b, b, b, b);
        }
        void OnPreprocessAudio()
        {
            var a = (AudioImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath);
            bool big = new FileInfo(assetPath).Length > 250000;
            var s = a.defaultSampleSettings;
            s.loadType = big ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = big ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = 0.7f; s.preloadAudioData = true;
            a.defaultSampleSettings = s; a.forceToMono = true;
        }
    }
}
