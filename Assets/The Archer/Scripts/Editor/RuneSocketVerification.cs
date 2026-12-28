using System;
using System.Linq;
using MrX.Armory;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class RuneSocketVerification
    {
        [MenuItem("Tools/MrX Studio/UI/Verify Rune Socket Migration")]
        private static void RunFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Run);
        public static void Run() => Debug.Log(Verify());

        public static string Verify()
        {
            static void Require(bool condition, string reason)
            {
                if (!condition) throw new InvalidOperationException(reason);
            }

            Require(!RuneBalanceSettings.CanSocketAtLevel(39) && RuneBalanceSettings.CanSocketAtLevel(40),
                "The campaign account level gate must open at 40.");
            Require(RuneInventory.Available.All(r => r != null && r.BonusType != RuneBonusType.ExtraFrontArrow),
                "Destroyed or retired rune in the active catalog.");
            var effects = Enum.GetValues(typeof(RuneBonusType)).Cast<RuneBonusType>()
                .Where(effect => effect != RuneBonusType.None && effect != RuneBonusType.ExtraFrontArrow).ToArray();
            foreach (ItemType item in Enum.GetValues(typeof(ItemType)))
            {
                var slot = item.ToEquipmentSlot();
                Require(slot != EquipmentSlot.SecondRing && slot.ToItemType() == item && RuneInventory.HasRunesFor(slot),
                    $"Invalid or missing rune slot for {item}.");
                foreach (var effect in effects)
                {
                    Require(RuneBalanceSettings.MaxPerSlot(effect) == 1 && RuneBalanceSettings.MaxCopies(effect) == 6,
                        $"Unexpected stacking limits for {effect}.");
                    for (var tier = RuneQuality.Standard; tier <= RuneQuality.Mythic; tier++)
                    {
                        var rune = RuneInventory.Resolve(slot, effect, tier);
                        Require(rune != null && rune.Icon != null && rune.BonusAmount > 0 &&
                            EquipmentRuneSockets.IsCompatible(slot, rune) && RuneInventory.Find(rune.Id) == rune,
                            $"Missing or invalid rune for {slot}, {effect}, {tier}.");
                    }
                }
            }

            // IDs from the original weapon pool and the previous generated tier format.
            const string arrow = "4a91d3eafdec570683feb5846822a25d";
            const string mythicArrow = "fusion-rune:0:2:5";
            const string attack = "5a504623b7374987b04b6604f4e2dcc7";
            const string betterAttack = "fusion-rune:0:6:2";
            const string speed = "fusion-rune:0:3:2";
            var ids = new[] { arrow, attack, speed, betterAttack, mythicArrow };
            Require(ids.All(id => RuneInventory.Find(id) != null), "A legacy ID is missing.");

            // Use a standalone save. No GameController or persistence state is replaced.
            var stacks = string.Join(",", ids.Select(id => "{\"id\":\"" + id + "\",\"amount\":1}"));
            var assigned = string.Join(",", ids.Select(id => "\"" + id + "\""));
            var json = "{\"migratedEquipmentSlotRunes\":true,\"migratedStandardRuneOwnership\":true," +
                "\"awardedRunes\":[" + stacks + "],\"equipmentSlotRunes\":[{\"slot\":0,\"openedSockets\":5," +
                "\"runeIds\":[" + assigned + "]}]}";
            for (int pass = 0; pass < 2; pass++)
            {
                var save = JsonUtility.FromJson<ArmorySave>(json);
                save.Init();
                foreach (var id in new[] { arrow, mythicArrow })
                {
                    Require(!save.TryReceiveRune(RuneInventory.Find(id), 1), "Archived rune was granted.");
                    Require(save.AvailableRuneAmount(id) == 1, "Archived rune was lost, duplicated or left assigned.");
                }
                Require(save.AvailableRuneAmount(attack) == 1 && save.AvailableRuneAmount(betterAttack) == 0 &&
                    save.AvailableRuneAmount(speed) == 0, "Keep the stronger duplicate and the independent effect.");
                Require(RuneInventory.InBag(save).Single().Id == attack, "Inactive runes must stay out of the bag.");
                save.Flush();
                json = JsonUtility.ToJson(save);
            }
            return "Rune socket checks passed: level gate, archived IDs, duplicates and save round trip.";
        }
    }
}
