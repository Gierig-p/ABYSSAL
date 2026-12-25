using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    /// <summary>
    /// Vida, estados de efeito (atordoado, congelado, levitando) e morte.
    /// Decisões ficam em EnemyBrain, poses em EnemyAnimator e física em EnemyRagdoll.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> Active = new List<Enemy>();

        public EnemyData data;
        public EnemyBrain brain;
        public EnemyAnimator animator;
        public EnemyRagdoll ragdoll;
        public EnemyLocomotion move;
        public Transform head, chest;
        public Renderer[] renderers;
        [Tooltip("Identificador persistente usado no salvamento.")]
        public string id;

        public float Health { get; private set; }
        public bool Alive { get; private set; } = true;
        public bool Frozen => Time.time < frozenUntil;
        public bool Stunned => Time.time < stunnedUntil;
        public bool Incapacitated => Frozen || Stunned || move.Airborne;
        /// <summary>Inchaço do Inchado antes de explodir (0 a 1).</summary>
        public float Swell { get; set; }
        public WaterVolume CurrentWater { get; set; }
        public Vector3 Center => chest.position;
        public Vector3 HeadPosition => head.position + Vector3.up * 0.08f;

        float frozenUntil, stunnedUntil, painAcc, painDecay, burst, burstUntil, lastVoice, frostVis, elecVis, flash;
        MaterialPropertyBlock mpb;
        bool mpbDirty;
        static readonly int FrostId = Shader.PropertyToID("_Frost"), ElecId = Shader.PropertyToID("_Electrify"), FlashId = Shader.PropertyToID("_Flash");

        void Awake() { Health = data.health; mpb = new MaterialPropertyBlock(); }
        void OnEnable() { if (Alive && !Active.Contains(this)) Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        void Update()
        {
            if (Alive && painAcc > 0f) painAcc = Mathf.Max(0f, painAcc - data.painThreshold * 0.6f * Time.deltaTime);
            float frostT = Frozen ? 1f : 0f, elecT = Stunned && !Frozen && Alive ? 1f : 0f;
            if (frostVis != frostT || elecVis != elecT || flash > 0f || mpbDirty)
            {
                frostVis = Mathf.MoveTowards(frostVis, frostT, Time.deltaTime * (frostT > frostVis ? 9f : 2f));
                elecVis = Mathf.MoveTowards(elecVis, elecT, Time.deltaTime * 5f);
                flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 9f);
                mpbDirty = flash > 0f;
                ApplyVisual();
            }
            if (Swell > 0f && Alive) { float beat = Mathf.Sin(Swell * Swell * 34f); flash = Mathf.Max(flash, beat > 0f ? Swell * (GameSettings.I.flashes ? 0.8f : 0.3f) : 0f); mpbDirty = true; }
            if (!Alive) return;
            if (elecT > 0f && Random.value < Time.deltaTime * 14f)
            {
                Vector3 a = Center + Random.insideUnitSphere * 0.45f;
                BeamFx.Lightning(a, Center + Random.insideUnitSphere * 0.5f, GameAssets.I.shock.color, 0.014f, 0.09f);
            }
            if (Frozen && Random.value < Time.deltaTime * 7f) Vfx.Frost(Center + Random.insideUnitSphere * 0.5f, Vector3.down * 0.25f, 0.35f, 0.9f, 0.22f);
        }

        void ApplyVisual()
        {
            mpb.SetFloat(FrostId, frostVis); mpb.SetFloat(ElecId, elecVis); mpb.SetFloat(FlashId, flash);
            foreach (var r in renderers) if (r != null) r.SetPropertyBlock(mpb);
        }

        // ------------------------------------------------------------------ dano

        public DamageResult TakeDamage(DamageInfo info, Hitbox box)
        {
            if (Time.time > burstUntil) burst = 0f;
            burst += info.amount; burstUntil = Time.time + 0.1f;
            bool ballistic = info.type == DamageType.Bullet || info.type == DamageType.Shell;
            if (!Alive)
            {
                // Projéteis restantes do mesmo disparo ainda empurram e mutilam o corpo.
                if (ballistic) { Vfx.Blood(info.point, info.direction, 0.5f); ragdoll.HitCorpse(info, box, burst); }
                return default;
            }
            bool wasFrozen = Frozen;
            float amount = info.amount * (wasFrozen ? 1.5f : 1f);
            bool headshot = box != null && box.part == BodyPart.Head;
            Health -= amount;
            flash = GameSettings.I.flashes ? 0.55f : 0.2f;
            if (ballistic) HitFeedback(info, box, headshot, wasFrozen);

            var result = new DamageResult { applied = true, dealt = amount, headshot = headshot };
            if (Health <= 0f) { result.killed = true; Die(info, box, headshot, wasFrozen); return result; }

            int bone = box != null ? box.boneIndex : -1;
            float strength = Mathf.Clamp(amount / 30f, 0.25f, 2.2f) * (info.type == DamageType.Shell ? 0.75f : 1f);
            animator.Flinch(bone, info.direction, strength);
            if (ballistic) move.Push(info.direction * info.force / data.mass);
            painAcc += amount * (headshot ? 1.6f : 1f);
            brain.OnHurt(info, painAcc >= data.painThreshold);
            if (painAcc >= data.painThreshold) painAcc = 0f;
            Voice("hurt", 0.35f);
            return result;
        }

        void HitFeedback(in DamageInfo info, Hitbox box, bool headshot, bool frozen)
        {
            if (frozen) { Vfx.IceBurst(info.point, 5, 4f); AudioManager.Play("impact_ice", info.point, 0.8f); return; }
            bool shell = info.type == DamageType.Shell;
            Vfx.Blood(info.point, info.direction, headshot ? 1.5f : shell ? 0.5f : 1f);
            if (!shell || Random.value < 0.35f) DecalManager.BloodSpray(info.point, info.direction, headshot ? 5 : 2);
            if (box != null && box.armored)
            {
                Vfx.Sparks(info.point, info.normal, shell ? 2 : 6, 6f, new Color(1f, 0.7f, 0.35f));
                AudioManager.Play("impact_armor", info.point, shell ? 0.5f : 0.9f);
            }
            else AudioManager.Play(headshot ? "impact_head" : "impact_flesh", info.point, shell ? 0.6f : 1f);
        }

        // --------------------------------------------------------------- efeitos

        public void Stun(float seconds)
        {
            if (!Alive || Frozen) return;
            stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
            brain.Interrupt();
        }

        public void Freeze(float seconds)
        {
            if (!Alive) return;
            frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds);
            stunnedUntil = 0f;
            brain.Interrupt();
        }

        public void Levitate(float height, float seconds, float fallDamage)
        {
            if (!Alive) return;
            brain.Interrupt();
            move.Lift(height, seconds, fallDamage);
        }

        public void OnLanded(float fallDamage, Vector3 velocity)
        {
            if (!Alive) return;
            AudioManager.Play("body_fall", transform.position);
            Vfx.Dust(transform.position, Vector3.up, new Color(0.5f, 0.5f, 0.46f, 0.4f), 5);
            bool froze = Frozen;
            var info = new DamageInfo { amount = fallDamage, type = DamageType.Fall, part = BodyPart.Torso, point = Center, direction = Vector3.down, normal = Vector3.up, force = 2f, fromPlayer = true };
            var r = TakeDamage(info, null);
            GameEvents.RaiseHit(r);
            if (Alive && !froze) stunnedUntil = Mathf.Max(stunnedUntil, Time.time + 0.55f);
        }

        // ----------------------------------------------------------------- morte

        void Die(DamageInfo info, Hitbox box, bool headshot, bool frozen)
        {
            Alive = false; Health = 0f;
            Active.Remove(this);
            brain.OnDeath();
            move.Shutdown();
            bool shell = info.type == DamageType.Shell;
            bool blast = info.type == DamageType.Explosion, slug = info.type == DamageType.Bullet && info.amount >= 150f, close = blast || slug || (shell && burst >= 60f);
            if (data.kind == EnemyKind.Inchado && !frozen && info.type != DamageType.Frost)
            {
                animator.enabled = false;
                StartCoroutine(BurstApart(blast ? Random.Range(0.08f, 0.2f) : 0f, info.fromPlayer));
            }
            else if (frozen || data.kind == EnemyKind.Inchado)
            {
                frozenUntil = 0f;
                Shatter(info.direction);
            }
            else
            {
                animator.enabled = false;
                ragdoll.Activate(info, box, headshot, close);
                if (blast) ragdoll.Dismember(info.direction, info.amount / data.health);
                Voice("death", 0f, true);
                if (shell || slug) AudioManager.Play("gore_burst", info.point, close ? 0.9f : 0.4f);
            }
            if (info.fromPlayer)
            {
                if (headshot || shell || slug || frozen) TimeController.Hitstop(headshot || frozen ? 0.05f : 0.035f);
                if (PlayerRig.I != null) PlayerRig.I.cam.ShakeAt(transform.position, headshot || shell || slug ? 0.16f : 0.06f, 14f);
            }
            DropLoot();
            GameEvents.RaiseKill(this, info, headshot);
        }

        /// <summary>O Inchado chega ao fim do pavio e explode sozinho.</summary>
        public void Burst()
        {
            if (!Alive || Frozen) return;
            Die(new DamageInfo { amount = Health, type = DamageType.Environment, point = Center, direction = Vector3.up, normal = Vector3.up }, null, false, false);
        }

        System.Collections.IEnumerator BurstApart(float delay, bool fromPlayer)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Vector3 c = Center;
            ragdoll.Burst();
            Explosion.Detonate(c, data.leapRange, data.leapDamage, data.attackDamage, fromPlayer, true);
        }

        void Shatter(Vector3 dir)
        {
            AudioManager.Play("ice_shatter", Center);
            Vfx.IceBurst(Center, 46, 6.5f);
            Vfx.Flash(Center, new Color(0.6f, 0.9f, 1f), 3f, 7f, 0.15f);
            ragdoll.Shatter(dir);
        }

        void DropLoot()
        {
            if (data.dropMax <= 0) return;
            var item = GameAssets.I.Item(data.dropItem);
            Vector3 p = transform.position + Vector3.up * 0.7f;
            var go = Instantiate(item.prefab, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var pk = go.GetComponent<Pickup>();
            pk.amount = Random.Range(data.dropMin, data.dropMax + 1);
            pk.id = ""; pk.dropped = true;
        }

        // ------------------------------------------------------------------- voz

        public void Voice(string kind, float cooldown, bool force = false)
        {
            if (!force && Time.time - lastVoice < cooldown) return;
            if (PlayerRig.I != null && Vector3.Distance(transform.position, PlayerRig.I.transform.position) > 45f) return;
            lastVoice = Time.time;
            string prefix = data.kind == EnemyKind.Inchado ? "bloater_" : data.kind == EnemyKind.Cao ? "dog_" : data.kind == EnemyKind.Executor ? "brute_" : data.kind == EnemyKind.Atirador ? "gunner_" : "mutant_";
            AudioManager.Play(prefix + kind, HeadPosition, 1f, 1f, force ? null : head);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Active.Clear();
    }
}
