using UnityEngine;

namespace Abyssal
{
    /// <summary>Luz do cenário: estável, com mau contato ou de emergência. Emissivo acompanha a intensidade.</summary>
    public class FlickerLight : MonoBehaviour
    {
        public enum Mode { Steady, Faulty, Emergency, Rotating }
        public Mode mode;
        public Light target;
        public Renderer bulb, cone;
        public Color color = Color.white;
        public float intensity = 3f, speed = 1f;
        float seed, level = 1f, nextBuzz; MaterialPropertyBlock mpb;
        static readonly int Emis = Shader.PropertyToID("_EmissionColor"), Col = Shader.PropertyToID("_Color");

        void Awake() { seed = Random.value * 50f; mpb = new MaterialPropertyBlock(); Apply(1f); }

        void Update()
        {
            if (mode == Mode.Steady) return;
            float t = Time.time * speed + seed, k;
            switch (mode)
            {
                case Mode.Faulty:
                    float n = Mathf.PerlinNoise(t * 0.7f, seed);
                    k = n > 0.42f ? 1f : Mathf.PerlinNoise(t * 17f, seed) > 0.5f ? 0.85f : 0.05f;
                    if (level < 0.3f && k > 0.7f && Time.time > nextBuzz) { nextBuzz = Time.time + 1.5f; AudioManager.Play("light_buzz", transform.position, 0.5f); }
                    break;
                case Mode.Emergency: k = 0.12f + 0.88f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.4f)), 1.5f); break;
                default: transform.Rotate(0f, 170f * speed * Time.deltaTime, 0f, Space.World); return;
            }
            level = Mathf.MoveTowards(level, k, Time.deltaTime * 16f);
            Apply(level);
        }

        void Apply(float k)
        {
            if (target != null) { target.color = color; target.intensity = intensity * k; }
            if (bulb != null) { mpb.Clear(); mpb.SetColor(Emis, color * (2.2f * k)); bulb.SetPropertyBlock(mpb); }
            if (cone != null) { mpb.Clear(); mpb.SetColor(Col, new Color(color.r, color.g, color.b, 0.13f * k)); cone.SetPropertyBlock(mpb); }
        }
    }
}
