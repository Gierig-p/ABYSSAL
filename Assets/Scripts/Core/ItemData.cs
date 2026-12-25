using UnityEngine;

namespace Abyssal
{
    [CreateAssetMenu(menuName = "Abyssal/Item")]
    public class ItemData : ScriptableObject
    {
        public ItemKind kind;
        public string displayName;
        public float restore;
        public int amount = 1;
        public int maxCarried = 3;
        public Color glow = Color.white;
        public GameObject prefab;
    }
}
