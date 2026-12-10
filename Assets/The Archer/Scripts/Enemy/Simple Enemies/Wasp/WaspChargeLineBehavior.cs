using UnityEngine;

namespace MrX.Enemy
{
    public class WaspChargeLineBehavior : MonoBehaviour
    {
        [SerializeField] protected SpriteRenderer chargeLineSprite;

        protected float distance;
        protected float duration;

        protected float time = 0;
        protected bool isGrowing;

        public Vector3 EndPosition { get; protected set; }
        protected float width;
        private bool useFixedOrigin;
        private Vector3 fixedOrigin;
        private Vector3 fixedForward;
        private float shownWidth;

        protected virtual void Awake()
        {
            width = chargeLineSprite.size.x;
        }

        public virtual void Show(float distance, float duration)
        {
            gameObject.SetActive(true);

            this.distance = distance;
            this.duration = duration;

            time = 0;
            isGrowing = true;
            useFixedOrigin = false;
            shownWidth = width;

            chargeLineSprite.size = new Vector2(width, 0);
        }

        public void ShowFixed(float distance, float duration, float laneWidth)
        {
            Show(distance, duration);
            fixedOrigin = transform.position;
            fixedForward = transform.forward;
            shownWidth = laneWidth;
            useFixedOrigin = true;
        }

        protected virtual void Update()
        {
            if (isGrowing)
            {
                time += Time.deltaTime;
                if (time >= duration)
                {
                    isGrowing = false;
                    time = duration;
                }
            }

            var t = time / duration;

            var origin = useFixedOrigin ? fixedOrigin : transform.position;
            var forward = useFixedOrigin ? fixedForward : transform.forward;
            EndPosition = origin + forward * t * distance;
            if (!StageController.NavigationManager.IsStraightPathAvailable(origin, EndPosition, out var obstaclePosition, out var hitNormal))
            {
                EndPosition = obstaclePosition;
            }

            var localDistance = Vector3.Distance(origin, EndPosition);

            chargeLineSprite.size = new Vector2(shownWidth, localDistance);
            chargeLineSprite.transform.position = origin + forward * localDistance / 2;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
