using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyssal
{
    /// <summary>Ações de entrada definidas em código, com remapeamento salvo nas configurações.</summary>
    public static class GameInput
    {
        public static InputActionMap Map { get; private set; }
        public static InputAction Move, Look, Fire, Cast, Reload, Weapon1, Weapon2, Weapon3, Power1, Power2, Power3,
            CyclePower, SwapWeapon, Interact, Medkit, Potion, Run, Crouch, Jump, Pause;

        /// <summary>Entrada sintética usada pelos testes automáticos.</summary>
        public static class Bot
        {
            public static bool active;
            public static Vector2 move, look;
            public static bool fire, cast, run, crouch;
            public static readonly HashSet<InputAction> pressed = new HashSet<InputAction>();
            public static void Press(InputAction a) => pressed.Add(a);
        }

        public static readonly List<(string label, InputAction action, int binding)> Rebindable = new List<(string, InputAction, int)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Bot.active = false; Bot.pressed.Clear(); Rebindable.Clear();
            Map = new InputActionMap("Abyssal");
            Move = Map.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Rebindable.Add(("Avançar", Move, 1)); Rebindable.Add(("Recuar", Move, 2));
            Rebindable.Add(("Esquerda", Move, 3)); Rebindable.Add(("Direita", Move, 4));
            Look = Map.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            Fire = Btn("Disparar arma", "<Mouse>/leftButton");
            Cast = Btn("Utilizar poder", "<Mouse>/rightButton");
            Reload = Btn("Recarregar", "<Keyboard>/r");
            Weapon1 = Btn("Revólver", "<Keyboard>/1");
            Weapon2 = Btn("Escopeta", "<Keyboard>/2");
            Power1 = Btn("Descarga Abissal", "<Keyboard>/3");
            Power2 = Btn("Maré Gravitacional", "<Keyboard>/4");
            Power3 = Btn("Zero Abissal", "<Keyboard>/5");
            CyclePower = Map.AddAction("CyclePower", InputActionType.Value, "<Mouse>/scroll/y");
            SwapWeapon = Btn("Alternar arma", "<Keyboard>/q");
            Interact = Btn("Interagir", "<Keyboard>/e");
            Medkit = Btn("Kit médico", "<Keyboard>/f");
            Potion = Btn("Poção de mana", "<Keyboard>/g");
            Run = Btn("Correr", "<Keyboard>/leftShift");
            Crouch = Btn("Agachar", "<Keyboard>/leftCtrl");
            Jump = Btn("Pular", "<Keyboard>/space");
            Weapon3 = Btn("Fuzil", "<Keyboard>/x");
            Pause = Map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            if (!string.IsNullOrEmpty(GameSettings.I.bindings))
            {
                try { Map.LoadBindingOverridesFromJson(GameSettings.I.bindings); }
                catch (System.Exception e) { Debug.LogWarning("Controles salvos inválidos: " + e.Message); }
            }
            Map.Enable();
        }

        static InputAction Btn(string name, string path)
        {
            var a = Map.AddAction(name, InputActionType.Button, path);
            Rebindable.Add((name, a, 0));
            return a;
        }

        public static void SaveBindings() { GameSettings.I.bindings = Map.SaveBindingOverridesAsJson(); GameSettings.Save(); }
        public static void ResetBindings() { Map.RemoveAllBindingOverrides(); SaveBindings(); }
        public static string KeyName(InputAction a, int binding = 0) => a.GetBindingDisplayString(binding, InputBinding.DisplayStringOptions.DontIncludeInteractions).ToUpperInvariant();

        // ---- Leitura (o bot substitui o hardware durante os testes) ----
        public static Vector2 MoveValue => Bot.active ? Bot.move : Move.ReadValue<Vector2>();
        public static Vector2 LookValue => Bot.active ? Bot.look : Look.ReadValue<Vector2>();
        public static bool FireHeld => Bot.active ? Bot.fire : Fire.IsPressed();
        public static bool CastHeld => Bot.active ? Bot.cast : Cast.IsPressed();
        public static bool RunHeld => Bot.active ? Bot.run : Run.IsPressed();
        public static bool CrouchHeld => Bot.active ? Bot.crouch : Crouch.IsPressed();
        public static float Scroll => Bot.active ? 0f : CyclePower.ReadValue<float>();
        public static bool Down(InputAction a) => Bot.active ? Bot.pressed.Remove(a) : a.WasPressedThisFrame();
    }
}
