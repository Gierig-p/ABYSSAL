using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Object pooling por prefab, com teto de instâncias vivas (a mais antiga é reciclada).</summary>
    public static class Pool
    {
        class Bucket { public readonly Queue<GameObject> live = new Queue<GameObject>(); public int cap; }
        static readonly Dictionary<GameObject, Bucket> buckets = new Dictionary<GameObject, Bucket>();
        static Transform root;

        public static GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, int cap = 24)
        {
            if (prefab == null) return null;
            if (root == null) { root = new GameObject("~Pool").transform; buckets.Clear(); }
            if (!buckets.TryGetValue(prefab, out var b)) buckets[prefab] = b = new Bucket { cap = cap };
            GameObject go = null;
            // Recicla o mais antigo se estiver inativo ou se o teto foi atingido.
            if (b.live.Count > 0 && (b.live.Count >= b.cap || (b.live.Peek() != null && !b.live.Peek().activeSelf))) go = b.live.Dequeue();
            if (go == null) go = Object.Instantiate(prefab, root);
            go.SetActive(false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.SetActive(true);
            b.live.Enqueue(go);
            return go;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { buckets.Clear(); root = null; }
    }
}
