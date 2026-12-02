using System;
using System.Collections.Generic;
using System.Reflection;
using MrX.Armory;
using MrX.Currency;
using MrX.Save;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class StageStarVerification
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        public static string Verify()
        {
            var stages = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath);
            var stage = stages.GetStageData(0);
            const string armoryPath = "Assets/The Archer/Scriptables/Armory";
            var armory = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<ArmoryDatabase>($"{armoryPath}/Armory Database.asset"));
            var ranger = armory.Heroes.Find(candidate => candidate.Name == "Ranger");
            var mage = armory.Heroes.Find(candidate => candidate.Name == "Mage");
            var lockedHero = AssetDatabase.LoadAssetAtPath<HeroData>($"{armoryPath}/Heroes/Hero Data 002.asset");
            if (!armory.Heroes.Contains(lockedHero)) armory.Heroes.Add(lockedHero);
            var root = new GameObject("Isolated stage stars");
            root.SetActive(false);
            var saves = new TestSaves();
            var wallets = new TestWallets();
            var save = saves.GetSave<StageSave>("Stage");
            save.Init();
            var armorySave = new ArmorySave();
            armorySave.Init();
            var rangerSave = armorySave.GetHeroSave(ranger.Id);
            var mageSave = armorySave.GetHeroSave(mage.Id);
            var lockedHeroSave = armorySave.GetHeroSave(lockedHero.Id);
            var previousSaves = GameController.SaveManager;
            var previousWallets = GameController.CurrenciesManager;
            var previousArmory = GameController.ArmoryManager;
            var previousRandom = UnityEngine.Random.state;
            int checks = 0;

            void Check(bool valid, string message)
            {
                if (!valid) throw new InvalidOperationException(message);
                checks++;
            }

            try
            {
                var manager = root.AddComponent<ArmoryManager>();
                typeof(ArmoryManager).GetField("database", PrivateInstance).SetValue(manager, armory);
                typeof(ArmoryManager).GetField("save", PrivateInstance).SetValue(manager, armorySave);
                typeof(ArmoryManager).GetProperty("EquippedHero").SetValue(manager, ranger);
                SetGameService(nameof(GameController.SaveManager), saves);
                SetGameService(nameof(GameController.CurrenciesManager), wallets);
                SetGameService(nameof(GameController.ArmoryManager), manager);
                UnityEngine.Random.InitState(1729);
                var record = typeof(StageSave).GetMethod("RecordStarClear", PrivateInstance);

                Check(save.GetBestStars(stage, StageDifficulty.Basic) == 0, "Uncleared stage must start at zero stars.");
                Check(!StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 1), "Uncleared reward must be locked.");
                save.UnlockStage(stage);
                save.CompleteDifficulty(stage, StageDifficulty.Basic);
                Check(save.GetBestStars(stage, StageDifficulty.Basic) == 1, "Legacy clear proves one star.");
                record.Invoke(save, new object[] { stage, StageDifficulty.Basic, 49.99f, 100f });
                Check(save.GetBestStars(stage, StageDifficulty.Basic) == 1, "Below half HP must award one star.");
                record.Invoke(save, new object[] { stage, StageDifficulty.Basic, 50f, 100f });
                Check(save.GetBestStars(stage, StageDifficulty.Basic) == 2, "Exactly half HP must award the second star.");
                record.Invoke(save, new object[] { stage, StageDifficulty.Basic, 99.99f, 100f });
                Check(!StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 3), "Rounded full HP must not award a perfect clear.");
                record.Invoke(save, new object[] { stage, StageDifficulty.Basic, 100f, 100f });
                record.Invoke(save, new object[] { stage, StageDifficulty.Basic, 10f, 100f });
                Check(save.GetBestStars(stage, StageDifficulty.Basic) == 3, "Perfect clear must persist after a weaker clear.");
                Check(save.GetBestStars(stage, StageDifficulty.Intermediate) == 0, "Star progress must be independent by difficulty.");
                Check(!StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 1) &&
                    !save.IsStarRewardClaimed(stage, StageDifficulty.Basic, 1) && Gold() == 0 && saves.SaveCount == 0,
                    "Claiming hero cards with no unlocked hero must keep the milestone unclaimed and wallets intact.");

                rangerSave.IsUnlocked = true;
                rangerSave.IsEquipped = true;
                mageSave.IsUnlocked = true;
                bool observedCoherentClaim = false;
                var gold = wallets.GetCurrency("gold", false);
                gold.OnAmountChanged += wallet => observedCoherentClaim = wallet.Amount == 360 &&
                    wallets.GetCurrency("gem", false).Amount == 50 &&
                    wallets.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false).Amount == 30 &&
                    rangerSave.Shards + mageSave.Shards == 150 && save.IsStarRewardClaimed(stage, StageDifficulty.Basic, 3) &&
                    !StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 3);
                Check(StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 3) && observedCoherentClaim,
                    "Perfect reward must credit all resources and block duplicate claims before wallet notifications.");
                Check(rangerSave.Shards > 0 && mageSave.Shards > 0 && lockedHeroSave.Shards == 0,
                    "Cards must be split across unlocked heroes, including the hero that is not equipped.");
                Check(!StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 3) &&
                    rangerSave.Shards + mageSave.Shards == 150 && lockedHeroSave.Shards == 0,
                    "Second click must not pay again.");

                int rangerBefore = rangerSave.Shards;
                int mageBefore = mageSave.Shards;
                Check(StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 1) &&
                    rangerSave.Shards > rangerBefore && mageSave.Shards > mageBefore &&
                    rangerSave.Shards + mageSave.Shards == 200 && lockedHeroSave.Shards == 0,
                    "The first chest must split exactly 50 cards between Ranger and Mage.");
                rangerBefore = rangerSave.Shards;
                mageBefore = mageSave.Shards;
                mageSave.IsUnlocked = false;
                Check(StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 2) &&
                    rangerSave.Shards == rangerBefore + 100 && mageSave.Shards == mageBefore && lockedHeroSave.Shards == 0,
                    "The sole unlocked hero must receive all 100 cards.");
                Check(Gold() == 600 && wallets.GetCurrency("gem", false).Amount == 58 &&
                    wallets.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false).Amount == 40,
                    "Each earned milestone must pay the authored reward and remain independently claimable.");
                Check(saves.SaveCount == 3, "Only successful claims should save.");

                save.Flush();
                var restored = JsonUtility.FromJson<StageSave>(JsonUtility.ToJson(save));
                restored.Init();
                Check(restored.GetBestStars(stage, StageDifficulty.Basic) == 3 &&
                    restored.IsStarRewardClaimed(stage, StageDifficulty.Basic, 3) &&
                    !restored.IsStarRewardClaimed(stage, StageDifficulty.Intermediate, 3),
                    "Star progress and claims must round-trip without affecting other difficulties.");
                Check(restored.GetBestStars(stage, StageDifficulty.Nightmare) == 0 &&
                    stage.GetStarReward(StageDifficulty.Nightmare, 1) == null &&
                    !StageStarRewards.TryClaim(stage, StageDifficulty.Nightmare, 1), "Nightmare must have no star milestones.");

                foreach (var registeredStage in stages.Stages)
                {
                    save.UnlockStage(registeredStage);
                    save.CompleteDifficulty(registeredStage, StageDifficulty.Basic);
                    save.CompleteDifficulty(registeredStage, StageDifficulty.Intermediate);
                    save.CompleteDifficulty(registeredStage, StageDifficulty.Hard);
                    record.Invoke(save, new object[] { registeredStage, StageDifficulty.Hard, 100f, 100f });
                    for (int tier = 1; tier <= 3; tier++)
                    {
                        var silver = wallets.GetCurrency("silver_chest_key", false);
                        var goldKey = wallets.GetCurrency("gold_chest_key", false);
                        int expectedSilver = silver.Amount + (tier < 3 ? 1 : 0);
                        int expectedGold = goldKey.Amount + (tier == 3 ? 1 : 0);
                        int savesBefore = saves.SaveCount;
                        Check(StageStarRewards.TryClaim(registeredStage, StageDifficulty.Hard, tier) &&
                            silver.Amount == expectedSilver && goldKey.Amount == expectedGold && saves.SaveCount == savesBefore + 1,
                            $"{registeredStage.StageName} Hard chest {tier} must deliver its one key and save the claim.");
                        Check(!StageStarRewards.TryClaim(registeredStage, StageDifficulty.Hard, tier) &&
                            silver.Amount == expectedSilver && goldKey.Amount == expectedGold && saves.SaveCount == savesBefore + 1,
                            $"{registeredStage.StageName} Hard chest {tier} cannot award its key again.");
                    }
                }
                return $"Stage stars: {checks} isolated checks passed.";

                int Gold() => wallets.GetCurrency("gold", false).Amount;
            }
            finally
            {
                SetGameService(nameof(GameController.SaveManager), previousSaves);
                SetGameService(nameof(GameController.CurrenciesManager), previousWallets);
                SetGameService(nameof(GameController.ArmoryManager), previousArmory);
                UnityEngine.Random.state = previousRandom;
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(armory);
            }
        }

        private static void SetGameService(string name, object service) => typeof(GameController).GetProperty(name).SetValue(null, service);

        private sealed class TestSaves : ISaveManager
        {
            private readonly SaveDatabase data = new SaveDatabase();
            public int SaveCount { get; private set; }
            public TestSaves() => data.Init();
            public T GetSave<T>(int hash) where T : ISave, new() => data.GetSave<T>(hash);
            public T GetSave<T>(string key) where T : ISave, new() => data.GetSave<T>(key);
            public void Save(bool multithreading = false) => SaveCount++;
        }

        private sealed class TestWallets : ICurrenciesManager
        {
            private readonly Dictionary<string, CurrencySave> wallets = new Dictionary<string, CurrencySave>
            {
                { "gold", new CurrencySave() },
                { "gem", new CurrencySave() },
                { "silver_chest_key", new CurrencySave() },
                { "gold_chest_key", new CurrencySave() },
                { EquipmentRuneSockets.HammerCurrencyId, new CurrencySave() }
            };

            public CurrencySave GetCurrency(string id, bool gameplay) => !gameplay && wallets.TryGetValue(id, out var wallet) ? wallet : null;
            public CurrencySave GetDefaultCurrency(bool gameplay) => GetCurrency("gold", gameplay);
            public List<CurrencySave> GetAllCurrencies(bool gameplay) => gameplay ? new List<CurrencySave>() : new List<CurrencySave>(wallets.Values);
            public void ApplyGameplayAmounts() { }
            public void EraseGameplayAmounts() { }
        }
    }
}
