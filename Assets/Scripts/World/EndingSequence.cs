using System.Collections;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Encerramento: a cápsula sobe enquanto a estação se apaga no fundo.</summary>
    public class EndingSequence : MonoBehaviour
    {
        public Transform pod, station, cam;
        public Light[] stationLights;
        public Light surface;
        public float duration = 26f;

        IEnumerator Start()
        {
            Vector3 podFrom = pod.position, camFrom = cam.position;
            AudioManager.Play2D("ending_theme");
            AudioManager.Play2D("whale", 0.7f);
            float bubble = 0f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration, rise = k * k * 0.35f + k * 0.65f;
                pod.position = podFrom + Vector3.up * rise * 62f + new Vector3(Mathf.Sin(t * 0.6f) * 0.5f, 0f, Mathf.Cos(t * 0.45f) * 0.4f);
                pod.rotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 4f, t * 9f, Mathf.Cos(t * 0.5f) * 4f);
                // A câmera acompanha a cápsula por cima: a estação encolhe até sumir na névoa.
                Vector3 want = pod.position + new Vector3(Mathf.Sin(k * 1.6f + 0.4f) * 9f, Mathf.Lerp(1.5f, 6.5f, k), -Mathf.Cos(k * 1.6f + 0.4f) * 9f);
                cam.position = Vector3.Lerp(camFrom, want, MathUtil.Smooth01(t / 5f));
                Vector3 look = Vector3.Lerp(pod.position, station.position, Mathf.Lerp(0.25f, 0.12f, k));
                cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(look - cam.position), 1f - Mathf.Exp(-3f * Time.deltaTime));
                for (int i = 0; i < stationLights.Length; i++)
                {
                    float off = 5f + i * 1.7f;
                    if (stationLights[i].enabled && t > off) { stationLights[i].enabled = false; AudioManager.Play2D("metal_groan", 0.5f); }
                    else if (t > off - 1f) stationLights[i].intensity *= Random.Range(0.7f, 1.2f);
                }
                RenderSettings.fogColor = Color.Lerp(new Color(0.004f, 0.016f, 0.026f), new Color(0.03f, 0.16f, 0.2f), k * k);
                cam.GetComponent<Camera>().backgroundColor = RenderSettings.fogColor;
                if (surface != null) surface.intensity = k * k * 1.4f;
                bubble += Time.deltaTime;
                if (bubble > 0.05f) { bubble = 0f; Vfx.Glow(pod.position + Vector3.down * 1.4f + Random.insideUnitSphere * 0.6f, Vector3.down * 0.4f, Random.Range(0.05f, 0.16f), 3f, new Color(0.3f, 0.7f, 0.75f, 0.6f)); }
                yield return null;
            }
            yield return GameManager.I.Ui.Fade(1f, 2f);
            GameManager.Cursor(true);
            GameManager.I.Ui.ShowFinal(SaveSystem.Current.previousStats);
        }
    }
}
