using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Abyssal
{
    /// <summary>Objeto persistente: carrega cenas, controla pausa, morte e transições.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }
        public const string Menu = "MainMenu", Arena = "TestArena", Level1 = "Level01", Level2 = "Level02", EndingScene = "Ending";
        public bool Loading { get; private set; }
        public UiRoot Ui { get; private set; }
        /// <summary>Estatísticas exibidas na tela de conclusão.</summary>
        public RunStats LastStats { get; private set; }
        public int LastLevel { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("~Sistemas");
            DontDestroyOnLoad(go);
            go.AddComponent<TimeController>(); go.AddComponent<GraphicsController>(); go.AddComponent<AudioManager>();
            I = go.AddComponent<GameManager>();
            I.Ui = UiRoot.Create(go.transform);
            SceneManager.sceneLoaded += I.OnSceneLoaded;
            GameEvents.PlayerDied += I.OnPlayerDied;
            if (AutoTestArgs.Active) go.AddComponent<AutoTest>();
        }
        void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; GameEvents.PlayerDied -= OnPlayerDied; }

        void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            bool gameplay = s.name != Menu && s.name != EndingScene;
            var fx = new GameObject("~Efeitos");
            fx.AddComponent<Vfx>(); fx.AddComponent<DecalManager>(); fx.AddComponent<BeamFx>(); fx.AddComponent<LightManager>();
            TimeController.SetPaused(false);
            Cursor(!gameplay);
            Ui.SceneChanged(s.name, gameplay);
        }

        public static void Cursor(bool visible)
        {
            UnityEngine.Cursor.visible = visible;
            UnityEngine.Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
        }

        public bool InGameplay => LevelManager.I != null;

        void Update()
        {
            if (Loading || !InGameplay || LevelManager.I.Finished) return;
            if (GameInput.Down(GameInput.Pause) && PlayerRig.I != null && PlayerRig.I.vitals.Alive) SetPause(!TimeController.Paused);
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && !AutoTestArgs.Active && !Application.isEditor && InGameplay && !Loading && !TimeController.Paused && PlayerRig.I != null && PlayerRig.I.vitals.Alive && !LevelManager.I.Finished) SetPause(true);
        }

        public void SetPause(bool p) { TimeController.SetPaused(p); Cursor(p); Ui.ShowPause(p); }

        // ---- fluxo ----
        public void NewGame() { SaveSystem.NewGame(); Load(Level1); }

        public void Continue()
        {
            var s = SaveSystem.Current;
            Load(s.level == 2 ? Level2 : Level1);
        }

        public static int EnemiesIn(int level) => level == 1 ? 39 : 45;

        /// <summary>Seleção de fase: a segunda começa com um arsenal padrão se não houver progresso.</summary>
        public void StartLevel(int level)
        {
            var s = SaveSystem.Current;
            bool carry = level == 2 && s.level == 2;
            var inv = level == 1 ? new InventoryState() : carry ? s.levelStart : new InventoryState { medkits = 2, potions = 2, revolverReserve = 36, shotgunMag = 6, shotgunReserve = 12, hasShotgun = true, hasLevitate = true, hasFreeze = true };
            if (!carry) s.previousStats = new RunStats();
            Begin(level, inv);
        }

        void Begin(int level, InventoryState inv)
        {
            var s = SaveSystem.Current;
            s.level = level; s.checkpoint = ""; s.deathsHere = 0; s.consumed.Clear(); s.levelStats = new RunStats(); s.inventory = inv; s.levelStart = inv; s.hasRun = true;
            s.highestLevel = Mathf.Max(s.highestLevel, level);
            SaveSystem.Write();
            Load(level == 2 ? Level2 : Level1);
        }

        public void RestartLevel() { if (LevelManager.I != null && LevelManager.I.sandbox) { Load(Arena); return; } Begin(SaveSystem.Current.level, SaveSystem.Current.levelStart); }

        public void ReloadCheckpoint()
        {
            if (LevelManager.I != null && LevelManager.I.sandbox) { Load(Arena); return; }
            Continue();
        }

        public void ToMenu() => Load(Menu);

        void OnPlayerDied()
        {
            if (LevelManager.I != null && !LevelManager.I.sandbox)
            {
                var kept = SaveSystem.Current.levelStats; kept.deaths++; SaveSystem.Current.deathsHere++;
                // O tempo e o dano da tentativa perdida contam no resultado final.
                kept.time = LevelManager.I.Stats.time; kept.damageTaken = LevelManager.I.Stats.damageTaken; SaveSystem.Write();
            }
            StartCoroutine(DeathFlow());
        }

        IEnumerator DeathFlow()
        {
            yield return new WaitForSecondsRealtime(1.9f);
            if (Loading || LevelManager.I == null) yield break;
            Cursor(true); Ui.ShowDeath();
        }

        public void LevelFinished(LevelManager lm)
        {
            var s = SaveSystem.Current;
            LastLevel = lm.levelIndex; LastStats = lm.Stats.Clone();
            if (lm.levelIndex == 1)
            {
                s.previousStats = lm.Stats.Clone();
                // O inventário restante segue para a segunda fase.
                var inv = PlayerRig.I.inventory.Capture();
                s.level = 2; s.checkpoint = ""; s.deathsHere = 0; s.consumed.Clear(); s.levelStats = new RunStats(); s.inventory = inv; s.levelStart = inv; s.highestLevel = 2;
                SaveSystem.Write();
                StartCoroutine(FinishFlow());
            }
            else
            {
                s.previousStats.Add(lm.Stats); s.levelStats = new RunStats(); s.checkpoint = ""; s.deathsHere = 0; s.consumed.Clear(); s.hasRun = false; s.level = 1; s.highestLevel = 2;
                SaveSystem.Write();
                Load(EndingScene);
            }
        }

        IEnumerator FinishFlow()
        {
            PlayerRig.I.InputEnabled = false; PlayerRig.I.vitals.Invulnerable = true;
            yield return Ui.Fade(1f, 1.2f);
            Cursor(true); Ui.ShowResults(LastStats, LastLevel);
        }

        public void Load(string scene) { if (!Loading) StartCoroutine(LoadRoutine(scene)); }

        IEnumerator LoadRoutine(string scene)
        {
            Loading = true;
            yield return Ui.Fade(1f, 0.35f);
            Ui.HideAll(); Ui.SetLoading(true);
            TimeController.SetPaused(false);
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
            yield return null; yield return null;
            Ui.SetLoading(false); Loading = false;
            yield return Ui.Fade(0f, 0.7f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => I = null;
    }
}
