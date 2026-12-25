using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Abyssal.EditorTools
{
    /// <summary>Converte os modelos de ArtSource/Export (JSON) em malhas, materiais e prefabs da Unity.</summary>
    public static class ModelLib
    {
        [Serializable] public class Part { public string name, parent, tex; public float[] pos, rot, v, n, uv, c; public int[] t; }
        [Serializable] public class Model { public string name, texture, emission; public Part[] parts; }

        public const string MatDir = "Assets/Art/Materials", MeshDir = "Assets/Art/Models", PropDir = "Assets/Prefabs/Props";
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        // ---------------------------------------------------------------- materiais
        static readonly Dictionary<string, Color> glow = new Dictionary<string, Color>
        {
            { "glow_warm", new Color(1f, .75f, .35f) }, { "glow_red", new Color(1f, .1f, .06f) }, { "glow_green", new Color(.2f, 1f, .5f) }, { "glow_cyan", new Color(.1f, .8f, 1f) },
            { "glow_purple", new Color(.6f, .2f, 1f) }, { "glow_ice", new Color(.6f, .9f, 1f) }, { "glow_amber", new Color(1f, .5f, .1f) },
        };
        static readonly HashSet<string> characters = new HashSet<string> { "mutant", "gunner", "brute", "dog", "bloater", "hands", "weapons" };

        public static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/" + path + ".png");

        public static Material Mat(string key, string shader, Action<Material> setup)
        {
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            string p = MatDir + "/" + key + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(p);
            bool fresh = m == null;
            if (fresh) m = new Material(Shader.Find(shader)); else m.shader = Shader.Find(shader);
            setup(m);
            if (fresh) { Directory.CreateDirectory(MatDir); AssetDatabase.CreateAsset(m, p); } else EditorUtility.SetDirty(m);
            mats[key] = m;
            return m;
        }

        static void Transparent(Material m, bool additive = false)
        {
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent"); m.SetShaderPassEnabled("ShadowCaster", false);
        }

        /// <summary>Material de cenário ou personagem pelo nome usado nos modelos. Sufixo "_vm" = mãos do jogador.</summary>
        public static Material Get(string tex, bool vm = false, bool wet = false)
        {
            string key = tex + (vm ? "_vm" : "") + (wet ? "_wet" : "");
            return Mat(key, "Abyssal/RetroLit", m =>
            {
                m.SetFloat("_ViewModel", vm ? 1f : 0f); m.SetFloat("_Wet", wet ? 0.85f : 0f); m.enableInstancing = true;
                if (glow.TryGetValue(tex, out var g))
                {
                    m.SetTexture("_BaseMap", Tex("Environment/bulb")); m.SetTexture("_EmissionMap", Tex("Environment/bulb"));
                    m.SetColor("_BaseColor", Color.Lerp(g, Color.black, 0.5f)); m.SetColor("_EmissionColor", g * 1.7f); return;
                }
                if (characters.Contains(tex))
                {
                    m.SetTexture("_BaseMap", Tex("Characters/" + tex)); m.SetTexture("_EmissionMap", Tex("Characters/" + tex + "_e")); m.SetColor("_EmissionColor", Color.white * 1.8f);
                    m.SetFloat("_Specular", tex == "weapons" ? 0.9f : tex == "hands" ? 0.3f : 0.35f); m.SetFloat("_Gloss", tex == "weapons" ? 34f : 20f); return;
                }
                switch (tex)
                {
                    case "dark": m.SetTexture("_BaseMap", Tex("Environment/metal_trim")); m.SetColor("_BaseColor", new Color(.09f, .09f, .1f)); return;
                    case "white": m.SetTexture("_BaseMap", Tex("Environment/fabric")); m.SetColor("_BaseColor", new Color(1.25f, 1.2f, 1.1f)); return;
                    case "red": m.SetTexture("_BaseMap", Tex("Environment/metal_trim")); m.SetColor("_BaseColor", new Color(1.7f, .16f, .12f)); m.SetFloat("_Specular", .4f); return;
                    case "liquid": m.SetTexture("_BaseMap", Tex("Environment/glass")); m.SetColor("_BaseColor", new Color(.2f, .9f, .7f, .8f)); m.SetColor("_EmissionColor", new Color(.03f, .2f, .16f)); return;
                }
                var t = Tex("Environment/" + tex);
                if (t == null) t = Tex("Signs/" + tex);
                if (t == null) Debug.LogError("Textura ausente: " + tex);
                m.SetTexture("_BaseMap", t);
                switch (tex)
                {
                    case "glass": m.SetColor("_BaseColor", new Color(.75f, 1f, 1f, .32f)); m.SetFloat("_Specular", 2.2f); m.SetFloat("_Gloss", 90f); Transparent(m); m.SetFloat("_Cull", 0f); break;
                    case "grate": m.SetFloat("_Cutoff", .5f); m.SetFloat("_Cull", 0f); m.SetFloat("_Specular", .5f); m.renderQueue = 2450; break;
                    case "screens": m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", Color.white * 1.7f); m.SetColor("_BaseColor", Color.white * .5f); break;
                    case "brass": m.SetFloat("_Specular", .9f); m.SetFloat("_Gloss", 30f); break;
                    case "metal_trim": case "floor_plate": case "wall_panel": case "wall_tile": m.SetFloat("_Specular", .45f); m.SetFloat("_Gloss", 26f); break;
                    case "wall_rust": case "leather": case "floor_check": m.SetFloat("_Specular", .3f); break;
                }
                if (tex.StartsWith("wall_") && Tex("Environment/" + tex) == null) { Transparent(m); m.renderQueue = 2960; m.SetFloat("_Offset", -2f); m.SetFloat("_Specular", .8f); }
            });
        }

        public static Material Fx(string key, string tex, bool additive, Action<Material> extra = null) => Mat("fx_" + key, "Abyssal/RetroParticle", m =>
        { m.SetTexture("_BaseMap", Tex(tex)); m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", additive ? 1f : 10f); m.SetFloat("_Lit", additive ? 0f : 1f); m.renderQueue = additive ? 3010 : 3005; extra?.Invoke(m); });

        public static Material Decal(string key) => Mat("decal_" + key, "Abyssal/RetroLit", m =>
        { m.SetTexture("_BaseMap", Tex("Decals/" + key)); Transparent(m); m.renderQueue = 2950; m.SetFloat("_Offset", -3f); m.SetFloat("_Specular", key == "pool" || key == "blood" ? 1.1f : .1f); m.SetFloat("_Gloss", 40f); });

        // ---------------------------------------------------------------- malhas
        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        public static Model Load(string name)
        {
            if (models.TryGetValue(name, out var m)) return m;
            return models[name] = JsonUtility.FromJson<Model>(File.ReadAllText("ArtSource/Export/" + name + ".json"));
        }

        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<Color32> c = new List<Color32>();
            public readonly List<string> tex = new List<string>(); public readonly List<List<int>> tris = new List<List<int>>();
            public void Add(Part p, Matrix4x4 m, string t)
            {
                if (p.v == null || p.v.Length == 0) return;
                int k = tex.IndexOf(t); if (k < 0) { k = tex.Count; tex.Add(t); tris.Add(new List<int>()); }
                int b = v.Count, count = p.v.Length / 3;
                for (int i = 0; i < count; i++)
                {
                    v.Add(m.MultiplyPoint3x4(new Vector3(p.v[i * 3], p.v[i * 3 + 1], p.v[i * 3 + 2]))); n.Add(m.MultiplyVector(new Vector3(p.n[i * 3], p.n[i * 3 + 1], p.n[i * 3 + 2])).normalized);
                    uv.Add(new Vector2(p.uv[i * 2], p.uv[i * 2 + 1])); byte g = (byte)Mathf.Clamp(p.c[i] * 255f, 0f, 255f); c.Add(new Color32(g, g, g, 255));
                }
                foreach (int i in p.t) tris[k].Add(b + i);
            }
            public Mesh Mesh(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.subMeshCount = tris.Count;
                for (int i = 0; i < tris.Count; i++) m.SetTriangles(tris[i], i);
                m.RecalculateBounds(); return m;
            }
        }

        static bool Moving(string n) => n.StartsWith("Mv_") || n.StartsWith("Glass_");
        static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        /// <summary>
        /// Monta a hierarquia de um modelo. separate=true mantém cada peça como osso próprio (personagens e armas);
        /// caso contrário, só as peças móveis ficam separadas e o restante vira uma malha única.
        /// </summary>
        public static GameObject Build(string name, bool separate, bool vm = false)
        {
            var model = Load(name);
            string path = MeshDir + "/" + name + ".asset";
            Directory.CreateDirectory(MeshDir);
            var root = new GameObject(name);
            var nodes = new Dictionary<string, Transform>(); var group = new Dictionary<string, string>(); var local = new Dictionary<string, Matrix4x4>();
            var builders = new Dictionary<string, Builder> { { "", new Builder() } };
            nodes[""] = root.transform;
            foreach (var p in model.parts)
            {
                string par = p.parent ?? ""; bool own = separate || Moving(p.name);
                var trs = Matrix4x4.TRS(V(p.pos), Quaternion.Euler(V(p.rot)), Vector3.one);
                string g = par == "" ? "" : group[par]; var m = (par == "" ? Matrix4x4.identity : local[par]) * trs;
                if (own)
                {
                    var t = new GameObject(p.name).transform; t.SetParent(nodes[g], false);
                    t.localPosition = m.GetColumn(3); t.localRotation = m.rotation;
                    nodes[p.name] = t; g = p.name; m = Matrix4x4.identity; builders[g] = new Builder();
                }
                group[p.name] = g; local[p.name] = m;
                builders[g].Add(p, m, string.IsNullOrEmpty(p.tex) ? model.texture : p.tex);
            }
            // Reaproveita as malhas existentes para não quebrar referências de cenas e prefabs.
            var old = new Dictionary<string, Mesh>();
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Mesh om) old[om.name] = om;
            bool created = old.Count > 0;
            foreach (var kv in builders)
            {
                if (kv.Value.v.Count == 0) continue;
                string mn = kv.Key == "" ? name : name + "_" + kv.Key;
                var mesh = kv.Value.Mesh(mn);
                if (old.TryGetValue(mn, out var prev)) { EditorUtility.CopySerialized(mesh, prev); mesh = prev; }
                else if (!created) { AssetDatabase.CreateAsset(mesh, path); created = true; }
                else AssetDatabase.AddObjectToAsset(mesh, path);
                var go = nodes[kv.Key].gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); var ms = new Material[kv.Value.tex.Count];
                for (int i = 0; i < ms.Length; i++) ms[i] = Get(kv.Value.tex[i], vm);
                r.sharedMaterials = ms; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                bool cast = !vm && !kv.Key.StartsWith("Glass_"); r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            return root;
        }

        public static Mesh FirstMesh(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(MeshDir + "/" + name + ".asset")) if (o is Mesh m) return m;
            var go = Build(name, true); var r = go.GetComponentInChildren<MeshFilter>().sharedMesh; UnityEngine.Object.DestroyImmediate(go); return r;
        }

        // ---------------------------------------------------------------- objetos de cenário
        static readonly HashSet<string> noCollider = new HashSet<string> { "cable", "papers", "lamp_wall", "lamp_dome", "lamp_tube", "lamp_cage", "op_lamp", "coral", "corpse_back", "corpse_prone", "corpse_sit", "valve", "vent_cover", "bottle", "can", "debris", "whale", "angler", "iv_stand", "fan", "station", "pipes" };
        static readonly HashSet<string> meshCollider = new HashSet<string> { "elevator", "generator", "statue", "submarine", "door_frame", "bunk", "stove", "rock_a", "rock_b", "console", "op_table", "vent_smoker", "column", "mess_table", "desk", "sink" };
        static readonly HashSet<string> wooden = new HashSet<string> { "crate", "crate_small", "desk", "chair", "board", "mess_table", "shelf" };
        static readonly HashSet<string> skip = new HashSet<string> { "mutant", "gunner", "brute", "dog", "bloater", "revolver", "shotgun", "rifle", "casing_rifle", "rifle_live", "hand_left", "casing_revolver", "casing_shotgun", "round_live", "shell_live", "gib0", "gib1", "gib2", "gib3", "ice0", "ice1", "ice2", "muzzleflash" };

        [MenuItem("Abyssal/2. Importar modelos de cenário")]
        public static void Props()
        {
            Directory.CreateDirectory(PropDir); int n = 0;
            foreach (var f in Directory.GetFiles("ArtSource/Export", "*.json"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                if (name[0] == '_' || skip.Contains(name) || name.StartsWith("pk_") || name.EndsWith("_world")) continue;
                var go = Build(name, false); var mf = go.GetComponent<MeshFilter>();
                if (!noCollider.Contains(name) && mf != null)
                {
                    if (meshCollider.Contains(name)) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    else { var b = go.AddComponent<BoxCollider>(); var bb = mf.sharedMesh.bounds; b.center = bb.center; b.size = Vector3.Max(bb.size - new Vector3(.04f, 0f, .04f), Vector3.one * .05f); }
                    go.AddComponent<SurfaceTag>().kind = wooden.Contains(name) ? SurfaceKind.Wood : name.StartsWith("lab_tank") ? SurfaceKind.Glass : name is "bed" or "bunk" or "toilet" or "rock_a" or "rock_b" ? SurfaceKind.Concrete : SurfaceKind.Metal;
                }
                PrefabUtility.SaveAsPrefabAsset(go, PropDir + "/" + name + ".prefab"); UnityEngine.Object.DestroyImmediate(go); n++;
            }
            AssetDatabase.SaveAssets(); Debug.Log("Objetos de cenário: " + n);
        }

        public static GameObject Prop(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PropDir + "/" + name + ".prefab");
        public static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = Find(c, name); if (r != null) return r; }
            return null;
        }
    }
}
