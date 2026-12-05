using System;
using UnityEngine;

namespace MrX
{
    [DisallowMultipleComponent]
    public sealed class DirectionalSpriteAnimator : MonoBehaviour
    {
        public enum Direction { N, NE, E, SE, S, SW, W, NW }
        public enum ActionState { Idle, Walk, Attack, Hit, Death, Run }

        [Serializable]
        private sealed class DirectionFrames
        {
            [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();

            public Sprite[] Frames => frames;
        }

        [Serializable]
        private sealed class DirectionalClip
        {
            [SerializeField, Min(.001f)] private float frameSeconds = .06f;
            [SerializeField, Min(0), Tooltip("Zero-based attack impact frame. Leave at 0 for uniform timing.")]
            private int impactSpriteIndex;
            [SerializeField, Tooltip("Order: N, NE, E, SE, S, SW, W, NW.")]
            private DirectionFrames[] directions = new DirectionFrames[8];

            public float FrameSeconds => Mathf.Max(.001f, frameSeconds);
            public int ImpactSpriteIndex => impactSpriteIndex;

            public Sprite[] GetFrames(Direction direction)
            {
                int index = (int)direction;
                return directions != null && index >= 0 && index < directions.Length ? directions[index]?.Frames : null;
            }

            public bool HasFrames(Direction direction) => GetFrames(direction) is { Length: > 0 } frames && frames[0] != null;
        }

        [SerializeField, Tooltip("Use a visual child so the camera and pose changes never rotate or shift the actor root.")]
        private SpriteRenderer spriteRenderer;
        [SerializeField] private Direction startDirection = Direction.S;
        [SerializeField] private DirectionalClip walk = new();
        [SerializeField] private DirectionalClip run = new();
        [SerializeField] private DirectionalClip idle = new();
        [SerializeField] private DirectionalClip combatIdle = new();
        [SerializeField] private DirectionalClip attack = new();
        [SerializeField] private DirectionalClip attack2 = new();
        [SerializeField] private DirectionalClip hit = new();
        [SerializeField] private DirectionalClip death = new();

        private const float DirectionThresholdSquared = .0004f;
        private Transform visual;
        private Sprite startSprite;
        private Color restColor = Color.white, statusTint = Color.white;
        private Vector3 restPosition, restScale;
        private Quaternion restRotation;
        private Vector3 worldFacing;
        private Camera viewCamera;
        private bool moving, running, combatEngaged;
        private int attackIndex;
        private float elapsed, actionDuration, attackImpact, playbackSpeed = 1f;

        public Direction CurrentDirection { get; private set; }
        public ActionState CurrentState { get; private set; }
        public int CurrentAttackIndex => CurrentState == ActionState.Attack ? attackIndex : 0;
        public bool IsDeathAnimationComplete => CurrentState == ActionState.Death && elapsed >= actionDuration;

        private void Awake()
        {
            if (spriteRenderer != null && !spriteRenderer.transform.IsChildOf(transform)) spriteRenderer = null;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
            if (spriteRenderer == null) return;

            startSprite = spriteRenderer.sprite;
            restColor = spriteRenderer.color;
            if (spriteRenderer.transform == transform) return;

            visual = spriteRenderer.transform;
            restPosition = visual.localPosition;
            restScale = visual.localScale;
            restRotation = visual.localRotation;
        }

        private void OnEnable() => ResetAnimation();

        private void OnDisable()
        {
            if (spriteRenderer != null) spriteRenderer.color = restColor;
            if (visual == null) return;
            visual.localPosition = restPosition;
            visual.localScale = restScale;
            visual.localRotation = restRotation;
        }

        public void ResetAnimation()
        {
            worldFacing = Vector3.zero;
            moving = false;
            running = false;
            combatEngaged = false;
            attackIndex = 0;
            playbackSpeed = 1f;
            statusTint = Color.white;
            CurrentDirection = startDirection;
            Enter(ActionState.Idle, 0f);
            Render();
        }

        public void SetSpeed(float speed) => playbackSpeed = Mathf.Max(0f, speed);

        public void SetStatusTint(Color tint) => statusTint = tint;

        public void SetCombatIdle(bool engaged)
        {
            if (combatEngaged == engaged || CurrentState == ActionState.Death) return;
            combatEngaged = engaged;
            if (CurrentState == ActionState.Idle) elapsed = 0f;
        }

        public void SetMovement(Vector3 worldVelocity) => SetMovement(worldVelocity, false);

        public void SetMovement(Vector3 worldVelocity, bool running)
        {
            if (CurrentState == ActionState.Death) return;

            worldVelocity.y = 0f;
            moving = worldVelocity.sqrMagnitude >= DirectionThresholdSquared;
            this.running = moving && running;
            if (!IsLocomotion) return;

            if (moving) Face(worldVelocity);
            SetLocomotion();
        }

        public void Face(Vector3 worldDirection)
        {
            if (CurrentState is ActionState.Attack or ActionState.Death) return;
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude >= DirectionThresholdSquared) worldFacing = worldDirection.normalized;
        }

        public void PlayIdle()
        {
            if (CurrentState == ActionState.Death) return;
            moving = false;
            running = false;
            if (CurrentState != ActionState.Idle) Enter(ActionState.Idle, 0f);
        }

        public void PlayAttack(float duration) => PlayAttack(duration, .55f);

        // Timed actions sample their authored clips across the supplied duration.
        public void PlayAttack(float duration, float impactFraction) => PlayAttack(duration, impactFraction, 0);

        public void PlayAttack(float duration, float impactFraction, int attackIndex)
        {
            if (CurrentState == ActionState.Death) return;
            this.attackIndex = Mathf.Clamp(attackIndex, 0, 1);
            attackImpact = Mathf.Clamp(impactFraction, .01f, .99f);
            Enter(ActionState.Attack, duration);
        }

        public void PlayHit(float duration) => PlayHit(duration, false);

        public void PlayHit(float duration, bool interruptAttack)
        {
            if (IsLocomotion || (interruptAttack && CurrentState == ActionState.Attack))
                Enter(ActionState.Hit, duration);
        }

        public void PlayDeath(float duration)
        {
            if (CurrentState == ActionState.Death) return;
            moving = false;
            running = false;
            Enter(ActionState.Death, duration);
        }

        private bool IsLocomotion => CurrentState is ActionState.Idle or ActionState.Walk or ActionState.Run;

        private void LateUpdate()
        {
            elapsed += Time.deltaTime * (CurrentState == ActionState.Death ? 1f : playbackSpeed);
            if ((CurrentState is ActionState.Attack or ActionState.Hit) && elapsed >= actionDuration)
                SetLocomotion();
            Render();
        }

        private void SetLocomotion()
        {
            var state = ActionState.Idle;
            if (moving) state = running ? ActionState.Run : ActionState.Walk;
            if (CurrentState == state) return;

            // Keep the same stride when changing pace without stopping.
            float phase = 0f;
            if ((CurrentState is ActionState.Walk or ActionState.Run) && moving)
            {
                float loopDuration = GetMovementLoopDuration(CurrentState);
                if (loopDuration > 0f) phase = Mathf.Repeat(elapsed / loopDuration, 1f);
            }
            Enter(state, 0f);
            if (phase > 0f) elapsed = phase * GetMovementLoopDuration(state);
        }

        private void Enter(ActionState state, float duration)
        {
            CurrentState = state;
            elapsed = 0f;
            actionDuration = Mathf.Max(.001f, duration);
        }

        private void Render()
        {
            if (spriteRenderer == null) return;
            if (viewCamera == null || !viewCamera.isActiveAndEnabled) viewCamera = Camera.main;

            var cameraRight = viewCamera != null ? viewCamera.transform.right : Vector3.right;
            cameraRight.y = 0f;
            cameraRight = cameraRight.sqrMagnitude > .0001f ? cameraRight.normalized : Vector3.right;
            if (worldFacing != Vector3.zero)
            {
                var cameraForward = Vector3.Cross(cameraRight, Vector3.up);
                float angle = Mathf.Atan2(Vector3.Dot(worldFacing, cameraRight), Vector3.Dot(worldFacing, cameraForward));
                int sector = Mathf.RoundToInt(angle * Mathf.Rad2Deg / 45f);
                CurrentDirection = (Direction)((sector + 8) % 8);
            }

            var clip = GetClip(CurrentState);
            var frames = clip?.GetFrames(CurrentDirection);
            float progress = Mathf.Clamp01(elapsed / actionDuration);
            bool hasFrames = frames is { Length: > 0 } && frames[0] != null;
            Sprite frame;
            if (hasFrames)
            {
                int index = IsLocomotion
                    ? (int)(elapsed / GetFrameSeconds(CurrentState, clip) % frames.Length)
                    : GetActionFrame(clip, progress, frames.Length);
                frame = frames[index] ?? GetRestSprite();
            }
            else frame = GetRestSprite();
            if (spriteRenderer.sprite != frame) spriteRenderer.sprite = frame;

            Color color = restColor * statusTint;
            if (!hasFrames && CurrentState == ActionState.Hit)
                color *= Color.Lerp(Color.white, new Color(1f, .52f, .52f), Mathf.Sin(Mathf.PI * progress));
            if (!hasFrames && CurrentState == ActionState.Death) color.a *= 1f - .40f * progress;
            if (spriteRenderer.color != color) spriteRenderer.color = color;

            if (visual != null) Pose(progress, hasFrames, cameraRight);
        }

        private int GetActionFrame(DirectionalClip clip, float progress, int frameCount)
        {
            int impactIndex = clip.ImpactSpriteIndex;
            if (CurrentState != ActionState.Attack || impactIndex <= 0 || impactIndex >= frameCount)
                return Mathf.Min((int)(progress * frameCount), frameCount - 1);

            if (progress < attackImpact) return (int)(progress / attackImpact * impactIndex);

            float recoveryProgress = (progress - attackImpact) / (1f - attackImpact);
            return Mathf.Min(impactIndex + (int)(recoveryProgress * (frameCount - impactIndex)), frameCount - 1);
        }

        private Sprite GetRestSprite()
        {
            var restFrames = GetClip(ActionState.Idle)?.GetFrames(CurrentDirection);
            if (restFrames is { Length: > 0 } && restFrames[0] != null) return restFrames[0];
            var walkFrames = walk?.GetFrames(CurrentDirection);
            return walkFrames is { Length: > 0 } && walkFrames[0] != null ? walkFrames[0] : startSprite;
        }

        private DirectionalClip GetClip(ActionState state) => state switch
        {
            ActionState.Walk => walk,
            ActionState.Run => run?.HasFrames(CurrentDirection) == true ? run : walk,
            ActionState.Attack => CurrentAttackIndex == 1 && attack2?.HasFrames(CurrentDirection) == true ? attack2 : attack,
            ActionState.Hit => hit,
            ActionState.Death => death,
            _ => combatEngaged && combatIdle?.HasFrames(CurrentDirection) == true ? combatIdle : idle
        };

        private float GetMovementLoopDuration(ActionState state)
        {
            var clip = GetClip(state);
            var frames = clip?.GetFrames(CurrentDirection);
            return frames is { Length: > 0 } ? frames.Length * GetFrameSeconds(state, clip) : 0f;
        }

        private float GetFrameSeconds(ActionState state, DirectionalClip clip) =>
            state == ActionState.Run && clip == walk ? clip.FrameSeconds / 1.5f : clip.FrameSeconds;

        private void Pose(float progress, bool hasFrames, Vector3 cameraRight)
        {
            Vector3 scale = Vector3.one;
            Vector3 displacement = Vector3.zero;
            float tilt = 0f;
            if (!hasFrames)
            {
                switch (CurrentState)
                {
                    case ActionState.Idle:
                        scale.y += Mathf.Sin(elapsed * 3.5f) * .025f;
                        break;
                    case ActionState.Attack:
                        Vector3 facing = GetFacing(cameraRight);
                        float lunge = progress < attackImpact
                            ? .32f * Mathf.Pow(progress / attackImpact, 3f) - .13f * Mathf.Sin(progress / attackImpact * Mathf.PI)
                            : Mathf.Lerp(.32f, 0f, (progress - attackImpact) / (1f - attackImpact));
                        displacement = facing * lunge;
                        scale.y += lunge * .38f;
                        tilt = -lunge * 45f * Vector3.Dot(facing, cameraRight);
                        break;
                    case ActionState.Hit:
                        float recoil = Mathf.Sin(Mathf.PI * progress);
                        displacement = -GetFacing(cameraRight) * (.09f * recoil);
                        scale = new Vector3(1f + .12f * recoil, 1f - .20f * recoil, 1f);
                        break;
                    case ActionState.Death:
                        float fall = Mathf.SmoothStep(0f, 1f, progress);
                        scale.y -= .65f * fall;
                        tilt = 32f * fall;
                        break;
                }
            }

            visual.localScale = Vector3.Scale(restScale, scale);
            visual.localPosition = restPosition + visual.parent.InverseTransformDirection(displacement);
            if (viewCamera != null) visual.rotation = viewCamera.transform.rotation * Quaternion.Euler(0f, 0f, tilt);
            else visual.localRotation = restRotation * Quaternion.Euler(0f, 0f, tilt);
        }

        private Vector3 GetFacing(Vector3 cameraRight)
        {
            if (worldFacing != Vector3.zero) return worldFacing;

            float angle = (int)CurrentDirection * 45f * Mathf.Deg2Rad;
            return cameraRight * Mathf.Sin(angle) + Vector3.Cross(cameraRight, Vector3.up) * Mathf.Cos(angle);
        }
    }
}
