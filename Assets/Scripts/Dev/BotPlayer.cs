using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Abyssal
{
    /// <summary>
    /// Jogador automático usado nos testes. Usa a mesma entrada do jogador (GameInput.Bot):
    /// mira com velocidade e erro humanos, anda pelo NavMesh e segue os objetivos da fase.
    /// </summary>
    public class BotPlayer : MonoBehaviour
    {
        public float turnSpeed = 300f, aimError = 1.6f, reaction = 0.28f, headChance = 0.35f;
        public bool fight = true, travel = true, usePowers = true, hunt = true, sneak;
        public Vector3? forcedGoal;
        public string Status { get; private set; } = "";
        public int Stuck { get; private set; }
        PlayerRig rig; Enemy target; Pickup skip; float seenAt, errAt, castAt, strafeAt, pathAt, stuckT, unstickUntil, healAt, pickAt, powerAt;
        bool wantHead; float strafe; Vector2 err; Vector3 lastPos, goal; bool hasGoal; IInteractable goalItem; Transform goalT;
        NavMeshPath path; Pickup loot; readonly HashSet<Pickup> ignored = new HashSet<Pickup>();
        readonly Dictionary<string, float> visited = new Dictionary<string, float>();

        void OnEnable() { rig = PlayerRig.I; path = new NavMeshPath(); GameInput.Bot.active = true; lastPos = rig.transform.position; }
        void OnDisable() { GameInput.Bot.active = false; GameInput.Bot.move = GameInput.Bot.look = Vector2.zero; GameInput.Bot.fire = GameInput.Bot.cast = GameInput.Bot.run = GameInput.Bot.crouch = false; }

        void Update()
        {
            GameInput.Bot.fire = GameInput.Bot.cast = GameInput.Bot.crouch = false; GameInput.Bot.move = Vector2.zero;
            if (rig == null || !rig.CanAct || Time.timeScale == 0f) return;
            Consumables();
            target = fight ? PickTarget() : null;
            if (target != null) Fight(); else if (travel) Travel();
        }

        void Consumables()
        {
            if (Time.time < healAt) return;
            var inv = rig.inventory;
            if (rig.vitals.Health < 45f && inv.Medkits > 0) { GameInput.Bot.Press(GameInput.Medkit); healAt = Time.time + 1f; }
            else if (rig.vitals.Mana < 25f && inv.Potions > 0) { GameInput.Bot.Press(GameInput.Potion); healAt = Time.time + 1f; }
        }

        int Near(float r) { int n = 0; foreach (var e in Enemy.Active) if (e.Alive && Vector3.Distance(e.transform.position, rig.transform.position) < r) n++; return n; }
        bool Visible(Enemy e) => !Physics.Linecast(rig.EyePosition, e.HeadPosition, Layers.Sight, QueryTriggerInteraction.Ignore) || !Physics.Linecast(rig.EyePosition, e.Center, Layers.Sight, QueryTriggerInteraction.Ignore);

        Enemy PickTarget()
        {
            Enemy best = null; float bs = 34f;
            foreach (var e in Enemy.Active)
            {
                if (!e.Alive) continue;
                float d = Vector3.Distance(e.Center, rig.EyePosition);
                float s = d - (e == target ? 3f : 0f);
                if (s < bs && Visible(e)) { bs = s; best = e; }
            }
            if (best != target) { seenAt = Time.time; wantHead = Random.value < headChance; }
            return best;
        }

        void Fight()
        {
            float d = Vector3.Distance(target.Center, rig.EyePosition);
            Status = "lutando com " + target.name;
            if (Time.time > errAt) { errAt = Time.time + Random.Range(0.25f, 0.6f); err = Random.insideUnitCircle * aimError; wantHead = Random.value < headChance; }
            Vector3 lead = target.move != null ? target.move.LastVelocity * 0.04f : Vector3.zero;
            float off = Aim((wantHead ? target.HeadPosition : target.Center) + lead, err);
            bool melee = target.data.kind == EnemyKind.Deformado || target.data.kind == EnemyKind.Cao;
            var inv = rig.inventory; var w = rig.weapons;
            int rTot = inv.Mag(WeaponKind.Revolver) + inv.Reserve(WeaponKind.Revolver), sTot = inv.HasShotgun ? inv.Mag(WeaponKind.Shotgun) + inv.Reserve(WeaponKind.Shotgun) : 0;
            bool shot = sTot > 0 && (d < 8.5f || rTot == 0);
            var want = shot ? WeaponKind.Shotgun : WeaponKind.Revolver;
            // O fuzil fica para alvos resistentes a distância.
            if (inv.HasRifle && inv.Mag(WeaponKind.Rifle) + inv.Reserve(WeaponKind.Rifle) > 0 && (target.data.kind == EnemyKind.Executor && d > 3.5f || target.data.kind == EnemyKind.Atirador && d > 11f)) want = WeaponKind.Rifle;
            if (w.Current != want && !w.Switching && (w.Active == null || !w.Active.Reloading)) GameInput.Bot.Press(want == WeaponKind.Shotgun ? GameInput.Weapon2 : want == WeaponKind.Rifle ? GameInput.Weapon3 : GameInput.Weapon1);
            float tol = Mathf.Max(1.6f, Mathf.Atan(0.3f / Mathf.Max(d, 1f)) * Mathf.Rad2Deg);
            if (Time.time - seenAt > reaction && off < tol && Time.frameCount % 3 == 0) GameInput.Bot.fire = true;
            if (usePowers && Time.time > powerAt && Time.time - seenAt > reaction && off < 9f && d < 15f && rig.vitals.Mana > 20f)
            {
                var k = AbilityKind.Shock;
                if (inv.HasFreeze && target.data.kind == EnemyKind.Executor) k = AbilityKind.Freeze;
                else if (inv.HasLevitate && d < 8f && Near(9f) > 1 && rig.vitals.Mana > 40f) k = AbilityKind.Levitate;
                else if (inv.HasFreeze && d < 7f && Random.value < 0.3f) k = AbilityKind.Freeze;
                if (rig.abilities.Current != k) GameInput.Bot.Press(k == AbilityKind.Shock ? GameInput.Power1 : k == AbilityKind.Levitate ? GameInput.Power2 : GameInput.Power3);
                else { GameInput.Bot.cast = true; powerAt = Time.time + Random.Range(1.6f, 3.4f); }
            }
            // Movimento lateral constante; recua dos corpo a corpo e avança contra atiradores distantes.
            if (Time.time > strafeAt) { strafeAt = Time.time + Random.Range(0.6f, 1.5f); strafe = Random.value < 0.5f ? -1f : 1f; }
            float fwd = melee && d < 5f ? -1f : d > 13f ? 0.7f : d < 4f ? -0.6f : 0f;
            Vector2 mv = Vector2.ClampMagnitude(new Vector2(strafe, fwd), 1f);
            Vector3 wd = rig.transform.TransformDirection(new Vector3(mv.x, 0f, mv.y));
            if (NavMesh.Raycast(rig.transform.position, rig.transform.position + wd * 1.1f, out _, NavMesh.AllAreas)) { strafe = -strafe; mv.x = strafe; mv.y *= 0.3f; }
            GameInput.Bot.move = mv; GameInput.Bot.run = false;
        }

        /// <summary>Gira em direção ao ponto e devolve o erro angular restante.</summary>
        float Aim(Vector3 p, Vector2 e)
        {
            Vector3 dir = p - rig.EyePosition;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + e.x, pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg + e.y;
            float dy = Mathf.DeltaAngle(rig.cam.Yaw, yaw), dp = pitch - rig.cam.Pitch;
            float step = turnSpeed * Time.deltaTime; float ease = 1f - Mathf.Exp(-16f * Time.deltaTime);
            GameInput.Bot.look = new Vector2(Mathf.Clamp(dy * ease, -step, step), Mathf.Clamp(-dp * ease, -step, step)) * 1f;
            if (GameSettings.I.invertY) GameInput.Bot.look.y *= -1f;
            return Mathf.Max(Mathf.Abs(dy), Mathf.Abs(dp));
        }

        void Travel()
        {
            var a = rig.weapons.Active;
            if (a != null && !a.Reloading && a.Mag <= a.data.magazine / 2 && a.Reserve > 0) GameInput.Bot.Press(GameInput.Reload);
            if (Time.time > pathAt) { pathAt = Time.time + 0.35f; ChooseGoal(); }
            if (goalItem != null && goalT == null) { goalItem = null; hasGoal = false; pathAt = 0f; }
            if (!hasGoal) { Status = "sem destino"; return; }
            Vector3 me = rig.transform.position;
            float dist = MathUtil.Flat(goal - me).magnitude;
            if (goalItem != null && dist < 2.1f)
            {
                var gc = goalT.GetComponentInChildren<Collider>();
                Aim(gc != null ? gc.bounds.center : goalT.position, Vector2.zero);
                if (rig.interaction.Target != null && Time.time > pickAt) { pickAt = Time.time + 0.4f; GameInput.Bot.Press(GameInput.Interact); }
                if (dist > (rig.interaction.Target == null ? 0.3f : 1.1f)) GameInput.Bot.move = Local(goal - me) * 0.5f;
                Watch(false); return;
            }
            Vector3 next = goal;
            for (int i = 1; i < path.corners.Length; i++) if (MathUtil.Flat(path.corners[i] - me).magnitude > 0.45f) { next = path.corners[i]; break; }
            Vector3 dir = MathUtil.Flat(next - me);
            if (dir.sqrMagnitude > 0.01f) Aim(rig.EyePosition + dir.normalized * 4f + Vector3.up * -0.2f, Vector2.zero);
            Vector2 mv = Local(next - me);
            if (Time.time < unstickUntil) { mv = new Vector2(strafe, 0.4f); if (Random.value < 0.05f) GameInput.Bot.Press(GameInput.Jump); }
            GameInput.Bot.move = Vector2.ClampMagnitude(mv, 1f);
            GameInput.Bot.run = !sneak && dist > 9f && path.corners.Length < 5; GameInput.Bot.crouch = sneak;
            Watch(true);
        }
        Vector2 Local(Vector3 world) { Vector3 l = rig.transform.InverseTransformDirection(MathUtil.Flat(world)).normalized; return new Vector2(l.x, l.z); }

        void Watch(bool moving)
        {
            stuckT += Time.deltaTime;
            if (stuckT < 1.5f) return;
            stuckT = 0f;
            if (moving && Vector3.Distance(lastPos, rig.transform.position) < 0.5f) { Stuck++; unstickUntil = Time.time + 0.7f; strafe = Random.value < 0.5f ? -1f : 1f; if (loot != null) ignored.Add(loot); }
            lastPos = rig.transform.position;
        }

        bool PathTo(Vector3 p, out float len, bool partial = false)
        {
            len = 0f;
            if (!NavMesh.SamplePosition(p, out var h, 2.6f, NavMesh.AllAreas) || !NavMesh.SamplePosition(rig.transform.position, out var m, 2f, NavMesh.AllAreas)) return false;
            if (!NavMesh.CalculatePath(m.position, h.position, NavMesh.AllAreas, path)) return false;
            if (path.status != NavMeshPathStatus.PathComplete && !partial) return false;
            for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return true;
        }

        void ChooseGoal()
        {
            hasGoal = false; goalItem = null; goalT = null; loot = null;
            if (forcedGoal.HasValue) { hasGoal = PathTo(forcedGoal.Value, out _, true); goal = forcedGoal.Value; Status = "indo ao ponto"; return; }
            // Itens próximos que ainda cabem no inventário.
            Pickup best = null; float bl = 11f;
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            {
                if (ignored.Contains(p) || !Useful(p) || Vector3.Distance(p.transform.position, rig.transform.position) > bl) continue;
                if (PathTo(p.transform.position, out float l) && l < bl) { bl = l; best = p; }
            }
            if (best != null) { loot = best; SetGoal(best.transform.position, best.requireInteract ? best : null, best.transform); PathTo(goal, out _); Status = "pegando " + best.kind; return; }
            var lm = LevelManager.I; if (lm == null) return;
            // Limpa a área alcançável antes de seguir: prova que nenhum inimigo ficou preso.
            if (hunt)
            {
                Enemy near = null; float nl = 60f;
                foreach (var e in Enemy.Active) if (e.Alive && !e.brain.Held && Vector3.Distance(e.transform.position, rig.transform.position) < nl && PathTo(e.transform.position, out float l) && l < nl) { nl = l; near = e; }
                if (near != null) { SetGoal(near.transform.position, null, near.transform); PathTo(goal, out _); Status = "caçando " + near.name; return; }
            }
            foreach (var o in lm.objectives)
            {
                if (lm.HasFlag(o.flag)) continue;
                if (Provider(o.flag, out var pos, out var it, out var tr)) { if (it == null && !NavMesh.SamplePosition(pos, out _, 2.6f, NavMesh.AllAreas) && NavMesh.SamplePosition(pos, out var wide, 16f, NavMesh.AllAreas)) pos = wide.position; SetGoal(pos, it, tr); hasGoal = PathTo(goal, out _, true); Status = "objetivo " + o.flag; }
                else Status = "objetivo sem origem: " + o.flag;
                break;
            }
        }
        void SetGoal(Vector3 p, IInteractable i, Transform t) { goal = p; goalItem = i; goalT = t; hasGoal = true; }

        bool Useful(Pickup p)
        {
            var inv = rig.inventory; var it = GameAssets.I.Item(p.kind);
            return p.kind switch
            {
                ItemKind.Medkit => inv.Medkits < it.maxCarried, ItemKind.ManaPotion => inv.Potions < it.maxCarried,
                ItemKind.RevolverAmmo => inv.Reserve(WeaponKind.Revolver) < GameAssets.I.revolver.maxReserve,
                ItemKind.ShotgunAmmo => inv.HasShotgun && inv.Reserve(WeaponKind.Shotgun) < GameAssets.I.shotgun.maxReserve,
                ItemKind.RifleAmmo => inv.HasRifle && inv.Reserve(WeaponKind.Rifle) < GameAssets.I.rifle.maxReserve, _ => true
            };
        }

        /// <summary>Descobre na cena o que ativa o sinalizador de um objetivo.</summary>
        bool Provider(string flag, out Vector3 pos, out IInteractable item, out Transform t)
        {
            var lm = LevelManager.I;
            foreach (var s in FindObjectsByType<InteractSwitch>(FindObjectsSortMode.None)) if (s.flag == flag) { if (s.requiredFlag != "" && !lm.HasFlag(s.requiredFlag)) return Provider(s.requiredFlag, out pos, out item, out t); return Front(s.transform, s, out pos, out item, out t); }
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None)) if (p.setFlag == flag) { pos = p.transform.position; item = p.requireInteract ? p : null; t = p.transform; return true; }
            foreach (var z in FindObjectsByType<EncounterZone>(FindObjectsSortMode.None))
                if (z.clearedFlag == flag)
                {
                    pos = z.transform.position; item = null; t = z.transform;
                    foreach (var e in z.All) if (e.Alive && e.gameObject.activeInHierarchy) { pos = e.transform.position; break; }
                    return true;
                }
            foreach (var l in FindObjectsByType<LiftEnding>(FindObjectsSortMode.None)) if (flag == l.openFlag || flag == "final") { if (lm.HasFlag(l.openFlag)) return Front(l.transform, l, out pos, out item, out t); pos = l.transform.position + l.transform.forward * 4f; item = null; t = l.transform; return true; }
            foreach (var l in FindObjectsByType<EscapePod>(FindObjectsSortMode.None)) if (flag == l.readyFlag || flag == "final") { if (lm.HasFlag(l.readyFlag)) return Front(l.transform, l, out pos, out item, out t); pos = l.transform.position + l.transform.forward * 5f; item = null; t = l.transform; return true; }
            pos = default; item = null; t = null; return false;
        }
        bool Front(Transform tr, IInteractable i, out Vector3 pos, out IInteractable item, out Transform t)
        {
            var c = tr.GetComponentInChildren<Collider>(); Vector3 at = c != null ? c.bounds.center : tr.position;
            pos = at + tr.forward * 1.0f; pos.y = tr.position.y; item = i; t = c != null ? c.transform : tr; return true;
        }
    }
}
