using UnityEngine;

namespace MrX.SpritePreview
{
    [RequireComponent(typeof(Animator))]
    public sealed class SpriteWalkAnimator : MonoBehaviour
    {
        public enum Direction { N, NE, E, SE, S, SW, W, NW }

        [SerializeField] private Direction startDirection = Direction.S;
        [SerializeField] private bool previewOnStart = true;

        private static readonly int[] StateIds =
        {
            GetStateId(Direction.N), GetStateId(Direction.NE), GetStateId(Direction.E), GetStateId(Direction.SE),
            GetStateId(Direction.S), GetStateId(Direction.SW), GetStateId(Direction.W), GetStateId(Direction.NW)
        };

        private Animator animator;
        private Direction currentDirection;
        private bool playing;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            currentDirection = startDirection;
        }

        private void Start()
        {
            animator.Play(StateIds[(int)currentDirection], 0, 0f);
            animator.speed = previewOnStart ? 1f : 0f;
            playing = previewOnStart;
        }

        public void Walk(Vector2 screenDirection)
        {
            if (screenDirection.sqrMagnitude < .0001f)
            {
                if (playing) SetDirection(currentDirection, false);
                return;
            }

            float angle = Mathf.Atan2(screenDirection.x, screenDirection.y) * Mathf.Rad2Deg;
            int index = (Mathf.RoundToInt(angle / 45f) + StateIds.Length) % StateIds.Length;
            SetDirection((Direction)index, true);
        }

        public void PreviewDirection(int clockwiseIndex)
        {
            if (clockwiseIndex >= 0 && clockwiseIndex < StateIds.Length)
                SetDirection((Direction)clockwiseIndex, true);
        }

        private void SetDirection(Direction direction, bool animate)
        {
            if (currentDirection == direction && playing == animate) return;

            float phase = playing && animate
                ? Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f)
                : 0f;
            currentDirection = direction;
            playing = animate;
            animator.Play(StateIds[(int)direction], 0, phase);
            animator.speed = animate ? 1f : 0f;
        }

        private static int GetStateId(Direction direction) => Animator.StringToHash("Base Layer.Walk " + direction);
    }
}
