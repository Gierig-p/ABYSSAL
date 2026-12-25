using UnityEngine;

namespace Abyssal
{
    /// <summary>Ponto de acesso aos componentes do jogador e controle de bloqueio de entrada.</summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig I { get; private set; }

        public PlayerMotor motor;
        public PlayerCamera cam;
        public PlayerVitals vitals;
        public PlayerInventory inventory;
        public PlayerInteraction interaction;
        public WeaponController weapons;
        public AbilityController abilities;
        public ViewModelRig viewModel;
        public LeftHandView leftHand;

        /// <summary>Verdadeiro enquanto o jogador pode agir.</summary>
        public bool InputEnabled { get; set; } = true;
        public bool CanAct => InputEnabled && vitals.Alive && !TimeController.Paused;
        public Vector3 EyePosition => cam.transform.position;
        public Vector3 ChestPosition => transform.position + Vector3.up * (motor.Height * 0.62f);

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        public void Teleport(Vector3 pos, float yaw)
        {
            motor.Teleport(pos);
            cam.SetLook(yaw, 0f);
        }

        /// <summary>Quanto o jogador está exposto: usado pela precisão dos atiradores.</summary>
        public float SpeedFactor => Mathf.Clamp01(motor.PlanarSpeed / motor.data.runSpeed);
    }
}
