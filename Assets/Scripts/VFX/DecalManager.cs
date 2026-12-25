using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Manchas persistentes em anel: ao atingir o limite, a mais antiga é reaproveitada.</summary>
    public class DecalManager : MonoBehaviour
    {
        class Decal { public Transform t; public MeshRenderer r; public float grow, size, target; }
        static DecalManager I;
        readonly List<Decal> ring = new List<Decal>();
        readonly List<Decal> growing = new List<Decal>();
        int next;
        Mesh[] quads;

        void Awake()
        {
            I = this;
            quads = new Mesh[4];
            for (int i = 0; i < 4; i++)
            {
                float u = (i % 2) * 0.5f, v = (i / 2) * 0.5f;
                var m = new Mesh { name = "Decal" + i };
                m.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) };
                m.uv = new[] { new Vector2(u, v), new Vector2(u + .5f, v), new Vector2(u + .5f, v + .5f), new Vector2(u, v + .5f) };
                m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                m.RecalculateBounds();
                quads[i] = m;
            }
        }

        Decal Next()
        {
            int cap = GraphicsController.MaxDecals;
            if (ring.Count < cap)
            {
                var go = new GameObject("Mancha");
                go.transform.SetParent(transform);
                go.AddComponent<MeshFilter>();
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var d = new Decal { t = go.transform, r = r };
                ring.Add(d);
                return d;
            }
            next = (next + 1) % ring.Count;
            growing.Remove(ring[next]);
            return ring[next];
        }

        static void Place(Material mat, Vector3 pos, Vector3 normal, float size, float growTime = 0f, float stretch = 1f, Vector3 up = default)
        {
            if (I == null) return;
            var d = I.Next();
            if (up == default || Mathf.Abs(Vector3.Dot(up.normalized, normal)) > 0.98f) up = Quaternion.AngleAxis(Random.Range(0f, 360f), normal) * (Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up);
            // Um deslocamento mínimo e variável evita z-fighting entre manchas sobrepostas.
            d.t.SetPositionAndRotation(pos + normal * Random.Range(0.006f, 0.014f), Quaternion.LookRotation(-normal, up));
            d.r.GetComponent<MeshFilter>().sharedMesh = I.quads[Random.Range(0, 4)];
            d.r.sharedMaterial = mat;
            d.size = growTime > 0f ? size * 0.15f : size; d.target = size; d.grow = growTime > 0f ? size * 0.85f / growTime : 0f;
            d.t.localScale = new Vector3(d.size, d.size * stretch, 1f);
            if (d.grow > 0f) I.growing.Add(d);
        }

        void Update()
        {
            for (int i = growing.Count - 1; i >= 0; i--)
            {
                var d = growing[i];
                d.size = Mathf.Min(d.target, d.size + d.grow * Time.deltaTime);
                d.t.localScale = new Vector3(d.size, d.size, 1f);
                if (d.size >= d.target) growing.RemoveAt(i);
            }
        }

        public static void Bullet(RaycastHit hit, float size = 0.11f) => Place(GameAssets.I.decalBullet, hit.point, hit.normal, size);
        public static void Scorch(Vector3 pos, Vector3 normal, float size) => Place(GameAssets.I.decalScorch, pos, normal, size);
        public static void Frost(Vector3 pos, Vector3 normal, float size) => Place(GameAssets.I.decalFrost, pos, normal, size, 0.25f);

        /// <summary>Projeta respingos nas superfícies atrás do alvo, na direção do disparo.</summary>
        public static void BloodSpray(Vector3 pos, Vector3 dir, int rays, float maxDist = 5f)
        {
            float gore = GameSettings.I.gore;
            if (gore <= 0f) return;
            rays = Mathf.Max(1, Mathf.RoundToInt(rays * gore));
            for (int i = 0; i < rays; i++)
            {
                Vector3 d = MathUtil.ConeDirection(dir, 28f);
                if (Random.value < 0.3f) d = (d + Vector3.down * 0.9f).normalized;
                if (Physics.Raycast(pos, d, out var h, maxDist, Layers.World, QueryTriggerInteraction.Ignore))
                    Place(GameAssets.I.decalBlood, h.point, h.normal, Mathf.Lerp(0.9f, 0.35f, h.distance / maxDist) * Random.Range(0.6f, 1.35f), 0f, Mathf.Abs(h.normal.y) < 0.5f ? Random.Range(1f, 1.5f) : 1f, d);
            }
            if (Physics.Raycast(pos, Vector3.down, out var g, 3f, Layers.World, QueryTriggerInteraction.Ignore) && Random.value < 0.6f)
                Place(GameAssets.I.decalBlood, g.point, g.normal, Random.Range(0.3f, 0.7f));
        }

        public static void BloodPool(Vector3 pos, float size)
        {
            if (GameSettings.I.gore <= 0f) return;
            if (Physics.Raycast(pos + Vector3.up * 0.4f, Vector3.down, out var g, 3f, Layers.World, QueryTriggerInteraction.Ignore))
                Place(GameAssets.I.decalPool, g.point, g.normal, size, 5f);
        }
    }
}
