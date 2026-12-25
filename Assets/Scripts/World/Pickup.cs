using UnityEngine;

namespace Abyssal
{
    /// <summary>Item coletável. Itens comuns são pegos ao encostar; os importantes exigem interação.</summary>
    public class Pickup : MonoBehaviour, IInteractable
    {
        public ItemKind kind;
        public int amount = 1;
        public string id = "";
        public bool requireInteract;
        public bool dropped;
        [Tooltip("Sinalizador ativado ao coletar (opcional).")]
        public string setFlag = "";
        public Transform visual;
        public Light glow;
        Vector3 vel; bool settled; float seed, lastDeny = -9f, born;

        public string Prompt => "Pegar " + GameAssets.I.Item(kind).displayName;
        public bool CanInteract => requireInteract;

        void Start()
        {
            seed = Random.value * 10f; born = Time.time;
            settled = !dropped;
            if (dropped) vel = new Vector3(Random.Range(-1.2f, 1.2f), 2.4f, Random.Range(-1.2f, 1.2f));
        }

        void Update()
        {
            if (glow != null) glow.intensity = 0.55f + 0.25f * Mathf.Sin(Time.time * 2.6f + seed);
            if (settled) return;
            vel.y -= 14f * Time.deltaTime;
            Vector3 step = vel * Time.deltaTime;
            if (Physics.Raycast(transform.position, step.normalized, out var h, step.magnitude + 0.08f, Layers.World, QueryTriggerInteraction.Ignore))
            {
                if (h.normal.y > 0.5f) { transform.position = h.point + Vector3.up * 0.02f; settled = true; }
                else vel = Vector3.Reflect(vel, h.normal) * 0.3f;
            }
            else transform.position += step;
            if (Time.time - born > 5f) settled = true;
        }

        void OnTriggerStay(Collider c) { if (!requireInteract && c.gameObject.layer == Layers.Player && Time.time - born > 0.25f) Take(PlayerRig.I); }
        public void Interact(PlayerRig player) => Take(player);

        void Take(PlayerRig p)
        {
            if (p == null || !p.vitals.Alive) return;
            if (!p.inventory.Collect(kind, amount))
            {
                if (Time.time - lastDeny > 3f) { lastDeny = Time.time; GameEvents.RaiseNotify("Limite atingido: " + GameAssets.I.Item(kind).displayName); }
                return;
            }
            AudioManager.Play2D(kind >= ItemKind.ShotgunPickup ? "pickup_major" : kind <= ItemKind.ManaPotion ? "pickup_item" : "pickup_ammo");
            Vfx.Sparks(transform.position + Vector3.up * 0.1f, Vector3.up, 8, 2.5f, GameAssets.I.Item(kind).glow);
            if (LevelManager.I != null)
            {
                LevelManager.I.Consume(id);
                if (setFlag != "") LevelManager.I.SetFlag(setFlag);
            }
            Destroy(gameObject);
        }
    }
}
