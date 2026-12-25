using UnityEngine;

namespace Abyssal
{
    /// <summary>Dispara rangidos, gotas, alarmes e chamados oceânicos ao redor do jogador.</summary>
    public class AmbienceDirector : MonoBehaviour
    {
        [System.Serializable] public class Layer { public string key; public Vector2 interval = new Vector2(6, 15); public Vector2 distance = new Vector2(8, 18); public float volume = 1f; [HideInInspector] public float next; }
        public Layer[] layers;

        void Start() { foreach (var l in layers) l.next = Time.time + Random.Range(1f, l.interval.y); }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            foreach (var l in layers)
            {
                if (Time.time < l.next) continue;
                l.next = Time.time + Random.Range(l.interval.x, l.interval.y);
                Vector2 c = Random.insideUnitCircle.normalized * Random.Range(l.distance.x, l.distance.y);
                AudioManager.Play(l.key, rig.EyePosition + new Vector3(c.x, Random.Range(0f, 3f), c.y), l.volume * GameSettings.I.ambience, Random.Range(0.9f, 1.1f));
            }
        }
    }
}
