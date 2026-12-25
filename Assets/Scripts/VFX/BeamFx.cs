using UnityEngine;

namespace Abyssal
{
    /// <summary>Linhas temporárias: traçantes de bala e raios elétricos segmentados.</summary>
    public class BeamFx : MonoBehaviour
    {
        class Beam { public LineRenderer lr; public float end, dur, width, jitter; public Vector3 a, b; public Transform follow; public Color color; public float nextJitter; public bool vm; }
        static BeamFx I;
        readonly Beam[] beams = new Beam[28];
        readonly Vector3[] pts = new Vector3[16];

        void Awake()
        {
            I = this;
            for (int i = 0; i < beams.Length; i++)
            {
                var go = new GameObject("Raio" + i); go.transform.SetParent(transform);
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = GameAssets.I.beam; lr.useWorldSpace = true; lr.textureMode = LineTextureMode.Stretch;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false; lr.enabled = false;
                beams[i] = new Beam { lr = lr };
            }
        }

        static Beam Next()
        {
            Beam best = I.beams[0];
            foreach (var b in I.beams) { if (!b.lr.enabled) return b; if (b.end < best.end) best = b; }
            return best;
        }

        static void Start(Vector3 a, Vector3 b, Color c, float width, float dur, float jitter, Transform follow)
        {
            if (I == null) return;
            var x = Next();
            x.a = a; x.b = b; x.color = c; x.width = width; x.dur = dur; x.end = Time.time + dur; x.jitter = jitter; x.follow = follow; x.nextJitter = 0f;
            x.lr.enabled = true;
            I.Shape(x);
        }

        public static void Tracer(Vector3 a, Vector3 b, Color c) => Start(a, b, c, 0.018f, 0.05f, 0f, null);
        public static void Lightning(Vector3 a, Vector3 b, Color c, float width = 0.06f, float dur = 0.22f, Transform follow = null)
        {
            Start(a, b, c, width, dur, 0.09f, follow);
            Start(a, b, Color.Lerp(c, Color.white, 0.7f), width * 0.4f, dur * 0.8f, 0.05f, follow);
        }

        void Shape(Beam b)
        {
            if (b.jitter <= 0f) { b.lr.positionCount = 2; b.lr.SetPosition(0, b.a); b.lr.SetPosition(1, b.b); return; }
            Vector3 d = b.b - b.a; float len = d.magnitude;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.45f) + 2, 4, pts.Length);
            Vector3 side = Vector3.Cross(d.normalized, Mathf.Abs(d.normalized.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 up = Vector3.Cross(side, d.normalized);
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                float amp = Mathf.Sin(t * Mathf.PI) * b.jitter * Mathf.Min(len, 6f);
                pts[i] = b.a + d * t + (side * Random.Range(-1f, 1f) + up * Random.Range(-1f, 1f)) * amp;
            }
            b.lr.positionCount = n;
            for (int i = 0; i < n; i++) b.lr.SetPosition(i, pts[i]);
        }

        void Update()
        {
            foreach (var b in beams)
            {
                if (!b.lr.enabled) continue;
                float k = (b.end - Time.time) / b.dur;
                if (k <= 0f) { b.lr.enabled = false; continue; }
                if (b.follow != null) b.a = b.follow.position;
                if (b.jitter > 0f && Time.time > b.nextJitter) { b.nextJitter = Time.time + 0.035f; Shape(b); }
                Color c = b.color; c.a *= k;
                b.lr.startColor = b.lr.endColor = c;
                b.lr.startWidth = b.lr.endWidth = b.width * (0.4f + 0.6f * k);
            }
        }
    }
}
