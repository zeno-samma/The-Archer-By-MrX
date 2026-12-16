using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Currency;
using MrX.Save;
using UnityEngine;

namespace MrX.Development
{
    internal static class StarterProfile
    {
        internal static bool Apply(DeveloperToolsSettings settings, ArmoryManager armory, ICurrenciesManager wallets, ISaveManager saves)
        {
            if (!settings || StageDifficultyTrial.IsActive ||
                !armory || armory.Bag?.Save is not ArmorySave inventory ||
                wallets == null || saves == null)
                return false;

            bool open = settings.open;
            if (open ? inventory.OpenStarterProfileApplied : inventory.AlphaStarterProfileApplied) return false;
            var loadout = settings.GetStarterLoadout();
            if (loadout == null) return false;

            var currencyRewards = new Dictionary<CurrencySave, int>();
            if (!PlanCurrency(wallets, currencyRewards, "gold", loadout.gold) ||
                !PlanCurrency(wallets, currencyRewards, "gem", loadout.gems) ||
                !PlanCurrency(wallets, currencyRewards, EquipmentRuneSockets.HammerCurrencyId, loadout.socketHammers))
                return Invalid(settings, "a configured wallet is unavailable");

            var hero = armory.EquippedHero;
            HeroSaveData levelSave = null;
            int targetLevel = 0;
            if (loadout.heroLevel > 0)
            {
                levelSave = hero ? armory.GetHeroSave(hero.Id) : null;
                if (levelSave?.IsUnlocked != true || hero.HeroLevelCount == 0)
                    return Invalid(settings, "the selected hero has no level progression");
                targetLevel = Mathf.Min(loadout.heroLevel, hero.HeroLevelCount) - 1;
            }

            HeroSaveData cardSave = null;
            int missingCards = 0;
            if (loadout.heroCards > 0)
            {
                var cards = loadout.heroCardType ? loadout.heroCardType : hero?.Shard;
                var cardHero = cards ? cards.Hero : null;
                if (!cardHero || string.IsNullOrEmpty(cardHero.Id) || cardHero.Shard != cards ||
                    armory.GetHeroData(cardHero.Id) != cardHero)
                    return Invalid(settings, "the hero card type is not registered");
                cardSave = armory.GetHeroSave(cardHero.Id);
                missingCards = MissingAmount(loadout.heroCards, cardSave.Shards);
            }

            var runes = new Dictionary<RuneData, int>();
            foreach (var entry in loadout.startingRunes ?? Array.Empty<DeveloperToolsSettings.AlphaRuneEntry>())
            {
                if (entry == null || !entry.rune || entry.quantity <= 0 || RuneAvailabilitySettings.IsBanned(entry.rune)) continue;
                if (RuneInventory.Find(entry.rune.Id) != entry.rune)
                    return Invalid(settings, "rune is not registered: " + entry.rune.name);
                runes.TryGetValue(entry.rune, out int amount);
                runes[entry.rune] = (int)Math.Min(int.MaxValue, (long)amount + entry.quantity);
            }

            var items = new List<ItemData>();
            var selectedItems = new HashSet<string>();
            foreach (var item in loadout.startingEquipment ?? Array.Empty<ItemData>())
            {
                if (!item) continue;
                if (string.IsNullOrEmpty(item.Id) || armory.GetItemData(item.Id) != item || item.ItemLevelCount == 0)
                    return Invalid(settings, "equipment is not registered: " + item.name);
                if (selectedItems.Add(item.Id) && !armory.IsItemUnlocked(item.Id) &&
                    !inventory.PendingEquipment.Exists(entry => entry.id == item.Id))
                    items.Add(item);
            }

            bool configured = levelSave != null || cardSave != null || loadout.gold > 0 ||
                loadout.gems > 0 || loadout.socketHammers > 0 || runes.Count > 0 || selectedItems.Count > 0;
            if (!configured || saves.GetSave<ContinuePlayingSave>("Continue Playing").HasUnfinishedStageData)
                return false;

            bool changedLevel = false;
            bool changedRunes = false;
            // Set equipment and progression before publishing changes to wallet or inventory listeners.
            armory.GrantEquipmentLoot(items, () =>
            {
                if (!CurrencySave.TryDepositRewards(currencyRewards, () =>
                {
                    changedLevel = levelSave?.RaiseStartingLevel(targetLevel) ?? false;
                    if (missingCards > 0) cardSave.TryAddShards(missingCards);
                    foreach (var rune in runes)
                    {
                        int missing = MissingAmount(rune.Value, inventory.RuneAmount(rune.Key.Id));
                        if (missing > 0 && inventory.TryReceiveRune(rune.Key, missing, notify: false)) changedRunes = true;
                    }
                    if (open) inventory.OpenStarterProfileApplied = true;
                    else inventory.AlphaStarterProfileApplied = true;
                    return true;
                })) return;

                saves.Save(false);
            });
            if (changedLevel) levelSave.NotifyStartingLevelChanged();
            if (changedRunes && items.Count == 0) armory.NotifyRuneInventoryChanged();
            return open ? inventory.OpenStarterProfileApplied : inventory.AlphaStarterProfileApplied;
        }

        private static int MissingAmount(int target, int owned) => Mathf.Max(0, target - Mathf.Max(0, owned));

        private static bool PlanCurrency(ICurrenciesManager wallets, Dictionary<CurrencySave, int> rewards, string id, int target)
        {
            if (target <= 0) return true;
            var wallet = wallets.GetCurrency(id, false);
            if (wallet == null) return false;
            int missing = MissingAmount(target, wallet.Amount);
            return missing == 0 || rewards.TryAdd(wallet, missing);
        }

        private static bool Invalid(DeveloperToolsSettings settings, string reason)
        {
            Debug.LogWarning((settings.open ? "Open" : "Alpha Test") +
                " starter profile was skipped because " + reason + ".", settings);
            return false;
        }
    }
}
