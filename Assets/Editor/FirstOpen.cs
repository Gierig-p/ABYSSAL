using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Abyssal.EditorTools
{
    /// <summary>Ao abrir o projeto pela primeira vez, mostra o menu do jogo em vez de uma cena vazia.</summary>
    [InitializeOnLoad]
    static class FirstOpen
    {
        const string Menu = "Assets/Scenes/MainMenu.unity";

        static FirstOpen()
        {
            if (!Application.isBatchMode && !SessionState.GetBool("Abyssal.FirstOpen", false)) EditorApplication.update += Open;
        }

        static void Open()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Open; SessionState.SetBool("Abyssal.FirstOpen", true);
            var s = EditorSceneManager.GetActiveScene();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && s.path == "" && !s.isDirty && File.Exists(Menu)) EditorSceneManager.OpenScene(Menu);
        }
    }
}
