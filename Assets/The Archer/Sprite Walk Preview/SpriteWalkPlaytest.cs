using UnityEngine;
using UnityEngine.InputSystem;

namespace MrX.SpritePreview
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class SpriteWalkPlaytest : MonoBehaviour
    {
        private static readonly Key[] DirectionKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8
        };

        [SerializeField] private SpriteWalkAnimator animator;
        [SerializeField] private DirectionalSpriteAnimator directionalAnimator;
        [SerializeField] private Camera movementCamera;
        [SerializeField, Min(0f)] private float moveSpeed = 2.6f;

        private CharacterController character;
        private bool isPreviewingDirection;

        private void Awake()
        {
            character = GetComponent<CharacterController>();
            if (animator == null) animator = GetComponent<SpriteWalkAnimator>();
            if (directionalAnimator == null && animator == null)
                directionalAnimator = GetComponent<DirectionalSpriteAnimator>();
            if (movementCamera == null) movementCamera = Camera.main;
        }

        private void Update()
        {
            if ((animator == null && directionalAnimator == null) || movementCamera == null) return;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                for (int i = 0; i < DirectionKeys.Length; i++)
                {
                    if (!keyboard[DirectionKeys[i]].wasPressedThisFrame) continue;
                    PreviewDirection(i);
                    return;
                }
            }

            Vector2 input = ReadMovement(keyboard);
            if (input == Vector2.zero)
            {
                if (!isPreviewingDirection) SetMovementAnimation(Vector2.zero, Vector3.zero);
                return;
            }

            isPreviewingDirection = false;
            Vector3 worldDirection = ToWorldDirection(input);
            character.Move(worldDirection * (moveSpeed * Time.deltaTime));
            SetMovementAnimation(input.normalized, worldDirection);
        }

        public void PreviewDirection(int clockwiseIndex)
        {
            if (clockwiseIndex < 0 || clockwiseIndex >= DirectionKeys.Length) return;
            if (directionalAnimator != null)
            {
                if (movementCamera == null) return;
                float angle = clockwiseIndex * (45f * Mathf.Deg2Rad);
                var input = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                SetMovementAnimation(input, ToWorldDirection(input));
            }
            else
            {
                if (animator == null) return;
                animator.PreviewDirection(clockwiseIndex);
            }

            isPreviewingDirection = true;
        }

        public void FollowMovement()
        {
            isPreviewingDirection = false;
            SetMovementAnimation(Vector2.zero, Vector3.zero);
        }

        private Vector3 ToWorldDirection(Vector2 input)
        {
            Vector3 right = Vector3.ProjectOnPlane(movementCamera.transform.right, Vector3.up).normalized;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            return right * input.x + forward * input.y;
        }

        private void SetMovementAnimation(Vector2 screenDirection, Vector3 worldDirection)
        {
            if (directionalAnimator != null) directionalAnimator.SetMovement(worldDirection);
            else if (animator != null) animator.Walk(screenDirection);
        }

        private static Vector2 ReadMovement(Keyboard keyboard)
        {
            if (keyboard != null)
            {
                bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
                bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
                bool up = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
                bool down = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
                var input = new Vector2((right ? 1f : 0f) - (left ? 1f : 0f), (up ? 1f : 0f) - (down ? 1f : 0f));
                if (input != Vector2.zero) return Vector2.ClampMagnitude(input, 1f);
            }

            var gamepad = Gamepad.current;
            if (gamepad == null) return Vector2.zero;
            Vector2 stick = gamepad.leftStick.ReadValue();
            return stick.sqrMagnitude > .01f ? Vector2.ClampMagnitude(stick, 1f) : Vector2.zero;
        }
    }
}
