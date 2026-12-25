using UnityEngine;

namespace Abyssal
{
    public class Checkpoint : MonoBehaviour
    {
        public string id;
        public Transform spawn;
        [Tooltip("Área que este ponto encerra: chegar aqui conta como tê-la atravessado, mesmo sem matar todos.")]
        public EncounterZone waitFor;
        /// <summary>Perto e sem parede no meio.</summary>
        public static bool Beside(Vector3 enemy, Vector3 spawn) => Vector3.Distance(enemy, spawn) < 5f && !Physics.Linecast(enemy + Vector3.up * 1.2f, spawn + Vector3.up * 1.2f, Layers.World, QueryTriggerInteraction.Ignore);
        void OnTriggerStay(Collider c)
        {
            if (c.gameObject.layer != Layers.Player || LevelManager.I == null || !LevelManager.I.Ready) return;
            if (waitFor != null && waitFor.Fighting) return;
            // Voltar da morte ao lado de um inimigo seria injusto: só salva com o entorno livre.
            foreach (var e in Enemy.Active) if (e.Alive && !e.brain.Held && Beside(e.transform.position, spawn.position)) return;
            if (waitFor != null) LevelManager.I.SetFlag(waitFor.clearedFlag);
            LevelManager.I.ReachCheckpoint(this);
        }
    }
}
