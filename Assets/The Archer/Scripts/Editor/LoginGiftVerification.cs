using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
using MrX.LoginGifts;
using MrX.Weapon;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    /// <summary>Checks the day rules and the authored rewards without touching a player save.</summary>
    public static class LoginGiftVerification
    {
        private static int checks;

        [MenuItem("Tools/MrX Studio/Login Gift/Run Logic Checks")]
        private static void Run() => Debug.Log(Verify());

        public static string Verify()
        {
            checks = 0;
            var database = AssetDatabase.LoadAssetAtPath<LoginGiftDatabase>("Assets/The Archer/Scriptables/Resources/Login Gift Database.asset");
            Require(database != null && Resources.Load<LoginGiftDatabase>(LoginGiftDatabase.ResourcePath) == database, "The database must load from Resources.");
            VerifyRewards(database);
            VerifyDays(database.Days.Count);
            return $"Login gift: {checks} isolated checks passed. No player save modified.";
        }

        private static void VerifyRewards(LoginGiftDatabase database)
        {
            var currencies = new HashSet<string>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:CurrenciesDatabase"))
            {
                var list = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
                for (var property = list.GetIterator(); property.Next(true);)
                    if (property.propertyType == SerializedPropertyType.String && property.name == "id") currencies.Add(property.stringValue);
            }

            var armory = AssetDatabase.LoadAssetAtPath<ArmoryDatabase>("Assets/The Archer/Scriptables/Armory/Armory Database.asset");
            Require(database.Days.Count > 0, "Author at least one day.");
            for (int day = 0; day < database.Days.Count; day++)
            {
                var rewards = database.Days[day].Rewards;
                Require(rewards.Count > 0 && rewards.Count <= 2, $"Day {day + 1} must fit the two drawn slots.");
                foreach (var reward in rewards)
                {
                    if (reward.Kind == LoginGiftRewardKind.Equipment)
                    {
                        VerifyEquipment(armory, reward.Item, day + 1);
                        Require(rewards.Count == 1, $"Day {day + 1}: equipment fills the whole card.");
                        continue;
                    }

                    Require(reward.Amount > 0 && reward.Icon != null, $"Day {day + 1} needs an amount and an icon.");
                    if (reward.Kind == LoginGiftRewardKind.Currency)
                        Require(currencies.Contains(reward.CurrencyId), $"Day {day + 1} uses an unknown currency: {reward.CurrencyId}.");
                }
            }
        }

        private static void VerifyEquipment(ArmoryDatabase armory, ItemData item, int day)
        {
            Require(item != null && armory.GetItem(item.Id) == item, $"Day {day} needs an item registered in the armory.");
            Require(item.Icon != null && item.ItemLevelCount > 0, $"Day {day} needs an item with an icon and a level.");
            if (item is not WeaponData) return;
            foreach (var hero in armory.Heroes)
                Require(armory.Items.Any(other => other is WeaponData && other.EquipmentSet == item.EquipmentSet && other.AllowsHero(hero) &&
                    armory.HasWeaponAnimations(hero.Id, other.Id)), $"Day {day}: {hero.name} has no weapon in this set.");
        }

        private static void VerifyDays(int total)
        {
            var save = new LoginGiftSave();
            // One minute before midnight UTC.
            var now = new DateTime(2027, 1, 10, 23, 59, 0, DateTimeKind.Utc);
            Require(save.GetState(total, TrustedClock.Unconfirmed) == LoginGiftState.TimeUnconfirmed, "No gift before the date is confirmed.");

            for (int day = 0; day < total; day++)
            {
                Require(save.GetState(total, now) == LoginGiftState.Ready && save.ClaimedDays == day, "A new day must open exactly the next gift.");
                Require(!save.WasShown(now), "The board may open itself on a new day.");
                save.MarkShown(now);
                Require(save.WasShown(now), "The board must not open itself twice in one day.");
                save.MarkClaimed(now);
                var expected = day + 1 < total ? LoginGiftState.ClaimedToday : LoginGiftState.Finished;
                Require(save.GetState(total, now) == expected, "Only one gift may be claimed per day.");
                if (day + 1 == total) break;

                Require(save.GetState(total, TrustedClock.Unconfirmed) == LoginGiftState.TimeUnconfirmed, "Losing the clock must not open a gift.");
                Require(save.GetState(total, now.AddMinutes(1)) == LoginGiftState.Ready, "The next gift opens at midnight.");
                // Alternate between coming back the next day and after a long break.
                now = now.AddDays(day % 2 == 0 ? 1 : 9);
            }

            var restored = JsonUtility.FromJson<LoginGiftSave>(JsonUtility.ToJson(save));
            Require(restored.ClaimedDays == total && restored.GetState(total, now.AddDays(30)) == LoginGiftState.Finished, "The chain is given once per player.");
            Require(JsonUtility.FromJson<LoginGiftSave>("{}").GetState(total, now) == LoginGiftState.Ready, "Older profiles start at day one.");

            // 1.0.8 counted days at UTC+7, so a claim made after midnight in Vietnam is one day ahead of UTC.
            var vietnamNight = new DateTime(2027, 1, 10, 18, 0, 0, DateTimeKind.Utc);
            int aheadDay = (int)(vietnamNight.AddHours(7).Ticks / TimeSpan.TicksPerDay);
            var ahead = JsonUtility.FromJson<LoginGiftSave>($"{{\"claimedDays\":1,\"lastClaimDay\":{aheadDay}}}");
            Require(ahead.GetState(total, vietnamNight) == LoginGiftState.ClaimedToday && ahead.GetState(total, vietnamNight.AddHours(7)) == LoginGiftState.ClaimedToday,
                "The move to UTC must not hand out a second gift for the same day.");
            Require(ahead.GetState(total, vietnamNight.AddDays(1).AddHours(6)) == LoginGiftState.Ready, "The next gift opens on the following day.");
        }

        private static void Require(bool condition, string message)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
