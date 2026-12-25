using UnityEngine;

namespace Abyssal
{
    /// <summary>Resposta visual e sonora quando um projétil atinge o cenário.</summary>
    public static class ImpactFx
    {
        public static void Surface(RaycastHit hit, Vector3 dir, bool heavy)
        {
            var kind = SurfaceTag.Of(hit.collider);
            Vector3 refl = Vector3.Reflect(dir, hit.normal);
            Vector3 outDir = (refl + hit.normal).normalized;
            switch (kind)
            {
                case SurfaceKind.Metal:
                    Vfx.Sparks(hit.point, outDir, heavy ? 6 : 14, 9f, new Color(1f, 0.62f, 0.22f));
                    if (!heavy) Vfx.Flash(hit.point + hit.normal * 0.1f, new Color(1f, 0.6f, 0.25f), 2.2f, 3f, 0.06f);
                    AudioManager.Play("impact_metal", hit.point, heavy ? 0.5f : 0.9f);
                    break;
                case SurfaceKind.Glass:
                    Vfx.Sparks(hit.point, outDir, 8, 5f, new Color(0.7f, 0.9f, 1f));
                    AudioManager.Play("impact_glass", hit.point, heavy ? 0.5f : 0.9f);
                    break;
                case SurfaceKind.Wood:
                    Vfx.Dust(hit.point, outDir, new Color(0.42f, 0.28f, 0.16f, 0.45f), heavy ? 2 : 5);
                    AudioManager.Play("impact_wood", hit.point, heavy ? 0.5f : 0.9f);
                    break;
                case SurfaceKind.Water:
                    Vfx.Splash(hit.point, heavy ? 0.6f : 1.2f);
                    AudioManager.Play("impact_water", hit.point, 0.6f);
                    return;
                default:
                    Vfx.Dust(hit.point, outDir, new Color(0.52f, 0.52f, 0.48f, 0.45f), heavy ? 2 : 6);
                    if (!heavy) Vfx.Sparks(hit.point, outDir, 4, 6f, new Color(1f, 0.7f, 0.35f));
                    AudioManager.Play("impact_concrete", hit.point, heavy ? 0.5f : 0.9f);
                    break;
            }
            // Decalque só em cenário fixo: objetos móveis levariam a marca flutuando.
            if (hit.collider.attachedRigidbody == null && hit.collider.gameObject.layer == Layers.Default) DecalManager.Bullet(hit, heavy ? 0.07f : 0.12f);
        }
    }
}
