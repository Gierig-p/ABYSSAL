using UnityEngine;

namespace Abyssal
{
    /// <summary>Seleciona, troca e aciona as armas da mão direita. Nunca bloqueia a mão esquerda.</summary>
    public class WeaponController : MonoBehaviour
    {
        public Weapon revolver, shotgun, rifle;
        public Transform holder;
        PlayerRig rig;
        Weapon active, pending;
        float switchT = 1f;
        const float SwitchTime = 0.34f;
        bool swapped = true;

        public WeaponKind Current { get; private set; } = WeaponKind.Revolver;
        public Weapon Active => active;
        public bool Switching => switchT < 1f;

        void Awake() { rig = GetComponent<PlayerRig>(); }
        void Start() { if (active == null) Select(Current, true); }

        Weapon Get(WeaponKind k) => k == WeaponKind.Revolver ? revolver : k == WeaponKind.Shotgun ? shotgun : rifle;

        /// <summary>Próxima arma que o jogador possui.</summary>
        WeaponKind Next() { int k = (int)Current; do k = (k + 1) % 3; while (!rig.inventory.Has((WeaponKind)k)); return (WeaponKind)k; }

        public void Select(WeaponKind k, bool instant = false)
        {
            if (!rig.inventory.Has(k)) { if (!instant) { GameEvents.RaiseNotify(k == WeaponKind.Rifle ? "Fuzil não encontrado" : "Escopeta não encontrada"); AudioManager.PlayUI("ui_deny"); } return; }
            if (active != null && Current == k && !instant && !Switching) return;
            Current = k; pending = Get(k);
            if (instant || active == null)
            {
                if (active != null) active.OnHolster();
                revolver.gameObject.SetActive(false); shotgun.gameObject.SetActive(false); rifle.gameObject.SetActive(false);
                active = pending; active.OnEquip(); swapped = true; switchT = 1f; holder.localPosition = Vector3.zero; holder.localRotation = Quaternion.identity;
                return;
            }
            switchT = Switching ? Mathf.Min(switchT, 0.4f) : 0f; swapped = false;
        }

        void Update()
        {
            if (active == null) return;
            if (rig.CanAct)
            {
                if (GameInput.Down(GameInput.Weapon1)) Select(WeaponKind.Revolver);
                if (GameInput.Down(GameInput.Weapon2)) Select(WeaponKind.Shotgun);
                if (GameInput.Down(GameInput.Weapon3)) Select(WeaponKind.Rifle);
                if (GameInput.Down(GameInput.SwapWeapon) && Next() != Current) Select(Next());
            }
            if (Switching)
            {
                switchT = Mathf.Min(1f, switchT + Time.deltaTime / SwitchTime);
                if (!swapped && switchT >= 0.5f)
                {
                    swapped = true; active.OnHolster(); active = pending; active.OnEquip();
                    AudioManager.Play2D(Current == WeaponKind.Revolver ? "revolver_draw" : Current == WeaponKind.Shotgun ? "shotgun_draw" : "rifle_draw", 0.7f);
                }
                float k = 1f - Mathf.Abs(switchT * 2f - 1f);
                k = MathUtil.Smooth01(k);
                holder.localPosition = new Vector3(0.03f, -0.26f, -0.06f) * k;
                holder.localRotation = Quaternion.Euler(38f * k, 0f, -18f * k);
                return;
            }
            if (!rig.CanAct) return;
            bool pressed = GameInput.Bot.active ? GameInput.Bot.fire : GameInput.Fire.WasPressedThisFrame();
            // O clique dado um pouco antes do fim da cadência é aproveitado.
            if (pressed) fireBuffer = Time.time + 0.22f;
            bool want = pressed || Time.time < fireBuffer;
            int before = active.Mag;
            active.HandleInput(want, GameInput.FireHeld, GameInput.Down(GameInput.Reload));
            if (active.Mag != before) fireBuffer = 0f;
        }
        float fireBuffer;
    }
}
