using System.Collections.Generic;
using UnityEngine;

namespace MrX
{
    [CreateAssetMenu(fileName = "Experience Data", menuName = "MrX Studio/Experience Data")]
    public class ExperienceData: ScriptableObject 
    {
        [InspectorName("Các mốc lên cấp trong trận")]
        public List<ExperienceDataLevel> levels;

        public virtual float GetXP(int levelId)
        {
            if(levelId >= levels.Count) levelId = levels.Count - 1;
            return levels[levelId].xp;
        }

        protected virtual void OnValidate()
        {
            if (levels == null || levels.Count < 0) return;

            var prevMultiplier = levels[0].multiplier;
            for(int i = 1;  i < levels.Count; i++)
            {
                var prev = levels[i - 1];
                var level = levels[i];

                var multiplier = level.multiplier;
                if (multiplier <= 0)
                {
                    multiplier = prevMultiplier;
                } else
                {
                    prevMultiplier = multiplier;
                }

                level.xp = prev.xp * multiplier;

                levels[i] = level;
            }
        }
    }

    [System.Serializable]
    public struct ExperienceDataLevel
    {
        [InspectorName("Hệ số so với mốc trước (×)"), Tooltip("Dùng khi tính lại bảng: XP mốc này = XP mốc trước × hệ số.")]
        public float multiplier;
        [InspectorName("Kinh nghiệm cần để lên cấp")]
        public float xp;
    }
}