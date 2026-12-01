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
            var armory = AssetDatabase.LoadAssetAtPath<ArmoryDatabase>("Assets/The Archer/Scriptables/Armory/Armory Database.asset");
            var hero = armory.GetDefaultHero();
            var root = new GameObject("Isolated stage stars");
            root.SetActive(false);
            var saves = new TestSaves();
            var wallets = new TestWallets();
            var save = saves.GetSave<StageSave>("Stage");
            save.Init();
            var armorySave = new ArmorySave();
            armorySave.Init();
            var heroSave = armorySave.GetHeroSave(hero.Id);
            heroSave.IsUnlocked = true;
            var previousSaves = GameController.SaveManager;
            var previousWallets = GameController.CurrenciesManager;
            var previousArmory = GameController.ArmoryManager;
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
                typeof(ArmoryManager).GetProperty("EquippedHero").SetValue(manager, hero);
                SetGameService(nameof(GameController.SaveManager), saves);
                SetGameService(nameof(GameController.CurrenciesManager), wallets);
                SetGameService(nameof(GameController.ArmoryManager), manager);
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

                bool observedCoherentClaim = false;
                var gold = wallets.GetCurrency("gold", false);
                gold.OnAmountChanged += wallet => observedCoherentClaim = wallet.Amount == 360 &&
                    wallets.GetCurrency("gem", false).Amount == 50 &&
                    wallets.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false).Amount == 30 &&
                    heroSave.Shards == 150 && save.IsStarRewardClaimed(stage, StageDifficulty.Basic, 3) &&
                    !StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 3);
                Check(StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 3) && observedCoherentClaim,
                    "Perfect reward must credit all resources and block duplicate claims before wallet notifications.");
                Check(!StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 3), "Second click must not pay again.");
                Check(StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 1) && StageStarRewards.TryClaim(stage, StageDifficulty.Basic, 2) &&
                    Gold() == 600 && wallets.GetCurrency("gem", false).Amount == 58 &&
                    wallets.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false).Amount == 40 && heroSave.Shards == 300,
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
                return $"Stage stars: {checks} isolated checks passed.";

                int Gold() => wallets.GetCurrency("gold", false).Amount;
            }
            finally
            {
                SetGameService(nameof(GameController.SaveManager), previousSaves);
                SetGameService(nameof(GameController.CurrenciesManager), previousWallets);
                SetGameService(nameof(GameController.ArmoryManager), previousArmory);
                UnityEngine.Object.DestroyImmediate(root);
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
