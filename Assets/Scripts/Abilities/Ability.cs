using UnityEngine;

namespace Abyssal
{
    /// <summary>Base dos poderes: valida custo e recarga e aplica o efeito após o atraso do gesto.</summary>
    public abstract class Ability : MonoBehaviour
    {
        public AbilityData data;
        protected PlayerRig rig;
        public float ReadyAt { get; private set; }

        protected virtual void Awake() { rig = GetComponentInParent<PlayerRig>(); }

        public void Begin() { ReadyAt = Time.time + data.cooldown; Invoke(nameof(Run), data.castDelay); }
        void Run() { if (rig.vitals.Alive) { Execute(); GameEvents.RaiseNoise(rig.transform.position, data.noiseRadius, true); } }
        protected abstract void Execute();

        protected Vector3 Origin => rig.cam.cam.transform.position;
        protected Vector3 Forward => rig.cam.cam.transform.forward;
        protected Vector3 HandPoint(int finger) => rig.viewModel.ToWorldView(rig.leftHand.tips[finger].position);

        protected static bool Visible(Vector3 from, Enemy e) => !Physics.Linecast(from, e.Center, Layers.World, QueryTriggerInteraction.Ignore) || !Physics.Linecast(from, e.HeadPosition, Layers.World, QueryTriggerInteraction.Ignore);

        protected DamageInfo Info(float amount, DamageType type, Enemy e, Vector3 dir, float force) => new DamageInfo
        { amount = amount, type = type, headMultiplier = 1f, part = BodyPart.Torso, point = e.Center, direction = dir, normal = -dir, force = force, fromPlayer = true, source = rig.transform };

        /// <summary>Inimigo mais próximo do centro da mira dentro de um cone.</summary>
        protected Enemy AimTarget(float range, float cone)
        {
            Enemy best = null; float bestScore = float.MaxValue;
            foreach (var e in Enemy.Active)
            {
                if (!e.Alive) continue;
                Vector3 d = e.Center - Origin;
                float dist = d.magnitude;
                if (dist > range) continue;
                // Alvos próximos ocupam mais tela, então o cone tolera mais.
                float ang = Mathf.Max(0f, Vector3.Angle(Forward, d) - Mathf.Atan2(0.55f, dist) * Mathf.Rad2Deg);
                if (ang > cone) continue;
                float score = ang * 2f + dist * 0.25f;
                if (score < bestScore && Visible(Origin, e)) { best = e; bestScore = score; }
            }
            return best;
        }
    }
}
