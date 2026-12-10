using UnityEngine;

namespace MrX.Enemy
{
    [DisallowMultipleComponent]
    internal sealed class MageSoulArenaLayout : MonoBehaviour
    {
        public const int LanternCount = 5;

        [Header("Đèn hồn / Soul lanterns")]
        [SerializeField] private Transform lanternA;
        [SerializeField] private Transform lanternB;
        [SerializeField] private Transform lanternC;
        [SerializeField] private Transform lanternD;
        [SerializeField] private Transform lanternE;
        [SerializeField] private GameObject fireProjectilePrefab;
        [SerializeField] private GameObject skullModel;
        [SerializeField, Range(0.01f, 1f), Tooltip("Máu mỗi đèn tính theo một phần sinh lực tối đa của Mage.")]
        private float lanternHealthFraction = 0.01f;

        [Header("Tráo Hồn / Soul Swap")]
        [SerializeField, Min(0.1f)] private float soulTravelSpeed = 11f;
        [SerializeField, Min(0f)] private float swapRecovery = 1.5f;

        [Header("Hỏa Hồn / Soul Fire")]
        [SerializeField, Min(0.1f)] private float fireChargeTime = 0.4f;
        [SerializeField, Min(0f)] private float fireAimLockTime = 0.5f;
        [SerializeField, Min(1f)] private float fireProjectileSpeed = 25f;
        [SerializeField, Min(1)] private int fireBurstCount = 5;
        [SerializeField, Min(0f)] private float fireShotInterval = 0.105f;
        [SerializeField, Range(0f, 180f), Tooltip("Góc toàn bộ hình quạt, tính bằng độ.")]
        private float fireSpreadAngle = 16f;
        [SerializeField, Min(0f), Tooltip("Hệ số nhân sát thương của Mage cho mỗi viên đạn.")]
        private float fireDamageMultiplier = 0.55f;

        [Header("Vòng Tang / Funeral Ring")]
        [SerializeField, Range(1, 6)] private int ringCount = 4;
        [SerializeField, Min(0.1f)] private float ringInterval = 0.42f;
        [SerializeField, Min(2.2f)] private float ringMaxRadius = 24f;
        [SerializeField, Min(0.1f)] private float ringExpansionSpeed = 7.2f;
        [SerializeField, Range(-90f, 90f)] private float ringRotationSpeed = 45f;
        [SerializeField, Range(35f, 160f)] private float ringGapAngle = 112f;
        [SerializeField, Min(0f)] private float ringRecovery = 0.9f;

        [Header("Đấu trường / Arena")]
        [SerializeField, Tooltip("Nửa kích thước đấu trường theo trục X và Z của bố cục.")]
        private Vector2 arenaHalfExtents = new Vector2(6.5f, 13f);

        public GameObject FireProjectilePrefab => fireProjectilePrefab;
        public GameObject SkullModel => skullModel;
        public float LanternHealthFraction => Mathf.Clamp(lanternHealthFraction, 0.01f, 1f);
        public float SoulTravelSpeed => Mathf.Max(0.1f, soulTravelSpeed);
        public float SwapRecovery => swapRecovery;
        public float FireChargeTime => Mathf.Max(0.1f, fireChargeTime);
        public float FireAimLockTime => fireAimLockTime;
        public float FireProjectileSpeed => Mathf.Max(1f, fireProjectileSpeed);
        public int FireBurstCount => Mathf.Max(1, fireBurstCount);
        public float FireShotInterval => Mathf.Max(0f, fireShotInterval);
        public float FireSpreadAngle => fireSpreadAngle;
        public float FireDamageMultiplier => fireDamageMultiplier;
        public int RingCount => Mathf.Clamp(ringCount, 1, 6);
        public float RingInterval => Mathf.Max(0.1f, ringInterval);
        public float RingMaxRadius => Mathf.Max(2.2f, ringMaxRadius);
        public float RingExpansionSpeed => Mathf.Max(0.1f, ringExpansionSpeed);
        public float RingRotationSpeed => ringRotationSpeed;
        public float RingGapAngle => ringGapAngle;
        public float RingRecovery => ringRecovery;
        public Vector2 ArenaHalfExtents => arenaHalfExtents;

        public Transform GetLanternAnchor(int index) => index switch
        {
            0 => lanternA,
            1 => lanternB,
            2 => lanternC,
            3 => lanternD,
            4 => lanternE,
            _ => null
        };

        private void OnDrawGizmosSelected()
        {
            for (int i = 0; i < LanternCount; i++)
            {
                var anchor = GetLanternAnchor(i);
                if (anchor == null) continue;
                Gizmos.color = i == 2 ? new Color(0.95f, 0.5f, 1f) : new Color(0.15f, 0.95f, 1f);
                Gizmos.DrawWireCube(anchor.position + Vector3.up * 0.5f, new Vector3(0.7f, 1f, 0.7f));
                Gizmos.DrawLine(anchor.position, anchor.position + anchor.forward * 1.45f);
            }
        }
    }
}
