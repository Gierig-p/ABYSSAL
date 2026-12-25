using UnityEngine;

namespace Abyssal
{
    /// <summary>Cápsula ejetada: tilinta ao quicar e some depois de um tempo.</summary>
    public class Casing : MonoBehaviour
    {
        public string sound = "casing_brass";
        public float life = 9f;
        float born; int bounces;
        void OnEnable() { born = Time.time; bounces = 0; }
        void Update() { if (Time.time - born > life) gameObject.SetActive(false); }
        void OnCollisionEnter(Collision c)
        {
            if (bounces++ > 1 || c.relativeVelocity.sqrMagnitude < 0.8f) return;
            AudioManager.Play(sound, transform.position, bounces == 1 ? 0.8f : 0.4f);
        }
    }
}
