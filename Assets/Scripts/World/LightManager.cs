using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Limita luzes dinâmicas: apaga as distantes e concede sombras só às mais próximas.</summary>
    public class LightManager : MonoBehaviour
    {
        readonly List<Light> lights = new List<Light>();
        readonly List<(float d, Light l)> shadow = new List<(float, Light)>();
        readonly HashSet<Light> wants = new HashSet<Light>();
        float next;

        void Start()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional || l.GetComponentInParent<PlayerRig>(true) != null || l.GetComponentInParent<Vfx>(true) != null || l.GetComponentInParent<Pickup>(true) != null) continue;
                lights.Add(l);
                if (l.shadows != LightShadows.None) wants.Add(l);
            }
        }

        void Update()
        {
            if (Time.time < next || PlayerRig.I == null) return;
            next = Time.time + 0.2f;
            Vector3 p = PlayerRig.I.EyePosition;
            float max = GraphicsController.LightDistance; int budget = GraphicsController.MaxShadowLights;
            shadow.Clear();
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var l = lights[i];
                if (l == null) { lights.RemoveAt(i); continue; }
                float d = Vector3.Distance(p, l.transform.position) - l.range * 0.5f;
                l.enabled = d < max;
                if (l.enabled && wants.Contains(l)) shadow.Add((d, l));
            }
            shadow.Sort((a, b) => a.d.CompareTo(b.d));
            for (int i = 0; i < shadow.Count; i++) shadow[i].l.shadows = i < budget && shadow[i].d < 22f ? LightShadows.Hard : LightShadows.None;
        }
    }
}
