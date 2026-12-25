using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Abyssal
{
    /// <summary>
    /// Testes automáticos do executável: -autotest [arena|level1|level2|menu|ending|perf|tour1|tour2]
    /// com -testout [pasta]. Grava relatório JSON e capturas de tela. Nunca roda sem o argumento.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        string dir; readonly List<string> lines = new List<string>(); int fails, passes, errors, shot;
        readonly StringBuilder log = new StringBuilder();
        readonly List<float> frames = new List<float>(); bool sampling;

        void Awake()
        {
            dir = AutoTestArgs.Get("-testout", Path.Combine(Application.persistentDataPath, "testes")); Directory.CreateDirectory(dir);
            Application.logMessageReceived += OnLog; Application.runInBackground = true;
        }
        void OnLog(string m, string s, LogType t)
        {
            if (t != LogType.Error && t != LogType.Exception && t != LogType.Assert) return;
            if (errors++ < 25) log.AppendLine(t + ": " + m + "\n" + s.Split('\n')[0]);
        }
        void Check(string name, bool ok, string info = "") { if (ok) passes++; else fails++; lines.Add((ok ? "OK    " : "FALHA ") + name + (info != "" ? "  [" + info + "]" : "")); Debug.Log("[AutoTest] " + lines[lines.Count - 1]); }
        void Info(string s) { lines.Add("info  " + s); Debug.Log("[AutoTest] " + s); }
        void Update() { if (sampling) frames.Add(Time.unscaledDeltaTime); }
        IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, AutoTestArgs.Mode + "_" + (shot++).ToString("00") + "_" + name + ".png")); yield return null; }

        IEnumerator Start()
        {
            UnityEngine.Random.InitState(int.Parse(AutoTestArgs.Get("-seed", "7")));
            var s = GameSettings.I; s.vsync = false; s.fpsLimit = 0; s.internalRes = int.Parse(AutoTestArgs.Get("-res", "1")); s.quality = int.Parse(AutoTestArgs.Get("-quality", "2")); GameSettings.Apply();
            AudioListener.volume = 0f;
            yield return null; yield return null;
            string m = AutoTestArgs.Mode;
            IEnumerator run = m == "arena" ? Arena() : m == "level1" ? Level(1) : m == "level2" ? Level(2) : m == "menu" ? Menu() : m == "ending" ? Ending() : m == "items" ? Items() : m == "reload" ? Reload() : m == "blast" ? Blast() : m == "rifle" ? Rifle() : m == "stealth" ? Stealth() : m == "ghost" ? Ghost() : m == "migrate" ? Migrated() : m == "tour1" ? Tour(1) : m == "tour2" ? Tour(2) : m == "tour0" || m == "touror" ? Tour(0) : Perf();
            yield return StartCoroutine(run);
            Finish();
        }

        void Finish()
        {
            Check("sem erros no console", errors == 0, errors + " erros");
            var sb = new StringBuilder();
            sb.AppendLine("modo=" + AutoTestArgs.Mode + " ok=" + passes + " falhas=" + fails + " gpu=" + SystemInfo.graphicsDeviceName + " tela=" + Screen.width + "x" + Screen.height);
            foreach (var l in lines) sb.AppendLine(l);
            if (log.Length > 0) sb.AppendLine("---- erros").Append(log);
            File.WriteAllText(Path.Combine(dir, AutoTestArgs.Mode + "_relatorio.txt"), sb.ToString());
            Application.Quit(fails > 0 ? 1 : 0);
        }

        IEnumerator LoadGame(string scene)
        {
            GameManager.I.Load(scene);
            float t = Time.realtimeSinceStartup;
            while ((SceneManager.GetActiveScene().name != scene || GameManager.I.Loading || LevelManager.I == null || !LevelManager.I.Ready) && Time.realtimeSinceStartup - t < 60f) yield return null;
            yield return new WaitForSeconds(0.9f);
        }
        IEnumerator Until(Func<bool> c, float max) { float t = Time.time; while (!c() && Time.time - t < max) yield return null; }

        void FrameReport(string name, out float avg, out float low)
        {
            var f = new List<float>(frames); f.Sort(); float sum = 0f; foreach (var x in f) sum += x;
            avg = f.Count / Mathf.Max(sum, 0.001f); low = f.Count > 0 ? 1f / f[Mathf.Clamp((int)(f.Count * 0.99f), 0, f.Count - 1)] : 0f;
            Info(name + ": média " + avg.ToString("0") + " FPS, 1% pior " + low.ToString("0") + " FPS, " + f.Count + " quadros");
            frames.Clear();
        }

        // ------------------------------------------------------------------ arena
        Enemy Spawn(EnemyKind k, Vector3 p, bool ai = true)
        {
            if (NavMesh.SamplePosition(p, out var h, 4f, NavMesh.AllAreas)) p = h.position;
            var go = Instantiate(GameAssets.I.enemyPrefabs[(int)k], p, Quaternion.LookRotation(MathUtil.Flat(PlayerRig.I.transform.position - p)));
            var e = go.GetComponent<Enemy>(); e.brain.enabled = ai; return e;
        }
        IEnumerator AimAt(Vector3 p, float time = 0.12f)
        {
            GameInput.Bot.active = true; var c = PlayerRig.I.cam; Vector3 d = p - PlayerRig.I.EyePosition;
            c.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
            yield return null; yield return new WaitForSeconds(time);
        }
        IEnumerator Click(bool cast = false) { if (cast) GameInput.Bot.cast = true; else GameInput.Bot.fire = true; yield return null; yield return null; GameInput.Bot.cast = GameInput.Bot.fire = false; }
        IEnumerator Press(UnityEngine.InputSystem.InputAction a, float wait) { GameInput.Bot.Press(a); yield return new WaitForSeconds(wait); }
        void Clear() { foreach (var e in FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Destroy(e.gameObject); foreach (var z in FindObjectsByType<EncounterZone>(FindObjectsSortMode.None)) z.gameObject.SetActive(false); }

        IEnumerator Arena()
        {
            yield return LoadGame(GameManager.Arena);
            Check("cena da arena carregada", LevelManager.I != null && LevelManager.I.Ready); Check("NavMesh presente", NavMesh.SamplePosition(PlayerRig.I.transform.position, out _, 3f, NavMesh.AllAreas));
            var p = PlayerRig.I; GameInput.Bot.active = true; Clear(); yield return null;
            p.vitals.Invulnerable = true;
            var start = LevelManager.I.playerStart; Vector3 fwd = start.forward, at = start.position;
            yield return AimAt(p.EyePosition + fwd * 10f); yield return Shot("revolver");

            // Poses isoladas dos inimigos.
            for (int k = 0; k < 5; k++)
            {
                var e = Spawn((EnemyKind)k, at + fwd * 3f, false); yield return new WaitForSeconds(0.4f); yield return AimAt(e.Center + Vector3.up * 0.1f); yield return Shot("inimigo_" + e.data.kind);
                Destroy(e.gameObject); yield return null;
            }
            // Dano localizado do revólver.
            var d = Spawn(EnemyKind.Deformado, at + fwd * 5f, false); yield return new WaitForSeconds(0.3f);
            float hp = d.Health; yield return AimAt(d.Center); yield return Click(); yield return Shot("tiro_tronco"); yield return new WaitForSeconds(0.4f);
            Check("revólver no tronco", Mathf.Abs(hp - d.Health - GameAssets.I.revolver.damage) < 1.5f, hp + " → " + d.Health);
            Check("arma gastou munição", p.inventory.Mag(WeaponKind.Revolver) == 5, "tambor " + p.inventory.Mag(WeaponKind.Revolver));
            Destroy(d.gameObject); yield return null;
            var a = Spawn(EnemyKind.Atirador, at + fwd * 6f, false); yield return new WaitForSeconds(0.3f); yield return AimAt(a.head.position + Vector3.up * 0.08f); yield return Click(); yield return null; yield return Shot("tiro_cabeca"); yield return new WaitForSeconds(0.35f);
            Check("headshot do revólver mata o atirador", !a.Alive, "vida " + a.Health); yield return new WaitForSeconds(0.7f); yield return Shot("ragdoll"); Destroy(a.gameObject);
            // Recarga + poder simultâneo.
            GameInput.Bot.Press(GameInput.Reload); yield return new WaitForSeconds(0.7f);
            Check("recarga do revólver iniciou", p.weapons.Active.Reloading); float mana = p.vitals.Mana; yield return Shot("recarga_revolver"); yield return Click(true); yield return Shot("recarga_com_poder"); yield return new WaitForSeconds(0.1f);
            Check("poder funciona durante a recarga", p.vitals.Mana < mana && p.weapons.Active.Reloading, "mana " + mana + " → " + p.vitals.Mana);
            yield return new WaitForSeconds(0.45f); yield return Shot("recarga_revolver_b"); yield return Until(() => !p.weapons.Active.Reloading, 3f); Check("recarga completa 6 balas", p.inventory.Mag(WeaponKind.Revolver) == 6);
            // Eletricidade em cadeia.
            p.vitals.Restore(100f, 100f); var g = new[] { Spawn(EnemyKind.Deformado, at + fwd * 6f, false), Spawn(EnemyKind.Deformado, at + fwd * 7.5f + start.right * 1.8f, false), Spawn(EnemyKind.Atirador, at + fwd * 7.5f - start.right * 1.8f, false) }; yield return new WaitForSeconds(1f);
            yield return AimAt(g[0].Center); GameInput.Bot.cast = true; yield return null; yield return new WaitForSeconds(0.13f); GameInput.Bot.cast = false; yield return Shot("choque"); yield return new WaitForSeconds(0.25f);
            int shocked = 0; foreach (var e in g) if (e.Stunned || e.Health < e.data.health) shocked++; Check("descarga atinge até 3 alvos", shocked == 3, shocked + " alvos"); foreach (var e in g) Destroy(e.gameObject); yield return null;
            // Levitação.
            yield return Press(GameInput.Power2, 0.6f); yield return Shot("mao_levitacao"); p.vitals.Restore(100f, 100f); g = new[] { Spawn(EnemyKind.Deformado, at + fwd * 5f, false), Spawn(EnemyKind.Cao, at + fwd * 6f + start.right, false) }; yield return new WaitForSeconds(0.4f); yield return AimAt(g[0].Center);
            hp = g[0].Health; float y0 = g[0].transform.position.y; yield return Click(true); yield return new WaitForSeconds(1.1f); yield return Shot("levitacao"); Check("levitação ergue o alvo", g[0].transform.position.y - y0 > 1f, (g[0].transform.position.y - y0).ToString("0.00") + " m");
            yield return AimAt(g[0].Center); yield return Click(); yield return new WaitForSeconds(0.2f); yield return Until(() => g[0] == null || !g[0].move.Airborne, 5f); yield return new WaitForSeconds(0.4f); Check("queda e tiros causam dano", g[0].Health < hp - 20f, hp + " → " + g[0].Health); foreach (var e in g) Destroy(e.gameObject); yield return null;
            // Congelamento.
            yield return Press(GameInput.Power3, 0.6f); yield return Shot("mao_gelo"); p.vitals.Restore(100f, 100f); var f = Spawn(EnemyKind.Executor, at + fwd * 5f, false); yield return new WaitForSeconds(0.6f); yield return AimAt(f.Center); yield return Click(true); yield return new WaitForSeconds(0.3f); yield return Shot("congelado"); Check("congelamento prende o alvo", f.Frozen);
            hp = f.Health; yield return AimAt(f.Center); yield return Click(); yield return new WaitForSeconds(0.3f); Check("alvo congelado recebe +50%", Mathf.Abs(hp - f.Health - GameAssets.I.revolver.damage * 1.5f) < 3f, hp + " → " + f.Health); Destroy(f.gameObject); yield return null;
            // Escopeta.
            yield return Press(GameInput.Weapon2, 0.7f); yield return AimAt(p.EyePosition + fwd * 10f); yield return Shot("escopeta"); var b = Spawn(EnemyKind.Deformado, at + fwd * 2.6f, false); yield return new WaitForSeconds(0.3f); yield return AimAt(b.Center); yield return Click(); yield return Shot("escopeta_tiro"); Check("escopeta mata de perto", !b.Alive, "vida " + b.Health);
            for (int i = 0; i < 5; i++) { yield return new WaitForSeconds(0.1f); yield return Shot("alavanca_" + i); } yield return new WaitForSeconds(0.8f); yield return Shot("corpo");
            GameInput.Bot.Press(GameInput.Reload); yield return new WaitForSeconds(0.55f); yield return Shot("recarga_escopeta"); yield return Until(() => !p.weapons.Active.Reloading, 5f); Check("recarga da escopeta completa", p.inventory.Mag(WeaponKind.Shotgun) == GameAssets.I.shotgun.magazine, "tubo " + p.inventory.Mag(WeaponKind.Shotgun)); Destroy(b.gameObject);
            // Movimento.
            p.Teleport(at, start.eulerAngles.y); yield return new WaitForSeconds(0.3f); GameInput.Bot.move = Vector2.up; yield return new WaitForSeconds(0.6f); float walk = p.motor.PlanarSpeed; p.Teleport(at, start.eulerAngles.y); GameInput.Bot.run = true; yield return new WaitForSeconds(0.6f); float run = p.motor.PlanarSpeed; GameInput.Bot.move = Vector2.zero; GameInput.Bot.run = false;
            Check("velocidade ao andar", Mathf.Abs(walk - p.motor.data.walkSpeed) < 0.4f, walk.ToString("0.0")); Check("velocidade ao correr", Mathf.Abs(run - p.motor.data.runSpeed) < 0.5f, run.ToString("0.0"));
            yield return new WaitForSeconds(0.3f); float gy = p.transform.position.y, top = 0f; GameInput.Bot.Press(GameInput.Jump); for (float t = 0; t < 0.8f; t += Time.deltaTime) { top = Mathf.Max(top, p.transform.position.y - gy); yield return null; } Check("altura do salto", Mathf.Abs(top - p.motor.data.jumpHeight) < 0.2f, top.ToString("0.00"));
            GameInput.Bot.crouch = true; yield return new WaitForSeconds(0.5f); Check("agachar", p.motor.Crouching && p.motor.Height < 1.3f, p.motor.Height.ToString("0.00")); GameInput.Bot.crouch = false; yield return new WaitForSeconds(0.4f);
            // Consumíveis.
            p.vitals.Restore(30f, 10f); int mk = p.inventory.Medkits; yield return Press(GameInput.Medkit, 1f); Check("kit médico cura", p.vitals.Health > 60f && p.inventory.Medkits == mk - 1, "vida " + p.vitals.Health); yield return Press(GameInput.Potion, 1f); Check("poção restaura mana", p.vitals.Mana > 45f, "mana " + p.vitals.Mana);
            // Luta completa: cada tipo com IA ativa, depois grupo misto.
            p.vitals.Restore(100f, 100f); p.vitals.Invulnerable = false; float taken = 0f; void Took(float v, Vector3 s) => taken += v; GameEvents.PlayerDamaged += Took;
            for (int k = 0; k < 5; k++)
            {
                p.vitals.Restore(100f, 100f); p.Teleport(at, start.eulerAngles.y); taken = 0f; var e = Spawn((EnemyKind)k, at + fwd * 9f); e.brain.Engage(true); GameInput.Bot.move = Vector2.zero; float t0 = Time.time; yield return Until(() => taken > 0f || !p.vitals.Alive, 14f);
                Check("IA ataca: " + e.data.displayName, taken > 0f, "dano " + taken + " em " + (Time.time - t0).ToString("0.0") + " s"); yield return AimAt(e.Center, 0.02f); yield return Shot("ataque_" + e.data.kind); if (!p.vitals.Alive) break; Destroy(e.gameObject); yield return null;
            }
            p.vitals.Restore(100f, 100f); p.inventory.Restore(new InventoryState { medkits = 3, potions = 3, revolverReserve = 72, shotgunMag = 6, shotgunReserve = 36, hasShotgun = true, hasLevitate = true, hasFreeze = true, hasRifle = true, rifleMag = 5, rifleReserve = 10 }); p.Teleport(at, start.eulerAngles.y);
            var group = new List<Enemy>(); for (int i = 0; i < 6; i++) { var e = Spawn((EnemyKind)(i % 4), at + fwd * (8f + i % 3 * 2f) + start.right * (i % 2 == 0 ? -3f : 3f)); e.brain.Engage(true); group.Add(e); }
            var bot = gameObject.AddComponent<BotPlayer>(); sampling = true; float tb = Time.time; float ns = Time.time + 2f; int sh = 0; while (p.vitals.Alive && group.Exists(e => e != null && e.Alive) && Time.time - tb < 70f) { if (Time.time > ns && sh < 6) { ns = Time.time + 2.2f; sh++; yield return Shot("luta"); } yield return null; }
            sampling = false; int dead = group.FindAll(e => e == null || !e.Alive).Count; Info("grupo misto: " + dead + "/6 mortos em " + (Time.time - tb).ToString("0.0") + " s, vida final " + p.vitals.Health.ToString("0")); Check("grupo misto pode ser vencido", dead >= 4); FrameReport("combate na arena", out float avg, out float low); Check("60 FPS no combate", avg >= 60f);
            Destroy(bot); GameEvents.PlayerDamaged -= Took;
        }

        // ------------------------------------------------------------------ fases
        IEnumerator Level(int n)
        {
            SaveSystem.NewGame(); GameManager.I.StartLevel(n); string scene = n == 1 ? GameManager.Level1 : GameManager.Level2;
            float rt = Time.realtimeSinceStartup; while ((SceneManager.GetActiveScene().name != scene || GameManager.I.Loading || LevelManager.I == null || !LevelManager.I.Ready) && Time.realtimeSinceStartup - rt < 60f) yield return null;
            float speed = float.Parse(AutoTestArgs.Get("-speed", "1"), System.Globalization.CultureInfo.InvariantCulture); TimeController.TestScale = speed;
            float limit = float.Parse(AutoTestArgs.Get("-limit", "900")); int deaths = 0; bool god = AutoTestArgs.Get("-god", "0") == "1";
            var count = LevelManager.I.EnemyCount(); Check("total de inimigos da fase", count.total == GameManager.EnemiesIn(n), count.total.ToString()); Check("todos os inimigos já estão na fase ao carregar", Enemy.Active.Count == count.total, Enemy.Active.Count.ToString());
            float t0 = Time.time, nextShot = 0f, nextLog = 0f; string status = ""; sampling = speed <= 1.01f; int stuck = 0; float lastFlagT = Time.time; string lastObj = "";
            var hurt = new Dictionary<string, float>(); int leftWas = 999, maxAlert = 0; float byBlast = 0f;
            void Took(float v, Vector3 src)
            {
                Enemy who = null; float bd = 2.5f; foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) { float dd = Vector3.Distance(e.transform.position, src); if (dd < bd) { bd = dd; who = e; } }
                string key = who != null ? who.data.displayName : "outro"; hurt.TryGetValue(key, out float o); hurt[key] = o + v; if (who == null) byBlast += v;
            }
            GameEvents.PlayerDamaged += Took; int Alert() { int c = 0; foreach (var e in Enemy.Active) if (e.Alive && e.brain.Senses.Alerted) c++; return c; }
            BotPlayer bot = null; GameManager gm = GameManager.I; bool finished = false; RunStats st = null;
            while (Time.time - t0 < limit)
            {
                var p = PlayerRig.I;
                if (LevelManager.I != null && LevelManager.I.Finished) { finished = true; st = LevelManager.I.Stats; break; }
                if (gm.Loading || p == null || LevelManager.I == null || !LevelManager.I.Ready) { yield return null; continue; }
                if (!p.vitals.Alive) { deaths++; { string parts = ""; foreach (var h in hurt) parts += " " + h.Key + " " + h.Value.ToString("0"); Info("morte em " + (Time.time - t0).ToString("0") + " s em " + p.transform.position.ToString("0") + "; alertas " + Alert() + "; dano acumulado:" + parts + "; objetivo: " + LevelManager.I.CurrentObjective); lastFlagT = Time.time; } if (bot != null) { stuck += bot.Stuck; Destroy(bot); bot = null; } yield return Shot("morte"); if (deaths > 6) break; yield return new WaitForSeconds(2.2f); gm.ReloadCheckpoint(); yield return new WaitForSeconds(1.5f); continue; }
                if (bot == null) { bot = p.gameObject.AddComponent<BotPlayer>(); bot.aimError = float.Parse(AutoTestArgs.Get("-aim", "1.6"), System.Globalization.CultureInfo.InvariantCulture); }
                if (god) p.vitals.Restore(100f, p.vitals.Mana);
                if (LevelManager.I.CurrentObjective != lastObj) { lastObj = LevelManager.I.CurrentObjective; lastFlagT = Time.time; Info((Time.time - t0).ToString("0") + " s: " + lastObj); }
                { int l = LevelManager.I.EnemyCount().left; if (l != leftWas) { leftWas = l; lastFlagT = Time.time; } maxAlert = Mathf.Max(maxAlert, Alert()); }
                if (Time.time - lastFlagT > 170f) { Info("sem progresso há 170 s: " + bot.Status + " em " + p.transform.position); break; }
                if (Time.time > nextLog) { nextLog = Time.time + 15f; Info("t=" + (Time.time - t0).ToString("0") + " vida " + p.vitals.Health.ToString("0") + " mana " + p.vitals.Mana.ToString("0") + " bala " + p.inventory.Reserve(WeaponKind.Revolver) + "/" + p.inventory.Reserve(WeaponKind.Shotgun) + " kit " + p.inventory.Medkits + " poc " + p.inventory.Potions + " vivos " + LevelManager.I.EnemyCount().left + " | " + bot.Status + " @" + p.transform.position.ToString("0")); }
                if (Time.time > nextShot) { nextShot = Time.time + 11f * speed; yield return Shot("jogo"); }
                yield return null;
            }
            GameEvents.PlayerDamaged -= Took; { string parts = ""; foreach (var h in hurt) parts += " " + h.Key + " " + h.Value.ToString("0"); if (PlayerRig.I != null) Info("fuzil: " + (PlayerRig.I.inventory.HasRifle ? "obtido, balas restantes " + (PlayerRig.I.inventory.Mag(WeaponKind.Rifle) + PlayerRig.I.inventory.Reserve(WeaponKind.Rifle)) : "não obtido")); Info("dano por origem:" + parts + "; máximo de alertas ao mesmo tempo " + maxAlert); }
            sampling = false; TimeController.TestScale = 1f; st ??= LevelManager.I != null ? LevelManager.I.Stats : new RunStats();
            Check("fase concluída pelo jogador automático", finished, status); Info("tempo " + (Time.time - t0).ToString("0") + " s, mortes " + deaths + ", abates " + st.kills + ", headshots " + st.headshots + ", precisão " + st.Accuracy.ToString("P0") + ", dano sofrido " + st.damageTaken.ToString("0") + ", poderes " + st.powersUsed + ", travadas " + (stuck + (bot != null ? bot.Stuck : 0)));
            Check("todos os inimigos eliminados", st.kills >= count.total, st.kills + "/" + count.total); if (speed <= 1.01f) { FrameReport("fase " + n, out float avg, out _); Check("média acima de 60 FPS", avg >= 60f); }
            if (!finished) yield break;
            if (n == 1)
            {
                yield return new WaitForSecondsRealtime(3f); yield return Shot("conclusao");
                var kept = JsonUtility.ToJson(SaveSystem.Current.inventory); Check("fase 2 liberada no salvamento", SaveSystem.Current.level == 2 && SaveSystem.Current.highestLevel == 2);
                GameManager.I.Continue(); rt = Time.realtimeSinceStartup;
                while ((SceneManager.GetActiveScene().name != GameManager.Level2 || GameManager.I.Loading || LevelManager.I == null || !LevelManager.I.Ready) && Time.realtimeSinceStartup - rt < 30f) yield return null;
                var got = PlayerRig.I != null ? JsonUtility.ToJson(PlayerRig.I.inventory.Capture()) : ""; Check("inventário segue para a fase 2", got == kept, got == kept ? "" : kept + " | " + got);
            }
            else
            {
                rt = Time.realtimeSinceStartup; while (SceneManager.GetActiveScene().name != GameManager.EndingScene && Time.realtimeSinceStartup - rt < 20f) yield return null;
                Check("encerramento aberto ao embarcar", SceneManager.GetActiveScene().name == GameManager.EndingScene); yield return new WaitForSecondsRealtime(3f); yield return Shot("conclusao");
            }
        }

        /// <summary>Fotografa pontos fixos da fase, em altura de jogador, sem inimigos ativos.</summary>
        IEnumerator Tour(int n)
        {
            SaveSystem.NewGame(); string scene = n == 0 ? GameManager.Arena : n == 1 ? GameManager.Level1 : GameManager.Level2; if (n > 0) GameManager.I.StartLevel(n); else GameManager.I.Load(scene);
            float rt = Time.realtimeSinceStartup; while ((SceneManager.GetActiveScene().name != scene || GameManager.I.Loading || LevelManager.I == null || !LevelManager.I.Ready) && Time.realtimeSinceStartup - rt < 60f) yield return null;
            GameInput.Bot.active = true; PlayerRig.I.vitals.Invulnerable = true; if (AutoTestArgs.Get("-enemies", "0") == "0") foreach (var e in Enemy.Active.ToArray()) e.gameObject.SetActive(false);
            var pts = new List<Transform>(); foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("Tour_")) pts.Add(t); pts.Sort((x, y) => string.CompareOrdinal(x.name, y.name)); int from = int.Parse(AutoTestArgs.Get("-from", "0")), to = int.Parse(AutoTestArgs.Get("-to", "999"));
            for (int i = from; i < pts.Count && i <= to; i++) { PlayerRig.I.Teleport(pts[i].position, pts[i].eulerAngles.y); yield return new WaitForSeconds(0.9f); frames.Clear(); sampling = true; yield return new WaitForSeconds(0.5f); sampling = false; FrameReport(pts[i].name, out _, out _); yield return Shot(pts[i].name); }
            Check("pontos fotografados", pts.Count > 0, pts.Count.ToString());
        }

        IEnumerator Menu()
        {
            float rt = Time.realtimeSinceStartup; while (SceneManager.GetActiveScene().name != GameManager.Menu && Time.realtimeSinceStartup - rt < 20f) yield return null; yield return new WaitForSeconds(2.5f); yield return Shot("menu");
            Check("cena do menu", SceneManager.GetActiveScene().name == GameManager.Menu);
            foreach (var label in AutoTestArgs.Get("-press", "CONFIGURAÇÕES|VÍDEO|CONTROLES|VOLTAR|CRÉDITOS|VOLTAR|SELEÇÃO DE FASE|VOLTAR").Split('|')) { bool ok = Push(label); Check("botão " + label, ok); yield return new WaitForSeconds(0.6f); yield return Shot("menu_" + label.Replace(' ', '_')); }
            SaveSystem.NewGame(); yield return LoadGame(GameManager.Level1); Check("novo jogo abre a fase 1", LevelManager.I != null && LevelManager.I.levelIndex == 1); GameManager.I.SetPause(true); yield return new WaitForSecondsRealtime(0.5f); yield return Shot("pausa"); Check("pausa congela o tempo", Time.timeScale == 0f); GameManager.I.SetPause(false); yield return null;
            // Salvamento: checkpoint, morte e retorno com o mesmo inventário.
            var cp = FindAnyObjectByType<Checkpoint>(); var p = PlayerRig.I; p.inventory.Collect(ItemKind.RevolverAmmo, 7); int res = p.inventory.Reserve(WeaponKind.Revolver); LevelManager.I.ReachCheckpoint(cp); Check("checkpoint gravado", SaveSystem.Current.checkpoint == cp.id); p.vitals.Damage(999f, p.transform.position + Vector3.forward, DamageType.Melee); yield return new WaitForSeconds(2.6f); yield return Shot("morte"); Check("jogador morreu", !p.vitals.Alive);
            GameManager.I.ReloadCheckpoint(); yield return new WaitForSeconds(0.6f); while (GameManager.I.Loading) yield return null; yield return new WaitForSeconds(0.8f); p = PlayerRig.I; Check("retorno ao checkpoint", p.vitals.Alive && Vector3.Distance(p.transform.position, FindCp(SaveSystem.Current.checkpoint)) < 2.5f); Check("inventário restaurado", p.inventory.Reserve(WeaponKind.Revolver) == res, p.inventory.Reserve(WeaponKind.Revolver) + "/" + res);
        }
        static Vector3 FindCp(string id) { foreach (var c in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None)) if (c.id == id) return c.spawn.position; return Vector3.one * 999f; }
        static bool Push(string label)
        {
            foreach (var b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) { var t = b.GetComponentInChildren<UnityEngine.UI.Text>(); if (t != null && t.text.Trim().ToUpperInvariant() == label && b.interactable) { b.onClick.Invoke(); return true; } }
            return false;
        }

        IEnumerator Ending()
        {
            SaveSystem.Current.previousStats = new RunStats { time = 730f, kills = 75, headshots = 31, shots = 160, hits = 108, powersUsed = 22, secrets = 4, deaths = 1 };
            GameManager.I.Load(GameManager.EndingScene); yield return new WaitForSeconds(2f); for (int i = 0; i < 6; i++) { yield return Shot("final"); yield return new WaitForSeconds(4.6f); } yield return new WaitForSeconds(4f); yield return Shot("final_tela"); Check("cena final", SceneManager.GetActiveScene().name == GameManager.EndingScene);
        }

        /// <summary>Percepção: cone de visão, tempo até notar, audição, grito, sono e volta ao posto.</summary>
        IEnumerator Stealth()
        {
            yield return LoadGame(GameManager.Arena); Clear(); yield return null; GameInput.Bot.active = true; var p = PlayerRig.I; p.vitals.Invulnerable = true; var start = LevelManager.I.playerStart; Vector3 fwd = start.forward, right = start.right, at = start.position;
            Enemy Put(EnemyKind k, Vector3 pos, Vector3 look, bool sleep = false) { var e = Spawn(k, pos); e.transform.rotation = Quaternion.LookRotation(look); e.brain.Post(); e.brain.asleep = sleep; return e; }
            IEnumerator Reset(Vector3 pos) { foreach (var e in Enemy.Active.ToArray()) Destroy(e.gameObject); GameInput.Bot.move = Vector2.zero; GameInput.Bot.crouch = GameInput.Bot.run = false; p.Teleport(pos, start.eulerAngles.y); yield return new WaitForSeconds(0.35f); }
            float saw = -1f; IEnumerator Watch(Enemy e, float max) { saw = -1f; float t0 = Time.time; while (Time.time - t0 < max) { if (e.brain.Senses.Alerted) { saw = Time.time - t0; yield break; } yield return null; } }
            // Tempo até notar, em pé e agachado, parado na frente.
            float near = 0f, far = 0f, low = 0f; Vector3 clear = at + fwd * 17f; for (int i = -8; i <= 8; i++) { Vector3 c = at + fwd * 17f + right * i; if (NavMesh.SamplePosition(c, out var nh, 0.4f, NavMesh.AllAreas) && !Physics.Linecast(nh.position + Vector3.up * 1.6f, p.ChestPosition, Layers.Sight) && !Physics.Linecast(nh.position + Vector3.up * 1.6f, at + Vector3.up * 0.3f, Layers.Sight)) { clear = nh.position; break; } } Info("posto distante a " + Vector3.Distance(clear, at).ToString("0") + " m");
            for (int i = 0; i < 3; i++) { yield return Reset(at); var e = Put(EnemyKind.Deformado, at + fwd * 5f, -fwd); yield return Watch(e, 5f); near += saw < 0f ? 9f : saw; yield return Reset(at); e = Put(EnemyKind.Atirador, clear, -fwd); e.transform.rotation = Quaternion.LookRotation(MathUtil.Flat(at - clear)); e.brain.Post(); yield return Watch(e, 7f); far += saw < 0f ? 9f : saw; yield return Reset(at); GameInput.Bot.crouch = true; yield return new WaitForSeconds(0.4f); e = Put(EnemyKind.Deformado, at + fwd * 5f, -fwd); yield return Watch(e, 5f); low += saw < 0f ? 9f : saw; }
            near /= 3f; far /= 3f; low /= 3f; Check("de perto percebe em cerca de meio segundo", near > 0.3f && near < 1f, near.ToString("0.00") + " s"); Check("de longe demora mais", far > near + 0.4f && far < 3.5f, far.ToString("0.00") + " s"); Check("agachado demora mais para ser notado", low > near * 1.3f, low.ToString("0.00") + " s");
            // De costas.
            yield return Reset(at); var g = Put(EnemyKind.Atirador, at + fwd * 6f, fwd); GameInput.Bot.crouch = true; float side = 1f, tw = Time.time; while (Time.time - tw < 7f) { if (Vector3.Dot(p.transform.position - at, right) * side > 3f) side = -side; GameInput.Bot.move = new Vector2(side, 0f); yield return null; } Check("passar agachado pelas costas não é notado", !g.brain.Senses.Alerted && g.brain.State == EnemyStateId.Idle, g.brain.State.ToString()); yield return Shot("costas");
            yield return Reset(at); g = Put(EnemyKind.Atirador, at + fwd * 6f, fwd); p.cam.SetLook(start.eulerAngles.y, 0f); GameInput.Bot.move = Vector2.up; GameInput.Bot.run = true; yield return Until(() => g.brain.State != EnemyStateId.Idle, 2f); GameInput.Bot.move = Vector2.zero; GameInput.Bot.run = false; Check("correr atrás dele é ouvido", g.brain.State != EnemyStateId.Idle, g.brain.State.ToString());
            // Tiro: vai até o som, sem saber a posição exata; depois volta ao posto.
            yield return Reset(at); g = Put(EnemyKind.Deformado, at + fwd * 14f, fwd); Vector3 home = g.transform.position; yield return new WaitForSeconds(0.3f); yield return AimAt(p.EyePosition - fwd * 5f); yield return Click(); yield return new WaitForSeconds(0.15f); float err = Vector3.Distance(g.brain.NoisePoint, p.transform.position); Check("tiro faz investigar o som", g.brain.State == EnemyStateId.Investigate && !g.brain.Senses.Alerted, g.brain.State + ", erro " + err.ToString("0.0") + " m");
            p.vitals.Invulnerable = true; p.Teleport(at + Vector3.up * 0.1f - fwd * 0.5f, start.eulerAngles.y); foreach (var e in new[] { g }) { e.brain.Senses.Alerted = false; } p.Teleport(at + new Vector3(0f, 60f, 0f), 0f); p.motor.enabled = false; yield return Until(() => g.brain.State == EnemyStateId.Idle && !g.brain.Returning && Vector3.Distance(g.transform.position, home) < 1.7f && Time.time > 0f, 60f); yield return new WaitForSeconds(0.5f); Check("sem achar ninguém volta ao posto", Vector3.Distance(g.transform.position, home) < 1.8f, Vector3.Distance(g.transform.position, home).ToString("0.0") + " m, " + g.brain.State); p.motor.enabled = true;
            // Grito alcança só quem está perto.
            yield return Reset(at); var a = Put(EnemyKind.Deformado, at + fwd * 6f, -fwd); var n1 = Put(EnemyKind.Deformado, at + fwd * 11f, fwd); var n2 = Put(EnemyKind.Deformado, at + fwd * 21f, fwd); yield return Watch(a, 4f); yield return new WaitForSeconds(0.3f); bool instant = n1.brain.Senses.Alerted; yield return new WaitForSeconds(1.4f); Check("grito chega com atraso a quem está perto", n1.brain.Senses.Alerted, "na hora: " + instant + ", distância " + Vector3.Distance(a.transform.position, n1.transform.position).ToString("0")); Check("grito não alcança quem está longe", !n2.brain.Senses.Alerted);
            // Cão dormindo.
            yield return Reset(at); g = Put(EnemyKind.Cao, at + fwd * 3.4f, right, true); yield return new WaitForSeconds(0.6f); yield return AimAt(g.transform.position + Vector3.up * 0.3f); yield return Shot("cao_dormindo"); yield return new WaitForSeconds(2f); Check("cão dormindo não vê o jogador parado à frente", g.brain.asleep && !g.brain.Senses.Alerted); GameInput.Bot.move = Vector2.right; GameInput.Bot.run = true; yield return Until(() => !g.brain.asleep, 2f); GameInput.Bot.move = Vector2.zero; GameInput.Bot.run = false; Check("barulho perto acorda o cão", !g.brain.asleep); yield return new WaitForSeconds(0.25f); yield return Shot("cao_acordando");
            // Preso em sala trancada.
            yield return Reset(at); g = Put(EnemyKind.Deformado, at + fwd * 6f, -fwd); g.brain.Held = true; yield return AimAt(p.EyePosition - fwd * 5f); yield return Click(); yield return new WaitForSeconds(1.5f); bool still = !g.brain.Senses.Alerted && g.brain.State == EnemyStateId.Idle; g.brain.Release(); yield return null; Check("defesa: espera trancado e sai no alarme", still && g.brain.State == EnemyStateId.Chase, g.brain.State.ToString());
            // Salvamento antigo.
            var old = new SaveData { version = 1, level = 2, checkpoint = "galeria", highestLevel = 2, hasRun = true, inventory = new InventoryState { hasShotgun = true, hasFreeze = true, revolverReserve = 31, medkits = 2 } }; old.consumed.Add("Level02_e10"); SaveSystem.Migrate(old); Check("salvamento antigo volta ao início do setor com tudo", old.version == 2 && old.level == 2 && old.checkpoint == "" && old.consumed.Count == 0 && old.inventory.revolverReserve == 31 && old.levelStart.hasFreeze && old.levelStart.medkits == 2);
        }

        /// <summary>Abre uma cópia de um salvamento antigo de verdade e continua o jogo.</summary>
        IEnumerator Migrated()
        {
            string json = System.IO.File.ReadAllText(AutoTestArgs.Get("-savefile", "")); var raw = JsonUtility.FromJson<SaveData>(json); SaveSystem.LoadText(json); GameManager.I.Continue(); yield return null;
            float rt = Time.realtimeSinceStartup; while ((GameManager.I.Loading || LevelManager.I == null || !LevelManager.I.Ready) && Time.realtimeSinceStartup - rt < 30f) yield return null; yield return new WaitForSeconds(0.6f);
            var p = PlayerRig.I; var a = raw.inventory; var b = p.inventory.Capture(); Info("antes: " + JsonUtility.ToJson(a)); Info("depois: " + JsonUtility.ToJson(b));
            Check("mesmo setor", LevelManager.I.levelIndex == raw.level); Check("volta ao início do setor", Vector3.Distance(p.transform.position, LevelManager.I.playerStart.position) < 1f); Check("todos os inimigos presentes", Enemy.Active.Count == GameManager.EnemiesIn(raw.level), Enemy.Active.Count.ToString());
            Check("armas, poderes e itens mantidos", a.hasShotgun == b.hasShotgun && a.hasLevitate == b.hasLevitate && a.hasFreeze == b.hasFreeze && b.health > 99f && b.medkits >= Mathf.Max(2, a.medkits) && b.potions >= Mathf.Max(2, a.potions) && a.revolverMag == b.revolverMag && b.revolverReserve >= Mathf.Max(24, a.revolverReserve) && a.shotgunMag == b.shotgunMag && a.shotgunReserve == b.shotgunReserve); yield return Shot("inicio");
        }

        /// <summary>Atravessa salas reais agachado, pela rota mais curta, e conta quem percebeu.</summary>
        IEnumerator Ghost()
        {
            GameInput.Bot.active = true;
            foreach (var (level, name, from, to) in new[] { (1, "enfermaria", new Vector3(-2f, 0.1f, 1f), new Vector3(0f, 0.1f, 15f)), (1, "refeitório", new Vector3(29.4f, 0.1f, 56f), new Vector3(36.2f, 0.1f, 45.2f)), (1, "máquinas", new Vector3(36.2f, -2.9f, 32f), new Vector3(27f, -2.9f, 24f)), (2, "transferência", new Vector3(0f, 0.1f, 1f), new Vector3(-1.6f, 0.1f, 17.4f)), (2, "galeria", new Vector3(4f, 0.1f, 17.6f), new Vector3(4f, 0.1f, 49f)) })
            {
                int clean = 0, tries = 4; string log = "";
                for (int i = 0; i < tries; i++)
                {
                    SaveSystem.NewGame(); GameManager.I.StartLevel(level); yield return null; float rt = Time.realtimeSinceStartup; while ((GameManager.I.Loading || LevelManager.I == null || !LevelManager.I.Ready) && Time.realtimeSinceStartup - rt < 30f) yield return null;
                    TimeController.TestScale = 4f; var p = PlayerRig.I; p.vitals.Invulnerable = true; GameInput.Bot.active = true; GameInput.Bot.crouch = true; yield return new WaitForSeconds(0.3f + i * 1.7f); p.Teleport(from, 0f); var bot = p.gameObject.AddComponent<BotPlayer>(); bot.fight = false; bot.sneak = true; bot.forcedGoal = to; float t0 = Time.time; int seen = 0; string who = "";
                    while (Time.time - t0 < 40f && Vector3.Distance(MathUtil.Flat(p.transform.position), MathUtil.Flat(to)) > 1.4f) { foreach (var e in Enemy.Active) if (e.Alive && e.brain.Senses.Alerted && !who.Contains(e.id)) { who += " " + e.id; seen++; } yield return null; }
                    if (seen == 0 && Time.time - t0 < 40f) clean++; log += " [" + (Time.time - t0).ToString("0") + " s," + (who == "" ? " ninguém" : who.Replace("Level0", "")) + "]"; Destroy(bot); yield return null; TimeController.TestScale = 1f;
                }
                Info(name + ": " + clean + "/" + tries + " travessias sem ser notado" + log); Check("dá para atravessar sem ser notado: " + name, clean > 0, clean + "/" + tries);
            }
        }

        /// <summary>Fuzil: dano em cada inimigo, atravessar corpos, troca de arma e ferrolho com a outra mão livre.</summary>
        IEnumerator Rifle()
        {
            yield return LoadGame(GameManager.Arena); Clear(); yield return null; GameInput.Bot.active = true; var p = PlayerRig.I; p.vitals.Invulnerable = true; var start = LevelManager.I.playerStart; Vector3 fwd = start.forward, right = start.right, at = start.position; float step = float.Parse(AutoTestArgs.Get("-step", "0.09"), System.Globalization.CultureInfo.InvariantCulture);
            void Fill(bool rifle = true) => p.inventory.Restore(new InventoryState { mana = 100f, revolverMag = 6, revolverReserve = 72, shotgunMag = 6, shotgunReserve = 36, hasShotgun = true, hasLevitate = true, hasFreeze = true, hasRifle = rifle, rifleMag = rifle ? 5 : 0, rifleReserve = rifle ? 10 : 0 });
            Fill(false); yield return Press(GameInput.Weapon3, 0.5f); Check("sem fuzil a tecla X não troca", p.weapons.Current == WeaponKind.Revolver); p.inventory.Collect(ItemKind.RiflePickup, 1); yield return new WaitForSeconds(0.6f); Check("fuzil pego já vem carregado", p.weapons.Current == WeaponKind.Rifle && p.inventory.Mag(WeaponKind.Rifle) == 5);
            Fill(); yield return Press(GameInput.Weapon3, 0.6f); Check("X seleciona o fuzil", p.weapons.Active.data.kind == WeaponKind.Rifle); yield return Press(GameInput.SwapWeapon, 0.6f); bool c1 = p.weapons.Current == WeaponKind.Revolver; yield return Press(GameInput.SwapWeapon, 0.6f); bool c2 = p.weapons.Current == WeaponKind.Shotgun; yield return Press(GameInput.SwapWeapon, 0.6f); Check("Q percorre as três armas", c1 && c2 && p.weapons.Current == WeaponKind.Rifle);
            // Ferrolho fotografado quadro a quadro, sem e com poder.
            foreach (bool cast in new[] { false, true })
            {
                Fill(); p.weapons.Select(WeaponKind.Rifle, true); yield return AimAt(p.EyePosition + fwd * 10f); yield return new WaitForSeconds(0.4f); if (!cast) yield return Shot("parado"); float mana = p.vitals.Mana, t0 = Time.time; yield return Click(); int n = 0; bool did = false;
                while (Time.time - t0 < 1.35f) { if (Time.time - t0 >= n * step) { yield return Shot((cast ? "poder_" : "ferrolho_") + n.ToString("00")); n++; } if (cast && !did && Time.time - t0 > 0.5f) { did = true; GameInput.Bot.cast = true; yield return null; yield return null; GameInput.Bot.cast = false; } yield return null; }
                Check(cast ? "poder sai durante o ferrolho" : "um tiro gasta uma bala", cast ? p.vitals.Mana < mana - 5f && !p.weapons.Active.Busy : p.inventory.Mag(WeaponKind.Rifle) == 4);
            }
            // Um tiro em cada parte do corpo de cada inimigo, com vida e distância variadas.
            for (int k = 0; k < 4; k++) for (int part = 0; part < 3; part++)
            {
                Fill(); p.weapons.Select(WeaponKind.Rifle, true); var e = Spawn((EnemyKind)k, at + fwd * 11f, false); yield return new WaitForSeconds(0.2f); Vector3 pt = part == 0 ? e.Center : part == 1 ? e.HeadPosition : System.Array.Find(e.GetComponentsInChildren<Hitbox>(), h => h.part == BodyPart.Leg).GetComponent<Collider>().bounds.center; yield return AimAt(pt, 0.05f); yield return Click(); yield return null; yield return null;
                if (part < 2) Check("um tiro mata " + e.data.displayName + (part == 0 ? " (tronco)" : " (cabeça)"), !e.Alive, "vida " + e.Health.ToString("0")); else Info(e.data.displayName + " na perna: vida " + e.Health.ToString("0") + "/" + e.data.health); if (k == 2 && part == 0) { yield return new WaitForSeconds(0.1f); yield return Shot("executor"); } Destroy(e.gameObject); yield return new WaitForSeconds(1.25f);
            }
            Fill(); p.weapons.Select(WeaponKind.Rifle, true); var a = Spawn(EnemyKind.Deformado, at + fwd * 6f, false); var b = Spawn(EnemyKind.Deformado, at + fwd * 7.4f, false); yield return new WaitForSeconds(0.3f); yield return AimAt(a.Center); yield return Click(); yield return null; yield return null; Check("a bala atravessa e mata dois em linha", !a.Alive && !b.Alive, a.Health + " / " + b.Health);
        }

        /// <summary>Explosões: barris, reação em cadeia, proteção das paredes e o Inchado.</summary>
        IEnumerator Blast()
        {
            yield return LoadGame(GameManager.Arena); Clear(); yield return null; GameInput.Bot.active = true; var p = PlayerRig.I; var start = LevelManager.I.playerStart; Vector3 fwd = start.forward, right = start.right, at = start.position;
            float taken = 0f; void Took(float v, Vector3 s) => taken += v; GameEvents.PlayerDamaged += Took;
            void Home() { p.Teleport(at, start.eulerAngles.y); p.vitals.Restore(100f, 100f); p.inventory.Restore(new InventoryState { mana = 100f, revolverMag = 6, revolverReserve = 72, hasLevitate = true, hasFreeze = true }); taken = 0f; }
            var bombs = new List<ExplosiveBarrel>(FindObjectsByType<ExplosiveBarrel>(FindObjectsSortMode.None)); Check("barris na arena", bombs.Count == 4, bombs.Count.ToString()); if (bombs.Count < 4) yield break;
            foreach (var x in bombs) x.transform.position += Vector3.up * 40f;
            void Put(ExplosiveBarrel x, Vector3 q) { NavMesh.SamplePosition(q, out var h, 3f, NavMesh.AllAreas); x.transform.position = h.position; Physics.SyncTransforms(); }

            // Parede protege: barril de um lado, inimigo do outro.
            Home(); Vector3 a = default, w = default; for (float z = 7f; z < 16f; z += 0.5f) { a = new Vector3(-7.2f, at.y, z); w = new Vector3(-9.6f, at.y, z); if (Physics.Linecast(a + Vector3.up * 0.6f, w + Vector3.up * 0.3f, Layers.World) && Physics.Linecast(a + Vector3.up * 0.6f, w + Vector3.up * 1.7f, Layers.World) && NavMesh.SamplePosition(w, out _, 0.4f, NavMesh.AllAreas) && NavMesh.SamplePosition(a, out _, 0.4f, NavMesh.AllAreas)) break; } Put(bombs[0], a); var hid = Spawn(EnemyKind.Deformado, w, false); var open = Spawn(EnemyKind.Deformado, a + Vector3.right * 2.4f, false); yield return new WaitForSeconds(0.4f);
            bool wall = Physics.Linecast(bombs[0].transform.position + Vector3.up * 0.6f, hid.Center, Layers.World); float hidHp = hid.Health; bombs[0].TakeDamage(new DamageInfo { amount = 50f, type = DamageType.Bullet, fromPlayer = true }); yield return new WaitForSeconds(0.2f);
            Check("explosão mata quem está exposto", !open.Alive); Check("parede protege da explosão", wall && hid.Alive && hid.Health == hidHp, "parede " + wall + ", vida " + hid.Health); Clear(); yield return null;

            // Tiro no barril, reação em cadeia e cada tipo de inimigo por perto.
            Home(); for (int i = 1; i < 3; i++) Put(bombs[i], at + fwd * (8f + (i - 1) * 3.4f)); var near = new List<Enemy>(); for (int k = 0; k < 4; k++) near.Add(Spawn((EnemyKind)k, at + fwd * (8.2f + k * 1.2f) + right * (k % 2 == 0 ? 1.4f : -1.4f), false)); yield return new WaitForSeconds(0.5f); yield return AimAt(bombs[1].transform.position + Vector3.up * 0.7f); yield return Shot("barril");
            float t0 = Time.time, t1 = -1f, t2 = -1f; GameInput.Bot.fire = true; while (Time.time - t0 < 1.5f && t2 < 0f) { yield return null; GameInput.Bot.fire = false; if (t1 < 0f && bombs[1] == null) { t1 = Time.time; yield return Shot("explosao"); } if (t2 < 0f && bombs[2] == null) t2 = Time.time; }
            yield return new WaitForSeconds(0.08f); yield return Shot("explosao_b"); yield return new WaitForSeconds(0.2f); yield return Shot("explosao_c");
            Check("tiro detona o barril", t1 > 0f); Check("explosão em cadeia com atraso", t2 > t1 && t2 - t1 < 0.6f, (t2 - t1).ToString("0.00") + " s"); int dead = near.FindAll(e => e == null || !e.Alive).Count; Check("inimigos perto do barril morrem", dead >= 3, dead + "/4"); Check("jogador longe não se fere", taken == 0f, taken.ToString("0")); yield return new WaitForSeconds(0.8f); yield return Shot("explosao_fim"); Clear(); yield return null;

            // Eletricidade.
            Home(); Put(bombs[3], at + fwd * 9f); yield return new WaitForSeconds(0.3f); yield return AimAt(bombs[3].transform.position + Vector3.up * 0.5f); yield return Click(true); yield return new WaitForSeconds(0.6f); Check("eletricidade detona o barril", bombs[3] == null);

            // Inchado corre, incha e explode; fere o jogador e quem estiver perto.
            Home(); var b = Spawn(EnemyKind.Inchado, at + fwd * 9f); var victim = Spawn(EnemyKind.Deformado, at + fwd * 2.6f + right * 1.2f, false); b.brain.Engage(false); b.brain.Set(EnemyStateId.Chase); b.brain.Senses.Inform(p.transform.position); t0 = Time.time; yield return Until(() => b == null || b.brain.State == EnemyStateId.Attack, 8f); t1 = Time.time; float gap = b != null ? Vector3.Distance(b.transform.position, p.transform.position) : 0f; int sn = 0;
            while (b != null && b.Alive && Time.time - t1 < 3f) { yield return AimAt(b.Center, 0.02f); if (Time.time - t1 > sn * 0.28f) { yield return Shot("inchado_" + sn); sn++; } }
            t2 = Time.time; yield return new WaitForSeconds(0.15f); yield return Shot("inchado_explode"); Check("inchado chega perto e para", gap > 1f && gap < 2.6f, gap.ToString("0.0") + " m em " + (t1 - t0).ToString("0.0") + " s"); Check("explode depois do aviso", t2 - t1 > 0.7f && t2 - t1 < 1.3f, (t2 - t1).ToString("0.00") + " s"); Check("explosão do inchado fere o jogador", taken > 10f && taken < 60f, taken.ToString("0")); Check("explosão do inchado mata inimigo próximo", !victim.Alive); Clear(); yield return null;

            // Fugir durante o aviso funciona.
            Home(); b = Spawn(EnemyKind.Inchado, at + fwd * 6f); b.brain.Engage(false); b.brain.Set(EnemyStateId.Chase); b.brain.Senses.Inform(p.transform.position); yield return Until(() => b == null || b.brain.State == EnemyStateId.Attack, 8f);
            Vector3 away = MathUtil.Flat(p.transform.position - b.transform.position).normalized; away = NavMesh.Raycast(p.transform.position, p.transform.position + away * 5f, out _, NavMesh.AllAreas) ? fwd : away; p.Teleport(at + right * 0.01f, Quaternion.LookRotation(NavMesh.Raycast(at, at + right * 5f, out _, NavMesh.AllAreas) ? -right : right).eulerAngles.y); GameInput.Bot.move = Vector2.up; GameInput.Bot.run = true; yield return Until(() => b == null || !b.Alive, 3f); yield return null; GameInput.Bot.move = Vector2.zero; GameInput.Bot.run = false; Check("dá para fugir correndo", taken < 12f, "dano " + taken.ToString("0")); Clear(); yield return null;

            // Um tiro de longe detona no lugar; congelado apenas quebra.
            Home(); b = Spawn(EnemyKind.Inchado, at + fwd * 8f, false); victim = Spawn(EnemyKind.Atirador, at + fwd * 8f + right * 1.6f, false); yield return new WaitForSeconds(0.4f); yield return AimAt(b.Center); yield return Click(); yield return new WaitForSeconds(0.25f); Check("um tiro mata e detona o inchado", (b == null || !b.Alive) && !victim.Alive && taken == 0f, "vítima " + victim.Health); Clear(); yield return null;
            Home(); yield return Press(GameInput.Power3, 0.6f); b = Spawn(EnemyKind.Inchado, at + fwd * 5f, false); victim = Spawn(EnemyKind.Executor, at + fwd * 5f + right * 1.5f, false); yield return new WaitForSeconds(0.4f); yield return AimAt(b.Center); yield return Click(true); yield return new WaitForSeconds(0.5f); yield return Shot("inchado_gelo"); Check("congelado quebra sem explodir", (b == null || !b.Alive) && victim.Alive && victim.Health > victim.data.health - 20f, "vizinho " + victim.Health);
            GameEvents.PlayerDamaged -= Took;
        }

        /// <summary>Fotografa a recarga de cada arma quadro a quadro, com e sem poder no meio.</summary>
        IEnumerator Reload()
        {
            yield return LoadGame(GameManager.Arena); Clear(); GameInput.Bot.active = true; var p = PlayerRig.I; p.vitals.Invulnerable = true; yield return null;
            float step = float.Parse(AutoTestArgs.Get("-step", "0.1"), System.Globalization.CultureInfo.InvariantCulture); string only = AutoTestArgs.Get("-weapon", "");
            foreach (WeaponKind k in System.Enum.GetValues(typeof(WeaponKind)))
                foreach (bool cast in new[] { false, true })
                {
                    if (only != "" && only != k.ToString()) continue;
                    p.inventory.Restore(new InventoryState { mana = 100f, revolverMag = 6, revolverReserve = 72, shotgunMag = 6, shotgunReserve = 36, hasShotgun = true, hasLevitate = true, hasFreeze = true, hasRifle = true, rifleMag = 5, rifleReserve = 10, weapon = (int)k }); p.weapons.Select(k, true); yield return new WaitForSeconds(1.2f);
                    int full = GameAssets.I.Weapon(k).magazine; while (p.inventory.Mag(k) > (cast ? full - 3 : 0)) p.inventory.SpendRound(k); yield return null;
                    GameInput.Bot.Press(GameInput.Reload); float t0 = Time.time, mana = p.vitals.Mana; int n = 0, castMag = -1, minMag = 0; bool lost = false;
                    yield return null; yield return null;
                    while (p.weapons.Active.Reloading && Time.time - t0 < 9f)
                    {
                        if (Time.time - t0 >= n * step) { yield return Shot((cast ? "p_" : "") + k + "_" + n.ToString("00")); n++; }
                        if (cast && castMag < 0 && p.inventory.Mag(k) >= full - 2) { castMag = p.inventory.Mag(k); minMag = castMag; GameInput.Bot.cast = true; yield return null; yield return null; GameInput.Bot.cast = false; }
                        if (p.inventory.Mag(k) < minMag) lost = true; yield return null;
                    }
                    Check("recarga completa " + k + (cast ? " com poder no meio" : ""), p.inventory.Mag(k) == full && !p.weapons.Active.Reloading && !lost, p.inventory.Mag(k) + "/" + full + " em " + (Time.time - t0).ToString("0.00") + " s");
                    if (cast) Check("poder saiu durante a recarga " + k, p.vitals.Mana < mana - 5f, mana + " → " + p.vitals.Mana);
                }
        }

        /// <summary>Entra em cada área secreta e coleta cada item das duas fases.</summary>
        IEnumerator Items()
        {
            foreach (var scene in new[] { GameManager.Level1, GameManager.Level2 })
            {
                SaveSystem.NewGame(); SaveSystem.Current.level = scene == GameManager.Level1 ? 1 : 2;
                yield return LoadGame(scene); Clear(); GameInput.Bot.active = true; var p = PlayerRig.I; p.vitals.Invulnerable = true; yield return null;
                var count = new Dictionary<ItemKind, int>(); foreach (var it in FindObjectsByType<Pickup>(FindObjectsSortMode.None)) if (!it.requireInteract) { count.TryGetValue(it.kind, out int c); count[it.kind] = c + 1; }
                var areas = FindObjectsByType<SecretArea>(FindObjectsSortMode.None); int before = LevelManager.I.Stats.secrets;
                foreach (var s in areas) { p.Teleport(s.GetComponent<Collider>().bounds.center - Vector3.up * 0.8f, 0f); yield return new WaitForSeconds(0.35f); yield return Shot(scene + "_segredo"); }
                Check("segredos contados " + scene, areas.Length == 3 && LevelManager.I.Stats.secrets - before == areas.Length, (LevelManager.I.Stats.secrets - before) + "/" + areas.Length);
                var left = new List<string>();
                foreach (var it in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
                {
                    if (it == null || it.requireInteract) continue;
                    p.inventory.Restore(new InventoryState { medkits = 0, potions = 0, revolverMag = 0, revolverReserve = 0, hasShotgun = true }); string where = it.kind + " " + it.transform.position;
                    p.Teleport(it.transform.position + Vector3.up * 0.1f, 0f); for (float t = 0; t < 0.6f && it != null; t += Time.deltaTime) yield return null;
                    if (it != null) left.Add(where);
                }
                var parts = new List<string>(); foreach (var kv in count) parts.Add(kv.Key + " " + kv.Value);
                Check("todos os itens coletáveis " + scene, left.Count == 0, left.Count == 0 ? string.Join(", ", parts) : "sobraram " + string.Join("; ", left));
            }
        }

        IEnumerator Perf()
        {
            foreach (var scene in new[] { GameManager.Arena, GameManager.Level1, GameManager.Level2 })
            {
                if (scene != GameManager.Arena) { SaveSystem.NewGame(); SaveSystem.Current.level = scene == GameManager.Level1 ? 1 : 2; }
                yield return LoadGame(scene); Clear(); GameInput.Bot.active = true; PlayerRig.I.vitals.Invulnerable = true; yield return new WaitForSeconds(0.5f);
                for (int i = 0; i < 10; i++) Spawn((EnemyKind)(i % 4), PlayerRig.I.transform.position + Quaternion.Euler(0, i * 36, 0) * Vector3.forward * 6f).brain.Engage(false);
                yield return new WaitForSeconds(1f); frames.Clear(); sampling = true; for (float t = 0; t < 8f; t += Time.deltaTime) { GameInput.Bot.look = new Vector2(70f * Time.deltaTime, 0f); GameInput.Bot.fire = Time.frameCount % 40 == 0; GameInput.Bot.cast = Time.frameCount % 90 == 0; yield return null; }
                sampling = false; yield return Shot("perf_" + scene); FrameReport("estresse 10 inimigos " + scene, out float avg, out float low); Check("60 FPS " + scene, avg >= 60f && low >= 50f);
            }
        }
    }
}
