using UnityEngine;

namespace Abyssal
{
    /// <summary>Alavanca, painel ou válvula que ativa um sinalizador da fase.</summary>
    public class InteractSwitch : MonoBehaviour, IInteractable
    {
        public string flag = "", requiredFlag = "";
        public string prompt = "Ativar", lockedPrompt = "Sem energia", doneNotice = "";
        public Transform handle; public Vector3 handleOn = new Vector3(-70f, 0f, 0f);
        public Renderer lamp;
        public string sound = "lever_big";
        public Light statusLight;
        Quaternion off; float k; MaterialPropertyBlock mpb; int shown = -1;
        static readonly int Emis = Shader.PropertyToID("_EmissionColor");

        void Awake() { if (handle != null) off = handle.localRotation; mpb = new MaterialPropertyBlock(); }
        bool Done => LevelManager.I != null && LevelManager.I.HasFlag(flag);
        bool Ready => requiredFlag == "" || (LevelManager.I != null && LevelManager.I.HasFlag(requiredFlag));
        public string Prompt => Ready ? prompt : lockedPrompt;
        public bool CanInteract => !Done;

        public void Interact(PlayerRig p)
        {
            if (Done) return;
            if (!Ready) { AudioManager.PlayUI("ui_deny"); GameEvents.RaiseNotify(lockedPrompt); return; }
            AudioManager.Play(sound, transform.position);
            p.cam.Shake(0.15f);
            if (doneNotice != "") GameEvents.RaiseNotify(doneNotice);
            LevelManager.I.SetFlag(flag);
        }

        void Update()
        {
            k = Mathf.MoveTowards(k, Done ? 1f : 0f, Time.deltaTime * 2.6f);
            if (handle != null) handle.localRotation = off * Quaternion.Euler(handleOn * MathUtil.Smooth01(k));
            int s = Done ? 2 : Ready ? 1 : 0;
            if (s == shown) return;
            shown = s;
            Color c = s == 2 ? new Color(0.2f, 1.8f, 0.7f) : s == 1 ? new Color(2.2f, 1.2f, 0.2f) : new Color(1.6f, 0.1f, 0.08f);
            if (lamp != null) { mpb.SetColor(Emis, c); lamp.SetPropertyBlock(mpb); }
            if (statusLight != null) statusLight.color = c / Mathf.Max(c.r, c.g, c.b);
        }
    }
}
