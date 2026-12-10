using System;
using UnityEngine;

namespace MekaSim.VoxelRendering
{
    public enum KeyboardLayout
    {
        Qwerty,
        Azerty
    }

    public static class KeyboardLayoutSettings
    {
        private const string PreferenceKey = "MekaSim.KeyboardLayout";

        private static KeyboardLayout _current = Load();

        public static KeyboardLayout Current => _current;
        public static string CurrentMovementLabel =>
            _current == KeyboardLayout.Azerty ? "AZERTY (ZQSD)" : "QWERTY (WASD)";

        public static void SetLayout(KeyboardLayout layout)
        {
            if (layout != KeyboardLayout.Qwerty && layout != KeyboardLayout.Azerty)
            {
                throw new ArgumentOutOfRangeException(nameof(layout));
            }

            _current = layout;
            PlayerPrefs.SetInt(PreferenceKey, (int)layout);
            PlayerPrefs.Save();
        }

        public static void GetMovementKeys(
            out KeyCode left,
            out KeyCode right,
            out KeyCode forward,
            out KeyCode backward)
        {
            left = _current == KeyboardLayout.Azerty ? KeyCode.Q : KeyCode.A;
            right = KeyCode.D;
            forward = _current == KeyboardLayout.Azerty ? KeyCode.Z : KeyCode.W;
            backward = KeyCode.S;
        }

        private static KeyboardLayout Load()
        {
            var storedValue = PlayerPrefs.GetInt(PreferenceKey, (int)KeyboardLayout.Qwerty);
            return storedValue == (int)KeyboardLayout.Azerty
                ? KeyboardLayout.Azerty
                : KeyboardLayout.Qwerty;
        }
    }
}
