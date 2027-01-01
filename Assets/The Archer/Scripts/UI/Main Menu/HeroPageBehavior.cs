using MrX.Abilities;
using MrX.Armory;
using MrX.Currency;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class HeroPageBehavior : MainMenuPageBehavior
    {
        [SerializeField] private Button[] slots;
        [SerializeField] private RectTransform details;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button selectButton;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private AbilitiesDatabase abilitiesDatabase;
        [SerializeField] private RectTransform upgradePopupRoot;
        [SerializeField] private HeroShowcase showcase;
        [SerializeField] private MayaHeroDetails detailView;
        private HeroData preview;

        private ArmoryManager Armory => GameController.ArmoryManager;
        private HeroData selected;
        private HeroUpgradePopup upgradePopup;
        private int upgradeFromLevel = -1;
        private CurrencySave observedUpgradeCurrency;
        private InputAction cancelUpgradeAction;
        private bool wasPageInteractable;

        protected override void Start()
        {
            base.Start();
            closeButton.onClick.AddListener(Close);
            selectButton.onClick.AddListener(SelectHero);
            upgradeButton.onClick.AddListener(OpenUpgradePopup);
            if (showcase)
            {
                showcase.Details.onClick.AddListener(PreviewDetails);
                showcase.Previous.onClick.AddListener(PreviewPrevious);
                showcase.Next.onClick.AddListener(PreviewNext);
                showcase.Upgrade.onClick.AddListener(PreviewUpgrade);
                showcase.Choose.onClick.AddListener(ChoosePreview);
                showcase.Unlock.onClick.AddListener(UnlockPreview);
                MenuLanguage.Changed += OnLanguageChanged;
            }
            if (upgradePopupRoot)
            {
                upgradePopup = new HeroUpgradePopup(upgradePopupRoot, UpgradeHero, () => CloseUpgradePopup());
                upgradePopup.Hide();
            }
            Close();
            RefreshSlots();
        }

        public override void MoveCenter()
        {
            preview = Armory.EquippedHero;
            RefreshSlots();
            base.MoveCenter();
        }

        public override void MoveLeft()
        {
            Close();
            base.MoveLeft();
        }

        public override void MoveRight()
        {
            Close();
            base.MoveRight();
        }

        private void RefreshSlots()
        {
            var heroes = Armory.GetAllHeroDataList();
            if (showcase)
            {
                if (!preview || !heroes.Contains(preview)) preview = Armory.EquippedHero;
                if (!preview && heroes.Count > 0) preview = heroes[0];
                RefreshPreview();
                return;
            }
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                slot.gameObject.SetActive(i < heroes.Count);
                if (i >= heroes.Count) continue;

                var hero = heroes[i];
                var save = Armory.GetHeroSave(hero.Id);
                slot.onClick.RemoveAllListeners();
                slot.onClick.AddListener(() => Show(hero));
                SetText(slot.transform, "Text_Name", hero.Name);
                SetText(slot.transform, "Text_Level", $"{GetLevel(hero, save) + 1}");
                BindShardProgress(slot.transform, "Text_Slider", hero, save);
                SetPortrait(slot.transform, "Character", hero.Icon);
            }
        }

        private void OnLanguageChanged()
        {
            RefreshPreview();
            if (detailView && selected && details.gameObject.activeSelf) BindDetails(selected);
        }

        private void RefreshPreview()
        {
            if (showcase && preview && Armory)
                showcase.Bind(Armory, preview);
        }

        private bool CanUsePreview => preview && canvasGroup.interactable && !details.gameObject.activeSelf;

        private void PreviewPrevious() => Browse(-1);

        private void PreviewNext() => Browse(1);

        private void Browse(int step)
        {
            var heroes = Armory.GetAllHeroDataList();
            if (!CanUsePreview || heroes.Count == 0) return;
            preview = heroes[(heroes.IndexOf(preview) + step + heroes.Count) % heroes.Count];
            RefreshPreview();
        }

        private void PreviewDetails()
        {
            if (CanUsePreview) Show(preview);
        }

        private void PreviewUpgrade()
        {
            if (!CanUsePreview) return;
            selected = preview;
            OpenUpgradePopup();
        }

        private void ChoosePreview()
        {
            if (!CanUsePreview) return;
            bool chosen = TrySelect(preview);
            RefreshPreview();
            if (chosen && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(showcase.Next.gameObject);
        }

        private void UnlockPreview()
        {
            if (!CanUsePreview || !Armory.TryUnlockHeroWithCards(preview)) return;
            RefreshPreview();
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject((showcase.Choose.interactable ? showcase.Choose : showcase.Next).gameObject);
        }

        private void OnDestroy()
        {
            MenuLanguage.Changed -= OnLanguageChanged;
            if (showcase)
            {
                showcase.Details.onClick.RemoveListener(PreviewDetails);
                showcase.Previous.onClick.RemoveListener(PreviewPrevious);
                showcase.Next.onClick.RemoveListener(PreviewNext);
                showcase.Upgrade.onClick.RemoveListener(PreviewUpgrade);
                showcase.Choose.onClick.RemoveListener(ChoosePreview);
                showcase.Unlock.onClick.RemoveListener(UnlockPreview);
            }
            if (closeButton) closeButton.onClick.RemoveListener(Close);
            if (selectButton) selectButton.onClick.RemoveListener(SelectHero);
            if (upgradeButton) upgradeButton.onClick.RemoveListener(OpenUpgradePopup);
        }

        private static int GetLevel(HeroData hero, HeroSaveData save) =>
            Mathf.Clamp(save?.Level ?? 0, 0, hero.HeroLevelCount - 1);

        private void Show(HeroData hero)
        {
            selected = hero;
            BindDetails(hero);
            if (detailView && showcase) showcase.gameObject.SetActive(false);
            details.gameObject.SetActive(true);
            details.SetAsLastSibling();
            GameController.MainMenuScreenBehavior.DisableDock();
            if (detailView && EventSystem.current && upgradeFromLevel < 0)
                EventSystem.current.SetSelectedGameObject((upgradeButton.interactable ? upgradeButton : closeButton).gameObject);
        }

        private void BindDetails(HeroData hero)
        {
            var save = Armory.GetHeroSave(hero.Id);
            int index = GetLevel(hero, save);
            var level = hero.GetHeroLevel(index);
            RefreshUpgradeButton(hero, save);
            RefreshSelectButton(hero, save);
            bool hasAbility = RefreshAbilities(hero, index, level);
            if (detailView)
            {
                detailView.Bind(hero, save, index, level, hasAbility);
                return;
            }

            var left = details.Find("Group_Left");
            SetText(left, "Text_Lv", (index + 1).ToString());
            BindShardProgress(left, "Text_Exp", hero, save, " cards");
            SetText(left, "Text_Rank", level.HeroRarity.ToString());
            SetText(left, "Text_Info", hero.Name);
            SetPortrait(details.Find("Group_Center/Character_Panel"), "Character", hero.Icon);

            var stats = details.Find("Group_Center/Stats");
            SetStat(stats.Find("Attack"), "Attack", "ATK", level.GetStatValue(StatType.Damage));
            SetStat(stats.Find("Health"), "Text_Value", "HP", level.GetStatValue(StatType.HP));
            SetStat(stats.Find("Damage"), "Text_Value", "CRIT", level.GetStatValue(StatType.CriticalChance), "%");
            SetStat(stats.Find("MoveSpeed"), "Text_Value", "SPD", level.GetStatValue(StatType.MovementSpeed));
        }

        private void RefreshSelectButton(HeroData hero, HeroSaveData save)
        {
            bool equipped = Armory.EquippedHero == hero;
            bool unlocked = save?.IsUnlocked == true;
            string blocked = unlocked && !equipped ? Armory.GetHeroSelectionBlockReason(hero.Id) : null;
            selectButton.interactable = unlocked && !equipped && blocked == null;
            SetText(selectButton.transform, "Text_Select", equipped ? "Selected" : unlocked ? blocked ?? "Select" : MenuLanguage.Text("Locked"));
        }

        private bool RefreshAbilities(HeroData hero, int index, HeroLevel level)
        {
            var parent = detailView ? detailView.abilityRows : details.Find("Group_Right/Ability");
            var seen = new System.Collections.Generic.HashSet<AbilityType>();
            int rowIndex = 0;
            for (int i = 0; i < hero.AuthoredLevelCount && rowIndex < parent.childCount; i++)
            {
                var skills = hero.GetHeroLevel(i).AttachedAbilities;
                if (skills == null) continue;
                foreach (var skill in skills)
                {
                    if (rowIndex >= parent.childCount || !seen.Add(skill)) continue;
                    var row = parent.GetChild(rowIndex++);
                    var ability = abilitiesDatabase.GetAbility(skill);
                    row.gameObject.SetActive(true);
                    SetText(row, "Text_Stats", MenuLanguage.Text(ability != null ? ability.Title : skill.ToString()));
                    SetText(row, "Text_Value", level.AttachedAbilities?.Contains(skill) == true
                        ? MenuLanguage.Text("Active") : MenuLanguage.Text(i > index && !detailView ? $"Lv. {i + 1} · Locked" : $"Lv. {i + 1}"));
                    var icon = row.Find("Icon");
                    if (icon != null) icon.gameObject.SetActive(ability != null && ability.Icon != null);
                    if (ability != null) SetPortrait(row, "Icon", ability.Icon);
                }
            }

            for (int i = rowIndex; i < parent.childCount; i++)
                parent.GetChild(i).gameObject.SetActive(false);
            return rowIndex > 0;
        }

        private static void BindShardProgress(Transform root, string label, HeroData hero, HeroSaveData save, string suffix = "")
        {
            float progress = 0f;
            string text = MenuLanguage.Text("Locked");
            if (save?.IsUnlocked == true)
            {
                if (GetLevel(hero, save) >= hero.HeroLevelCount - 1)
                {
                    progress = 1f;
                    text = "MAX";
                }
                else
                {
                    progress = Mathf.Clamp01((float)save.Shards / save.ShardsToUpgrade);
                    text = $"{save.Shards} / {save.ShardsToUpgrade}{suffix}";
                }
            }

            SetText(root, label, text);
            var slider = root.GetComponentInChildren<Slider>(true);
            if (slider == null) return;

            slider.interactable = false;
            slider.wholeNumbers = false;
            slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue, slider.maxValue, progress));
        }

        private static bool HasNextLevel(HeroData hero, HeroSaveData save) =>
            save?.IsUnlocked == true && save.Level >= 0 && save.Level < hero.HeroLevelCount - 1;

        private static Price GetUpgradePrice(HeroData hero, HeroSaveData save) =>
            HasNextLevel(hero, save) ? hero.GetHeroLevel(save.Level + 1).Price : null;

        private static CurrencySave GetUpgradeCurrency(Price price) =>
            price != null && price.Amount >= 0 && !string.IsNullOrEmpty(price.CurrencyId)
                ? GameController.CurrenciesManager.GetCurrency(price.CurrencyId, false)
                : null;

        private void RefreshUpgradeButton(HeroData hero, HeroSaveData save)
        {
            var price = GetUpgradePrice(hero, save);
            var currency = GetUpgradeCurrency(price);
            bool canPreview = upgradePopup != null && HasNextLevel(hero, save);
            var label = save?.IsUnlocked != true ? MenuLanguage.Text("Locked")
                : GetLevel(hero, save) >= hero.HeroLevelCount - 1 ? "MAX" : "Upgrade";
            if (currency != null && price.Amount > 0)
                label = detailView
                    ? $"{MenuLanguage.Text("Upgrade")} · {price.Amount:N0} {MenuLanguage.Text(currency.Data.Name)}"
                    : $"{price.Amount:N0} {currency.Data.Name}";

            SetText(upgradeButton.transform, "Text_Gold", label);
            upgradeButton.interactable = canPreview;
        }

        private void OpenUpgradePopup()
        {
            if (upgradePopup == null || upgradeFromLevel >= 0 || !selected) return;
            var save = Armory.GetHeroSave(selected.Id);
            if (!HasNextLevel(selected, save)) return;

            var price = GetUpgradePrice(selected, save);
            observedUpgradeCurrency = GetUpgradeCurrency(price);
            upgradeFromLevel = save.Level;
            wasPageInteractable = canvasGroup.interactable;
            canvasGroup.interactable = false;
            // The details page has already locked the dock. The hero page has not.
            if (!details.gameObject.activeSelf) GameController.MainMenuScreenBehavior.DisableDock();
            upgradePopup.Show(selected, upgradeFromLevel, save, price, observedUpgradeCurrency);
            if (observedUpgradeCurrency != null)
                observedUpgradeCurrency.OnAmountChanged += OnUpgradeBalanceChanged;
            if (GameController.InputManager?.InputAsset != null)
            {
                cancelUpgradeAction = GameController.InputManager.InputAsset.UI.Cancel;
                cancelUpgradeAction.performed += OnUpgradeCancel;
            }
        }

        private void OnUpgradeBalanceChanged(CurrencySave currency)
        {
            var save = Armory.GetHeroSave(selected.Id);
            if (save?.Level == upgradeFromLevel)
                upgradePopup.BindCosts(GetUpgradePrice(selected, save), currency, save, selected.HeroLevelCount);
        }

        private void OnUpgradeCancel(InputAction.CallbackContext context) => CloseUpgradePopup();

        private void CloseUpgradePopup(bool restoreSelection = true)
        {
            if (upgradeFromLevel < 0) return;
            upgradeFromLevel = -1;
            if (observedUpgradeCurrency != null) observedUpgradeCurrency.OnAmountChanged -= OnUpgradeBalanceChanged;
            observedUpgradeCurrency = null;
            if (cancelUpgradeAction != null) cancelUpgradeAction.performed -= OnUpgradeCancel;
            cancelUpgradeAction = null;
            upgradePopup.Hide();
            canvasGroup.interactable = wasPageInteractable;
            bool fromDetails = details && details.gameObject.activeSelf;
            if (!fromDetails && GameController.MainMenuScreenBehavior) GameController.MainMenuScreenBehavior.EnableDock();
            if (restoreSelection && EventSystem.current)
                EventSystem.current.SetSelectedGameObject((fromDetails || !showcase ? upgradeButton : showcase.Upgrade).gameObject);
        }

        private void OnDisable() => CloseUpgradePopup(false);

        private void UpgradeHero()
        {
            var hero = selected;
            if (upgradeFromLevel < 0 || !hero) return;

            var save = Armory.GetHeroSave(hero.Id);
            if (save?.Level != upgradeFromLevel)
            {
                CloseUpgradePopup(false);
                ShowUpgradeResult(hero);
                return;
            }
            if (!TryUpgradeWithCards(hero))
            {
                var price = GetUpgradePrice(hero, save);
                upgradePopup.BindCosts(price, GetUpgradeCurrency(price), save, hero.HeroLevelCount);
                return;
            }

            CloseUpgradePopup(false);
            RefreshSlots();
            ShowUpgradeResult(hero);
        }

        // Stays on the page that opened the popup.
        private void ShowUpgradeResult(HeroData hero)
        {
            if (showcase && !details.gameObject.activeSelf)
            {
                RefreshPreview();
                if (EventSystem.current)
                    EventSystem.current.SetSelectedGameObject((showcase.Upgrade.gameObject.activeSelf ? showcase.Upgrade : showcase.Details).gameObject);
                return;
            }
            Show(hero);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject((upgradeButton.interactable ? upgradeButton : closeButton).gameObject);
        }

        public static bool TryUpgradeWithCards(HeroData hero)
        {
            var armory = GameController.ArmoryManager;
            if (!hero || !armory || armory.GetHeroData(hero.Id) != hero) return false;
            var save = armory.GetHeroSave(hero.Id);
            if (save == null || !save.CanUpgradeWithShards(hero.HeroLevelCount)) return false;
            var price = GetUpgradePrice(hero, save);
            var currency = GetUpgradeCurrency(price);
            if (currency == null || !currency.CanAfford(price.Amount)) return false;

            bool upgraded = false;
            if (!currency.TryWithdrawAndCommit(price.Amount, () =>
            {
                upgraded = save.TryUpgradeWithShards(hero.HeroLevelCount);
                if (!upgraded) currency.Deposit(price.Amount);
            }) || !upgraded) return false;

            GameController.SaveManager.Save(false);
            return true;
        }

        private void SelectHero()
        {
            if (selected == null) return;
            var save = Armory.GetHeroSave(selected.Id);
            if (save?.IsUnlocked != true || Armory.EquippedHero == selected) return;
            if (TrySelect(selected)) Show(selected);
            else RefreshSelectButton(selected, save);
        }

        private bool TrySelect(HeroData hero)
        {
            var save = Armory.GetHeroSave(hero.Id);
            if (save?.IsUnlocked != true || Armory.EquippedHero == hero ||
                Armory.GetHeroSelectionBlockReason(hero.Id) != null) return false;
            save.IsEquipped = true;
            if (!save.IsEquipped) return false;
            GameController.SaveManager.Save(false);
            return true;
        }

        private void Close()
        {
            CloseUpgradePopup(false);
            if (!details.gameObject.activeSelf) return;
            details.gameObject.SetActive(false);
            if (detailView && showcase) showcase.gameObject.SetActive(true);
            GameController.MainMenuScreenBehavior.EnableDock();
            RefreshPreview();
            if (showcase && EventSystem.current && canvasGroup.interactable)
                EventSystem.current.SetSelectedGameObject(showcase.Details.gameObject);
        }

        private static void SetStat(Transform row, string valueName, string label, float value, string suffix = "")
        {
            SetText(row, "Text_Stats", label);
            SetText(row, valueName, value.ToString("0.##") + suffix);
        }

        private static void SetText(Transform root, string name, string value)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                if (text.name == name) text.text = value;
        }

        private static void SetPortrait(Transform root, string name, Sprite sprite)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.name != name || sprite == null) continue;
                image.sprite = sprite;
                image.preserveAspect = true;
                break;
            }
        }
    }
}
