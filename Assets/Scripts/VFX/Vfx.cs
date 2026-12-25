using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Efeitos de partículas. Há um único ParticleSystem por tipo, alimentado por Emit():
    /// sem instanciar objetos por disparo e com limite global de partículas.
    /// </summary>
    public class Vfx : MonoBehaviour
    {
        static Vfx I;
        ParticleSystem blood, bloodMist, spark, dust, smoke, ice, frost, water, glow, chunk, ember;
        Light[] flashes; float[] flashEnd, flashPower, flashDur; int flashNext;

        void Awake()
        {
            I = this;
            var a = GameAssets.I;
            // coluna do atlas 4x4 de partículas: 0 disco, 1 fumaça, 2 estilhaço, 3 gota
            blood = Make("Sangue", a.particleLit, 700, 14f, 3, 0.35f, false);
            bloodMist = Make("Nevoa de sangue", a.particleLit, 120, 1.2f, 1, 2.5f, true);
            spark = Make("Faisca", a.particleGlow, 500, 13f, 0, 0.4f, false, 0.045f);
            dust = Make("Poeira", a.particleLit, 200, 0.5f, 1, 2.2f, true);
            smoke = Make("Fumaca", a.particleLit, 160, -0.5f, 1, 1.6f, true);
            ice = Make("Gelo", a.particleGlow, 300, 11f, 2, 0.6f, false);
            frost = Make("Vapor", a.particleLit, 260, -0.12f, 1, 1.8f, true);
            water = Make("Agua", a.particleLit, 400, 12f, 3, 0.3f, false);
            glow = Make("Brilho", a.particleGlow, 400, -0.6f, 0, 1.2f, true);
            chunk = Make("Carne", a.particleLit, 240, 15f, 2, 0.4f, false);
            ember = Make("Brasa", a.particleGlow, 200, -0.8f, 0, 1.0f, true);
            flashes = new Light[6]; flashEnd = new float[6]; flashPower = new float[6]; flashDur = new float[6];
            for (int i = 0; i < flashes.Length; i++)
            {
                var g = new GameObject("Clarao" + i); g.transform.SetParent(transform);
                flashes[i] = g.AddComponent<Light>(); flashes[i].type = LightType.Point; flashes[i].enabled = false; flashes[i].shadows = LightShadows.None;
            }
        }

        ParticleSystem Make(string n, Material mat, int max, float gravity, int tile, float drag, bool soft, float stretch = 0f)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform);
            go.SetActive(false);
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.playOnAwake = true; m.loop = true; m.maxParticles = Mathf.RoundToInt(max * GraphicsController.ParticleScale);
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity / 9.81f;
            m.startSpeed = 0f; m.startLifetime = 1f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.drag = drag; lim.limit = 100f; lim.multiplyDragByParticleSize = false;
            var ts = ps.textureSheetAnimation; ts.enabled = true; ts.numTilesX = 4; ts.numTilesY = 4;
            ts.animation = ParticleSystemAnimationType.SingleRow; ts.rowMode = ParticleSystemAnimationRowMode.Custom; ts.rowIndex = tile;
            ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f); ts.frameOverTime = 0f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                soft ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) } : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (soft) { var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.5f)); }
            else if (tile != 1) { var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.35f)); }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            if (stretch > 0f) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = stretch; r.lengthScale = 1.2f; }
            go.SetActive(true);
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color c, float spin = 180f)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c,
                rotation = Random.Range(0f, 360f), angularVelocity = Random.Range(-spin, spin), applyShapeToPosition = false
            };
            ps.Emit(p, 1);
        }

        static Color Vary(Color c, float v) { float k = Random.Range(1f - v, 1f + v); return new Color(c.r * k, c.g * k, c.b * k, c.a); }
        static readonly Color BloodColor = new Color(0.62f, 0.02f, 0.025f);
        static int N(float n) => Mathf.Max(1, Mathf.RoundToInt(n * GraphicsController.ParticleScale));

        /// <summary>Jato de sangue direcional: um cone de saída e um respingo menor de volta ao atirador.</summary>
        public static void Blood(Vector3 pos, Vector3 dir, float amount)
        {
            if (I == null || GameSettings.I.gore <= 0f) return;
            amount *= GameSettings.I.gore;
            for (int i = 0, n = N(12 * amount); i < n; i++)
                Emit(I.blood, pos, MathUtil.ConeDirection(dir, 26f) * Random.Range(2f, 8.5f) + Vector3.up * Random.Range(0f, 2.2f), Random.Range(0.035f, 0.12f), Random.Range(0.35f, 0.9f), Vary(BloodColor, 0.35f));
            for (int i = 0, n = N(5 * amount); i < n; i++)
                Emit(I.blood, pos, MathUtil.ConeDirection(-dir, 42f) * Random.Range(1f, 3.4f) + Vector3.up, Random.Range(0.03f, 0.08f), Random.Range(0.3f, 0.6f), Vary(BloodColor, 0.3f));
            for (int i = 0, n = N(2.5f * amount); i < n; i++)
                Emit(I.bloodMist, pos, MathUtil.ConeDirection(dir, 30f) * Random.Range(0.5f, 2.2f), Random.Range(0.3f, 0.75f), Random.Range(0.25f, 0.55f), new Color(0.45f, 0.02f, 0.02f, 0.65f), 60f);
        }

        public static void Chunks(Vector3 pos, Vector3 dir, int count, float power)
        {
            if (I == null || GameSettings.I.gore <= 0f) return;
            for (int i = 0, n = N(count); i < n; i++)
                Emit(I.chunk, pos + Random.insideUnitSphere * 0.1f, (dir * 0.6f + Random.insideUnitSphere + Vector3.up * 0.5f) * power * Random.Range(0.4f, 1f), Random.Range(0.05f, 0.13f), Random.Range(0.6f, 1.4f), Vary(new Color(0.55f, 0.06f, 0.06f), 0.4f), 500f);
        }

        public static void Sparks(Vector3 pos, Vector3 dir, int count, float speed, Color c)
        {
            if (I == null) return;
            for (int i = 0, n = N(count); i < n; i++)
                Emit(I.spark, pos, MathUtil.ConeDirection(dir, 48f) * speed * Random.Range(0.3f, 1f), Random.Range(0.02f, 0.05f), Random.Range(0.15f, 0.5f), Vary(c, 0.25f));
        }

        public static void Dust(Vector3 pos, Vector3 normal, Color c, int count = 5, float size = 0.35f)
        {
            if (I == null) return;
            for (int i = 0, n = N(count); i < n; i++)
                Emit(I.dust, pos + normal * 0.05f, MathUtil.ConeDirection(normal, 38f) * Random.Range(0.3f, 1.7f), size * Random.Range(0.5f, 1.2f), Random.Range(0.4f, 1.1f), c, 50f);
            for (int i = 0, n = N(count); i < n; i++)
                Emit(I.chunk, pos, MathUtil.ConeDirection(normal, 50f) * Random.Range(1f, 4.5f), Random.Range(0.02f, 0.05f), Random.Range(0.4f, 0.8f), new Color(c.r, c.g, c.b, 1f), 400f);
        }

        public static void Smoke(Vector3 pos, Vector3 vel, float size, float life, float alpha = 0.4f)
        {
            if (I != null) Emit(I.smoke, pos, vel + Random.insideUnitSphere * 0.12f, size, life, new Color(0.6f, 0.6f, 0.58f, alpha), 40f);
        }

        public static void IceBurst(Vector3 pos, int count, float power)
        {
            if (I == null) return;
            for (int i = 0, n = N(count); i < n; i++)
                Emit(I.ice, pos + Random.insideUnitSphere * 0.25f, (Random.insideUnitSphere + Vector3.up * 0.4f) * power * Random.Range(0.3f, 1f), Random.Range(0.03f, 0.1f), Random.Range(0.5f, 1.2f), Vary(new Color(0.55f, 0.85f, 1f, 0.9f), 0.25f), 600f);
            for (int i = 0, n = N(count * 0.25f); i < n; i++) Frost(pos, Random.insideUnitSphere * 1.2f, 0.7f, 0.9f);
        }

        public static void Frost(Vector3 pos, Vector3 vel, float size, float life, float alpha = 0.3f)
        {
            if (I != null) Emit(I.frost, pos, vel, size * Random.Range(0.7f, 1.2f), life * Random.Range(0.8f, 1.2f), new Color(0.72f, 0.9f, 1f, alpha), 30f);
        }

        public static void Splash(Vector3 pos, float amount)
        {
            if (I == null) return;
            for (int i = 0, n = N(9 * amount); i < n; i++)
                Emit(I.water, pos, (Vector3.up * Random.Range(1.2f, 3.2f) + Random.insideUnitSphere * 1.3f) * Mathf.Sqrt(amount), Random.Range(0.03f, 0.08f), Random.Range(0.3f, 0.6f), new Color(0.55f, 0.75f, 0.8f, 0.8f));
        }

        public static void WaterJet(Vector3 pos, Vector3 vel) { if (I != null) Emit(I.water, pos, vel, Random.Range(0.03f, 0.08f), Random.Range(0.4f, 0.8f), new Color(0.6f, 0.8f, 0.85f, 0.75f)); }
        public static void Glow(Vector3 pos, Vector3 vel, float size, float life, Color c) { if (I != null) Emit(I.glow, pos, vel, size, life, c, 0f); }
        public static void Ember(Vector3 pos, Vector3 vel) { if (I != null) Emit(I.ember, pos, vel, Random.Range(0.02f, 0.045f), Random.Range(0.6f, 1.6f), new Color(1f, 0.45f, 0.1f), 0f); }

        /// <summary>Luz momentânea reutilizável para clarões e raios.</summary>
        public static void Flash(Vector3 pos, Color c, float intensity, float range, float duration)
        {
            if (I == null) return;
            if (!GameSettings.I.flashes) intensity *= 0.35f;
            int k = I.flashNext; I.flashNext = (k + 1) % I.flashes.Length;
            var l = I.flashes[k];
            l.transform.position = pos; l.color = c; l.range = range; l.intensity = intensity; l.enabled = true;
            I.flashEnd[k] = Time.time + duration; I.flashPower[k] = intensity; I.flashDur[k] = duration;
        }

        void Update()
        {
            for (int i = 0; i < flashes.Length; i++)
            {
                if (!flashes[i].enabled) continue;
                float k = (flashEnd[i] - Time.time) / Mathf.Max(0.001f, flashDur[i]);
                if (k <= 0f) flashes[i].enabled = false; else flashes[i].intensity = flashPower[i] * k;
            }
        }
    }
}
