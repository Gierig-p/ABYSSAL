using UnityEngine;

namespace Abyssal
{
    /// <summary>Balanço lento da câmera do menu principal.</summary>
    public class MenuCamera : MonoBehaviour
    {
        public float sway = 1.6f, drift = 0.12f;
        Vector3 pos; Quaternion rot;
        void Start() { pos = transform.localPosition; rot = transform.localRotation; }
        void Update()
        {
            float t = Time.unscaledTime;
            transform.localPosition = pos + new Vector3(Mathf.Sin(t * 0.17f), Mathf.Sin(t * 0.23f + 1f) * 0.6f, Mathf.Sin(t * 0.11f + 2f)) * drift;
            transform.localRotation = rot * Quaternion.Euler(Mathf.Sin(t * 0.21f) * sway * 0.5f, Mathf.Sin(t * 0.13f) * sway, Mathf.Sin(t * 0.19f) * sway * 0.3f);
        }
    }
}
