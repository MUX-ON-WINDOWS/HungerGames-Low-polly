using System.IO;
using UnityEditor;
using UnityEngine;

namespace Arena.EditorTools.Setup
{
    /// <summary>
    /// Makes sure the project uses the Input System as its active input handler.
    /// Without it, InputActions never receive keyboard/mouse/gamepad data.
    /// Changing the handler requires an editor restart.
    /// </summary>
    internal static class InputSystemConfigurator
    {
        // Values of PlayerSettings.activeInputHandler: 0 = Input Manager (old), 1 = Input System, 2 = Both.
        private const int InputSystemOnly = 1;

        /// <summary>True if the new Input System backend is compiled in (ENABLE_INPUT_SYSTEM).</summary>
        public static bool IsInputSystemActive
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// Switches the active input handler to the Input System and offers to restart the editor.
        /// Returns true when a restart was triggered.
        /// </summary>
        public static bool EnsureInputSystemActive(bool askBeforeRestart)
        {
            if (IsInputSystemActive)
            {
                return false;
            }

            PlayerSettings[] playerSettings = Resources.FindObjectsOfTypeAll<PlayerSettings>();
            if (playerSettings.Length == 0)
            {
                Debug.LogError("[Arena Setup] PlayerSettings not found; set Active Input Handling manually (Project Settings > Player).");
                return false;
            }

            var serializedSettings = new SerializedObject(playerSettings[0]);
            SerializedProperty handler = serializedSettings.FindProperty("activeInputHandler");
            if (handler == null)
            {
                Debug.LogError("[Arena Setup] 'activeInputHandler' not found; set Active Input Handling manually (Project Settings > Player).");
                return false;
            }

            handler.intValue = InputSystemOnly;
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[Arena Setup] Active Input Handling set to 'Input System Package (New)'. A restart is required.");

            bool restart = !askBeforeRestart || EditorUtility.DisplayDialog("Arena — Input System",
                "Keyboard, mouse and gamepad input did not work because the project still used the old Input Manager.\n\n" +
                "This has been switched to the new Input System. Unity must restart to apply it.\n\nRestart now?",
                "Restart Unity", "Later");

            if (restart)
            {
                EditorApplication.OpenProject(Directory.GetCurrentDirectory());
                return true;
            }

            return false;
        }
    }
}
