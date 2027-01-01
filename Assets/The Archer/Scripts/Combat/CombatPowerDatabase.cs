using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Combat
{
    [Serializable]
    public sealed class CombatPowerTier
    {
        [InspectorName("Tên tiếng Việt")]
        [SerializeField] private string vietnameseName;
        [InspectorName("Tên tiếng Anh")]
        [SerializeField] private string englishName;
        [InspectorName("Lực chiến cần có"), Tooltip("Bậc đầu tiên luôn là 0. Bậc sau phải lớn hơn bậc trước.")]
        [SerializeField, Min(0)] private int minimumPower;
        [InspectorName("Huy hiệu")]
        [SerializeField] private Sprite badge;
        [InspectorName("Dòng giải thích tiếng Việt"), Tooltip("Hiện dưới tên bậc trong bảng lực chiến.")]
        [SerializeField] private string vietnameseHint;
        [InspectorName("Dòng giải thích tiếng Anh"), Tooltip("Hiện dưới tên bậc trong bảng lực chiến.")]
        [SerializeField] private string englishHint;

        public int MinimumPower => minimumPower;
        public Sprite Badge => badge;
        public string GetName(bool vietnamese) => vietnamese ? vietnameseName : englishName;
        public string GetHint(bool vietnamese) => vietnamese ? vietnameseHint : englishHint;
    }

    [CreateAssetMenu(fileName = "Combat Power Database", menuName = "MrX Studio/Combat/Combat Power Database")]
    public sealed class CombatPowerDatabase : ScriptableObject
    {
        public const string ResourcePath = "Combat Power Database";

        [Header("Formula · Công thức lực chiến")]
        [InspectorName("Hệ số sức đánh"), Tooltip("Nhân với công × tốc đánh × chí mạng.")]
        [SerializeField, Min(0f)] private float attackWeight = 1f;
        [InspectorName("Hệ số độ trâu"), Tooltip("Nhân với máu tối đa sau khi tính giảm sát thương.")]
        [SerializeField, Min(0f)] private float toughnessWeight = 2f;
        [InspectorName("Điểm cho mỗi điểm đánh trúng")]
        [SerializeField, Min(0f)] private float accuracyWeight = 1f;
        [InspectorName("Điểm cho mỗi 1% né tránh")]
        [SerializeField, Min(0f)] private float dodgeWeight = 20f;
        [InspectorName("Điểm cho mỗi điểm kháng"), Tooltip("Nhân với trung bình của năm loại kháng.")]
        [SerializeField, Min(0f)] private float resistanceWeight = 4f;
        [InspectorName("Điểm cho mỗi cấp hero")]
        [SerializeField, Min(0f)] private float heroLevelWeight = 20f;
        [InspectorName("Điểm cho mỗi điểm kỹ năng đã dùng")]
        [SerializeField, Min(0f)] private float skillPointWeight = 10f;

        [Header("Tiers · Các bậc, từ thấp đến cao")]
        [InspectorName("Danh sách bậc"), Tooltip("Bảng lực chiến trong game vẽ sẵn năm hàng. Thêm bậc thì thêm hàng trong prefab.")]
        [SerializeField] private CombatPowerTier[] tiers = Array.Empty<CombatPowerTier>();

        public float AttackWeight => attackWeight;
        public float ToughnessWeight => toughnessWeight;
        public float AccuracyWeight => accuracyWeight;
        public float DodgeWeight => dodgeWeight;
        public float ResistanceWeight => resistanceWeight;
        public float HeroLevelWeight => heroLevelWeight;
        public float SkillPointWeight => skillPointWeight;
        public IReadOnlyList<CombatPowerTier> Tiers => tiers;

        public int GetTierIndex(int power)
        {
            int index = 0;
            for (int i = 1; i < tiers.Length; i++)
                if (power >= tiers[i].MinimumPower) index = i;
            return index;
        }
    }
}
