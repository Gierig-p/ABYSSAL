using System;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Munição, consumíveis e poderes desbloqueados.</summary>
    public class PlayerInventory : MonoBehaviour
    {
        PlayerRig rig;
        public int Medkits { get; private set; }
        public int Potions { get; private set; }
        public bool HasShotgun { get; private set; }
        public bool HasRifle { get; private set; }
        public bool HasLevitate { get; private set; }
        public bool HasFreeze { get; private set; }
        readonly int[] mag = new int[3];
        readonly int[] reserve = new int[3];
        public event Action Changed;
        /// <summary>Item coletado e quantidade, para o HUD.</summary>
        public event Action<ItemKind, int> Collected;

        void Awake()
        {
            rig = GetComponent<PlayerRig>();
            var d = GameAssets.I.player;
            Medkits = d.startMedkits; Potions = d.startPotions;
            mag[0] = GameAssets.I.revolver.magazine; reserve[0] = d.startReserve;
        }

        void Update()
        {
            if (!rig.CanAct) return;
            if (GameInput.Down(GameInput.Medkit)) UseMedkit();
            if (GameInput.Down(GameInput.Potion)) UsePotion();
        }

        public int Mag(WeaponKind k) => mag[(int)k];
        public int Reserve(WeaponKind k) => reserve[(int)k];
        public bool Has(WeaponKind k) => k == WeaponKind.Revolver || (k == WeaponKind.Shotgun ? HasShotgun : HasRifle);
        public bool Has(AbilityKind k) => k == AbilityKind.Shock || (k == AbilityKind.Levitate ? HasLevitate : HasFreeze);

        public void SpendRound(WeaponKind k) { mag[(int)k] = Mathf.Max(0, mag[(int)k] - 1); Changed?.Invoke(); }

        /// <summary>Move munição da reserva para a arma e devolve quantas foram carregadas.</summary>
        public int LoadRounds(WeaponKind k, int count)
        {
            int i = (int)k;
            int n = Mathf.Min(count, reserve[i], GameAssets.I.Weapon(k).magazine - mag[i]);
            if (n <= 0) return 0;
            mag[i] += n; reserve[i] -= n;
            Changed?.Invoke();
            return n;
        }

        public bool UseMedkit()
        {
            if (Medkits <= 0) { GameEvents.RaiseNotify("Sem kits médicos"); AudioManager.PlayUI("ui_deny"); return false; }
            if (!rig.vitals.Heal(GameAssets.I.Item(ItemKind.Medkit).restore)) { GameEvents.RaiseNotify("Vida cheia"); return false; }
            Medkits--; AudioManager.Play2D("use_medkit"); Changed?.Invoke();
            return true;
        }

        public bool UsePotion()
        {
            if (Potions <= 0) { GameEvents.RaiseNotify("Sem poções de mana"); AudioManager.PlayUI("ui_deny"); return false; }
            if (!rig.vitals.RestoreMana(GameAssets.I.Item(ItemKind.ManaPotion).restore)) { GameEvents.RaiseNotify("Mana cheia"); return false; }
            Potions--; AudioManager.Play2D("use_potion"); Changed?.Invoke();
            return true;
        }

        /// <summary>Tenta coletar; devolve falso se já estiver no limite.</summary>
        public bool Collect(ItemKind kind, int amount)
        {
            var it = GameAssets.I.Item(kind);
            switch (kind)
            {
                case ItemKind.Medkit:
                    if (Medkits >= it.maxCarried) return false;
                    Medkits = Mathf.Min(it.maxCarried, Medkits + amount); break;
                case ItemKind.ManaPotion:
                    if (Potions >= it.maxCarried) return false;
                    Potions = Mathf.Min(it.maxCarried, Potions + amount); break;
                case ItemKind.RevolverAmmo: if (!AddAmmo(WeaponKind.Revolver, amount)) return false; break;
                case ItemKind.ShotgunAmmo: if (!AddAmmo(WeaponKind.Shotgun, amount)) return false; break;
                case ItemKind.ShotgunPickup:
                    if (!HasShotgun) { HasShotgun = true; mag[1] = GameAssets.I.shotgun.magazine; }
                    AddAmmo(WeaponKind.Shotgun, amount);
                    rig.weapons.Select(WeaponKind.Shotgun);
                    break;
                case ItemKind.RifleAmmo: if (!AddAmmo(WeaponKind.Rifle, amount)) return false; break;
                case ItemKind.RiflePickup:
                    // Quem já tem o fuzil aproveita a munição do segundo.
                    if (!HasRifle) { HasRifle = true; mag[2] = GameAssets.I.rifle.magazine; } else AddAmmo(WeaponKind.Rifle, GameAssets.I.rifle.magazine);
                    rig.weapons.Select(WeaponKind.Rifle);
                    break;
                case ItemKind.LevitatePower: HasLevitate = true; rig.abilities.Select(AbilityKind.Levitate); break;
                case ItemKind.FreezePower: HasFreeze = true; rig.abilities.Select(AbilityKind.Freeze); break;
            }
            Collected?.Invoke(kind, amount);
            Changed?.Invoke();
            return true;
        }

        bool AddAmmo(WeaponKind k, int n)
        {
            int max = GameAssets.I.Weapon(k).maxReserve;
            if (reserve[(int)k] >= max) return false;
            reserve[(int)k] = Mathf.Min(max, reserve[(int)k] + n);
            return true;
        }

        public InventoryState Capture() => new InventoryState
        {
            health = rig.vitals.Health, mana = rig.vitals.Mana, medkits = Medkits, potions = Potions,
            revolverMag = mag[0], revolverReserve = reserve[0], shotgunMag = mag[1], shotgunReserve = reserve[1],
            hasShotgun = HasShotgun, hasLevitate = HasLevitate, hasFreeze = HasFreeze, hasRifle = HasRifle, rifleMag = mag[2], rifleReserve = reserve[2],
            weapon = (int)rig.weapons.Current, ability = (int)rig.abilities.Current
        };

        public void Restore(InventoryState s)
        {
            Medkits = s.medkits; Potions = s.potions;
            mag[0] = s.revolverMag; reserve[0] = s.revolverReserve; mag[1] = s.shotgunMag; reserve[1] = s.shotgunReserve;
            HasShotgun = s.hasShotgun; HasLevitate = s.hasLevitate; HasFreeze = s.hasFreeze;
            HasRifle = s.hasRifle; mag[2] = s.rifleMag; reserve[2] = s.rifleReserve;
            rig.vitals.Restore(s.health, s.mana);
            rig.weapons.Select((WeaponKind)s.weapon, true);
            rig.abilities.Select((AbilityKind)s.ability, true);
            Changed?.Invoke();
        }
    }
}
