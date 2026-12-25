using UnityEngine;

namespace Abyssal
{
    /// <summary>Material físico de um colisor, usado por impactos, passos e som.</summary>
    public class SurfaceTag : MonoBehaviour
    {
        public SurfaceKind kind = SurfaceKind.Concrete;
        public static SurfaceKind Of(Collider c) => c != null && c.TryGetComponent<SurfaceTag>(out var t) ? t.kind : SurfaceKind.Concrete;
    }
}
