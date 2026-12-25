using System;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Barramento de eventos que mantém sistemas desacoplados (HUD, estatísticas, áudio, IA).</summary>
    public static class GameEvents
    {
        public static event Action<DamageResult> PlayerHitEnemy;
        public static event Action<Enemy, DamageInfo, bool> EnemyKilled;
        public static event Action<float, Vector3> PlayerDamaged;
        public static event Action PlayerDied;
        public static event Action<string> Notify;
        public static event Action<string> ObjectiveChanged;
        public static event Action<int, int> ShotFired; // disparos, projéteis que acertaram
        public static event Action<AbilityKind> AbilityUsed;
        public static event Action SecretFound;
        public static event Action<string> AreaEntered;
        /// <summary>posição, raio, é do jogador</summary>
        public static event Action<Vector3, float, bool> Noise;

        public static void RaiseHit(DamageResult r) => PlayerHitEnemy?.Invoke(r);
        public static void RaiseKill(Enemy e, DamageInfo i, bool head) => EnemyKilled?.Invoke(e, i, head);
        public static void RaisePlayerDamaged(float a, Vector3 from) => PlayerDamaged?.Invoke(a, from);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaiseNotify(string s) => Notify?.Invoke(s);
        public static void RaiseObjective(string s) => ObjectiveChanged?.Invoke(s);
        public static void RaiseShot(int fired, int hits) => ShotFired?.Invoke(fired, hits);
        public static void RaiseAbility(AbilityKind k) => AbilityUsed?.Invoke(k);
        public static void RaiseSecret() => SecretFound?.Invoke();
        public static void RaiseArea(string s) => AreaEntered?.Invoke(s);
        public static void RaiseNoise(Vector3 p, float r, bool player) => Noise?.Invoke(p, r, player);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            PlayerHitEnemy = null; EnemyKilled = null; PlayerDamaged = null; PlayerDied = null; Notify = null;
            ObjectiveChanged = null; ShotFired = null; AbilityUsed = null; SecretFound = null; AreaEntered = null; Noise = null;
        }
    }
}
