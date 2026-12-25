using System;
using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    [Serializable]
    public class SoundEntry
    {
        public string key;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        public float pitchVariation = 0.05f;
        public float minDistance = 2f, maxDistance = 30f;
    }

    /// <summary>
    /// Registro central de recursos. É preenchido pelas ferramentas de editor
    /// (menu Abyssal) e carregado de Resources em tempo de execução.
    /// </summary>
    public class GameAssets : ScriptableObject
    {
        static GameAssets instance;
        public static GameAssets I
        {
            get
            {
                if (instance == null) instance = Resources.Load<GameAssets>("GameAssets");
                return instance;
            }
        }

        [Header("Dados")]
        public PlayerData player;
        public WeaponData revolver, shotgun, rifle;
        public AbilityData shock, levitate, freeze;
        public EnemyData[] enemies;
        public ItemData[] items;

        [Header("Prefabs")]
        public GameObject playerPrefab;
        public GameObject[] enemyPrefabs;
        public GameObject revolverCasing, shotgunCasing, rifleCasing, liveRound, liveShell, liveRifle;

        [Header("Materiais")]
        public Material particleLit, particleGlow, decalBlood, decalBullet, decalPool, decalScorch, decalFrost;
        public Material beam, ice, lightCone;
        public Mesh[] gibMeshes, iceMeshes;
        public Material gibMaterial;

        [Header("Interface")]
        public Font bodyFont, titleFont;
        public Sprite[] icons;

        [Header("Áudio")]
        public List<SoundEntry> sounds = new List<SoundEntry>();
        Dictionary<string, SoundEntry> soundMap;

        public SoundEntry Sound(string key)
        {
            if (soundMap == null)
            {
                soundMap = new Dictionary<string, SoundEntry>();
                foreach (var s in sounds) soundMap[s.key] = s;
            }
            soundMap.TryGetValue(key, out var e);
            return e;
        }

        public EnemyData Enemy(EnemyKind k) => enemies[(int)k];
        public ItemData Item(ItemKind k) => items[(int)k];
        public AbilityData Ability(AbilityKind k) => k == AbilityKind.Shock ? shock : k == AbilityKind.Levitate ? levitate : freeze;
        public WeaponData Weapon(WeaponKind k) => k == WeaponKind.Revolver ? revolver : k == WeaponKind.Shotgun ? shotgun : rifle;

        public Sprite Icon(string name)
        {
            foreach (var s in icons) if (s != null && s.name == name) return s;
            return null;
        }
    }
}
