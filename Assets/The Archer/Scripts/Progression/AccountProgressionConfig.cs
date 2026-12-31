using System;
using MrX.UI;
using UnityEngine;

namespace MrX.Progression
{
    [CreateAssetMenu(menuName = "MrX Studio/Account Progression")]
    public sealed class AccountProgressionConfig : ScriptableObject
    {
        [Serializable]
        internal struct Level
        {
            [InspectorName("Kinh nghiệm để lên cấp kế tiếp")]
            [Min(1)] public int xpToNextLevel;
            [InspectorName("Trang được mở ở cấp này")]
            public MainMenuPageType[] unlocks;
        }

        [InspectorName("Các cấp tài khoản"), Tooltip("Element 0 là cấp 1. Cấp cuối không dùng ô kinh nghiệm.")]
        [SerializeField] private Level[] levels;

        internal int LevelCount => levels?.Length ?? 0;
        internal int Cost(int index) => Mathf.Max(1, levels[index].xpToNextLevel);

        internal int TotalXp
        {
            get
            {
                long total = 0;
                for (int i = 0; i < LevelCount - 1; i++) total += Cost(i);
                return (int)Math.Min(total, int.MaxValue);
            }
        }

        internal int RequiredLevel(MainMenuPageType page)
        {
            for (int i = 0; i < LevelCount; i++)
                if (levels[i].unlocks != null && Array.IndexOf(levels[i].unlocks, page) >= 0)
                    return i + 1;
            return 0;
        }
    }
}
