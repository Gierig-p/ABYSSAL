using UnityEngine;

namespace Abyssal
{
    /// <summary>Silhueta gigante que cruza lentamente a água escura do lado de fora.</summary>
    public class OceanCreature : MonoBehaviour
    {
        public Vector3 from, to;
        public float duration = 38f, pause = 14f, wave = 7f;
        public Transform[] segments;
        public string call = "whale";
        float t; bool called;

        void Start() { t = Random.Range(0f, duration * 0.4f); }
        void Update()
        {
            t += Time.deltaTime;
            float k = t / duration;
            if (k > 1f) { if (t > duration + pause) { t = 0f; called = false; (from, to) = (to, from); } return; }
            if (!called && k > 0.4f) { called = true; if (call != "") AudioManager.Play(call, transform.position, 1f); }
            transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(t * 0.35f) * 1.4f;
            transform.rotation = Quaternion.LookRotation((to - from).normalized) * Quaternion.Euler(Mathf.Sin(t * 0.35f) * 4f, 0f, 0f);
            for (int i = 0; i < segments.Length; i++) segments[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f - i * 0.75f) * wave * (0.4f + i * 0.3f), 0f, 0f);
        }
    }
}
