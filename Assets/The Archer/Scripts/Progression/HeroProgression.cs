using MrX.Armory;
using UnityEngine;

namespace MrX.Progression
{
    public static class HeroProgression
    {
        private const int ProfileDrivenLevelCap = 5;

        public static int GetEffectiveLevelIndex(HeroData hero, HeroSaveData heroSave)
        {
            if (!heroSave.IsUnlocked)
                return 0;

            int profileLevelIndex = Mathf.Min(PlayerProgression.Current.Level,
                Mathf.Min(ProfileDrivenLevelCap, hero.AuthoredLevelCount)) - 1;
            int effectiveLevelIndex = Mathf.Max(heroSave.Level, profileLevelIndex);
            return Mathf.Clamp(effectiveLevelIndex, 0, hero.HeroLevelCount - 1);
        }
    }
}
