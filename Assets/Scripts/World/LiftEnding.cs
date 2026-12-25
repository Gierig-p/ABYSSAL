using System.Collections;
using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Final da fase 1: chamar o elevador inicia o cerco; ele só abre quando a cabine chega
    /// e o encontro termina. Entrar e acionar o painel conclui a fase.
    /// </summary>
    public class LiftEnding : MonoBehaviour, IInteractable
    {
        public string calledFlag = "lift_called", clearedFlag = "lift_cleared", openFlag = "lift_open";
        public Transform cabin; public float descent = 14f, arriveTime = 26f;
        public Collider insideZone;
        public Light cabinLight;
        Vector3 cabinRest; float t; bool leaving;

        void Start() { cabinRest = cabin.localPosition; if (!LevelManager.I.HasFlag(openFlag)) cabin.localPosition = cabinRest + Vector3.up * descent; }
        public string Prompt => "Descer para a Estação Hadal";
        public bool CanInteract => LevelManager.I.HasFlag(openFlag) && !leaving && (insideZone == null || (PlayerRig.I != null && insideZone.bounds.Contains(PlayerRig.I.transform.position + Vector3.up)));

        void Update()
        {
            var lm = LevelManager.I;
            if (leaving || lm == null || !lm.HasFlag(calledFlag) || lm.HasFlag(openFlag)) return;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / arriveTime);
            cabin.localPosition = cabinRest + Vector3.up * descent * (1f - MathUtil.Smooth01(k));
            if (k >= 1f && lm.HasFlag(clearedFlag))
            {
                lm.SetFlag(openFlag);
                AudioManager.Play("elevator_arrive", transform.position);
            }
        }

        public void Interact(PlayerRig p) { if (CanInteract) StartCoroutine(Leave(p)); }

        IEnumerator Leave(PlayerRig p)
        {
            leaving = true;
            AudioManager.Play2D("elevator_go");
            p.vitals.Invulnerable = true;
            for (float s = 0f; s < 2.6f; s += Time.deltaTime) { p.cam.Shake(Time.deltaTime * 1.4f); yield return null; }
            LevelManager.I.Finish();
        }
    }
}
