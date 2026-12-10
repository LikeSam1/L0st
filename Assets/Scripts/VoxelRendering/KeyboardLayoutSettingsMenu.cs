using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MekaSim.VoxelRendering
{
    public sealed class KeyboardLayoutSettingsMenu : MonoBehaviour
    {
        private static KeyboardLayoutSettingsMenu _instance;

        private bool _isOpen;
        private bool _ownsInstance;
        private float _resumeTimeScale = 1f;

        public static bool IsOpen => _instance != null && _instance._isOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Debug.LogError("Only one keyboard layout settings menu can exist in a scene.", this);
                enabled = false;
                return;
            }

            _instance = this;
            _ownsInstance = true;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_isOpen)
                {
                    Resume();
                }
                else
                {
                    Pause();
                }
            }
        }

        private void OnGUI()
        {
            if (!_isOpen)
            {
                return;
            }

            var panelWidth = Mathf.Min(440f, Screen.width - 32f);
            var panelHeight = 294f;
            var panel = new Rect(
                (Screen.width - panelWidth) * 0.5f,
                (Screen.height - panelHeight) * 0.5f,
                panelWidth,
                panelHeight);

            GUILayout.BeginArea(panel, GUI.skin.box);
            GUILayout.Space(12f);
            GUILayout.Label("PAUSE / REGLAGES");
            GUILayout.Label("Choisis la disposition de ton clavier. Le choix est enregistre automatiquement.");
            GUILayout.Space(8f);

            var selectedSuffix = "  [ACTIF]";
            var qwertyLabel = "QWERTY (WASD)"
                + (KeyboardLayoutSettings.Current == KeyboardLayout.Qwerty ? selectedSuffix : string.Empty);
            if (GUILayout.Button(qwertyLabel, GUILayout.Height(36f)))
            {
                KeyboardLayoutSettings.SetLayout(KeyboardLayout.Qwerty);
            }

            var azertyLabel = "AZERTY (ZQSD)"
                + (KeyboardLayoutSettings.Current == KeyboardLayout.Azerty ? selectedSuffix : string.Empty);
            if (GUILayout.Button(azertyLabel, GUILayout.Height(36f)))
            {
                KeyboardLayoutSettings.SetLayout(KeyboardLayout.Azerty);
            }

            GUILayout.Space(8f);
            if (GUILayout.Button("Reprendre (Echap)", GUILayout.Height(36f)))
            {
                Resume();
            }

            if (GUILayout.Button("Quitter", GUILayout.Height(36f)))
            {
                QuitGame();
            }

            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            if (!_ownsInstance)
            {
                return;
            }

            if (_isOpen)
            {
                Time.timeScale = _resumeTimeScale;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            _instance = null;
        }

        private void Pause()
        {
            _resumeTimeScale = Time.timeScale;
            _isOpen = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Resume()
        {
            _isOpen = false;
            Time.timeScale = _resumeTimeScale;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
