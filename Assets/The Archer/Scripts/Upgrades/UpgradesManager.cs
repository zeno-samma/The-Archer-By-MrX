using System.Collections.Generic;
using UnityEngine;

namespace MrX.Upgrades
{
    public class UpgradesManager : MonoBehaviour, IUpgradesManager
    {
        [SerializeField] protected UpgradesDatabase database;

        protected UpgradesSave save;

        protected List<UpgradeBehavior> acquiredUpgrades = new List<UpgradeBehavior>();

        protected virtual void Awake()
        {
            if (!GameController.RegisterUpgradesManager(this))
            {
                Destroy(gameObject);

                return;
            }

            save = GameController.SaveManager.GetSave<UpgradesSave>("Upgrades Save");
            save.Init();

            foreach (var upgrade in database.GetAvailableUpgrades())
            {
                if (GetUpgradeLevel(upgrade.UpgradeType) < upgrade.DevStartLevel)
                {
                    save.SetUpgradeLevel(upgrade.UpgradeType, upgrade.DevStartLevel);
                }
            }
        }

        public virtual void OnStageLoaded()
        {
            foreach (var upgrade in database.GetAvailableUpgrades())
            {
                var upgradeLevel = save.GetUpgradeLevel(upgrade.UpgradeType);
                if (upgradeLevel >= 0)
                {
                    var upgradeBehavior = Instantiate(upgrade.Prefab).GetComponent<UpgradeBehavior>();

                    upgradeBehavior.Init(upgrade);
                    upgradeBehavior.SetUpgradeLevel(upgradeLevel);

                    acquiredUpgrades.Add(upgradeBehavior);
                }
            }
        }

        public virtual void OnStageUnloaded()
        {
            for (int i = 0; i < acquiredUpgrades.Count; i++)
            {
                acquiredUpgrades[i].Clear();
            }

            acquiredUpgrades.Clear();
        }

        public virtual List<UpgradeData> GetAllUpgrades()
        {
            return new List<UpgradeData>(database.GetAvailableUpgrades());
        }

        public virtual void IncrementUpgradeLevel(UpgradeType upgradeType)
        {
            var upgradeData = GetUpgradeData(upgradeType);
            if (upgradeData == null) return;

            var level = save.GetUpgradeLevel(upgradeType);
            save.SetUpgradeLevel(upgradeType, level + 1);

            upgradeData.SetLevel(level + 1);
            GameController.AchievementsManager?.Record(Achievements.AchievementMetric.PermanentUpgrades);
        }

        public virtual int GetUpgradeLevel(UpgradeType upgradeType)
        {
            return save.GetUpgradeLevel(upgradeType);
        }

        public virtual bool IsUpgradeAquired(UpgradeType upgradeType)
        {
            var level = save.GetUpgradeLevel(upgradeType);

            return level != -1;
        }

        public virtual UpgradeData GetUpgradeData(UpgradeType upgradeType)
        {
            return UpgradesDatabase.IsAvailable(upgradeType) ? database.GetUpgrade(upgradeType) : null;
        }

        public virtual float GetUpgadeValue(UpgradeType upgradeType)
        {
            var data = GetUpgradeData(upgradeType);
            var level = GetUpgradeLevel(upgradeType);

            if (level >= 0 && data != null)
            {
                return data.GetLevel(level).Value;
            }

            return 0;
        }
    }
}
