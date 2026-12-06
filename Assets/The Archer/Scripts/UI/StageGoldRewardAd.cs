using System;
using System.Collections;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Crafting;
using MrX.Progression;
using MrX.Rewards;
using MrX.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    [RequireComponent(typeof(StageCompleteScreen))]
    public sealed class StageGoldRewardAd : MonoBehaviour
    {
        private const string AndroidTestRewardedId = "ca-app-pub-3940256099942544/5224354917";
        private const string DailyUsageSaveKey = "Stage Reward Ad Daily Usage";
        private const int DefaultResetUtcOffsetHours = 7;

        [SerializeField] private Button watchAdButton;
        [SerializeField] private Button claimButton;
        [SerializeField] private GameObject dailyAdQuota;
        [SerializeField] private TMP_Text dailyAdsRemaining;
        [SerializeField, Min(1)] private int dailyAdLimit = 5;

        private StageCompleteScreen resultScreen;
        private RewardedAdSession rewardedAd;
        private bool rewardGranted;
        private StageRewardAdDailySave dailyUsage;
        private float nextDailyCheck;

        private int DailyLimit => Mathf.Max(1, dailyAdLimit);
        private int ResetUtcOffsetHours => GameController.DailyQuestsManager?.Database?.resetUtcOffsetHours
            ?? DefaultResetUtcOffsetHours;
        private static bool AllowsRewardAd => StageController.CurrentDifficulty is
            StageDifficulty.Basic or StageDifficulty.Intermediate or StageDifficulty.Hard;
        private bool CanOfferAd => AllowsRewardAd && isActiveAndEnabled && resultScreen.IsOpen && !rewardGranted
            && dailyUsage != null && dailyUsage.Remaining(DailyLimit) > 0 && HasRewards();

        private void Awake()
        {
            resultScreen = GetComponent<StageCompleteScreen>();
            if (watchAdButton == null || claimButton == null || claimButton == watchAdButton) return;

            rewardedAd = new RewardedAdSession(AndroidTestRewardedId);
            rewardedAd.Changed += RefreshAdButton;
            watchAdButton.interactable = false;
            watchAdButton.onClick.AddListener(ShowAd);
        }

        private void OnEnable()
        {
            if (!AllowsRewardAd)
            {
                if (rewardedAd != null) watchAdButton.gameObject.SetActive(false);
                if (dailyAdQuota != null) dailyAdQuota.SetActive(false);
                return;
            }

            if (rewardedAd != null) StartCoroutine(PrepareForResult());
        }

        private IEnumerator PrepareForResult()
        {
            yield return new WaitUntil(() => resultScreen.IsOpen);

            dailyUsage = GameController.SaveManager.GetSave<StageRewardAdDailySave>(DailyUsageSaveKey);
            if (!RefreshDailyUsage()) UpdateDailyUsageDisplay();
            PrepareAd();
        }

        private void Update()
        {
            if (dailyUsage == null || !resultScreen.IsOpen || Time.unscaledTime < nextDailyCheck) return;
            nextDailyCheck = Time.unscaledTime + 1f;
            RefreshDailyUsage();
            PrepareAd();
        }

        private bool RefreshDailyUsage()
        {
            if (!dailyUsage.EnsureDay(DateTime.UtcNow, ResetUtcOffsetHours)) return false;
            UpdateDailyUsageDisplay();
            GameController.SaveManager.Save(false);
            return true;
        }

        private void UpdateDailyUsageDisplay()
        {
            if (dailyAdsRemaining != null)
                dailyAdsRemaining.text = $"{dailyUsage.Remaining(DailyLimit)}/{DailyLimit}";
        }

        private static bool HasRewards()
        {
            if (StageController.ResultProfileXp > 0 && PlayerProgression.TotalXp < PlayerXpCurve.MaxTotalXp) return true;
            foreach (var entry in StageController.DropManager.ResultCurrencies)
                if (entry.Value > 0) return true;
            foreach (var loot in StageController.DropManager.ResultItems)
                if (loot.amount > 0) return true;
            return false;
        }

        private void PrepareAd()
        {
            if (CanOfferAd) rewardedAd.Prepare();
            RefreshAdButton();
        }

        private void RefreshAdButton()
        {
            watchAdButton.interactable = rewardedAd.Ready && CanOfferAd;
        }

        private void ShowAd()
        {
            if (!AllowsRewardAd || dailyUsage == null) return;
            RefreshDailyUsage();
            if (!CanOfferAd || !rewardedAd.Ready)
            {
                PrepareAd();
                return;
            }

            bool claimWasInteractable = claimButton.interactable;
            claimButton.interactable = false;
            if (!rewardedAd.TryShow(OnRewardEarned, FinishAd)) FinishAd();

            void FinishAd()
            {
                if (this == null) return;
                claimButton.interactable = claimWasInteractable;
                PrepareAd();
            }
        }

        private void OnRewardEarned()
        {
            if (!AllowsRewardAd || rewardGranted || !resultScreen.IsOpen || dailyUsage == null) return;
            dailyUsage.EnsureDay(DateTime.UtcNow, ResetUtcOffsetHours);
            if (dailyUsage.Remaining(DailyLimit) == 0) return;
            rewardGranted = true;
            RefreshAdButton();

            var armory = GameController.ArmoryManager;
            var wallets = GameController.CurrenciesManager;
            var drop = StageController.DropManager;
            var currencyDeposits = new Dictionary<CurrencySave, int>();
            var currencyAwarded = new Dictionary<string, int>();
            var lootAwarded = new Dictionary<LuckyGrant, int>();

            foreach (var entry in drop.ResultCurrencies)
            {
                int amount = AddCurrencyBonus(wallets.GetCurrency(entry.Key, false), entry.Value, currencyDeposits);
                if (amount > 0) currencyAwarded.Add(entry.Key, amount);
            }
            foreach (var reward in drop.ResultItems)
            {
                if (reward.kind != LuckyRewardKind.Currency || reward.amount <= 0) continue;
                int amount = AddCurrencyBonus(wallets.GetCurrency(reward.currencyId, false), reward.amount, currencyDeposits);
                if (amount > 0) lootAwarded.Add(reward, amount);
            }

            var saves = GameController.SaveManager;
            var batch = saves as SaveManager;
            batch?.BeginGameplayBatch();
            int awardedXp;
            try
            {
                if (!CurrencySave.TryDepositRewards(currencyDeposits, () => true))
                {
                    currencyAwarded.Clear();
                    lootAwarded.Clear();
                }

                bool runesChanged = false;
                foreach (var reward in drop.ResultItems)
                {
                    if (reward.kind == LuckyRewardKind.Currency || reward.amount <= 0) continue;
                    int amount = GrantLootBonus(armory, reward);
                    if (amount <= 0) continue;
                    lootAwarded.Add(reward, amount);
                    runesChanged |= reward.kind == LuckyRewardKind.Rune;
                }

                awardedXp = PlayerProgression.AwardResultBonusXp(StageController.ResultProfileXp);
                if (awardedXp > 0 || currencyAwarded.Count > 0 || lootAwarded.Count > 0)
                    dailyUsage.TryRecordReward(DailyLimit);
                if (runesChanged) armory.NotifyRuneInventoryChanged();
                GameController.AchievementsManager?.RecordDaily(Achievements.DailyAchievementType.RewardedAds);
                GameController.AchievementsManager?.FlushPending();
                armory.Crafting?.FlushPending();
            }
            finally
            {
                if (batch != null) batch.CommitGameplayBatch();
                else saves.Save(false);
            }

            UpdateDailyUsageDisplay();
            resultScreen.ShowDoubledRewards(awardedXp, currencyAwarded, lootAwarded);
            PlayerProgression.NotifyRunSettled(awardedXp);
        }

        private static int AddCurrencyBonus(CurrencySave wallet, int amount, IDictionary<CurrencySave, int> deposits)
        {
            if (wallet == null || amount <= 0) return 0;
            deposits.TryGetValue(wallet, out int reserved);
            int credited = (int)Math.Min(amount, (long)int.MaxValue - wallet.Amount - reserved);
            if (credited <= 0) return 0;
            deposits[wallet] = reserved + credited;
            return credited;
        }

        private static int GrantLootBonus(ArmoryManager armory, LuckyGrant reward)
        {
            switch (reward.kind)
            {
                case LuckyRewardKind.HeroShard:
                    return armory.GetHeroSave(reward.heroId)?.TryAddShards(reward.amount) == true ? reward.amount : 0;
                case LuckyRewardKind.Rune:
                    var rune = RuneInventory.Find(reward.runeId);
                    return armory.Bag.Save.TryReceiveRune(rune, reward.amount) ? reward.amount : 0;
                case LuckyRewardKind.Material:
                case LuckyRewardKind.Fragments:
                    var loot = new CraftingLoot
                    {
                        isFragment = reward.kind == LuckyRewardKind.Fragments,
                        itemId = reward.itemId,
                        material = reward.material,
                        amount = reward.amount
                    };
                    return armory.Crafting?.Service.AddLoot(loot) == true ? reward.amount : 0;
                case LuckyRewardKind.Equipment:
                    var item = armory.GetItemData(reward.itemId);
                    if (item == null) return 0;
                    int awarded = 0;
                    while (awarded < reward.amount)
                    {
                        if (armory.IsItemUnlocked(item))
                        {
                            if (!armory.IncreaseItemLevel(item)) break;
                        }
                        else armory.UnlockItem(item);
                        awarded++;
                    }
                    return awarded;
                default:
                    return 0;
            }
        }

        private void OnDestroy()
        {
            if (rewardedAd == null) return;
            watchAdButton.onClick.RemoveListener(ShowAd);
            rewardedAd.Dispose();
        }
    }

    [Serializable]
    internal sealed class StageRewardAdDailySave : ISave
    {
        [SerializeField] private int activeDay = -1;
        [SerializeField] private int rewardsGranted;

        public bool EnsureDay(DateTime utcNow, int utcOffsetHours)
        {
            int day = (int)(utcNow.AddHours(utcOffsetHours).Ticks / TimeSpan.TicksPerDay);
            if (day <= activeDay) return false;

            activeDay = day;
            rewardsGranted = 0;
            return true;
        }

        public int Remaining(int limit) => limit - Mathf.Clamp(rewardsGranted, 0, limit);

        public bool TryRecordReward(int limit)
        {
            int remaining = Remaining(limit);
            if (remaining == 0) return false;

            rewardsGranted = limit - remaining + 1;
            return true;
        }

        public void Flush() { }
    }
}
