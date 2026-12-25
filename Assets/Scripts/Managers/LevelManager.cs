using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>Fase em andamento: objetivos, sinalizadores, checkpoints, estatísticas e conclusão.</summary>
    [DefaultExecutionOrder(-100)]
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager I { get; private set; }

        [Serializable] public class Objective { public string flag; [TextArea] public string text; }

        public int levelIndex = 1;
        public string levelTitle = "";
        public Transform playerStart;
        public List<Objective> objectives = new List<Objective>();
        public int totalSecrets;
        [Tooltip("Arena de testes: nada é salvo.")]
        public bool sandbox;
        [Tooltip("Arena de testes: começa com tudo desbloqueado.")]
        public bool fullArsenal;

        public bool Ready { get; private set; }
        public bool Finished { get; private set; }
        public RunStats Stats { get; private set; } = new RunStats();
        public string CurrentObjective { get; private set; } = "";
        readonly HashSet<string> consumed = new HashSet<string>();
        string lastCheckpoint = "";

        void Awake()
        {
            I = this;
            if (!sandbox && SaveSystem.Current.level == levelIndex) foreach (var c in SaveSystem.Current.consumed) consumed.Add(c);
            if (PlayerRig.I == null && FindAnyObjectByType<PlayerRig>() == null) Instantiate(GameAssets.I.playerPrefab, playerStart.position, playerStart.rotation);
        }
        void OnDestroy() { if (I == this) I = null; }

        void OnEnable()
        {
            GameEvents.EnemyKilled += OnKill; GameEvents.ShotFired += OnShot; GameEvents.PlayerDamaged += OnDamaged;
            GameEvents.AbilityUsed += OnAbility; GameEvents.SecretFound += OnSecret;
        }
        void OnDisable()
        {
            GameEvents.EnemyKilled -= OnKill; GameEvents.ShotFired -= OnShot; GameEvents.PlayerDamaged -= OnDamaged;
            GameEvents.AbilityUsed -= OnAbility; GameEvents.SecretFound -= OnSecret;
        }
        void OnKill(Enemy e, DamageInfo i, bool head) { Stats.kills++; if (head) Stats.headshots++; Consume(e.id); }
        void OnShot(int fired, int hits) { Stats.shots += fired; Stats.hits += hits; }
        void OnDamaged(float a, Vector3 p) => Stats.damageTaken += a;
        void OnAbility(AbilityKind k) => Stats.powersUsed++;
        void OnSecret() => Stats.secrets++;

        IEnumerator Start()
        {
            var save = SaveSystem.Current;
            var player = PlayerRig.I;
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (IsConsumed(p.id)) Destroy(p.gameObject);
            foreach (var d in FindObjectsByType<Destructible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (IsConsumed(d.id)) { if (d.reveal != null) { d.reveal.SetActive(true); d.reveal.transform.SetParent(null, true); } Destroy(d.gameObject); }
            foreach (var e in FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (IsConsumed(e.id)) Destroy(e.gameObject);

            Vector3 pos = playerStart.position; float yaw = playerStart.eulerAngles.y;
            if (!sandbox)
            {
                bool resume = save.level == levelIndex && save.checkpoint != "";
                if (resume)
                {
                    Stats = save.levelStats.Clone(); lastCheckpoint = save.checkpoint;
                    foreach (var c in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None)) if (c.id == save.checkpoint) { pos = c.spawn.position; yaw = c.spawn.eulerAngles.y; }
                }
                yield return null; // componentes do jogador terminam o próprio Start
                if (resume)
                {
                    // Voltar da morte sem nenhum recurso criaria um ciclo sem saída.
                    // Cada morte seguida no mesmo checkpoint aumenta um pouco o mínimo.
                    int help = Mathf.Clamp(save.deathsHere - 1, 0, 2); var inv = save.inventory;
                    inv.medkits = Mathf.Max(inv.medkits, 1 + help); inv.potions = Mathf.Max(inv.potions, 1 + help); inv.revolverReserve = Mathf.Max(inv.revolverReserve, 12 + 6 * help);
                    if (inv.hasShotgun) inv.shotgunReserve = Mathf.Max(inv.shotgunReserve, 6 * help);
                }
                player.inventory.Restore(save.inventory);
                // Evita ficar preso num checkpoint alcançado quase sem vida.
                if (resume) player.vitals.Restore(save.deathsHere > 1 ? 100f : Mathf.Max(player.vitals.Health, 75f), save.deathsHere > 1 ? 100f : Mathf.Max(player.vitals.Mana, 60f));
            }
            else
            {
                yield return null;
                if (fullArsenal) player.inventory.Restore(new InventoryState { medkits = 3, potions = 3, revolverMag = 6, revolverReserve = 72, shotgunMag = 6, shotgunReserve = 36, hasShotgun = true, hasLevitate = true, hasFreeze = true, hasRifle = true, rifleMag = 5, rifleReserve = 10 });
            }
            player.Teleport(pos, yaw);
            player.cam.GetComponentInChildren<Camera>().backgroundColor = RenderSettings.fogColor;
            Ready = true;
            RefreshObjective(true);
            if (levelTitle != "" && lastCheckpoint == "") GameEvents.RaiseArea(levelTitle);
        }

        void Update() { if (Ready && !Finished && PlayerRig.I != null && PlayerRig.I.vitals.Alive) Stats.time += Time.deltaTime; }

        // ---- persistência ----
        public bool IsConsumed(string id) => !string.IsNullOrEmpty(id) && consumed.Contains(id);
        public void Consume(string id) { if (!string.IsNullOrEmpty(id)) consumed.Add(id); }
        public bool HasFlag(string f) => string.IsNullOrEmpty(f) || consumed.Contains("flag:" + f);
        public void SetFlag(string f)
        {
            if (string.IsNullOrEmpty(f) || !consumed.Add("flag:" + f)) return;
            RefreshObjective(false);
        }

        void RefreshObjective(bool force)
        {
            string text = "";
            foreach (var o in objectives) if (!HasFlag(o.flag)) { text = o.text; break; }
            if (text == CurrentObjective && !force) return;
            CurrentObjective = text;
            if (text != "") { GameEvents.RaiseObjective(text); if (!force) AudioManager.PlayUI("objective"); }
        }

        public void ReachCheckpoint(Checkpoint c)
        {
            if (sandbox || Finished || c.id == lastCheckpoint || IsConsumed("cp:" + c.id) || !PlayerRig.I.vitals.Alive) return;
            lastCheckpoint = c.id; Consume("cp:" + c.id);
            var s = SaveSystem.Current;
            s.level = levelIndex; s.checkpoint = c.id; s.deathsHere = 0; s.inventory = PlayerRig.I.inventory.Capture();
            s.levelStats = Stats.Clone(); s.consumed = new List<string>(consumed); s.hasRun = true;
            SaveSystem.Write();
            GameEvents.RaiseNotify("PROGRESSO SALVO"); AudioManager.PlayUI("checkpoint");
        }

        public void Finish()
        {
            if (Finished) return;
            Finished = true;
            if (sandbox) { GameManager.I.ToMenu(); return; }
            GameManager.I.LevelFinished(this);
        }

        public (int total, int left) EnemyCount()
        {
            int left = 0, total = 0;
            foreach (var z in FindObjectsByType<EncounterZone>(FindObjectsSortMode.None)) foreach (var e in z.All) { total++; if (e.Alive) left++; }
            return (total, left);
        }
    }
}
