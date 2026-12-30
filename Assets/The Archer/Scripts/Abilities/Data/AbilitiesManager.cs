using MrX.Extensions;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MrX.Abilities
{
    public class AbilitiesManager : MonoBehaviour
    {
        [SerializeField] protected AbilitiesDatabase abilitiesDatabase;
        public AbilitiesDatabase AbilitiesDatabase => abilitiesDatabase;

        [SerializeField] protected TestingDatabase testingDatabase;

        protected List<IAbilityBehavior> acquiredAbilities = new List<IAbilityBehavior>();

        protected AbilitiesSave save;
        protected ContinuePlayingSave ContinuePlayingSave { get; set; }
        internal bool IsRestoringSavedAbilities { get; private set; }

        protected virtual void Awake()
        {
            save = GameController.SaveManager.GetSave<AbilitiesSave>("Abilities Save");
            save.Init();

            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");

            // Usualy the data isn't getting reset only if the Player continues the game after they've closed it without dying
            if (!ContinuePlayingSave.HasUnfinishedStageData) save.Clear();
        }

        protected virtual void Start()
        {
            StageController.RegisterAbilitiesManager(this);
        }

        #region Initialization

        public virtual void Init()
        {
            if (ContinuePlayingSave.HasUnfinishedStageData)
            {
                LoadAbilitiesFromSave();
            }

            if (testingDatabase != null)
            {
                for (int i = 0; i < testingDatabase.Presets.Count; i++)
                {
                    var preset = testingDatabase.Presets[i];

#if UNITY_EDITOR
                    if (preset.EnabledInEditor)
#else
                    if (preset.EnabledInBuild)
#endif
                    {
                        if (preset.Abilities.Count > 0) StageController.MarkDailyAchievementTrial();
                        AddTestingPresetAbilities(preset);
                    }
                }
            }
            LoadArmoryAbilities();
        }

        protected virtual void LoadAbilitiesFromSave()
        {
            var savedAbilities = save.GetSavedAbilities();
            IsRestoringSavedAbilities = true;
            try
            {
                for (int i = 0; i < savedAbilities.Count; i++)
                {
                    AbilityType type = savedAbilities[i];
                    AbilityData data = abilitiesDatabase.GetAbility(type);
                    AddAbility(data, save.GetAbilityLevel(type));
                }
            }
            finally
            {
                IsRestoringSavedAbilities = false;
            }
        }

        protected virtual void AddTestingPresetAbilities(TestingPreset testingPreset)
        {
            for (int i = 0; testingPreset.Abilities.Count > i; i++)
            {
                AbilityType abilityType = testingPreset.Abilities[i].abilityType;

                if (IsAbilityAquired(abilityType)) continue;

                var data = abilitiesDatabase.GetAbility(abilityType);
                var level = testingPreset.Abilities[i].level;
                if (level >= data.LevelsCount) level = data.LevelsCount - 1;
                AddAbility(data, level);
            }
        }

        protected virtual void LoadArmoryAbilities()
        {
            foreach (var grant in GameController.ArmoryManager.GetEquippedItemAndHeroAbilityLevels())
            {
                var data = abilitiesDatabase.GetAbility(grant.Ability);
                int level = grant.GetEffectiveLevel(data) - 1;
                if (level < 0 || !CanUseInRun(grant.Ability)) continue;

                if (!IsAbilityAquired(grant.Ability))
                    AddAbility(data, level);
                else if (save.GetAbilityLevel(grant.Ability) < level)
                {
                    save.SetAbilityLevel(grant.Ability, level);
                    data.Upgrade(level);
                }
            }
        }

        #endregion

        public virtual AbilityData GetAvailableAbility(AbilityRarity rarity)
        {
            var abilities = GetRollCandidates(rarity);
            if (abilities.Count == 0)
            {
                abilities = GetRollCandidates(rarity, endgame: true);
            }

            return abilities.Count > 0 ? abilities.Random() : null;
        }

        public virtual List<AbilityData> GetAcquiredAbilities()
        {
            return acquiredAbilities.ConvertAll((ability) => ability.AbilityData);
        }

        public virtual List<AbilityData> GetAllAbilitiesOfRarity(AbilityRarity rarity)
        {
            var abilities = new List<AbilityData>();
            var rarityData = abilitiesDatabase.GetRarityData(rarity);

            for (int i = 0; i < abilitiesDatabase.AbilitiesCount; i++)
            {
                var ability = abilitiesDatabase.GetAbility(i);
                if (ability.Rarity == rarity)
                {
                    abilities.Add(ability);
                }
            }

            return abilities;
        }

        public virtual List<AbilityData> GetAllEndgameAbilitiesOfRarity(AbilityRarity rarity)
        {
            var abilities = new List<AbilityData>();
            var rarityData = abilitiesDatabase.GetRarityData(rarity);
            for (int i = 0; i < abilitiesDatabase.AbilitiesCount; i++)
            {
                var ability = abilitiesDatabase.GetAbility(i);
                if (ability.Rarity == rarity && ability.IsEndgameAbility)
                {
                    abilities.Add(ability);
                }
            }
            return abilities;
        }

        public virtual List<AbilityData> GetAbilitiesForSelector()
        {
            var rarities = abilitiesDatabase.GetRarities();
            var settings = abilitiesDatabase.RunAbilityRollSettings;
            bool useConfiguredWeights = settings != null && rarities.Any(r => settings.GetRarityWeight(r.Rarity) > 0);
            int Weight(AbilityRarityData rarity) => useConfiguredWeights ? settings.GetRarityWeight(rarity.Rarity) : rarity.Chance;
            float roll = Random.value * rarities.Sum(Weight);

            AbilityRarity selectedRarity = AbilityRarity.Common;
            foreach (var rarity in rarities)
            {
                int weight = Weight(rarity);
                if (weight <= 0) continue;
                selectedRarity = rarity.Rarity;
                if (roll < weight) break;
                roll -= weight;
            }

            if ((settings?.ApplyRarityBonus ?? true) && selectedRarity != AbilityRarity.Legendary &&
                Random.value * 100 < StageController.Player.Stats.ChanceToIncreaseRarity)
            {
                selectedRarity++;
            }

            return GetRunAbilitiesForSelector(selectedRarity);
        }

        internal List<AbilityData> GetRunAbilitiesForSelector(AbilityRarity rarity)
        {
            var settings = abilitiesDatabase.RunAbilityRollSettings;
            return settings != null ? SelectAbilities(rarity, settings) : GetAbilitiesForSelector(rarity);
        }

        public virtual List<AbilityData> GetAbilitiesForSelector(AbilityRarity rarity) => SelectAbilities(rarity, null);

        private List<AbilityData> SelectAbilities(AbilityRarity rarity, RunAbilityRollSettings settings)
        {
            int choiceCount = settings?.ChoiceCount ?? 3;
            var abilities = GetRollCandidates(rarity, settings: settings);
            var selectedAbilities = new List<AbilityData>(choiceCount);

            while (selectedAbilities.Count < choiceCount && abilities.Count > 0)
            {
                selectedAbilities.Add(abilities.PopRandom());
            }

            if (selectedAbilities.Count < choiceCount && (settings?.UseEndgameFallback ?? true))
            {
                var endgameAbilities = GetRollCandidates(rarity, endgame: true, settings: settings);
                while (selectedAbilities.Count < choiceCount && endgameAbilities.Count > 0)
                {
                    selectedAbilities.Add(endgameAbilities.PopRandom());
                }
            }

            if (selectedAbilities.Count == 0)
            {
                Debug.LogWarning($"No abilities available for selector. Check endgame abilities for {rarity} rarity");
            }

            return selectedAbilities;
        }

        private List<AbilityData> GetRollCandidates(AbilityRarity rarity, bool endgame = false, RunAbilityRollSettings settings = null)
        {
            if (!endgame)
            {
                var candidates = GetAllAbilitiesOfRarity(rarity);
                return settings == null ? candidates.Filter(IsAbilityAvailable) :
                    candidates.Filter(ability => IsAbilityAvailable(ability, settings));
            }

            var abilities = GetAllEndgameAbilitiesOfRarity(rarity);
            abilities.RemoveAll(ability => !CanRollInRun(ability.AbilityType, settings));
            return abilities;
        }

        private bool CanRollInRun(AbilityType type, RunAbilityRollSettings settings) =>
            CanUseInRun(type) && GameController.ArmoryManager?.EquippedHero?.BlocksAbility(type) != true &&
            !IsBlockedByExclusiveGroup(type) && (settings != null ? !settings.IsExcluded(type) : type is not (
                AbilityType.Defence_KilltoHeal or AbilityType.Orb_VampiricOrbs or AbilityType.Defence_Heal or
                AbilityType.Defence_Cure or AbilityType.Endgame_CommonHeal or AbilityType.Endgame_RareHeal or
                AbilityType.Endgame_MysticHeal or AbilityType.Endgame_LegendaryHeal));

        private bool IsBlockedByExclusiveGroup(AbilityType type) =>
            abilitiesDatabase.RunAbilityRollSettings?.HasExclusiveAbilityConflict(type, acquiredAbilities) == true &&
            !IsAbilityAquired(type);

        private static bool CanUseInRun(AbilityType type) =>
            type != AbilityType.Defence_SecondChance && type != AbilityType.Defence_HealEnhancement;

        public virtual bool IsAbilityAquired(AbilityType ability)
        {
            for (int i = 0; i < acquiredAbilities.Count; i++)
            {
                if (acquiredAbilities[i].AbilityType == ability) return true;
            }

            return false;
        }

        public virtual bool IsAbilityAvailable(AbilityData ability) => IsAbilityAvailable(ability, null);

        private bool IsAbilityAvailable(AbilityData ability, RunAbilityRollSettings settings)
        {
            if (ability == null || ability.IsEndgameAbility || !CanRollInRun(ability.AbilityType, settings)) return false;

            var isAquired = IsAbilityAquired(ability.AbilityType);

            if (!isAquired)
            {
                if (ability.Prerequisites.Count == 0) return true;

                var hasPrerequisite = false;
                for (int i = 0; i < ability.Prerequisites.Count; i++)
                {
                    var prerequisite = ability.Prerequisites[i];

                    if (IsAbilityAquired(prerequisite))
                    {
                        hasPrerequisite = true;
                        break;
                    }
                }

                return hasPrerequisite;
            }

            return save.GetAbilityLevel(ability.AbilityType) < ability.LevelsCount - 1 ||
                (ability.IsRepeatedAbility && (settings?.AllowRepeatAtMaxLevel ?? true));
        }

        public virtual void AddAbility(AbilityData abilityData, int level = 0)
        {
            if (abilityData == null || !CanUseInRun(abilityData.AbilityType)) return;
            if (!IsRestoringSavedAbilities && IsBlockedByExclusiveGroup(abilityData.AbilityType)) return;

            IAbilityBehavior ability = Instantiate(abilityData.Prefab).GetComponent<IAbilityBehavior>();
            ability.Init(abilityData, level);

            save.SetAbilityLevel(abilityData.AbilityType, level);
            acquiredAbilities.Add(ability);
        }

        public virtual void RemoveAbility(AbilityData abilityData)
        {
            for (int i = 0; i < acquiredAbilities.Count; i++)
            {
                var ability = acquiredAbilities[i];

                if (ability.AbilityData == abilityData)
                {
                    ability.Clear();

                    acquiredAbilities.RemoveAt(i);

                    save.RemoveAbility(abilityData.AbilityType);

                    break;
                }
            }
        }

        public virtual void DecreaseAbilityLevel(AbilityData abilityData)
        {
            var level = save.GetAbilityLevel(abilityData.AbilityType);
            if (level > 0)
            {
                save.SetAbilityLevel(abilityData.AbilityType, level - 1);

                for (int i = 0; i < acquiredAbilities.Count; i++)
                {
                    var ability = acquiredAbilities[i];

                    if (ability.AbilityData == abilityData)
                    {
                        abilityData.Upgrade(level - 1);

                        break;
                    }
                }
            }
        }

        public virtual void IncreaseAbilityLevel(AbilityData abilityData)
        {
            var level = save.GetAbilityLevel(abilityData.AbilityType);
            if (level < abilityData.LevelsCount - 1)
            {
                save.SetAbilityLevel(abilityData.AbilityType, level + 1);

                abilityData.Upgrade(level + 1);

            }
            else if (abilityData.IsRepeatedAbility)
            {
                abilityData.Upgrade(level);
            }
        }

        public virtual IAbilityBehavior GetAcquiredAbility(AbilityType abilityType)
        {
            for (int i = 0; i < acquiredAbilities.Count; i++)
            {
                if (acquiredAbilities[i].AbilityType == abilityType)
                {
                    return acquiredAbilities[i];
                }
            }

            return null;
        }

#if UNITY_EDITOR
        public virtual List<AbilityData> GetAllAbilitiesDev()
        {
            var abilities = new List<AbilityData>();

            for (int i = 0; i < abilitiesDatabase.AbilitiesCount; i++)
            {
                var ability = abilitiesDatabase.GetAbility(i);
                if (CanUseInRun(ability.AbilityType)) abilities.Add(ability);
            }

            return abilities;
        }

        public virtual int GetAbilityLevelDev(AbilityType type)
        {
            return save.GetAbilityLevel(type);
        }
#endif
    }
}
