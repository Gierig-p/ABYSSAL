using UnityEngine;

namespace Abyssal
{
    public class Checkpoint : MonoBehaviour
    {
        public string id;
        public Transform spawn;
        [Tooltip("Só salva quando não há combate neste encontro.")]
        public EncounterZone waitFor;
        void OnTriggerStay(Collider c)
        {
            if (c.gameObject.layer != Layers.Player || LevelManager.I == null || !LevelManager.I.Ready) return;
            if (waitFor != null && waitFor.Fighting) return;
            LevelManager.I.ReachCheckpoint(this);
        }
    }
}
