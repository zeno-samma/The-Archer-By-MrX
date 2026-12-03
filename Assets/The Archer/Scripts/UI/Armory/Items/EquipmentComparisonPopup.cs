using System;
using System.Text;
using MrX.Abilities;
using MrX.Armory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquipmentComparisonPopup : MonoBehaviour
    {
        public const string ResourcePath = "Equipment/Equipment Comparison Popup";

        [SerializeField] private AbilitiesDatabase abilities;
        [SerializeField] private ItemView equippedItem, selectedItem;
        [SerializeField] private StatRow[] equippedStats, selectedStats;
        [SerializeField] private Button closeButton, detailsButton, equipButton;
        [SerializeField] private TMP_Text equipmentType, equipLabel;

        private static readonly (StatType type, string label, string unit)[] StatDefinitions =
        {
            (StatType.Damage, "ATK", ""),
            (StatType.HP, "HP", ""),
            (StatType.AttackSpeed, "ATK Speed", "×"),
            (StatType.MovementSpeed, "Move Speed", "×"),
            (StatType.CriticalChance, "CRIT Rate", "%"),
            (StatType.DamageReduction, "Damage Taken", "×"),
            (StatType.HPRecovery, "HP Recovery", "")
        };

        private ItemData candidate;
        private ItemSaveData owned;
        private Button opener;
        private MainMenuScreenBehavior menu;
        private ArmoryManager armory;
        private InputAction cancel;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            detailsButton.onClick.AddListener(OpenDetails);
            equipButton.onClick.AddListener(Equip);
        }

        public bool Open(ItemData candidate, ItemSaveData owned, Button opener)
        {
            var currentMenu = GameController.MainMenuScreenBehavior;
            var currentArmory = GameController.ArmoryManager;
            if (gameObject.activeSelf || candidate == null || owned == null || owned.Id != candidate.Id ||
                owned.IsEquipped || candidate.GetItemLevel(owned.Level) == null || currentMenu == null ||
                !currentMenu.IsDockEnabled || currentArmory == null ||
                !currentArmory.GetItemSaveList().Contains(owned))
                return false;

            this.candidate = candidate;
            this.owned = owned;
            this.opener = opener;
            armory = currentArmory;
            menu = currentMenu;
            transform.SetAsLastSibling();
            menu.DisableDock();
            gameObject.SetActive(true);
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += Cancel;
            armory.OnItemEquipmentChanged += Refresh;
            armory.OnInventoryChanged += CheckOwnership;
            owned.OnItemLevelChanged += OnLevelChanged;
            Refresh();
            EventSystem.current?.SetSelectedGameObject(equipButton.gameObject);
            return true;
        }

        public void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (cancel != null) cancel.performed -= Cancel;
            cancel = null;
            if (armory != null)
            {
                armory.OnItemEquipmentChanged -= Refresh;
                armory.OnInventoryChanged -= CheckOwnership;
            }
            if (owned != null) owned.OnItemLevelChanged -= OnLevelChanged;
            if (menu != null) menu.EnableDock();
            if (opener != null && opener.IsActive() && opener.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(opener.gameObject);

            armory = null;
            menu = null;
            opener = null;
            owned = null;
            candidate = null;
        }

        private void Cancel(InputAction.CallbackContext _) => Close();

        private void OnLevelChanged(ItemSaveData _, int __) => Refresh();

        private void CheckOwnership()
        {
            if (armory != null && !armory.GetItemSaveList().Contains(owned)) Close();
        }

        private void OpenDetails()
        {
            var details = menu?.ExpandedItemPopup;
            if (details == null || candidate == null || owned == null) return;

            var item = candidate;
            var itemSave = owned;
            Close();
            details.Show(item, itemSave);
        }

        private void Equip()
        {
            if (candidate == null || owned == null || owned.IsEquipped) return;
            if (armory.TrySetItemEquipped(candidate.Id, true))
            {
                GameController.AudioManager.PlayButtonClick();
                Close();
            }
        }

        private void Refresh()
        {
            if (candidate == null || owned == null || armory == null) return;

            var slot = candidate.ItemType.ToEquipmentSlot();
            var current = armory.GetEquippedItemData(slot);
            var currentSave = armory.GetEquippedItemSave(slot);
            var before = currentSave != null && current != null ? current.GetItemLevel(currentSave.Level) : null;
            var after = candidate.GetItemLevel(owned.Level);

            equipmentType.text = candidate.ItemType.ToString();
            equippedItem.Bind(current, currentSave, before, armory, abilities);
            selectedItem.Bind(candidate, owned, after, armory, abilities);
            equipLabel.text = before == null ? "Equip" : "Replace";
            equipButton.interactable = after != null && !owned.IsEquipped;
            detailsButton.interactable = after != null;

            int rowIndex = 0;
            foreach (var (type, label, unit) in StatDefinitions)
            {
                if (!IsVisible(before, type) && !IsVisible(after, type)) continue;
                float basic = type == StatType.AttackSpeed || type == StatType.MovementSpeed ||
                    type == StatType.DamageReduction ? 1f : 0f;
                float currentValue = before?.GetStatValue(type) ?? basic;
                float candidateValue = after?.GetStatValue(type) ?? basic;
                equippedStats[rowIndex].Bind(label, unit, before != null ? currentValue : null);
                selectedStats[rowIndex].Bind(label, unit, candidateValue, currentValue, type == StatType.DamageReduction);
                rowIndex++;
            }
            for (int i = rowIndex; i < equippedStats.Length; i++)
            {
                equippedStats[i].Hide();
                selectedStats[i].Hide();
            }
        }

        private static bool IsVisible(ItemLevel level, StatType type) =>
            level?.Stats?.Exists(stat => stat != null && stat.StatType == type && stat.IsVisibleOnUI) == true;

        [Serializable]
        private sealed class ItemView
        {
            [SerializeField] private Image icon, iconFrame, rarityStripe;
            [SerializeField] private TMP_Text itemName, rarity, levelLabel, bonuses;
            [SerializeField] private GameObject bonusSection;

            public void Bind(ItemData item, ItemSaveData save, ItemLevel level, ArmoryManager armory,
                AbilitiesDatabase abilityData)
            {
                bool available = item != null && save != null && level != null;
                itemName.text = available ? item.ItemName : "Empty equipment slot";
                icon.sprite = available ? item.Icon : null;
                icon.enabled = icon.sprite != null;
                rarity.text = available ? level.ItemRarity.ToString() : string.Empty;
                var rarityData = available ? armory.GetItemRarityData(level.ItemRarity) : null;
                if (iconFrame != null)
                {
                    iconFrame.sprite = rarityData?.NarrowBorderBackground;
                    iconFrame.color = Color.white;
                    iconFrame.enabled = iconFrame.sprite != null;
                }
                rarityStripe.color = rarityData?.MainColor ?? new Color(.25f, .36f, .52f);
                levelLabel.text = available ? $"Level {save.Level + 1}" : string.Empty;
                string skills = available ? DescribeAbilities(level, abilityData) : string.Empty;
                bonuses.text = skills;
                if (bonusSection != null) bonusSection.SetActive(skills.Length > 0);
            }

            private static string DescribeAbilities(ItemLevel level, AbilitiesDatabase abilityData)
            {
                if (abilityData == null || level.AttachedAbilities == null || level.AttachedAbilities.Count == 0)
                    return string.Empty;

                var result = new StringBuilder();
                foreach (var type in level.AttachedAbilities)
                {
                    var ability = abilityData.GetAbility(type);
                    if (ability == null || string.IsNullOrWhiteSpace(ability.Title)) continue;
                    if (result.Length > 0) result.AppendLine();
                    result.Append(ability.Title);
                }
                return result.ToString();
            }
        }

        [Serializable]
        private sealed class StatRow
        {
            [SerializeField] private GameObject root;
            [SerializeField] private TMP_Text label, value, change;

            public void Hide() => root.SetActive(false);

            public void Bind(string label, string unit, float? amount, float? comparison = null, bool lowerIsBetter = false)
            {
                root.SetActive(true);
                this.label.text = label;
                value.text = amount.HasValue ? amount.Value.ToString("0.###") + unit : "—";
                if (change == null) return;

                float delta = amount.GetValueOrDefault() - comparison.GetValueOrDefault();
                bool hasChange = amount.HasValue && comparison.HasValue && Mathf.Abs(delta) >= .0005f;
                change.text = hasChange ? delta.ToString("+0.###;-0.###") + unit : string.Empty;
                bool improves = lowerIsBetter ? delta < 0 : delta > 0;
                change.color = improves ? new Color(.49f, .98f, .67f) : new Color(1f, .57f, .54f);
            }
        }
    }
}
