using UnityEngine;

namespace Abyssal
{
    public class PlayerInteraction : MonoBehaviour
    {
        public float reach = 2.4f;
        PlayerRig rig;
        public IInteractable Target { get; private set; }

        void Awake() { rig = GetComponent<PlayerRig>(); }

        void Update()
        {
            Target = null;
            if (!rig.CanAct) return;
            Ray ray = new Ray(rig.cam.transform.position, rig.cam.transform.forward);
            if (Physics.Raycast(ray, out var hit, reach, Layers.InteractMask, QueryTriggerInteraction.Collide)) Target = Valid(hit.collider);
            // Tolerância para alvos pequenos.
            if (Target == null && Physics.SphereCast(ray, 0.22f, out hit, reach - 0.2f, 1 << Layers.Interact, QueryTriggerInteraction.Collide)) Target = Valid(hit.collider);
            if (Target != null && GameInput.Down(GameInput.Interact)) Target.Interact(rig);
        }

        static IInteractable Valid(Collider c)
        {
            var i = c.GetComponentInParent<IInteractable>();
            return i != null && i.CanInteract ? i : null;
        }
    }
}
