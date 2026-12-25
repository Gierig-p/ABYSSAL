using UnityEngine;
using UnityEngine.AI;

namespace Abyssal
{
    /// <summary>Porta automática de duas folhas. Pode exigir um sinalizador, abrir só por um lado ou ter defeito.</summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public Transform leafA, leafB;
        public Vector3 openA = new Vector3(-1.1f, 0f, 0f), openB = new Vector3(1.1f, 0f, 0f);
        public float speed = 3.4f, range = 2.7f;
        [Tooltip("Vazio = destrancada. Caso contrário abre quando o sinalizador for ativado.")]
        public string requiredFlag = "";
        public string lockedMessage = "Sem energia";
        [Tooltip("Atalho: só pode ser destravada pelo lado +Z da porta.")]
        public bool oneWay;
        public string id = "";
        [Tooltip("Abre e fecha com defeito.")]
        public bool faulty;
        [Tooltip("Mantém fechada enquanto este encontro estiver ativo.")]
        public EncounterZone sealedBy;
        public Renderer lamp;
        public NavMeshObstacle obstacle;
        Vector3 closedA, closedB; float k, nextCheck, faultT; bool wantOpen, unlockedShortcut, lastLocked = true;
        MaterialPropertyBlock mpb;
        static readonly int Emis = Shader.PropertyToID("_EmissionColor");

        void Awake() { closedA = leafA.localPosition; if (leafB != null) closedB = leafB.localPosition; mpb = new MaterialPropertyBlock(); }
        void Start() { if (oneWay && LevelManager.I != null && LevelManager.I.IsConsumed(id)) unlockedShortcut = true; SetLamp(Locked, true); }

        public bool Locked => (requiredFlag != "" && (LevelManager.I == null || !LevelManager.I.HasFlag(requiredFlag))) || (oneWay && !unlockedShortcut) || (sealedBy != null && sealedBy.Fighting);
        bool OnOpenSide(Vector3 p) => transform.InverseTransformPoint(p).z > 0f;
        public string Prompt => oneWay && !unlockedShortcut ? (PlayerRig.I != null && OnOpenSide(PlayerRig.I.transform.position) ? "Destravar atalho" : "Travada pelo outro lado") : lockedMessage;
        public bool CanInteract => Locked;

        public void Interact(PlayerRig p)
        {
            if (oneWay && !unlockedShortcut && OnOpenSide(p.transform.position) && requiredFlag == "")
            {
                unlockedShortcut = true;
                LevelManager.I?.Consume(id);
                AudioManager.Play("door_unlock", transform.position); GameEvents.RaiseNotify("Atalho destravado");
                return;
            }
            AudioManager.Play("door_locked", transform.position); GameEvents.RaiseNotify(Prompt);
        }

        void SetLamp(bool locked, bool force = false)
        {
            if (locked == lastLocked && !force) return;
            lastLocked = locked;
            if (obstacle != null) obstacle.enabled = locked;
            if (lamp == null) return;
            mpb.SetColor(Emis, locked ? new Color(2.4f, 0.12f, 0.08f) : new Color(0.25f, 1.9f, 0.9f));
            lamp.SetPropertyBlock(mpb);
        }

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.12f;
                bool locked = Locked; SetLamp(locked);
                bool want = !locked && Someone();
                if (want != wantOpen) { wantOpen = want; AudioManager.Play(want ? "door_open" : "door_close", transform.position + Vector3.up); }
            }
            float target = wantOpen ? 1f : 0f;
            if (faulty && wantOpen)
            {
                faultT += Time.deltaTime;
                target = 0.62f + 0.38f * Mathf.PingPong(faultT * 0.9f, 1f);
                if (Random.value < Time.deltaTime * 1.6f) { Vfx.Sparks(transform.position + Vector3.up * 2.2f, Vector3.down, 10, 4f, new Color(1f, 0.6f, 0.2f)); AudioManager.Play("spark", transform.position + Vector3.up * 2f, 0.6f); }
            }
            if (Mathf.Approximately(k, target)) return;
            k = Mathf.MoveTowards(k, target, speed * Time.deltaTime);
            float e = MathUtil.Smooth01(k);
            leafA.localPosition = closedA + openA * e;
            if (leafB != null) leafB.localPosition = closedB + openB * e;
        }

        bool Someone()
        {
            if (PlayerRig.I != null && Near(PlayerRig.I.transform.position)) return true;
            foreach (var e in Enemy.Active) if (e.Alive && e.brain.State != EnemyStateId.Idle && Near(e.transform.position)) return true;
            return false;
        }
        bool Near(Vector3 p) { Vector3 d = p - transform.position; return Mathf.Abs(d.y) < 2.2f && d.x * d.x + d.z * d.z < range * range; }
    }
}
