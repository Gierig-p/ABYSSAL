using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyssal.EditorTools
{
    /// <summary>Comandos usados em lote: preparar recursos, montar cenas e gerar o executável.</summary>
    public static class BuildTool
    {
        public static readonly string[] Scenes = { "MainMenu", "TestArena", "Level01", "Level02", "Ending" };

        static void Guard(Action a) { try { a(); } catch (Exception e) { Debug.LogException(e); if (Application.isBatchMode) EditorApplication.Exit(3); throw; } }

        public static void Prepare() => Guard(() => { ProjectSetup.Run(); AssetDatabase.ImportAsset("Assets/Art/Textures", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset("Assets/Audio", ImportAssetOptions.ImportRecursive); ModelLib.Props(); PrefabBuilder.Run(); });
        public static void Assets() => Guard(() => { ModelLib.Props(); PrefabBuilder.Run(); });
        public static void Prefabs() => Guard(PrefabBuilder.Run);
        public static void Level1() => Guard(SceneLevel01.Build);
        public static void Level2() => Guard(SceneLevel02.Build);
        public static void Level1Player() => Guard(() => { SceneArena.Build(); SceneLevel01.Build(); Player(); });
        public static void Level2Player() => Guard(() => { SceneLevel02.Build(); SceneExtras.Menu(); SceneExtras.Ending(); Player(); });
        public static void Everything() => Guard(() => { PrefabBuilder.Run(); SceneArena.Build(); SceneLevel01.Build(); SceneLevel02.Build(); SceneExtras.Menu(); SceneExtras.Ending(); Player(); });
        public static void Arena() => Guard(SceneArena.Build);
        public static void PrefabsArenaPlayer() => Guard(() => { PrefabBuilder.Run(); SceneArena.Build(); Player(); });
        public static void ArenaPlayer() => Guard(() => { SceneArena.Build(); Player(); });

        [MenuItem("Abyssal/9. Gerar executável Windows x64")]
        public static void Player() => Guard(() => Make("Builds/Windows/ABYSSAL.exe", BuildOptions.None));
        /// <summary>Gera o jogo na pasta Jogo, que acompanha o repositório para quem só quer jogar.</summary>
        [MenuItem("Abyssal/10. Atualizar o jogo pronto (pasta Jogo)")]
        public static void Publish() => Guard(() => Make("Jogo/ABYSSAL.exe", BuildOptions.None));
        public static void Make(string path, BuildOptions opt)
        {
            var l = new System.Collections.Generic.List<EditorBuildSettingsScene>(); foreach (var s in Scenes) { string p = "Assets/Scenes/" + s + ".unity"; if (File.Exists(p)) l.Add(new EditorBuildSettingsScene(p, true)); else Debug.LogWarning("Cena ausente: " + s); }
            EditorBuildSettings.scenes = l.ToArray(); Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Array.ConvertAll(l.ToArray(), x => x.path), locationPathName = path, target = BuildTarget.StandaloneWindows64, options = opt });
            Debug.Log("[BUILD] " + r.summary.result + " " + r.summary.totalSize / 1048576 + " MB em " + r.summary.totalTime.TotalSeconds.ToString("0") + " s, erros " + r.summary.totalErrors); if (r.summary.result != BuildResult.Succeeded) throw new Exception("Build falhou");
            // As licenças das fontes acompanham o executável.
            string outDir = Path.Combine(Path.GetDirectoryName(path), "Licencas"); Directory.CreateDirectory(outDir); foreach (var f in Directory.GetFiles("Docs/Licencas")) File.Copy(f, Path.Combine(outDir, Path.GetFileName(f)), true);
            File.Copy("Docs/LICENCAS_E_FONTES.md", Path.Combine(outDir, "LICENCAS_E_FONTES.md"), true); File.Copy("README.md", Path.Combine(Path.GetDirectoryName(path), "LEIA-ME.md"), true);
        }
    }
}
