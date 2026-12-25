using UnityEngine;

namespace Abyssal
{
    /// <summary>Lógica comum das armas: cadência, traçado de projéteis e recuo. A animação fica nas subclasses.</summary>
    public abstract class Weapon : MonoBehaviour
    {
        public WeaponData data;
        public Transform model, muzzle;
        public MeshRenderer muzzleFlash;
        protected PlayerRig rig;
        protected Spring3 kickPos, kickRot;
        protected float nextFire, flashUntil;
        protected Vector3 basePos; protected Quaternion baseRot;
        float smokeUntil;

        public bool Reloading { get; protected set; }
        public int Mag => rig.inventory.Mag(data.kind);
        public int Reserve => rig.inventory.Reserve(data.kind);
        public virtual bool Busy => Time.time < nextFire;
        public float CurrentSpread => data.spread + data.moveSpread * rig.SpeedFactor * (rig.motor.Crouching ? 0.4f : 1f) + (rig.motor.Grounded ? 0f : data.moveSpread);
        /// <summary>Abertura da mira por causa do último tiro (0 a 1).</summary>
        public float Bloom { get; private set; }

        protected virtual void Awake()
        {
            rig = GetComponentInParent<PlayerRig>();
            basePos = model.localPosition; baseRot = model.localRotation;
            if (muzzleFlash != null) muzzleFlash.enabled = false;
        }

        public virtual void OnEquip() { gameObject.SetActive(true); }
        public virtual void OnHolster() { Reloading = false; gameObject.SetActive(false); }

        public void HandleInput(bool firePressed, bool fireHeld, bool reload)
        {
            if ((firePressed || fireHeld) && Time.time >= nextFire)
            {
                if (Reloading && !TryInterruptReload()) return;
                if (Mag > 0) Fire();
                else if (firePressed)
                {
                    if (Reserve > 0) StartReload();
                    else { nextFire = Time.time + 0.25f; AudioManager.Play2D("dry_fire"); GameEvents.RaiseNotify("Sem munição"); OnDryFire(); }
                }
            }
            else if (reload && !Reloading && Time.time >= nextFire && Mag < data.magazine)
            {
                if (Reserve > 0) StartReload(); else GameEvents.RaiseNotify("Sem munição de reserva");
            }
        }

        protected abstract void StartReload();
        protected virtual bool TryInterruptReload() => false;
        protected virtual void OnDryFire() { }
        protected abstract void OnFired();

        void Fire()
        {
            nextFire = Time.time + data.fireInterval;
            rig.inventory.SpendRound(data.kind);
            FireRays();
            Vector3 mz = rig.viewModel.ToWorldView(muzzle.position);
            Vector3 fwd = rig.cam.transform.forward;
            bool heavy = data.pellets > 1 || data.kind == WeaponKind.Rifle;
            Vfx.Flash(mz + fwd * 0.25f, new Color(1f, 0.72f, 0.36f), heavy ? 9f : 6f, heavy ? 13f : 10f, heavy ? 0.1f : 0.07f);
            for (int i = 0; i < (heavy ? 9 : 4); i++) Vfx.Smoke(mz + fwd * 0.1f, fwd * Random.Range(0.4f, heavy ? 3.2f : 1.8f) + rig.motor.Velocity * 0.4f, Random.Range(0.12f, heavy ? 0.5f : 0.28f), Random.Range(0.4f, 1.1f), 0.3f);
            Vfx.Sparks(mz, fwd, heavy ? 12 : 4, 12f, new Color(1f, 0.7f, 0.3f));
            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = true; flashUntil = Time.time + 0.045f;
                muzzleFlash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                muzzleFlash.transform.localScale = Vector3.one * Random.Range(0.85f, 1.15f) * (heavy ? 0.42f : 0.26f);
            }
            smokeUntil = Time.time + 0.9f;
            Bloom = 1f;
            rig.cam.AddRecoil(data.recoilPitch, data.recoilYaw, data.recoilRecovery);
            rig.cam.Shake(data.cameraShake);
            GameEvents.RaiseNoise(rig.transform.position, data.noiseRadius, true);
            OnFired();
        }

        void FireRays()
        {
            Physics.SyncTransforms();
            Vector3 origin = rig.cam.cam.transform.position, fwd = rig.cam.cam.transform.forward;
            Vector3 mz = rig.viewModel.ToWorldView(muzzle.position);
            float spread = CurrentSpread;
            DamageResult best = default; int landed = 0;
            for (int i = 0; i < data.pellets; i++)
            {
                Vector3 dir = MathUtil.ConeDirection(fwd, spread);
                Vector3 end = origin + dir * data.maxRange;
                if (TracePellet(origin, dir, 1f, ref best, out Vector3 stop)) landed++;
                end = stop;
                if (data.pellets == 1 || i % 3 == 0) BeamFx.Tracer(mz, end, new Color(1f, 0.8f, 0.45f, 0.55f));
            }
            GameEvents.RaiseShot(1, landed > 0 ? 1 : 0);
            if (landed > 0) GameEvents.RaiseHit(best);
        }

        bool TracePellet(Vector3 origin, Vector3 dir, float power, ref DamageResult best, out Vector3 stop)
        {
            stop = origin + dir * data.maxRange;
            bool any = false;
            float travelled = 0f;
            // Até duas etapas: o projétil pode atravessar um corpo e atingir quem está atrás.
            for (int pass = 0; pass < 2; pass++)
            {
                if (!Physics.Raycast(origin, dir, out var hit, data.maxRange - travelled, Layers.Shot, QueryTriggerInteraction.Ignore)) break;
                if (Physics.Raycast(origin, dir, out var wh, hit.distance, 1 << Layers.Water, QueryTriggerInteraction.Collide)) { Vfx.Splash(wh.point, 0.8f); AudioManager.Play("impact_water", wh.point, 0.5f); }
                stop = hit.point; travelled += hit.distance;
                var target = hit.collider.GetComponentInParent<IDamageable>();
                if (target == null) { ImpactFx.Surface(hit, dir, data.pellets > 1); break; }
                var info = new DamageInfo
                {
                    amount = data.damage * data.Falloff(travelled) * power, headMultiplier = data.headshotMultiplier,
                    type = data.pellets > 1 ? DamageType.Shell : DamageType.Bullet, point = hit.point, direction = dir, normal = hit.normal,
                    force = data.impactForce * data.Falloff(travelled), fromPlayer = true, source = rig.transform
                };
                var hb = target as Hitbox;
                var r = target.TakeDamage(info);
                if (r.applied)
                {
                    any = true; best.applied = true; best.dealt += r.dealt; best.killed |= r.killed; best.headshot |= r.headshot;
                }
                if (hb == null) { ImpactFx.Surface(hit, dir, data.pellets > 1); break; }
                power *= data.pierce; origin = hit.point + dir * 0.45f; travelled += 0.45f;
            }
            return any;
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (muzzleFlash != null && muzzleFlash.enabled && Time.time > flashUntil) muzzleFlash.enabled = false;
            Bloom = Mathf.MoveTowards(Bloom, 0f, dt * 4f);
            kickPos.Update(210f, 19f, dt); kickRot.Update(170f, 16f, dt);
            if (Time.time < smokeUntil && Random.value < dt * 26f)
                Vfx.Smoke(rig.viewModel.ToWorldView(muzzle.position), Vector3.up * 0.35f + rig.motor.Velocity * 0.6f, 0.06f, 0.8f, 0.22f);
            Animate(dt);
        }

        protected abstract void Animate(float dt);

        protected void SetPose(Vector3 offset, Vector3 euler)
        {
            model.localPosition = basePos + offset + kickPos.value;
            model.localRotation = baseRot * Quaternion.Euler(euler + kickRot.value);
        }

        /// <summary>Ponto do mundo no espaço do modelo, onde os caminhos da mão são descritos.</summary>
        protected Vector3 InModel(Vector3 world) => model.InverseTransformPoint(world);

        /// <summary>Orientação da mão descrita do ponto de vista do jogador, convertida para o espaço da arma.</summary>
        protected Quaternion Seen(Vector3 e) => Quaternion.Inverse(model.rotation) * rig.cam.cam.transform.rotation * Quaternion.Euler(e);

        /// <summary>Mostra a munição presa entre os dedos; fica suspensa no lugar se a mão for usar um poder.</summary>
        protected void Carry(Transform item, Vector3 localPos, Quaternion localRot, bool show)
        {
            if (item.gameObject.activeSelf != show) item.gameObject.SetActive(show);
            if (show) item.SetPositionAndRotation(model.TransformPoint(localPos), model.rotation * localRot);
        }

        protected void EjectCasing(GameObject prefab, Vector3 viewPoint, Vector3 velocity)
        {
            var go = Pool.Spawn(prefab, rig.viewModel.ToWorldView(viewPoint), Random.rotation, 28);
            if (go != null && go.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.linearVelocity = velocity + rig.motor.Velocity;
                rb.angularVelocity = Random.insideUnitSphere * 26f;
            }
        }
    }
}
