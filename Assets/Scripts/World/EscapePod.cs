using System.Collections;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Cápsula de fuga: preparação cronometrada sob ataque e embarque.</summary>
    public class EscapePod : MonoBehaviour, IInteractable
    {
        public string startedFlag = "pod_started", clearedFlag = "pod_cleared", readyFlag = "pod_ready";
        public float prepTime = 40f;
        public Transform hatch; public Vector3 hatchOpen = new Vector3(-105f, 0f, 0f);
        public Renderer[] gauges;
        public Light podLight;
        float t; float announced; bool leaving; Quaternion shut; float k; MaterialPropertyBlock mpb;
        static readonly int Emis = Shader.PropertyToID("_EmissionColor");
        public float Progress => Mathf.Clamp01(t / prepTime);

        void Awake() { shut = hatch.localRotation; mpb = new MaterialPropertyBlock(); }
        public string Prompt => "Embarcar na cápsula";
        public bool CanInteract => !leaving && LevelManager.I != null && LevelManager.I.HasFlag(readyFlag);

        void Update()
        {
            var lm = LevelManager.I;
            if (lm == null) return;
            bool ready = lm.HasFlag(readyFlag);
            if (!ready && lm.HasFlag(startedFlag))
            {
                t += Time.deltaTime;
                float next = announced + 0.25f;
                if (Progress >= next && next < 1f) { announced = next; GameEvents.RaiseNotify("Pressurização da cápsula: " + Mathf.RoundToInt(next * 100f) + "%"); AudioManager.Play("pod_hiss", transform.position); }
                if (Progress >= 1f && lm.HasFlag(clearedFlag)) { lm.SetFlag(readyFlag); AudioManager.Play("pod_ready", transform.position); }
            }
            float p = ready ? 1f : Progress;
            for (int i = 0; i < gauges.Length; i++)
            {
                bool on = p > (i + 0.5f) / gauges.Length;
                mpb.SetColor(Emis, on ? new Color(0.2f, 1.9f, 0.8f) : new Color(0.5f, 0.05f, 0.04f)); gauges[i].SetPropertyBlock(mpb);
            }
            k = Mathf.MoveTowards(k, ready && !leaving ? 1f : 0f, Time.deltaTime * 0.9f);
            hatch.localRotation = shut * Quaternion.Euler(hatchOpen * MathUtil.Smooth01(k));
        }

        public void Interact(PlayerRig p) { if (CanInteract) StartCoroutine(Leave(p)); }

        IEnumerator Leave(PlayerRig p)
        {
            leaving = true; p.InputEnabled = false; p.vitals.Invulnerable = true;
            AudioManager.Play2D("pod_launch");
            for (float s = 0f; s < 2.4f; s += Time.deltaTime) { p.cam.Shake(Time.deltaTime * 1.6f); yield return null; }
            LevelManager.I.Finish();
        }
    }
}
