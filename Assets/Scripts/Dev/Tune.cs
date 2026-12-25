using UnityEngine;
namespace Abyssal
{
    /// <summary>TEMPORARIO: ajusta poses pela linha de comando.</summary>
    public static class Tune
    {
        public static Vector3 V(string n, Vector3 d)
        {
            foreach (var p in AutoTestArgs.Get("-tune", "").Split(';')) { var kv = p.Split('='); if (kv.Length == 2 && kv[0] == n) { var f = kv[1].Split(','); var c = System.Globalization.CultureInfo.InvariantCulture; return new Vector3(float.Parse(f[0], c), float.Parse(f[1], c), float.Parse(f[2], c)); } }
            return d;
        }
    }
}
