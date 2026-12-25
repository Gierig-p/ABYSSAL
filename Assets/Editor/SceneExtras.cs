using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Abyssal.EditorTools
{
    /// <summary>Menu principal e encerramento.</summary>
    public static class SceneExtras
    {
        static Camera Cam(Vector3 p, Vector3 look, float fov, Color back, float far)
        {
            var g = new GameObject("Camera") { tag = "MainCamera" }; g.transform.position = p; g.transform.rotation = Quaternion.LookRotation(look - p); var c = g.AddComponent<Camera>(); c.fieldOfView = fov; c.nearClipPlane = .05f; c.farClipPlane = far; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = back; c.allowMSAA = false;
            var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.antialiasing = AntialiasingMode.None; g.AddComponent<AudioListener>(); return c;
        }

        [MenuItem("Abyssal/7. Montar menu principal")]
        public static void Menu()
        {
            var fog = new Color(.045f, .12f, .145f); var k = new LevelKit("MainMenu", fog, .016f, new Color(.27f, .34f, .36f), false);
            var deco = new Style { wall = "wall_deco", floor = "floor_check", trim = "brass", pipes = false, wet = true }; var r = k.R("Mirante", -9f, 0f, 9f, 11f, deco, 0f, 5.2f);
            k.Window(r, Side.N, 2.4f, 12f, 4.1f, .45f, null, 3); k.P("column", -4.4f, 10.2f, 0f, 0f, 1.45f); k.P("statue", 7.4f, 8.6f, 215f, 0f, .8f); k.P("bunk", -7.8f, 8f, 0f); k.P("corpse_sit", 5.2f, 10.2f, 200f); k.Stain("pool", 5f, 9.6f, 1.5f); k.Loose("chair", 1.4f, 8.2f, .05f, 5f, 10f); k.P("papers", 2.4f, 7.2f, 40f, .012f); k.Sign(r, Side.W, "poster_mergulho", 6f, 2f, 1.1f);
            k.Lamp("lamp_dome", 5.6f, 6f, LevelKit.Warm, .7f, FlickerLight.Mode.Faulty); k.Lamp("lamp_dome", -5f, 6.4f, LevelKit.Teal, .35f); k.WallLamp(r, Side.E, 7f, LevelKit.Amber); k.Hazard(HazardEmitter.Kind.Drip, new Vector3(3f, 5f, 7f), Vector3.down); k.Glow(2.4f, 2f, 13.5f, LevelKit.Teal, 6f, 12f);
            k.Ocean(6f, 62f, 130f, 96f, -7f, 21); var st = k.P("station", 22f, 58f, 30f, -8f, 1.25f, false); foreach (var p in new[] { (12f, 4f, 40f), (30f, 7f, 44f), (22f, 12f, 40f), (-14f, 3f, 34f), (4f, 1f, 26f) }) k.Glow(p.Item1, p.Item2, p.Item3, LevelKit.Teal, 60f, 32f); k.Glow(22f, 9f, 42f, LevelKit.Amber, 24f, 20f);
            k.Creature("whale", new Vector3(-46f, 7f, 34f), new Vector3(58f, 9f, 38f), 40f, .8f, 4f); k.Bed("amb_menu", .9f); var am = new GameObject("Ambiente").AddComponent<AmbienceDirector>(); am.layers = new[] { new AmbienceDirector.Layer { key = "metal_groan", interval = new Vector2(10, 26), distance = new Vector2(10, 20), volume = .7f } };
            Cam(new Vector3(-1.8f, 1.75f, 2.2f), new Vector3(.6f, 2.35f, 11f), 62f, fog, 160f).gameObject.AddComponent<MenuCamera>(); k.Finish(false, false);
        }

        [MenuItem("Abyssal/8. Montar encerramento")]
        public static void Ending()
        {
            var fog = new Color(.045f, .125f, .16f); var k = new LevelKit("Ending", fog, .0135f, new Color(.2f, .28f, .31f), false);
            k.Ocean(0f, 0f, 170f, 170f, -3f, 33); var st = k.P("station", 0f, 26f, 200f, -2f, 1.15f, false); var ls = new List<Light>();
            foreach (var p in new[] { (0f, 5f, 12f, true), (-14f, 5f, 18f, true), (14f, 5f, 18f, false), (0f, 15f, 20f, false), (-9f, 9f, 10f, true), (10f, 4f, 8f, true) }) ls.Add(k.Glow(p.Item1, p.Item2, p.Item3, p.Item4 ? LevelKit.Amber : LevelKit.Red, 60f, 26f));
            var pod = k.P("pod", 0f, 0f, 180f, 3f, 1f, false); foreach (var t in pod.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); foreach (var c in pod.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (var y in new[] { (0f, -1.4f, -3f), (0f, 2.6f, 3f) }) { var l = k.Glow(y.Item1, 3f + y.Item2, y.Item3, LevelKit.Warm, 9f, 11f); l.transform.SetParent(pod.transform, true); }
            var sun = new GameObject("Superficie").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(.45f, .85f, .95f); sun.intensity = 0f; sun.transform.rotation = Quaternion.Euler(82f, 20f, 0f); sun.shadows = LightShadows.None;
            k.Creature("whale", new Vector3(-60f, 34f, 44f), new Vector3(60f, 46f, 34f), 30f, 1.1f, 60f); k.Bed("amb_deep", .7f); var cam = Cam(new Vector3(5f, 4.4f, -10f), new Vector3(0f, 4f, 4f), 60f, fog, 190f); var s = new GameObject("Encerramento").AddComponent<EndingSequence>(); s.pod = pod.transform; s.station = st.transform; s.cam = cam.transform; s.stationLights = ls.ToArray(); s.surface = sun; k.Finish(false, false);
        }
    }
}
