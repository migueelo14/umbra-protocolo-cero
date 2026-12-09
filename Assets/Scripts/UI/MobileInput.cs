using UnityEngine;

namespace Umbra
{
    public enum TouchAction { Fire, Reload, Jump }

    /// <summary>
    /// Estado de los controles táctiles (joystick y botones). Los escriben TouchJoystick y TouchButton
    /// y lo leen PlayerController y PlayerWeapon junto al teclado.
    /// </summary>
    public static class MobileInput
    {
        private static readonly bool[] held = new bool[3];
        private static readonly bool[] pressed = new bool[3];

        /// <summary>Dirección del joystick en pantalla (x derecha, y arriba), magnitud 0..1.</summary>
        public static Vector2 Move { get; set; }

        public static bool IsHeld(TouchAction action) => held[(int)action];

        /// <summary>True una sola vez por pulsación (se consume al leerlo).</summary>
        public static bool ConsumePress(TouchAction action)
        {
            bool p = pressed[(int)action];
            pressed[(int)action] = false;
            return p;
        }

        public static void SetHeld(TouchAction action, bool value)
        {
            int i = (int)action;
            if (value && !held[i]) pressed[i] = true;
            held[i] = value;
        }

        /// <summary>Se llama al cargar escena para que no quede nada «pulsado».</summary>
        public static void Clear()
        {
            Move = Vector2.zero;
            for (int i = 0; i < held.Length; i++) held[i] = pressed[i] = false;
        }
    }
}
