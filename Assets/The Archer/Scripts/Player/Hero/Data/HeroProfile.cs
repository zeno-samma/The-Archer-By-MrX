using MrX.Localization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Armory
{
    public enum HeroDifficulty
    {
        [InspectorName("Easy · Dễ")] Easy = 0,
        [InspectorName("Normal · Vừa")] Normal = 1,
        [InspectorName("Hard · Khó")] Hard = 2
    }

    [Serializable]
    public sealed class HeroProfileLine
    {
        [SerializeField, InspectorName("Tiếng Việt")] private string vietnamese;
        [SerializeField, InspectorName("Tiếng Anh")] private string english;

        public string Text => MenuLanguage.Code == "vi" || string.IsNullOrEmpty(english) ? vietnamese : english;
    }

    // Presentation only. Combat reads HeroLevel stats and never these ratings.
    [Serializable]
    public sealed class HeroProfile
    {
        public const int MaxBars = 5;

        [SerializeField, InspectorName("Độ khó")] private HeroDifficulty difficulty;
        [SerializeField, Range(0, MaxBars), InspectorName("Vạch Sức công")] private int attackBars;
        [SerializeField, Range(0, MaxBars), InspectorName("Vạch Máu")] private int healthBars;
        [SerializeField, Range(0, MaxBars), InspectorName("Vạch Tốc độ đánh")] private int attackSpeedBars;
        [SerializeField, Range(0, MaxBars), InspectorName("Vạch Tốc độ chạy")] private int movementSpeedBars;
        [SerializeField, Range(0, MaxBars), InspectorName("Vạch Chí mạng")] private int criticalBars;
        [SerializeField, InspectorName("Ưu điểm")] private List<HeroProfileLine> strengths;
        [SerializeField, InspectorName("Nhược điểm")] private List<HeroProfileLine> weaknesses;

        public HeroDifficulty Difficulty => difficulty;
        public IReadOnlyList<HeroProfileLine> Strengths => strengths;
        public IReadOnlyList<HeroProfileLine> Weaknesses => weaknesses;

        public int GetBars(StatType stat)
        {
            switch (stat)
            {
                case StatType.Damage: return attackBars;
                case StatType.HP: return healthBars;
                case StatType.AttackSpeed: return attackSpeedBars;
                case StatType.MovementSpeed: return movementSpeedBars;
                case StatType.CriticalChance: return criticalBars;
                default: return 0;
            }
        }
    }
}
