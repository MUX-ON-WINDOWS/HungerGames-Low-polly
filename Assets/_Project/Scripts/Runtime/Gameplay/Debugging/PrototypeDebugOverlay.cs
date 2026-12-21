using Arena.Core.Events;
using Arena.Gameplay.Characters;
using UnityEngine;

namespace Arena.Gameplay.Debugging
{
    /// <summary>
    /// Temporary immediate-mode overlay for the prototype: stamina bar, movement state and controls.
    /// Toggle with F1. Replaced by the real HUD in Phase 10.
    /// </summary>
    public sealed class PrototypeDebugOverlay : MonoBehaviour
    {
        [SerializeField] private CharacterMotor _motor;
        [SerializeField] private Stamina _stamina;
        [SerializeField] private bool _visible = true;

        private GUIStyle _labelStyle;
        private Texture2D _pixel;

        private void OnEnable()
        {
            EventBus<LocalPlayerSpawnedEvent>.Subscribe(OnLocalPlayerSpawned);
        }

        private void OnDisable()
        {
            EventBus<LocalPlayerSpawnedEvent>.Unsubscribe(OnLocalPlayerSpawned);
        }

        /// <summary>Binds to players spawned at runtime (the match arena spawns the player in code).</summary>
        private void OnLocalPlayerSpawned(LocalPlayerSpawnedEvent gameEvent)
        {
            if (gameEvent.Player == null)
            {
                return;
            }

            _motor = gameEvent.Player.Motor;
            _stamina = gameEvent.Player.GetComponent<Stamina>();
        }

        private void Update()
        {
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
            {
                _visible = !_visible;
            }
        }

        private void OnDestroy()
        {
            if (_pixel != null)
            {
                Destroy(_pixel);
            }
        }

        private void OnGUI()
        {
            if (!_visible)
            {
                return;
            }

            EnsureStyles();

            const float width = 300f;
            GUILayout.BeginArea(new Rect(12f, 12f, width, 420f), GUI.skin.box);
            GUILayout.Label("<b>ARENA — Prototype</b>  (F1 to hide)", _labelStyle);

            if (_motor != null)
            {
                string state = !_motor.IsGrounded ? "Airborne"
                    : _motor.IsCrouching ? "Crouching"
                    : _motor.IsSprinting ? "Sprinting"
                    : _motor.HorizontalSpeed > 0.2f ? "Walking" : "Idle";
                GUILayout.Label($"State: {state}   Speed: {_motor.HorizontalSpeed:0.0} m/s", _labelStyle);
            }

            if (_stamina != null)
            {
                GUILayout.Label($"Stamina: {_stamina.Current:0}/{_stamina.Max:0}{(_stamina.IsExhausted ? "  (exhausted)" : string.Empty)}", _labelStyle);
                Rect bar = GUILayoutUtility.GetRect(width - 20f, 10f);
                DrawRect(bar, new Color(0f, 0f, 0f, 0.5f));
                bar.width *= _stamina.Normalized;
                DrawRect(bar, _stamina.IsExhausted ? new Color(0.9f, 0.35f, 0.25f) : new Color(0.45f, 0.85f, 0.4f));
            }

            GUILayout.Space(6f);
            GUILayout.Label(
                "WASD move · Mouse look · Shift sprint\n" +
                "Space jump · Ctrl/C crouch\n" +
                "Left click punch · E grab\n" +
                "Esc release cursor · Left click capture cursor\n" +
                "Gamepad: sticks, A jump, B crouch, L3 sprint, RT punch, X grab",
                _labelStyle);

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                GUILayout.Label("<color=#ffd966>Click in the Game view to capture the mouse.</color>", _labelStyle);
            }

            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13 };
            }

            if (_pixel == null)
            {
                _pixel = new Texture2D(1, 1);
                _pixel.SetPixel(0, 0, Color.white);
                _pixel.Apply();
            }
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _pixel);
            GUI.color = previous;
        }
    }
}
