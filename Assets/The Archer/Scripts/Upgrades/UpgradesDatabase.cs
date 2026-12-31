using System.Collections.Generic;
using UnityEngine;

namespace MrX.Upgrades
{
    [CreateAssetMenu(fileName = "Upgrades", menuName = "MrX Studio/Upgrades/Upgrades Database")]
    public class UpgradesDatabase : ScriptableObject
    {
        [InspectorName("Các nâng cấp vĩnh viễn")]
        [SerializeField] protected List<UpgradeData> upgrades;

        public int UpgradesCount => upgrades.Count;

        public static bool IsAvailable(UpgradeType type) =>
            type != UpgradeType.HPRecovery && type != UpgradeType.Revive;

        public IEnumerable<UpgradeData> GetAvailableUpgrades()
        {
            // Keep retired definitions available for historical achievement backfill.
            for (int i = 0; i < UpgradesCount; i++)
            {
                var upgrade = GetUpgrade(i);
                if (upgrade != null && IsAvailable(upgrade.UpgradeType))
                    yield return upgrade;
            }
        }

        public virtual UpgradeData GetUpgrade(int index)
        {
            return upgrades[index];
        }

        public virtual UpgradeData GetUpgrade(UpgradeType upgradeType)
        {
            foreach (var upgrade in upgrades)
            {
                if (upgrade.UpgradeType == upgradeType)
                {
                    return upgrade;
                }
            }

            return null;
        }
    }
}
