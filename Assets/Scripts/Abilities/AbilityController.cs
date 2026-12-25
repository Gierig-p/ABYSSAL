using System;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Controla os poderes da mão esquerda, em paralelo ao WeaponController.</summary>
    public class AbilityController : MonoBehaviour
    {
        public ShockAbility shock;
        public LevitateAbility levitate;
        public FreezeAbility freeze;
        PlayerRig rig;
        float lastDeny, scrollLock;
        public AbilityKind Current { get; private set; } = AbilityKind.Shock;
        public event Action<AbilityKind> Selected;

        void Awake() { rig = GetComponent<PlayerRig>(); }
        void Start() { rig.leftHand.SetPower(Current, true); Selected?.Invoke(Current); }

        public Ability Get(AbilityKind k) => k == AbilityKind.Shock ? shock : k == AbilityKind.Levitate ? levitate : freeze;
        public float CooldownFraction(AbilityKind k) { var a = Get(k); return Mathf.Clamp01((a.ReadyAt - Time.time) / a.data.cooldown); }

        public void Select(AbilityKind k, bool instant = false)
        {
            if (!rig.inventory.Has(k)) { if (!instant) { GameEvents.RaiseNotify("Poder ainda não desbloqueado"); AudioManager.PlayUI("ui_deny"); } return; }
            if (k == Current && !instant) return;
            Current = k;
            rig.leftHand.SetPower(k, instant);
            if (!instant) AudioManager.Play2D("power_switch", 0.6f);
            Selected?.Invoke(k);
        }

        void Update()
        {
            if (!rig.CanAct) return;
            if (GameInput.Down(GameInput.Power1)) Select(AbilityKind.Shock);
            if (GameInput.Down(GameInput.Power2)) Select(AbilityKind.Levitate);
            if (GameInput.Down(GameInput.Power3)) Select(AbilityKind.Freeze);
            float s = GameInput.Scroll;
            if (Mathf.Abs(s) > 0.01f && Time.unscaledTime > scrollLock)
            {
                scrollLock = Time.unscaledTime + 0.09f;
                int dir = s > 0f ? 1 : 2; // 2 ≡ -1 (mod 3)
                for (int i = 1; i <= 2; i++) { var k = (AbilityKind)(((int)Current + dir * i) % 3); if (rig.inventory.Has(k)) { Select(k); break; } }
            }
            if (!GameInput.CastHeld) return;
            var a = Get(Current);
            if (Time.time < a.ReadyAt) return;
            if (!rig.vitals.SpendMana(a.data.manaCost))
            {
                if (Time.time - lastDeny > 0.5f) { lastDeny = Time.time; rig.leftHand.PlayDeny(); AudioManager.PlayUI("ui_deny"); GameEvents.RaiseNotify("Mana insuficiente"); }
                return;
            }
            rig.leftHand.PlayCast();
            a.Begin();
            GameEvents.RaiseAbility(Current);
        }
    }
}
