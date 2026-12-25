using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Abyssal.EditorTools
{
    /// <summary>Aparência de uma sala: texturas de parede, faixa inferior, piso e teto.</summary>
    public class Style
    {
        public string wall = "wall_panel", low = "wall_rust", floor = "floor_plate", ceil = "ceiling", trim = "metal_trim";
        public float split = 1.15f; public bool wet; public float shade = 1f; public float ribs = 3.4f; public bool pipes = true;
        public Style With(Action<Style> f) { var s = (Style)MemberwiseClone(); f(s); return s; }
    }
    public enum Side { N, E, S, W }

    public class Room
    {
        public struct Hole { public float u0, u1, v0, v1; public bool solid; }
        public string name; public float x0, z0, x1, z1, y, h; public Style st; public GameObject go;
        public readonly List<Hole>[] walls = { new List<Hole>(), new List<Hole>(), new List<Hole>(), new List<Hole>() };
        public readonly List<Hole> floor = new List<Hole>(), ceil = new List<Hole>();
        public bool noCeil, noFloor; public bool[] noWall = new bool[4];
        public Vector3 Center => new Vector3((x0 + x1) * .5f, y, (z0 + z1) * .5f);
        public float Len(Side s) => s == Side.N || s == Side.S ? x1 - x0 : z1 - z0;
    }

    /// <summary>Kit de montagem das fases: salas com aberturas, portas, escadas, objetos, luzes, inimigos e navegação.</summary>
    public class LevelKit
    {
        public const float Gap = .4f;
        readonly string scene; readonly Transform root, geo, props, lights, actors, logic;
        readonly List<Room> rooms = new List<Room>(); readonly Dictionary<Room, Sink> sinks = new Dictionary<Room, Sink>();
        readonly List<(Vector3 p, bool low)> covers = new List<(Vector3, bool)>(); readonly List<Mesh> meshes = new List<Mesh>();
        public readonly LevelManager Lm; int ids, tour; public readonly List<string> problems = new List<string>();
        readonly System.Random rng = new System.Random(11);
        float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public LevelKit(string sceneName, Color fog, float density, Color ambient, bool level = true)
        {
            scene = sceneName; EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = new GameObject("Fase").transform; Transform G(string n) { var t = new GameObject(n).transform; t.SetParent(root); return t; }
            geo = G("Geometria"); props = G("Objetos"); lights = G("Luzes"); actors = G("Encontros"); logic = G("Logica");
            RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = ambient * 1.2f; RenderSettings.ambientEquatorColor = ambient; RenderSettings.ambientGroundColor = ambient * .7f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = fog; RenderSettings.fogDensity = density; RenderSettings.reflectionIntensity = 0f; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            var v = new GameObject("Volume").AddComponent<Volume>(); v.transform.SetParent(root); v.isGlobal = true; v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/AbyssalVolume.asset");
            if (level) Lm = new GameObject("Fase - Gerenciador").AddComponent<LevelManager>(); if (level) Lm.transform.SetParent(root);
        }

        // ================================================================ malhas
        public class Sink
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<Color32> c = new List<Color32>();
            public readonly List<string> mat = new List<string>(); public readonly List<List<int>> tris = new List<List<int>>();
            List<int> T(string m) { int k = mat.IndexOf(m); if (k < 0) { k = mat.Count; mat.Add(m); tris.Add(new List<int>()); } return tris[k]; }
            public void Quad(string m, Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Vector3 nrm, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, float ca, float cb, float cc, float cd)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c2); v.Add(d); for (int k = 0; k < 4; k++) n.Add(nrm); uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                c.Add(G(ca)); c.Add(G(cb)); c.Add(G(cc)); c.Add(G(cd)); var t = T(m); bool f = Vector3.Dot(Vector3.Cross(b - a, c2 - a), nrm) > 0f;
                // Diagonal escolhida pelo brilho evita manchas em X na oclusão.
                if (ca + cc > cb + cd) { if (f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); } else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); } }
                else { if (f) { t.Add(i); t.Add(i + 1); t.Add(i + 3); t.Add(i + 1); t.Add(i + 2); t.Add(i + 3); } else { t.Add(i); t.Add(i + 3); t.Add(i + 1); t.Add(i + 1); t.Add(i + 3); t.Add(i + 2); } }
            }
            static Color32 G(float f) { byte b = (byte)Mathf.Clamp(f * 255f, 0f, 255f); return new Color32(b, b, b, 255); }
            /// <summary>Caixa com UV em metros (2 m por repetição).</summary>
            public void Box(string m, Vector3 center, Vector3 size, Quaternion q, float shade = .9f, float tile = 2f)
            {
                Vector3 h = size * .5f; Vector3[] ax = { Vector3.right, Vector3.up, Vector3.forward };
                for (int f = 0; f < 6; f++)
                {
                    int a = f / 2, b = (a + 1) % 3, d = (a + 2) % 3; float s = f % 2 == 0 ? 1f : -1f; Vector3 nn = ax[a] * s, U = ax[b], W = ax[d]; if (a == 1) { U = ax[0]; W = ax[2]; b = 0; d = 2; } else if (a == 0) { U = ax[2]; W = ax[1]; b = 2; d = 1; }
                    Vector3 o = nn * h[a]; float hu = h[b], hv = h[d]; Vector3 P(float u, float w) => center + q * (o + U * u * hu + W * w * hv); Vector2 T2(float u, float w) { Vector3 w0 = q * (o + U * u * hu + W * w * hv) + center; float cu = Vector3.Dot(w0, q * U), cv = Vector3.Dot(w0, q * W); return new Vector2(cu, cv) / tile; }
                    float bot = a == 1 ? (s > 0 ? 1.05f : .5f) : .72f; Quad(m, P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), q * nn, T2(-1, -1), T2(1, -1), T2(1, 1), T2(-1, 1), shade * bot, shade * bot, shade, shade);
                }
            }
            public void Tube(string m, Vector3 a, Vector3 b, float r, int sides = 7, float shade = .85f)
            {
                Vector3 d = (b - a).normalized, x = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(d, x); float L = Vector3.Distance(a, b);
                for (int i = 0; i < sides; i++)
                {
                    float t0 = i / (float)sides * Mathf.PI * 2f, t1 = (i + 1) / (float)sides * Mathf.PI * 2f; Vector3 n0 = x * Mathf.Cos(t0) + y * Mathf.Sin(t0), n1 = x * Mathf.Cos(t1) + y * Mathf.Sin(t1), nm = (n0 + n1).normalized; float u0 = i / (float)sides * r * 4f, u1 = (i + 1) / (float)sides * r * 4f; float s0 = shade * (.72f + .28f * n0.y), s1 = shade * (.72f + .28f * n1.y);
                    int k = v.Count; Quad(m, a + n0 * r, a + n1 * r, b + n1 * r, b + n0 * r, nm, new Vector2(0, u0), new Vector2(0, u1), new Vector2(L / 2f, u1), new Vector2(L / 2f, u0), s0, s1, s1, s0); n[k] = n0; n[k + 1] = n1; n[k + 2] = n1; n[k + 3] = n0;
                }
            }
            public Mesh Mesh(string name)
            {
                var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.subMeshCount = tris.Count;
                for (int i = 0; i < tris.Count; i++) m.SetTriangles(tris[i], i); m.RecalculateBounds(); return m;
            }
        }

        static float Hash(Vector3 p) { float s = Mathf.Sin(p.x * 12.9898f + p.y * 37.719f + p.z * 78.233f) * 43758.5453f; return s - Mathf.Floor(s); }

        /// <summary>Painel plano com furos: gera malha com oclusão nos cantos e colisores por retângulo.</summary>
        void Panel(Room r, Sink s, Vector3 o, Vector3 U, Vector3 W, float lu, float lv, Vector3 nrm, List<Room.Hole> holes, string matLow, string matHigh, float split, float shade, float thick, SurfaceKind kind, bool deco, Transform parent)
        {
            var us = new List<float> { 0f, lu }; var vs = new List<float> { 0f, lv };
            void Add(List<float> l, float x, float max) { if (x <= .01f || x >= max - .01f) return; foreach (float e in l) if (Mathf.Abs(e - x) < .02f) return; l.Add(x); }
            foreach (var h in holes) { Add(us, h.u0, lu); Add(us, h.u1, lu); Add(vs, h.v0, lv); Add(vs, h.v1, lv); }
            var cu = new List<float>(us); var cv = new List<float>(vs); cu.Sort(); cv.Sort();
            if (split > 0f) Add(vs, split, lv);
            foreach (float e in new[] { .4f, 1.1f }) { Add(us, e, lu); Add(us, lu - e, lu); Add(vs, e, lv); Add(vs, lv - e, lv); }
            for (float x = 2.4f; x < lu; x += 1.7f) Add(us, x, lu); for (float x = 2.4f; x < lv; x += 1.7f) Add(vs, x, lv);
            us.Sort(); vs.Sort();
            bool In(float u, float v) { foreach (var h in holes) if (u > h.u0 && u < h.u1 && v > h.v0 && v < h.v1) return true; return false; }
            float Ao(float u, float v)
            {
                float K(float d) => Mathf.Lerp(.42f, 1f, Mathf.Pow(Mathf.Clamp01(d / 1.15f), .6f));
                return K(u) * K(lu - u) * K(v) * K(lv - v) * shade * Mathf.Lerp(.86f, 1.06f, Hash(o + U * u + W * v));
            }
            for (int i = 0; i < us.Count - 1; i++) for (int j = 0; j < vs.Count - 1; j++)
                {
                    float u0 = us[i], u1 = us[i + 1], v0 = vs[j], v1 = vs[j + 1]; if (In((u0 + u1) * .5f, (v0 + v1) * .5f)) continue;
                    string m = split > 0f && (v0 + v1) * .5f < split ? matLow : matHigh; Vector3 P(float u, float v) => o + U * u + W * v;
                    Vector2 T(float u, float v)
                    {
                        Vector3 p = P(u, v); if (deco && m == "wall_deco") return new Vector2(Vector3.Dot(p, U) / 2.6f, v / lv);
                        float tl = m.StartsWith("floor_plate") ? 1.15f : m == "floor_check" ? 1.7f : 2f; return new Vector2(Vector3.Dot(p, U), Vector3.Dot(p, W)) / tl;
                    }
                    s.Quad(m, P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1), nrm, T(u0, v0), T(u1, v0), T(u1, v1), T(u0, v1), Ao(u0, v0), Ao(u1, v0), Ao(u1, v1), Ao(u0, v1));
                }
            // Colisores: faixas verticais unidas quando livres.
            var used = new bool[cu.Count, cv.Count];
            for (int j = 0; j < cv.Count - 1; j++) for (int i = 0; i < cu.Count - 1; i++)
                {
                    if (used[i, j] || In((cu[i] + cu[i + 1]) * .5f, (cv[j] + cv[j + 1]) * .5f)) continue;
                    int e = i; while (e + 1 < cu.Count - 1 && !used[e + 1, j] && !In((cu[e + 1] + cu[e + 2]) * .5f, (cv[j] + cv[j + 1]) * .5f)) e++;
                    int f = j; bool ok = true; while (ok && f + 1 < cv.Count - 1) { for (int k = i; k <= e; k++) if (used[k, f + 1] || In((cu[k] + cu[k + 1]) * .5f, (cv[f + 1] + cv[f + 2]) * .5f)) ok = false; if (ok) f++; }
                    for (int a = i; a <= e; a++) for (int b = j; b <= f; b++) used[a, b] = true;
                    float su = cu[e + 1] - cu[i], sv = cv[f + 1] - cv[j]; Vector3 c = o + U * (cu[i] + su * .5f) + W * (cv[j] + sv * .5f) - nrm * thick * .5f;
                    Vector3 size = Abs(U) * su + Abs(W) * sv + Abs(nrm) * thick; Solid(c, size, Quaternion.identity, kind, parent);
                }
        }
        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        BoxCollider Solid(Vector3 c, Vector3 size, Quaternion q, SurfaceKind kind, Transform parent, int layer = 0)
        {
            var g = new GameObject("Colisor") { layer = layer }; g.transform.SetParent(parent); g.transform.SetPositionAndRotation(c, q); var b = g.AddComponent<BoxCollider>(); b.size = size;
            if (kind != SurfaceKind.Concrete) g.AddComponent<SurfaceTag>().kind = kind; return b;
        }

        // ================================================================ salas e aberturas
        public Room R(string name, float x0, float z0, float x1, float z1, Style st, float y = 0f, float h = 3.4f)
        {
            var r = new Room { name = name, x0 = x0, z0 = z0, x1 = x1, z1 = z1, st = st, y = y, h = h, go = new GameObject(name) }; r.go.transform.SetParent(geo); rooms.Add(r); sinks[r] = new Sink(); return r;
        }
        static SurfaceKind Kind(string tex) => tex switch { "wood" or "fabric" => SurfaceKind.Wood, "wall_concrete" or "wall_tile" or "floor_concrete" or "floor_check" or "rock" => SurfaceKind.Concrete, _ => SurfaceKind.Metal };

        static bool Near(float a, float b) => Mathf.Abs(a - b) < .06f;
        static Side SideOf(Room a, Room b)
        {
            if (Near(a.x1 + Gap, b.x0)) return Side.E; if (Near(b.x1 + Gap, a.x0)) return Side.W; if (Near(a.z1 + Gap, b.z0)) return Side.N; if (Near(b.z1 + Gap, a.z0)) return Side.S;
            throw new Exception("Salas não encostam: " + a.name + " / " + b.name);
        }
        static Side Opp(Side s) => (Side)(((int)s + 2) % 4);
        static Vector3 Nrm(Side s) => s switch { Side.N => Vector3.back, Side.S => Vector3.forward, Side.E => Vector3.left, _ => Vector3.right };
        static bool AlongX(Side s) => s == Side.N || s == Side.S;
        /// <summary>Ponto na face interna da parede.</summary>
        public Vector3 On(Room r, Side s, float pos, float up, float off = 0f)
        {
            Vector3 p = s switch { Side.N => new Vector3(pos, r.y + up, r.z1), Side.S => new Vector3(pos, r.y + up, r.z0), Side.E => new Vector3(r.x1, r.y + up, pos), _ => new Vector3(r.x0, r.y + up, pos) }; return p + Nrm(s) * off;
        }
        static Quaternion Face(Side s) => Quaternion.LookRotation(Nrm(s));
        void Cut(Room r, Side s, float pos, float w, float y0, float y1, bool solid = false)
        {
            float b = AlongX(s) ? r.x0 : r.z0; float u0 = pos - w * .5f - b, u1 = pos + w * .5f - b;
            if (u0 < .02f || u1 > r.Len(s) - .02f) problems.Add("abertura fora da parede em " + r.name + " " + s + " " + pos);
            r.walls[(int)s].Add(new Room.Hole { u0 = u0, u1 = u1, v0 = y0 - r.y, v1 = y1 - r.y, solid = solid });
        }

        /// <summary>Passagem aberta entre duas salas vizinhas.</summary>
        public Side Arch(Room a, Room b, float pos, float w, float h, float? baseY = null, string mat = "metal_trim")
        {
            var s = SideOf(a, b); float y = baseY ?? Mathf.Max(a.y, b.y); Cut(a, s, pos, w, y, y + h); Cut(b, Opp(s), pos, w, y, y + h);
            // Forro da passagem no vão entre as paredes.
            var k = sinks[a]; Vector3 c = On(a, s, pos, 0f, -Gap * .5f); c.y = y; bool ax = AlongX(s); Vector3 side = ax ? Vector3.right : Vector3.forward; Vector3 S(float x, float yy, float d) => ax ? new Vector3(x, yy, d) : new Vector3(d, yy, x);
            const float t = .14f; float g = Gap + .1f;
            k.Box(mat, c + side * (w * .5f + t * .5f - .02f) + Vector3.up * h * .5f, S(t, h, g), Quaternion.identity); k.Box(mat, c - side * (w * .5f + t * .5f - .02f) + Vector3.up * h * .5f, S(t, h, g), Quaternion.identity);
            k.Box(mat, c + Vector3.up * (h + t * .5f - .02f), S(w + t * 2f, t, g), Quaternion.identity); k.Box("floor_plate", c + Vector3.down * .06f, S(w + .04f, .12f, Gap + .02f), Quaternion.identity);
            Solid(c + Vector3.down * .25f, S(w, .5f, Gap + .04f), Quaternion.identity, SurfaceKind.Metal, a.go.transform);
            Solid(c + Vector3.up * (h + .25f), S(w, .5f, Gap), Quaternion.identity, SurfaceKind.Metal, a.go.transform);
            return s;
        }

        public Door Door(Room a, Room b, float pos, string flag = "", string msg = "Sem energia", bool faulty = false, bool flip = false, bool oneWay = false, float? baseY = null)
        {
            var s = Arch(a, b, pos, 2.46f, 2.7f, baseY); float y = baseY ?? Mathf.Max(a.y, b.y); Vector3 c = On(a, s, pos, 0f, -Gap * .5f); c.y = y;
            var g = new GameObject("Porta " + a.name + " - " + b.name); g.transform.SetParent(props); g.transform.SetPositionAndRotation(c, Quaternion.LookRotation(flip ? Nrm(s) : -Nrm(s)));
            var fr = Inst("door_frame", g.transform); var d = g.AddComponent<Door>(); var la = Inst("door_leaf", g.transform); la.transform.localPosition = new Vector3(-.55f, 0f, 0f); var lb = Inst("door_leaf", g.transform); lb.transform.localPosition = new Vector3(.55f, 0f, 0f); lb.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (var l in new[] { la, lb }) { l.AddComponent<NavMeshModifier>().ignoreFromBuild = true; Static(l, false); }
            d.leafA = la.transform; d.leafB = lb.transform; d.requiredFlag = flag; d.lockedMessage = msg; d.faulty = faulty; d.oneWay = oneWay; d.id = Id("porta", d.transform.position); var lamp = ModelLib.Find(fr.transform, "Mv_Lamp"); d.lamp = lamp.GetComponent<Renderer>(); Static(lamp.gameObject, false);
            var ob = g.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.center = Vector3.up * 1.2f; ob.size = new Vector3(2.3f, 2.4f, .3f); ob.carving = true; ob.enabled = false; d.obstacle = ob; return d;
        }

        /// <summary>Janela para o oceano (ou para outra sala, quando informada).</summary>
        public void Window(Room a, Side s, float pos, float w, float h, float sill, Room other = null, int bars = -1)
        {
            float y = a.y + sill; Cut(a, s, pos, w, y, y + h, true); if (other != null) Cut(other, Opp(s), pos, w, y, y + h, true);
            var k = sinks[a]; bool ax = AlongX(s); Vector3 c = On(a, s, pos, sill + h * .5f, -Gap * .5f), side = ax ? Vector3.right : Vector3.forward; Vector3 S(float x, float yy, float d) => ax ? new Vector3(x, yy, d) : new Vector3(d, yy, x); float g = Gap + .22f;
            foreach (int e in new[] { -1, 1 }) { k.Box("brass", c + side * e * (w * .5f + .04f), S(.16f, h + .24f, g), Quaternion.identity); k.Box("brass", c + Vector3.up * e * (h * .5f + .04f), S(w + .24f, .16f, g), Quaternion.identity); }
            int nb = bars >= 0 ? bars : Mathf.Max(0, Mathf.RoundToInt(w / 1.9f) - 1); for (int i = 1; i <= nb; i++) k.Box("metal_trim", c + side * (i / (float)(nb + 1) - .5f) * w, S(.13f, h, .22f), Quaternion.identity);
            if (h > 2.4f) k.Box("metal_trim", c, S(w, .11f, .2f), Quaternion.identity);
            k.Quad("glass", c - side * w * .5f - Vector3.up * h * .5f, c + side * w * .5f - Vector3.up * h * .5f, c + side * w * .5f + Vector3.up * h * .5f, c - side * w * .5f + Vector3.up * h * .5f, Nrm(s), Vector2.zero, new Vector2(w / 2f, 0), new Vector2(w / 2f, h / 2f), new Vector2(0, h / 2f), 1, 1, 1, 1);
            Solid(c, S(w, h, .2f), Quaternion.identity, SurfaceKind.Glass, a.go.transform);
        }

        public void FloorHole(Room r, float x0, float z0, float x1, float z1) => r.floor.Add(new Room.Hole { u0 = x0 - r.x0, u1 = x1 - r.x0, v0 = z0 - r.z0, v1 = z1 - r.z0 });
        public void CeilHole(Room r, float x0, float z0, float x1, float z1) => r.ceil.Add(new Room.Hole { u0 = x0 - r.x0, u1 = x1 - r.x0, v0 = z0 - r.z0, v1 = z1 - r.z0 });

        /// <summary>Fosso raso no piso, opcionalmente cheio de água.</summary>
        public WaterVolume Pit(Room r, float x0, float z0, float x1, float z1, float depth, float water = -1f, string mat = "wall_concrete", bool ramp = true)
        {
            FloorHole(r, x0, z0, x1, z1); var s = sinks[r]; float b = r.y - depth; var none = new List<Room.Hole>(); var t = r.go.transform;
            Panel(r, s, new Vector3(x0, b, z0), Vector3.right, Vector3.forward, x1 - x0, z1 - z0, Vector3.up, none, mat, mat, 0f, .8f, .4f, Kind(mat), false, t);
            Panel(r, s, new Vector3(x0, b, z1), Vector3.right, Vector3.up, x1 - x0, depth, Vector3.back, none, mat, mat, 0f, .8f, .3f, Kind(mat), false, t); Panel(r, s, new Vector3(x0, b, z0), Vector3.right, Vector3.up, x1 - x0, depth, Vector3.forward, none, mat, mat, 0f, .8f, .3f, Kind(mat), false, t);
            Panel(r, s, new Vector3(x1, b, z0), Vector3.forward, Vector3.up, z1 - z0, depth, Vector3.left, none, mat, mat, 0f, .8f, .3f, Kind(mat), false, t); Panel(r, s, new Vector3(x0, b, z0), Vector3.forward, Vector3.up, z1 - z0, depth, Vector3.right, none, mat, mat, 0f, .8f, .3f, Kind(mat), false, t);
            foreach (var e in new[] { (new Vector3((x0 + x1) * .5f, r.y, z0), new Vector3(x1 - x0 + .2f, .06f, .16f)), (new Vector3((x0 + x1) * .5f, r.y, z1), new Vector3(x1 - x0 + .2f, .06f, .16f)), (new Vector3(x0, r.y, (z0 + z1) * .5f), new Vector3(.16f, .06f, z1 - z0 + .2f)), (new Vector3(x1, r.y, (z0 + z1) * .5f), new Vector3(.16f, .06f, z1 - z0 + .2f)) }) s.Box("hazard", e.Item1, e.Item2, Quaternion.identity);
            return water > 0f ? Water(x0, z0, x1, z1, b + water, water + .1f) : null;
        }

        public WaterVolume Water(float x0, float z0, float x1, float z1, float top, float depth = .4f)
        {
            var g = new GameObject("Agua") { layer = Layers.Water }; g.transform.SetParent(props); g.transform.position = new Vector3((x0 + x1) * .5f, top - depth * .5f, (z0 + z1) * .5f);
            var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(x1 - x0, depth, z1 - z0);
            var s = new Sink(); float sx = x1 - x0, sz = z1 - z0; int nx = Mathf.CeilToInt(sx / 2f), nz = Mathf.CeilToInt(sz / 2f);
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { Vector3 P(float a, float c) => new Vector3(-sx * .5f + sx * a / nx, depth * .5f, -sz * .5f + sz * c / nz); Vector2 T(Vector3 p) => new Vector2(p.x + g.transform.position.x, p.z + g.transform.position.z) / 3f; Vector3 a0 = P(i, j), a1 = P(i + 1, j), a2 = P(i + 1, j + 1), a3 = P(i, j + 1); s.Quad("agua", a0, a1, a2, a3, Vector3.up, T(a0), T(a1), T(a2), T(a3), 1, 1, 1, 1); }
            var m = s.Mesh("Agua" + ids++); meshes.Add(m); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off;
            r.sharedMaterial = ModelLib.Mat("agua", "Abyssal/RetroWater", mt => { mt.SetTexture("_BaseMap", ModelLib.Tex("Environment/waves")); mt.SetColor("_BaseColor", new Color(.03f, .13f, .14f, .74f)); });
            var w = g.AddComponent<WaterVolume>(); w.surface = r; return w;
        }

        // ================================================================ estruturas
        public void Platform(Room r, float x0, float z0, float x1, float z1, float top, float thick = .22f, string mat = "floor_plate", string edge = "metal_trim")
        {
            var s = sinks[r]; Vector3 c = new Vector3((x0 + x1) * .5f, r.y + top - thick * .5f, (z0 + z1) * .5f), sz = new Vector3(x1 - x0, thick, z1 - z0);
            var none = new List<Room.Hole>(); s.Box(edge, c + Vector3.down * .01f, sz - new Vector3(0f, .02f, 0f), Quaternion.identity, .8f);
            for (float x = x0; x < x1 - .01f; x += 2f) for (float z = z0; z < z1 - .01f; z += 2f) { float a = Mathf.Min(x + 2f, x1), b = Mathf.Min(z + 2f, z1), y = r.y + top + .002f; s.Quad(mat, new Vector3(x, y, z), new Vector3(a, y, z), new Vector3(a, y, b), new Vector3(x, y, b), Vector3.up, new Vector2(x, z) / 2f, new Vector2(a, z) / 2f, new Vector2(a, b) / 2f, new Vector2(x, b) / 2f, .92f, .9f, .95f, .9f); }
            Solid(c, sz, Quaternion.identity, Kind(mat), r.go.transform);
        }
        public void Pillar(Room r, float x, float z, float top, float w = .22f, string mat = "metal_trim") { sinks[r].Box(mat, new Vector3(x, r.y + top * .5f, z), new Vector3(w, top, w), Quaternion.identity); Solid(new Vector3(x, r.y + top * .5f, z), new Vector3(w, top, w), Quaternion.identity, SurfaceKind.Metal, r.go.transform); }
        public void Block(Room r, string mat, Vector3 c, Vector3 size, float yaw = 0f, bool solid = true) { var q = Quaternion.Euler(0f, yaw, 0f); sinks[r].Box(mat, c, size, q); if (solid) Solid(c, size, q, Kind(mat), r.go.transform); }

        /// <summary>Escada reta: (x,z) é o centro do primeiro degrau, yaw a direção de subida.</summary>
        public float Stairs(Room r, float x, float z, float yaw, float w, float y0, float y1, string mat = "floor_plate", bool rails = true)
        {
            var q = Quaternion.Euler(0f, yaw, 0f); Vector3 f = q * Vector3.forward, sd = q * Vector3.right; float rise = y1 - y0; int n = Mathf.Max(2, Mathf.RoundToInt(rise / .19f)); float run = .29f, sh = rise / n; var s = sinks[r]; Vector3 b = new Vector3(x, r.y + y0, z);
            for (int i = 0; i < n; i++) { float top = sh * (i + 1); s.Box(mat, b + f * (run * (i + .5f)) + Vector3.up * (top - .05f), new Vector3(w, .1f, run + .04f), q, 1f); s.Box("dark", b + f * (run * i + .03f) + Vector3.up * (top - sh * .5f - .05f), new Vector3(w - .06f, sh, .04f), q, .7f); }
            float L = run * n, ang = Mathf.Atan2(rise, L) * Mathf.Rad2Deg, len = Mathf.Sqrt(L * L + rise * rise); var rq = q * Quaternion.Euler(-ang, 0f, 0f);
            foreach (int e in new[] { -1, 1 }) s.Box("metal_trim", b + f * L * .5f + Vector3.up * (rise * .5f - .06f) + sd * e * (w * .5f + .04f), new Vector3(.08f, .34f, len + .1f), rq);
            var c = Solid(b + f * L * .5f + Vector3.up * rise * .5f - rq * Vector3.up * .15f + Vector3.up * .03f, new Vector3(w, .3f, len + .12f), rq, SurfaceKind.Metal, r.go.transform); c.name = "Rampa";
            if (rails) foreach (int e in new[] { -1, 1 })
                {
                    Vector3 o = sd * e * (w * .5f + .02f); s.Box("brass", b + f * L * .5f + Vector3.up * (rise * .5f + .98f) + o, new Vector3(.06f, .06f, len), rq); s.Box("metal_trim", b + f * L * .5f + Vector3.up * (rise * .5f + .55f) + o, new Vector3(.035f, .035f, len), rq);
                    for (int i = 0; i <= 3; i++) s.Box("metal_trim", b + f * L * i / 3f + Vector3.up * (rise * i / 3f + .49f) + o, new Vector3(.05f, 1f, .05f), q);
                    Solid(b + f * L * .5f + Vector3.up * (rise * .5f + .6f) + o, new Vector3(.08f, 1.3f, len), rq, SurfaceKind.Metal, r.go.transform, 2);
                }
            return L;
        }
        /// <summary>Guarda-corpo reto entre dois pontos (altura relativa ao piso da sala).</summary>
        public void Rail(Room r, float xa, float za, float xb, float zb, float up)
        {
            Vector3 a = new Vector3(xa, r.y + up, za), b = new Vector3(xb, r.y + up, zb), d = b - a; float L = d.magnitude; var q = Quaternion.LookRotation(d); var s = sinks[r]; int n = Mathf.Max(1, Mathf.RoundToInt(L / 1.5f));
            s.Box("brass", (a + b) * .5f + Vector3.up * 1.02f, new Vector3(.07f, .06f, L), q); s.Box("metal_trim", (a + b) * .5f + Vector3.up * .55f, new Vector3(.035f, .035f, L), q); s.Box("metal_trim", (a + b) * .5f + Vector3.up * .08f, new Vector3(.03f, .14f, L), q);
            for (int i = 0; i <= n; i++) s.Box("metal_trim", Vector3.Lerp(a, b, i / (float)n) + Vector3.up * .51f, new Vector3(.05f, 1.02f, .05f), q); Solid((a + b) * .5f + Vector3.up * .55f, new Vector3(.08f, 1.1f, L), q, SurfaceKind.Metal, r.go.transform, 2);
        }
        public void Pipe(Room r, string mat, float radius, params Vector3[] pts) { var s = sinks[r]; for (int i = 0; i < pts.Length - 1; i++) { s.Tube(mat, pts[i], pts[i + 1], radius); Vector3 d = (pts[i + 1] - pts[i]).normalized; float L = Vector3.Distance(pts[i], pts[i + 1]); for (float t = .4f; t < L; t += 2.6f) s.Tube("brass", pts[i] + d * t, pts[i] + d * (t + .12f), radius * 1.25f); if (i > 0) s.Tube("brass", pts[i] - d * radius, pts[i] + d * radius, radius * 1.3f); } }

        // ================================================================ objetos
        static void Static(GameObject g, bool on) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, on ? StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic : 0); }
        GameObject Inst(string prop, Transform parent)
        {
            var p = ModelLib.Prop(prop); if (p == null) throw new Exception("Objeto inexistente: " + prop); var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.transform.SetParent(parent, false); Static(g, true); return g;
        }
        public Room At(float x, float z, float y = -999f) { Room best = null; foreach (var r in rooms) if (x >= r.x0 && x <= r.x1 && z >= r.z0 && z <= r.z1 && (y < -900f || (y >= r.y - .5f && y < r.y + r.h))) if (best == null || r.y < best.y || y > -900f) best = r; return best; }

        /// <summary>Coloca um objeto no piso da sala em (x,z); up desloca na vertical.</summary>
        public GameObject P(string prop, float x, float z, float yaw = 0f, float up = 0f, float scale = 1f, bool cover = true)
        {
            var r = At(x, z); float y = (r != null ? r.y : 0f) + up; var g = Inst(prop, props); g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); g.transform.localScale = Vector3.one * scale;
            foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Mv_") && t.name != "Mv_Lamp") Static(t.gameObject, false);
            if (g.GetComponent<Collider>() != null)
            {
                var m = g.AddComponent<NavMeshModifier>(); m.overrideArea = true; m.area = 1; var b = g.GetComponent<MeshFilter>().sharedMesh.bounds; float h = b.size.y * scale;
                if (cover && h > .75f && Mathf.Max(b.size.x, b.size.z) * scale > .5f && h < 3.6f) foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) { float e = (Mathf.Abs(d.x) > 0f ? b.extents.x : b.extents.z) * scale + .55f; covers.Add((g.transform.TransformPoint(b.center * 1f) - Vector3.up * (b.center.y * scale) + g.transform.rotation * d * e, h < 1.45f)); }
            }
            return g;
        }
        /// <summary>Objeto preso à parede, voltado para dentro da sala.</summary>
        public GameObject W(Room r, Side s, string prop, float pos, float up, float off = .02f, float yaw = 0f, float scale = 1f)
        {
            var g = Inst(prop, props); g.transform.SetPositionAndRotation(On(r, s, pos, up, off), Face(s) * Quaternion.Euler(0f, yaw, 0f)); g.transform.localScale = Vector3.one * scale; if (g.GetComponent<Collider>() != null) { var m = g.AddComponent<NavMeshModifier>(); m.overrideArea = true; m.area = 1; } return g;
        }
        /// <summary>Objeto pequeno solto: reage a tiros e à levitação.</summary>
        public GameObject Loose(string prop, float x, float z, float up = .05f, float mass = 4f, float yaw = 0f)
        {
            var g = P(prop, x, z, yaw, up, 1f, false); Object.DestroyImmediate(g.GetComponent<NavMeshModifier>()); Static(g, false); if (g.GetComponent<Collider>() == null) { var b = g.AddComponent<BoxCollider>(); var bb = g.GetComponent<MeshFilter>().sharedMesh.bounds; b.center = bb.center; b.size = bb.size; }
            Layers.SetRecursive(g, Layers.Prop); var rb = g.AddComponent<Rigidbody>(); rb.mass = mass; g.AddComponent<PhysicsProp>(); return g;
        }
        public Destructible Breakable(string prop, float x, float z, float yaw = 0f, float up = 0f, GameObject reveal = null, float health = 25f, bool blocks = false)
        {
            var g = P(prop, x, z, yaw, up, 1f, false); return MakeBreakable(g, reveal, health, blocks);
        }
        public Destructible MakeBreakable(GameObject g, GameObject reveal, float health, bool blocks, bool electric = false)
        {
            Static(g, false); var d = g.AddComponent<Destructible>(); d.health = health; d.reveal = reveal; d.electric = electric; d.id = Id("q", g.transform.position); var t = g.GetComponent<SurfaceTag>(); d.debris = t != null ? t.kind : SurfaceKind.Metal;
            if (g.GetComponent<Collider>() == null) { var b = g.AddComponent<BoxCollider>(); var bb = g.GetComponent<MeshFilter>().sharedMesh.bounds; b.center = bb.center; b.size = bb.size; }
            var nm = g.GetComponent<NavMeshModifier>(); if (nm == null) nm = g.AddComponent<NavMeshModifier>(); nm.overrideArea = false; nm.ignoreFromBuild = true; var bb2 = g.GetComponent<MeshFilter>().sharedMesh.bounds; var o = g.AddComponent<NavMeshObstacle>(); o.center = bb2.center; o.size = bb2.size; o.carving = true; return d;
        }

        /// <summary>Barril explosivo; o número é o identificador fixo usado no salvamento.</summary>
        public ExplosiveBarrel Bomb(float x, float z, float up = 0f, float yaw = 0f)
        {
            var g = P("barrel_red", x, z, yaw, up, 1f, false); Static(g, false); var d = g.AddComponent<ExplosiveBarrel>(); d.health = 12f; d.debris = SurfaceKind.Metal; d.id = scene + "_b" + bombs++;
            var nm = g.GetComponent<NavMeshModifier>(); nm.overrideArea = false; nm.ignoreFromBuild = true; var bb = g.GetComponent<MeshFilter>().sharedMesh.bounds; var o = g.AddComponent<NavMeshObstacle>(); o.center = bb.center; o.size = bb.size; o.carving = true; return d;
        }
        public int bombs;

        /// <summary>Placa, pôster ou pichação na parede.</summary>
        public void Sign(Room r, Side s, string tex, float pos, float up, float width)
        {
            var t = ModelLib.Tex("Signs/" + tex); if (t == null) { problems.Add("placa inexistente " + tex); return; } float h = width * t.height / t.width; bool flat = tex.StartsWith("wall_"); Vector3 c = On(r, s, pos, up, flat ? .012f : .035f), side = Vector3.Cross(Nrm(s), Vector3.up) * -1f * width * .5f, u = Vector3.up * h * .5f; var k = sinks[r];
            // Visto de dentro da sala, "side" aponta para a direita da imagem.
            side = Quaternion.LookRotation(-Nrm(s)) * Vector3.right * width * .5f;
            k.Quad(tex, c - side - u, c + side - u, c + side + u, c - side + u, Nrm(s), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), 1, 1, 1, 1);
            if (!flat) k.Box("metal_trim", c - Nrm(s) * .02f, AlongX(s) ? new Vector3(width + .06f, h + .06f, .03f) : new Vector3(.03f, h + .06f, width + .06f), Quaternion.identity, .7f);
        }
        /// <summary>Mancha fixa de cenário no piso.</summary>
        public void Stain(string decal, float x, float z, float size, float up = 0f)
        {
            var r = At(x, z); var k = sinks[r]; Vector3 c = new Vector3(x, r.y + up + .012f, z); var q = Quaternion.Euler(0f, Rnd(0, 360), 0f); Vector3 a = q * Vector3.right * size * .5f, b = q * Vector3.forward * size * .5f; int v = rng.Next(4); Vector2 o = new Vector2(v % 2, v / 2) * .5f;
            k.Quad("decal_" + decal, c - a - b, c + a - b, c + a + b, c - a + b, Vector3.up, o, o + new Vector2(.5f, 0), o + new Vector2(.5f, .5f), o + new Vector2(0, .5f), 1, 1, 1, 1);
        }
        public void WallStain(Room r, Side s, float pos, float up, float size) { var k = sinks[r]; Vector3 c = On(r, s, pos, up, .01f), a = Quaternion.LookRotation(-Nrm(s)) * Vector3.right * size * .5f, b = Vector3.up * size * .5f; int v = rng.Next(4); Vector2 o = new Vector2(v % 2, v / 2) * .5f; k.Quad("decal_blood", c - a - b, c + a - b, c + a + b, c - a + b, Nrm(s), o, o + new Vector2(.5f, 0), o + new Vector2(.5f, .5f), o + new Vector2(0, .5f), 1, 1, 1, 1); }

        // ================================================================ luzes
        static Mesh cone;
        static Mesh Cone()
        {
            if (cone != null) return cone; string p = ModelLib.MeshDir + "/cone_luz.asset"; cone = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (cone != null) return cone;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); const int S = 16;
            for (int i = 0; i <= S; i++) { float a = i / (float)S * Mathf.PI * 2f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v.Add(d * .08f); v.Add(d * .62f + Vector3.down); for (int k = 0; k < 2; k++) { n.Add(d); c.Add(Color.white); uv.Add(new Vector2(i / (float)S, k)); } if (i < S) { int b = i * 2; t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); } }
            cone = new Mesh { name = "cone_luz" }; cone.SetVertices(v); cone.SetNormals(n); cone.SetUVs(0, uv); cone.SetColors(c); cone.SetTriangles(t, 0); cone.RecalculateBounds(); AssetDatabase.CreateAsset(cone, p); return cone;
        }
        public static readonly Color Warm = new Color(1f, .74f, .42f), Cold = new Color(.62f, .9f, 1f), Red = new Color(1f, .13f, .08f), Green = new Color(.4f, 1f, .62f), Teal = new Color(.2f, .8f, .85f), Amber = new Color(1f, .5f, .16f);

        /// <summary>Luminária de teto com facho e sombra. kind: lamp_dome, lamp_tube ou op_lamp.</summary>
        public FlickerLight Lamp(string kind, float x, float z, Color color, float power = 1f, FlickerLight.Mode mode = FlickerLight.Mode.Steady, bool shadow = true, float yaw = 0f, float? height = null, bool beam = true)
        {
            var r = At(x, z); float top = height ?? r.h; var g = Inst(kind, lights); g.name = "Luminaria"; g.transform.SetPositionAndRotation(new Vector3(x, r.y + top, z), Quaternion.Euler(0f, yaw, 0f)); Static(g, false); foreach (var c in g.GetComponentsInChildren<Renderer>()) c.shadowCastingMode = ShadowCastingMode.Off;
            float drop = kind == "lamp_dome" ? .68f : kind == "op_lamp" ? 1.13f : .2f; var lg = new GameObject("Luz"); lg.transform.SetParent(g.transform, false); lg.transform.localPosition = new Vector3(0f, -drop, kind == "op_lamp" ? .3f : 0f); lg.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var l = lg.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = kind == "lamp_tube" ? 165f : 152f; l.innerSpotAngle = 50f; l.range = Mathf.Max(9f, top * 2.6f); l.shadows = shadow ? LightShadows.Hard : LightShadows.None; l.shadowStrength = .92f; l.shadowBias = .06f; l.shadowNormalBias = .3f;
            var f = g.AddComponent<FlickerLight>(); f.mode = mode; f.target = l; f.color = color; f.intensity = 26f * power * Mathf.Pow(top / 3.4f, 1.35f); f.speed = Rnd(.8f, 1.2f); f.bulb = Bulb(g, color);
            if (beam) { var cg = new GameObject("Facho"); cg.transform.SetParent(g.transform, false); cg.transform.localPosition = lg.transform.localPosition; float H = Mathf.Min(top - drop - .1f, 3.4f); cg.transform.localScale = new Vector3(H * .9f, H, H * .9f); cg.AddComponent<MeshFilter>().sharedMesh = Cone(); var cr = cg.AddComponent<MeshRenderer>(); cr.sharedMaterial = Resources.Load<GameAssets>("GameAssets").lightCone; cr.shadowCastingMode = ShadowCastingMode.Off; f.cone = cr; }
            // Luz refletida pelo chão: evita paredes totalmente negras com custo mínimo.
            var bl = new GameObject("Rebatida").AddComponent<Light>(); bl.transform.SetParent(g.transform, false); bl.transform.localPosition = Vector3.down * (top * .62f); bl.type = LightType.Point; bl.range = Mathf.Max(9f, top * 2.4f); bl.color = color; bl.intensity = (mode == FlickerLight.Mode.Steady ? 3.4f : 1.6f) * power * Mathf.Pow(Mathf.Max(1f, top / 3.4f), 1.7f); bl.shadows = LightShadows.None; return f;
        }
        static Renderer Bulb(GameObject g, Color c)
        {
            // Separa o vidro aceso da malha principal para poder piscar.
            var mf = g.GetComponent<MeshFilter>(); var mr = g.GetComponent<MeshRenderer>(); var ms = mr.sharedMaterials; int k = Array.FindIndex(ms, m => m.name.StartsWith("glow_")); if (k < 0) return null;
            string key = mf.sharedMesh.name; Mesh bulb = Part(mf.sharedMesh, key + "_lampada", i => i == k), body = Part(mf.sharedMesh, key + "_corpo", i => i != k); mf.sharedMesh = body; var l = new List<Material>(ms); l.RemoveAt(k); mr.sharedMaterials = l.ToArray();
            var b = new GameObject("Lampada"); b.transform.SetParent(g.transform, false); b.AddComponent<MeshFilter>().sharedMesh = bulb; var br = b.AddComponent<MeshRenderer>(); br.sharedMaterial = ModelLib.Get("glow_warm"); br.shadowCastingMode = ShadowCastingMode.Off; return br;
        }
        static Mesh Part(Mesh m, string name, Func<int, bool> keep)
        {
            string p = ModelLib.MeshDir + "/" + name + ".asset"; var e = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (e != null) return e;
            var n = Object.Instantiate(m); n.name = name; var subs = new List<int[]>(); for (int i = 0; i < m.subMeshCount; i++) if (keep(i)) subs.Add(m.GetTriangles(i)); n.subMeshCount = subs.Count; for (int i = 0; i < subs.Count; i++) n.SetTriangles(subs[i], i); AssetDatabase.CreateAsset(n, p); return n;
        }
        public FlickerLight WallLamp(Room r, Side s, float pos, Color c, float power = 1f, float up = 2.1f, FlickerLight.Mode mode = FlickerLight.Mode.Steady, string kind = "lamp_wall", bool shadow = false)
        {
            var g = Inst(kind, lights); g.name = "Arandela"; g.transform.SetPositionAndRotation(On(r, s, pos, up, .01f), Face(s)); Static(g, false); foreach (var q in g.GetComponentsInChildren<Renderer>()) q.shadowCastingMode = ShadowCastingMode.Off; var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0f, 0f, .42f); l.type = LightType.Point; l.range = 7.5f; l.shadows = shadow ? LightShadows.Hard : LightShadows.None;
            var f = g.AddComponent<FlickerLight>(); f.mode = mode; f.target = l; f.color = c; f.intensity = 5f * power; f.bulb = Bulb(g, c); return f;
        }
        public Light Glow(float x, float y, float z, Color c, float power, float range) { var l = new GameObject("Brilho").AddComponent<Light>(); l.transform.SetParent(lights); l.transform.position = new Vector3(x, y, z); l.type = LightType.Point; l.color = c; l.intensity = power; l.range = range; l.shadows = LightShadows.None; return l; }
        /// <summary>Sinalizador giratório de emergência.</summary>
        public void Beacon(Room r, Side s, float pos, float up, Color c, float power = 1f)
        {
            var g = Inst("lamp_cage", lights); g.name = "Giroflex"; g.transform.SetPositionAndRotation(On(r, s, pos, up, .01f), Face(s)); Static(g, false); var piv = new GameObject("Rotor"); piv.transform.SetParent(g.transform, false); piv.transform.localPosition = new Vector3(0f, 0f, .25f); piv.transform.rotation = Quaternion.identity;
            foreach (float y in new[] { 0f, 180f }) { var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(piv.transform, false); l.transform.localRotation = Quaternion.Euler(8f, y, 0f); l.type = LightType.Spot; l.spotAngle = 72f; l.innerSpotAngle = 30f; l.range = 13f; l.intensity = 22f * power; l.color = c; l.shadows = LightShadows.None; }
            var f = piv.AddComponent<FlickerLight>(); f.mode = FlickerLight.Mode.Rotating; f.color = c; f.intensity = 0f;
        }

        // ================================================================ lógica
        public Vector3 Floor(float x, float z, float up = 0f) { var r = At(x, z); return new Vector3(x, (r != null ? r.y : 0f) + up, z); }
        public Pickup Item(ItemKind k, float x, float z, float up = 0f, string flag = "", int amount = -1, float yaw = float.NaN)
        {
            var ga = Resources.Load<GameAssets>("GameAssets"); var g = (GameObject)PrefabUtility.InstantiatePrefab(ga.items[(int)k].prefab); g.transform.SetParent(actors); g.transform.SetPositionAndRotation(Floor(x, z, up + .01f), Quaternion.Euler(0f, float.IsNaN(yaw) ? Rnd(0, 360) : yaw, 0f)); var p = g.GetComponent<Pickup>(); p.id = Id("i", g.transform.position); p.setFlag = flag; if (amount > 0) p.amount = amount; return p;
        }
        public BoxCollider Trigger(string name, float x0, float z0, float x1, float z1, float y0 = -1f, float y1 = 4f, int layer = 2)
        { var g = new GameObject(name) { layer = layer }; g.transform.SetParent(logic); g.transform.position = new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f); var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(x1 - x0, y1 - y0, z1 - z0); return b; }

        public EncounterZone Zone(string name, string area, float x0, float z0, float x1, float z1, float y0 = -2f, float y1 = 6f) { var b = Trigger("Encontro " + name, x0, z0, x1, z1, y0, y1); b.transform.SetParent(actors); var z = b.gameObject.AddComponent<EncounterZone>(); z.areaName = area; return z; }
        public EncounterZone.Wave Wave(EncounterZone z, int whenRemaining = 1, float timeout = 0f, float delay = .8f) { var w = new EncounterZone.Wave { whenRemaining = whenRemaining, timeout = timeout, delay = delay }; z.waves.Add(w); return w; }
        public Enemy E(EncounterZone z, EncounterZone.Wave w, EnemyKind k, float x, float z2, float yaw = 180f, float up = 0f, bool alert = false, params (float x, float z)[] patrol)
        {
            var ga = Resources.Load<GameAssets>("GameAssets"); var g = (GameObject)PrefabUtility.InstantiatePrefab(ga.enemyPrefabs[(int)k]); g.transform.SetParent(z.transform); g.transform.SetPositionAndRotation(Floor(x, z2, up), Quaternion.Euler(0f, yaw, 0f));
            var e = g.GetComponent<Enemy>(); int n = 0; foreach (var o in z.All) n++; e.id = scene + "_" + z.name.Replace("Encontro ", "") + "_" + n; g.name = e.data.displayName + " " + e.id; e.brain.startAlerted = alert; w.enemies.Add(e);
            if (patrol.Length > 0) { e.brain.patrol = new Transform[patrol.Length]; for (int i = 0; i < patrol.Length; i++) { var t = new GameObject("Ronda").transform; t.SetParent(z.transform); t.position = Floor(patrol[i].x, patrol[i].z, up); e.brain.patrol[i] = t; } }
            return e;
        }
        public void Start(float x, float z, float yaw) { var t = new GameObject("Inicio").transform; t.SetParent(logic); t.SetPositionAndRotation(Floor(x, z, .02f), Quaternion.Euler(0f, yaw, 0f)); Lm.playerStart = t; }
        /// <summary>Cão dormindo no posto.</summary>
        public Enemy Sleep(Enemy e) { e.brain.asleep = true; return e; }
        readonly List<(EncounterZone z, Vector3 p)> entries = new List<(EncounterZone, Vector3)>();
        /// <summary>Por onde o jogador entra na área: ninguém pode estar encarando este ponto.</summary>
        public void Entry(EncounterZone z, float x, float zz, float up = 0f) => entries.Add((z, Floor(x, zz, up)));
        readonly HashSet<string> usedIds = new HashSet<string>();
        /// <summary>Identificador fixo pela posição: acrescentar objetos não invalida salvamentos.</summary>
        string Id(string kind, Vector3 p) { string id = scene + "_" + kind + "_" + Mathf.RoundToInt(p.x * 10f) + "_" + Mathf.RoundToInt(p.y * 10f) + "_" + Mathf.RoundToInt(p.z * 10f); if (!usedIds.Add(id)) problems.Add("identificador repetido " + id); return id; }
        /// <summary>Ninguém encara a entrada, ninguém nasce colado em outro nem ao lado de um ponto de retorno.</summary>
        void Posts()
        {
            Physics.SyncTransforms(); var all = Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None); int seen = 0;
            foreach (var (z, p) in entries) foreach (var e in z.All)
            {
                seen++; if (e.brain.asleep) continue; Vector3 eye = e.HeadPosition, to = p + Vector3.up * 1.3f - eye;
                if (to.magnitude < e.data.sightRange && Vector3.Angle(e.transform.forward, new Vector3(to.x, 0f, to.z)) < e.data.sightAngle * .5f && !Physics.Linecast(eye, p + Vector3.up * 1.3f, Layers.Sight, QueryTriggerInteraction.Ignore)) problems.Add(e.name + " encara a entrada " + p.ToString("0.0"));
            }
            for (int i = 0; i < all.Length; i++) for (int j = i + 1; j < all.Length; j++) if (Vector3.Distance(all[i].transform.position, all[j].transform.position) < 1.2f) problems.Add(all[i].name + " colado em " + all[j].name);
            foreach (var z in Object.FindObjectsByType<EncounterZone>(FindObjectsSortMode.None)) if (z.requiredFlag == "") foreach (var e in z.All) foreach (var c in Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None)) if (c.waitFor != z && Checkpoint.Beside(e.transform.position, c.spawn.position)) problems.Add(e.name + " perto demais do retorno " + c.id);
            Debug.Log("[KIT] postos verificados " + seen + ", inimigos " + all.Length);
        }
        public Checkpoint Save(string id, float x0, float z0, float x1, float z1, float sx, float sz, float yaw, EncounterZone wait = null)
        { var r = At(sx, sz); var b = Trigger("Checkpoint " + id, x0, z0, x1, z1, r.y - 1f, r.y + 3f); var c = b.gameObject.AddComponent<Checkpoint>(); c.id = id; var s = new GameObject("Retorno").transform; s.SetParent(b.transform); s.SetPositionAndRotation(Floor(sx, sz, .02f), Quaternion.Euler(0f, yaw, 0f)); c.spawn = s; c.waitFor = wait; return c; }
        public void Secret(float x0, float z0, float x1, float z1) { var b = Trigger("Segredo", x0, z0, x1, z1, At((x0 + x1) / 2, (z0 + z1) / 2).y - .5f, At((x0 + x1) / 2, (z0 + z1) / 2).y + 2.5f); b.gameObject.AddComponent<SecretArea>().id = Id("s", b.transform.position); Lm.totalSecrets++; }
        public InteractSwitch Switch(GameObject g, string flag, string need, string prompt, string locked, string notice, string sound = "lever_big")
        {
            var s = g.AddComponent<InteractSwitch>(); s.flag = flag; s.requiredFlag = need; s.prompt = prompt; s.lockedPrompt = locked; s.doneNotice = notice; s.sound = sound; var h = ModelLib.Find(g.transform, "Mv_Handle"); s.handle = h; var lamp = ModelLib.Find(g.transform, "Mv_Lamp"); if (lamp != null) { s.lamp = lamp.GetComponent<Renderer>(); Static(lamp.gameObject, false); } if (h != null) Static(h.gameObject, false);
            s.statusLight = Glow(g.transform.position.x + g.transform.forward.x * .5f, g.transform.position.y + 1.6f, g.transform.position.z + g.transform.forward.z * .5f, Amber, 1.6f, 3.5f); return s;
        }
        public FlagReactor React(string flag, GameObject[] on, GameObject[] off, string sound = "", Vector3 pos = default) { var g = new GameObject("Reage a " + flag); g.transform.SetParent(logic); g.transform.position = pos; var f = g.AddComponent<FlagReactor>(); f.flag = flag; f.enableOn = on ?? new GameObject[0]; f.disableOn = off ?? new GameObject[0]; f.sound = sound; return f; }
        public GameObject Loop(string key, float x, float y, float z, float vol = 1f) { var g = new GameObject("Som " + key); g.transform.SetParent(logic); g.transform.position = new Vector3(x, y, z); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1f; var l = g.AddComponent<LoopSound>(); l.key = key; l.volume = vol; return g; }
        public void Bed(string key, float vol = 1f) { var g = Loop(key, 0, 0, 0, vol); g.GetComponent<AudioSource>().spatialBlend = 0f; }
        public HazardEmitter Hazard(HazardEmitter.Kind k, Vector3 pos, Vector3 dir, float rate = 1f, float power = 1f, string loop = "", bool burst = false, float range = 6f)
        {
            var g = new GameObject("Efeito " + k); g.transform.SetParent(logic); g.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > .9f ? Vector3.forward : Vector3.up)); var h = g.AddComponent<HazardEmitter>(); h.kind = k; h.rate = rate; h.power = power; h.burstOnApproach = burst; h.burstRange = range;
            if (loop != "") { var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1f; var l = g.AddComponent<LoopSound>(); l.key = loop; l.volume = .8f; l.enabled = !burst; } return h;
        }
        public void Reverb(Room r, AudioReverbPreset p) { var g = new GameObject("Reverberacao " + r.name); g.transform.SetParent(logic); g.transform.position = r.Center + Vector3.up * 1.5f; var z = g.AddComponent<AudioReverbZone>(); float d = Mathf.Max(r.x1 - r.x0, r.z1 - r.z0) * .5f; z.minDistance = d; z.maxDistance = d + 3f; z.reverbPreset = p; }
        public void Tour(float x, float z, float yaw, string note = "", float up = 0f) { var t = new GameObject("Tour_" + (tour++).ToString("00") + (note != "" ? "_" + note : "")).transform; t.SetParent(logic); t.SetPositionAndRotation(Floor(x, z, up + .02f), Quaternion.Euler(0f, yaw, 0f)); }
        public void Goal(string flag, string text) => Lm.objectives.Add(new LevelManager.Objective { flag = flag, text = text });
        public Transform Spot(string name, Vector3 p) { var t = new GameObject(name).transform; t.SetParent(logic); t.position = p; return t; }

        /// <summary>Fundo do mar visível pelas janelas.</summary>
        bool Inside(float x, float z, float m, float y) { foreach (var r in rooms) if (x > r.x0 - m && x < r.x1 + m && z > r.z0 - m && z < r.z1 + m && r.y + r.h > y) return true; return false; }
        public Transform Ocean(float cx, float cz, float sx, float sz, float y, int seed)
        {
            var o = new GameObject("Oceano").transform; o.SetParent(root); var s = new Sink(); int nx = Mathf.CeilToInt(sx / 3f), nz = Mathf.CeilToInt(sz / 3f); var rg = new System.Random(seed); float q(float a, float b) => a + (float)rg.NextDouble() * (b - a);
            Vector3 P(int i, int j) { float x = cx - sx * .5f + sx * i / nx, z = cz - sz * .5f + sz * j / nz; return new Vector3(x, y + (Mathf.PerlinNoise(x * .07f + seed, z * .07f) - .4f) * 4.5f + (Mathf.PerlinNoise(x * .3f, z * .3f + seed) - .5f) * 1.1f, z); }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { Vector3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); bool under = false; foreach (var r in rooms) if (r.y < y + 3f && a.x < r.x1 && b.x > r.x0 && a.z < r.z1 && d.z > r.z0) under = true; if (under) continue; Vector3 n = Vector3.Cross(d - a, b - a).normalized; s.Quad("rock", a, b, c, d, n, new Vector2(a.x, a.z) / 4f, new Vector2(b.x, b.z) / 4f, new Vector2(c.x, c.z) / 4f, new Vector2(d.x, d.z) / 4f, .8f, .85f, .75f, .8f); }
            var m = s.Mesh("Fundo" + seed); meshes.Add(m); var g = new GameObject("Leito"); g.transform.SetParent(o); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = ModelLib.Get("rock");
            string[] kinds = { "rock_a", "rock_b", "coral", "coral", "rock_a", "vent_smoker" }; int count = Mathf.RoundToInt(sx * sz / 55f);
            for (int i = 0; i < count; i++)
            {
                float x = q(cx - sx * .5f, cx + sx * .5f), z = q(cz - sz * .5f, cz + sz * .5f); if (Inside(x, z, 2.8f, y)) continue; string k = kinds[rg.Next(kinds.Length)]; float yy = y + (Mathf.PerlinNoise(x * .07f + seed, z * .07f) - .4f) * 4.5f; var p = Inst(k, o); foreach (var c in p.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                p.transform.SetPositionAndRotation(new Vector3(x, yy - .2f, z), Quaternion.Euler(0f, q(0, 360), 0f)); p.transform.localScale = Vector3.one * q(.9f, k == "coral" ? 2.2f : 2.6f);
                if (k == "coral" && rg.NextDouble() < .3) { var l = Glow(x, yy + 1.4f, z, Teal, 3f, 7f); l.transform.SetParent(o); } if (k == "vent_smoker") { var l = Glow(x, yy + 3.6f, z, Amber, 4f, 8f); l.transform.SetParent(o); }
            }
            return o;
        }
        public OceanCreature Creature(string model, Vector3 from, Vector3 to, float dur, float scale, float pause = 14f)
        {
            var g = Inst(model, root); g.transform.position = from; g.transform.localScale = Vector3.one * scale; Static(g, false); var c = g.AddComponent<OceanCreature>(); c.from = from; c.to = to; c.duration = dur; c.pause = pause; var l = new List<Transform>(); foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Mv_S") && t.name != "Mv_S0") l.Add(t); c.segments = l.ToArray(); if (model == "angler") c.call = "metal_groan";
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; var lg = new GameObject("Biolum").AddComponent<Light>(); lg.transform.SetParent(g.transform, false); lg.transform.localPosition = new Vector3(0f, model == "angler" ? 2.6f : -3.5f, 4f); lg.type = LightType.Point; lg.color = Teal; lg.intensity = 9f; lg.range = 16f * scale; lg.shadows = LightShadows.None; return c;
        }

        // ================================================================ acabamento
        void BuildRoom(Room r)
        {
            var s = sinks[r]; var t = r.go.transform; float lx = r.x1 - r.x0, lz = r.z1 - r.z0; var st = r.st; string fl = st.floor + (st.wet ? "+wet" : "");
            if (!r.noFloor) Panel(r, s, new Vector3(r.x0, r.y, r.z0), Vector3.right, Vector3.forward, lx, lz, Vector3.up, r.floor, fl, fl, 0f, st.shade, .5f, Kind(st.floor), false, t);
            if (!r.noCeil) Panel(r, s, new Vector3(r.x0, r.y + r.h, r.z0), Vector3.right, Vector3.forward, lx, lz, Vector3.down, r.ceil, st.ceil, st.ceil, 0f, st.shade * .85f, .3f, SurfaceKind.Metal, false, t);
            for (int i = 0; i < 4; i++)
            {
                var sd = (Side)i; if (r.noWall[i]) continue; bool ax = AlongX(sd); Vector3 o = sd switch { Side.N => new Vector3(r.x0, r.y, r.z1), Side.S => new Vector3(r.x0, r.y, r.z0), Side.E => new Vector3(r.x1, r.y, r.z0), _ => new Vector3(r.x0, r.y, r.z0) };
                Panel(r, s, o, ax ? Vector3.right : Vector3.forward, Vector3.up, r.Len(sd), r.h, Nrm(sd), r.walls[i], st.low, st.wall, st.wall == "wall_deco" ? 0f : st.split, st.shade, Gap * .5f, Kind(st.wall), true, t); Dress(r, s, sd, st);
            }
            // Vigas do teto no menor vão.
            if (!r.noCeil && st.ribs > 0f) { bool alongX = lx >= lz; float L = alongX ? lx : lz; int n = Mathf.Max(1, Mathf.RoundToInt(L / st.ribs)); for (int i = 0; i <= n; i++) { float p = Mathf.Clamp(L * i / n, .12f, L - .12f); Vector3 c = alongX ? new Vector3(r.x0 + p, r.y + r.h - .11f, r.Center.z) : new Vector3(r.Center.x, r.y + r.h - .11f, r.z0 + p); bool over = false; foreach (var h in r.ceil) { float a = alongX ? h.u0 : h.v0, b = alongX ? h.u1 : h.v1; if (p > a - .1f && p < b + .1f) over = true; } if (over) continue; s.Box(st.trim, c, alongX ? new Vector3(.2f, .22f, lz) : new Vector3(lx, .22f, .2f), Quaternion.identity, .75f); } }
            var mesh = s.Mesh(r.name); meshes.Add(mesh); r.go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = r.go.AddComponent<MeshRenderer>(); var ms = new Material[s.mat.Count]; for (int i = 0; i < ms.Length; i++) { string m = s.mat[i]; ms[i] = m.StartsWith("decal_") ? ModelLib.Decal(m.Substring(6)) : m.EndsWith("+wet") ? ModelLib.Get(m.Substring(0, m.Length - 4), false, true) : ModelLib.Get(m); }
            mr.sharedMaterials = ms; mr.shadowCastingMode = ShadowCastingMode.TwoSided; mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; GameObjectUtility.SetStaticEditorFlags(r.go, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
        }
        /// <summary>Rodapé, friso, cornija e nervuras, interrompidos nas aberturas.</summary>
        void Dress(Room r, Sink s, Side sd, Style st)
        {
            bool ax = AlongX(sd); float L = r.Len(sd), b = ax ? r.x0 : r.z0; var hs = r.walls[(int)sd]; Vector3 S(float x, float y, float d) => ax ? new Vector3(x, y, d) : new Vector3(d, y, x);
            void Strip(string mat, float v0, float v1, float depth)
            {
                var cuts = new List<(float a, float b)>(); foreach (var h in hs) if (h.v0 < v1 && h.v1 > v0) cuts.Add((h.u0 - .12f, h.u1 + .12f)); cuts.Sort((p, q) => p.a.CompareTo(q.a)); float u = 0f;
                void Put(float a, float e) { if (e - a < .1f) return; s.Box(mat, On(r, sd, b + (a + e) * .5f, (v0 + v1) * .5f, depth * .5f), S(e - a, v1 - v0, depth), Quaternion.identity, .8f * st.shade); }
                foreach (var c in cuts) { Put(u, c.a); u = Mathf.Max(u, c.b); } Put(u, L);
            }
            Strip(st.trim, 0f, .16f, .05f); Strip(st.trim, r.h - .2f, r.h - .02f, .09f); if (st.wall != "wall_deco") Strip("brass", st.split - .03f, st.split + .03f, .035f);
            if (st.ribs <= 0f) return; int n = Mathf.Max(1, Mathf.RoundToInt(L / st.ribs));
            for (int i = 0; i <= n; i++) { float p = Mathf.Clamp(L * i / n, .09f, L - .09f); bool hit = false; foreach (var h in hs) if (p > h.u0 - .28f && p < h.u1 + .28f) hit = true; if (!hit) s.Box(st.trim, On(r, sd, b + p, r.h * .5f, .06f), S(.18f, r.h, .12f), Quaternion.identity, .8f * st.shade); }
            if (!st.pipes) return; float[] hsY = { r.h - .42f, r.h - .62f }; bool free = true; foreach (var h in hs) if (h.v1 > r.h - .75f) free = false; if (!free || ((int)sd + r.name.Length) % 2 == 0) return;
            for (int k = 0; k < 2; k++) { Vector3 a = On(r, sd, b + .05f, hsY[k], .15f + k * .03f), e = On(r, sd, b + L - .05f, hsY[k], .15f + k * .03f); s.Tube(k == 0 ? "wall_rust" : "metal_trim", a, e, k == 0 ? .075f : .05f, 6); Vector3 d = (e - a).normalized; for (float x = 1.2f; x < L; x += 2.8f) s.Tube("brass", a + d * x, a + d * (x + .1f), k == 0 ? .095f : .065f, 6); }
        }

        /// <summary>Gera malhas, navegação, coberturas e oclusão; salva a cena e devolve os problemas.</summary>
        public List<string> Finish(bool nav = true, bool occlusion = true)
        {
            string dir = "Assets/Art/Models/Levels"; Directory.CreateDirectory(dir); Directory.CreateDirectory("Assets/Scenes"); foreach (var r in rooms) BuildRoom(r);
            string mp = dir + "/" + scene + ".asset"; AssetDatabase.DeleteAsset(mp); for (int i = 0; i < meshes.Count; i++) if (i == 0) AssetDatabase.CreateAsset(meshes[i], mp); else AssetDatabase.AddObjectToAsset(meshes[i], mp);
            if (nav)
            {
                var sf = new GameObject("Navegacao").AddComponent<NavMeshSurface>(); sf.transform.SetParent(root); sf.collectObjects = CollectObjects.All; sf.useGeometry = NavMeshCollectGeometry.PhysicsColliders; sf.layerMask = 1 << 0; Physics.SyncTransforms(); sf.BuildNavMesh(); string np = dir + "/" + scene + "_Nav.asset"; AssetDatabase.DeleteAsset(np); if (sf.navMeshData == null) problems.Add("NavMesh vazio"); else AssetDatabase.CreateAsset(sf.navMeshData, np);
                Validate(); Clearance(); Posts(); Covers();
            }
            string sp = "Assets/Scenes/" + scene + ".unity"; EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), sp);
            if (occlusion) { StaticOcclusionCulling.smallestOccluder = 2.5f; StaticOcclusionCulling.smallestHole = .3f; StaticOcclusionCulling.backfaceThreshold = 100f; if (!StaticOcclusionCulling.Compute()) problems.Add("oclusão falhou"); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), sp); }
            AssetDatabase.SaveAssets(); int en = Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Debug.Log("[KIT] " + scene + ": salas " + rooms.Count + ", inimigos " + en + ", luzes " + Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length + ", renderizadores " + Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length + ", oclusão " + (File.Exists("Assets/Scenes/" + scene + "/OcclusionCullingData.asset") ? new FileInfo("Assets/Scenes/" + scene + "/OcclusionCullingData.asset").Length / 1024 : 0) + " KB, problemas " + problems.Count);
            foreach (var p in problems) Debug.Log("[KIT] ! " + p); return problems;
        }
        /// <summary>Nada sólido (escada, corrimão, móvel) pode ficar logo à frente de uma porta, em nenhum dos dois lados.</summary>
        void Clearance()
        {
            Physics.SyncTransforms(); int n = 0;
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
                foreach (int side in new[] { -1, 1 })
                {
                    n++; var t = d.transform; Vector3 c = t.position + t.forward * side * 1.1f + Vector3.up * 1.15f; var found = new HashSet<string>();
                    foreach (var h in Physics.OverlapBox(c, new Vector3(.95f, .85f, .6f), t.rotation, ~0, QueryTriggerInteraction.Ignore))
                        if (!h.transform.IsChildOf(t) && h.attachedRigidbody == null && h.GetComponentInParent<Enemy>() == null) found.Add(h.name + " " + h.bounds.center.ToString("0.0"));
                    if (found.Count > 0) problems.Add("porta obstruída: " + d.name + " em " + t.position.ToString("0.0") + " por " + string.Join(", ", found));
                }
            Debug.Log("[KIT] frentes de porta verificadas " + n);
        }
        void Covers()
        {
            var par = new GameObject("Coberturas").transform; par.SetParent(actors); int n = 0;
            foreach (var c in covers) { if (!NavMesh.SamplePosition(c.p, out var h, .45f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - c.p.y) > .4f) continue; var g = new GameObject("Cobertura"); g.transform.SetParent(par); g.transform.position = h.position; g.AddComponent<CoverPoint>().low = c.low; n++; }
            Debug.Log("[KIT] coberturas " + n);
        }
        NavMeshDataInstance crouch; bool crouchReady; int crouchType;
        /// <summary>Segredos ficam atrás de grades, tábuas e dutos: testa com o jogador agachado e os obstáculos quebrados.</summary>
        void Secrets(Vector3 start, SecretArea z)
        {
            if (!crouchReady)
            {
                crouchReady = true; var set = NavMesh.CreateSettings(); set.agentRadius = .33f; set.agentHeight = 1.1f; set.agentClimb = .35f; set.agentSlope = 45f; set.overrideVoxelSize = true; set.voxelSize = .1f; crouchType = set.agentTypeID;
                var src = new List<NavMeshBuildSource>(); var marks = new List<NavMeshBuildMarkup>(); foreach (var d in Object.FindObjectsByType<Destructible>(FindObjectsSortMode.None)) marks.Add(new NavMeshBuildMarkup { root = d.transform, ignoreFromBuild = true }); foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) { marks.Add(new NavMeshBuildMarkup { root = d.leafA, ignoreFromBuild = true }); marks.Add(new NavMeshBuildMarkup { root = d.leafB, ignoreFromBuild = true }); }
                foreach (var o in Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None)) o.enabled = false;
                NavMeshBuilder.CollectSources(null, 1 << 0, NavMeshCollectGeometry.PhysicsColliders, 0, marks, src); var b = new Bounds(start, Vector3.one * 400f); crouch = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(set, src, b, Vector3.zero, Quaternion.identity));
                foreach (var o in Object.FindObjectsByType<NavMeshObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None)) o.enabled = o.GetComponent<Door>() == null;
            }
            var f = new NavMeshQueryFilter { agentTypeID = crouchType, areaMask = NavMesh.AllAreas }; var path = new NavMeshPath(); Vector3 p = z.transform.position + Vector3.down * .9f;
            if (!NavMesh.SamplePosition(start, out var a, 1.5f, f) || !NavMesh.SamplePosition(p, out var h, 2f, f) || !NavMesh.CalculatePath(a.position, h.position, f, path) || path.status != NavMeshPathStatus.PathComplete) problems.Add("segredo bloqueado em " + p); else Debug.Log("[KIT] segredo acessível " + p);
        }
        /// <summary>Verifica se tudo o que importa está sobre a navegação e pode ser alcançado do início.</summary>
        void Validate()
        {
            if (Lm.playerStart == null) { problems.Add("sem início"); return; }
            var path = new NavMeshPath(); if (!NavMesh.SamplePosition(Lm.playerStart.position, out var s, 1f, NavMesh.AllAreas)) { problems.Add("início fora da navegação"); return; }
            void Check(string n, Vector3 p, float tol) { if (!NavMesh.SamplePosition(p, out var h, tol, NavMesh.AllAreas)) { problems.Add(n + " fora da navegação em " + p); return; } if (!NavMesh.CalculatePath(s.position, h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) problems.Add(n + " inalcançável em " + p); }
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { Check(e.name, e.transform.position, .5f); if (e.brain.patrol != null) foreach (var p in e.brain.patrol) Check("ronda " + e.name, p.position, .8f); }
            foreach (var i in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { bool sec = false; foreach (var z in Object.FindObjectsByType<SecretArea>(FindObjectsSortMode.None)) if (z.GetComponent<Collider>().bounds.Contains(i.transform.position + Vector3.up * .3f)) sec = true; if (!sec) Check(i.name + " " + i.id, i.transform.position, 1.6f); } foreach (var i in Object.FindObjectsByType<InteractSwitch>(FindObjectsSortMode.None)) Check("chave " + i.flag, i.transform.position + i.transform.forward * .9f, 1.2f);
            foreach (var c in Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None)) Check("checkpoint " + c.id, c.spawn.position, .6f); foreach (var z in Object.FindObjectsByType<SecretArea>(FindObjectsSortMode.None)) Secrets(s.position, z);
            if (crouchReady) { crouch.Remove(); NavMesh.RemoveSettings(crouchType); }
            foreach (Transform t in logic) if (t.name.StartsWith("Tour_")) Check(t.name, t.position, .8f);
        }
    }
}
