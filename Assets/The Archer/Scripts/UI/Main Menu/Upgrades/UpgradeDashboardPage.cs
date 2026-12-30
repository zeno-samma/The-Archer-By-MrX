using System;
using System.Collections.Generic;
using MrX.Currency;
using MrX.Upgrades;
using MrX.Localization;
using MrX.Progression;
using MrX.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>Only binds data to authored prefab views. No runtime UI construction.</summary>
    public sealed class UpgradeDashboardPage : MainMenuPageBehavior
    {
        [Serializable] public sealed class Row
        {
            public UpgradeData data;
            public Image icon, background, buyImage;
            public TMP_Text title, description, level, values, price;
            public Button select, buy;
            public Image[] segments;
            public GameObject highlight, ready, coin;
            [NonSerialized] public int quotedLevel;
        }
        [SerializeField] private List<Row> rows = new List<Row>();
        [SerializeField] private Image selectedIcon;
        [SerializeField] private TMP_Text selectedTitle, selectedDescription, selectedLevel, selectedEffect, selectedCost, feedback;
        [SerializeField] private TMP_Text[] currentStats, nextStats;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Sprite blueButton, yellowButton, grayButton;
        [SerializeField] private GameObject purchaseReady, lockMark, costGroup, maximum;
        [SerializeField] private TMP_Text statName, statBefore, statAfter, sectionTitle, actionTitle, pageTitle, maxLabel;
        [SerializeField] private TMP_Text readyTitle, readyCost;
        [SerializeField] private TMP_Text[] statCaptions;
        [Header("Nâng cấp kỹ năng")]
        [SerializeField, InspectorName("Phần chỉ số vĩnh viễn, ẩn khi cây mở")] private GameObject[] permanentViews;
        [SerializeField] private SkillTreePanel skillTree;
        [SerializeField, InspectorName("Thẻ mục tiêu mở cây")] private SkillGoalView goalCard;
        [SerializeField] private Button goalButton;
        [SerializeField] private TMP_Text goalTitle, goalAction;
        private readonly List<CurrencySave> observedWallets = new List<CurrencySave>();
        private PermanentUpgradeService purchases;
        private Row selected;
        private bool dirty = true, visible, previewing;
        protected override void Start()
        {
            base.Start();
            purchases = new PermanentUpgradeService(GameController.UpgradesManager, GameController.CurrenciesManager, GameController.SaveManager);
            for (int i = rows.Count - 1; i >= 0; i--)
            {
                var row = rows[i];
                if (UpgradesDatabase.IsAvailable(row.data.UpgradeType)) continue;
                row.select.gameObject.SetActive(false);
                rows.RemoveAt(i);
            }

            foreach (var row in rows)
            {
                var captured = row;
                row.select.onClick.AddListener(() => Select(captured)); row.buy.onClick.AddListener(() => Buy(captured));
                row.data.onUpgradeLevelChanged += OnUpgrade;
                foreach (var level in GetPrices(row.data))
                {
                    var wallet = GameController.CurrenciesManager.GetCurrency(level.CurrencyId, false);
                    if (wallet != null && !observedWallets.Contains(wallet)) { observedWallets.Add(wallet); wallet.OnAmountChanged += OnWallet; }
                }
            }
            upgradeButton.onClick.AddListener(() => { if (selected != null) Buy(selected); });
            GameController.ArmoryManager.OnItemEquipmentChanged += MarkDirty;
            GameController.ArmoryManager.OnSelectedHeroChanged += MarkDirty;
            MenuLanguage.Changed += MarkDirty;
            PlayerProgression.Changed += MarkDirty;
            SkillTree.Changed += MarkDirty;
            // The older PC layout shares this script but has neither the goal card nor the tree.
            if (goalButton != null)
                goalButton.onClick.AddListener(() => { if (GameController.MainMenuScreenBehavior.IsDockEnabled) ShowPreview(true); });
            if (skillTree != null) skillTree.BackRequested += () => ShowPreview(false);
            selected = rows.Count > 0 ? rows[0] : null; Refresh();
        }
        private static IEnumerable<Price> GetPrices(UpgradeData data)
        { for (int i = 0; i < data.LevelsCount; i++) if (data.GetLevel(i).Price != null) yield return data.GetLevel(i).Price; }
        private void MarkDirty() { dirty = true; }
        private void OnUpgrade(int level) => MarkDirty();
        private void OnWallet(CurrencySave wallet) => MarkDirty();
        private void LateUpdate() { if (visible && dirty && purchases != null) Refresh(); }
        public override void MoveCenter()
        { visible = true; dirty = true; canvasGroup.interactable = canvasGroup.blocksRaycasts = true; base.MoveCenter(); }
        public override void MoveLeft() { Leave(); base.MoveLeft(); }
        public override void MoveRight() { Leave(); base.MoveRight(); }
        private void Leave() { visible = previewing = false; canvasGroup.interactable = canvasGroup.blocksRaycasts = false; }
        protected override void OnMoveCenterFinished()
        { if (selected != null && !SkillTree.IsUnlocked && !previewing && EventSystem.current) EventSystem.current.SetSelectedGameObject(selected.select.gameObject); }
        /// <summary>Lets the player look around the tree before it opens. Nothing can be learned there yet.</summary>
        internal void ShowPreview(bool show)
        {
            if (skillTree == null || previewing == show) return;
            previewing = show;
            if (!visible || purchases == null) return;
            Refresh();
            var focus = previewing ? skillTree.PreviewFocus : goalButton.gameObject;
            if (focus.activeInHierarchy && EventSystem.current) EventSystem.current.SetSelectedGameObject(focus);
        }
        private void Select(Row row) { selected = row; feedback.text = ""; Refresh(); }
        private void Buy(Row row)
        {
            if (!visible || !GameController.MainMenuScreenBehavior.IsDockEnabled) return;
            selected = row;
            var result = purchases.TryBuy(row.data.UpgradeType, row.quotedLevel);
            feedback.text = result == UpgradePurchaseResult.Success ? "Upgrade complete!" : result == UpgradePurchaseResult.InsufficientFunds ? "Not enough gold." : "Upgrade unavailable. Please check the current level.";
            if (result == UpgradePurchaseResult.Success) GameController.AudioManager.PlayButtonClick();
            Refresh();
        }
        /// <summary>The second tier takes over the page once the account level and all permanent upgrades are ready.</summary>
        private bool ShowSkillTree(bool vi)
        {
            if (skillTree == null) return false;
            bool open = SkillTree.RefreshUnlock() || previewing;
            foreach (var view in permanentViews) view.SetActive(!open);
            skillTree.gameObject.SetActive(open);
            if (open)
            {
                // Every hero has its own tree, so the title says whose points are being spent.
                var hero = SkillTree.Hero;
                string heroName = hero != null ? MenuLanguage.Text(hero.Name).ToUpper(System.Globalization.CultureInfo.GetCultureInfo(vi ? "vi-VN" : "en-US")) : "";
                pageTitle.text = vi ? "KỸ NĂNG " + heroName : heroName + " SKILLS";
            }
            return open;
        }

        private void Refresh()
        {
            dirty = false;
            bool vi = MenuLanguage.Code == "vi";
            if (ShowSkillTree(vi)) return;
            if (goalCard != null)
            {
                goalTitle.text = vi ? "NÂNG CẤP KỸ NĂNG" : "SKILL UPGRADES";
                goalAction.text = vi ? "Xem trước" : "Preview";
                goalCard.Show(SkillTree.Goal, vi);
            }
            foreach (var row in rows)
            {
                var state = purchases.Quote(row.data.UpgradeType, out var level, out var price); row.quotedLevel = level;
                var max = state == UpgradePurchaseResult.Maximum;
                row.icon.sprite = row.data.Icon; row.title.text = row.data.Title; row.description.text = row.data.Description;
                row.level.text = (vi ? "Cấp " : "Lv. ") + (Mathf.Clamp(level, -1, row.data.LevelsCount - 1) + 1);
                if (row.values && row.values.gameObject.activeSelf)
                    row.values.text = Effect(row.data, level) + (max ? "" : "  →  " + Effect(row.data, level + 1));
                row.price.text = max ? (vi ? "Tối đa" : "MAX") : price == null ? "--" : price.Amount.ToString("N0");
                row.buy.interactable = state == UpgradePurchaseResult.Ready;
                if (row.highlight) row.highlight.SetActive(row == selected);
                if (row.ready) row.ready.SetActive(row.buy.interactable);
                if (row.coin) row.coin.SetActive(!max && price != null);
                if (row.segments != null)
                {
                    int earned = Mathf.Clamp(level + 1, 0, row.data.LevelsCount);
                    for (int i = 0; i < row.segments.Length; i++)
                        if (row.segments[i]) row.segments[i].gameObject.SetActive(i < earned);
                }
            }
            if (selected == null) return;
            selectedIcon.sprite = selected.data.Icon; selectedTitle.text = selected.data.Title; selectedDescription.text = selected.data.Description;
            var quote = purchases.Quote(selected.data.UpgradeType, out var current, out var cost);
            bool hasNext = current >= -1 && current + 1 < selected.data.LevelsCount;
            selectedLevel.text = (vi ? "Cấp " : "Lv. ") + (current + 1) + (hasNext ? "  →  " + (current + 2) : "");
            selectedEffect.text = Effect(selected.data, current) + (hasNext ? "  →  " + Effect(selected.data, current + 1) : "");
            selectedCost.text = purchaseReady ? cost?.Amount.ToString("N0") ?? "--"
                : cost == null ? "MAX LEVEL" : cost.Amount.ToString("N0") + " " + cost.CurrencyId.ToUpperInvariant() + "\nUPGRADE";
            upgradeButton.interactable = quote == UpgradePurchaseResult.Ready;
            var now = ArmoryStatsSnapshot.Current();
            var preview = hasNext ? ArmoryStatsSnapshot.Current(new PreviewUpgrades(GameController.UpgradesManager, selected.data.UpgradeType, current + 1)) : now;
            if (purchaseReady)
            {
                purchaseReady.SetActive(upgradeButton.interactable);
                lockMark.SetActive(hasNext && !upgradeButton.interactable);
                maximum.SetActive(!hasNext);
                costGroup.SetActive(hasNext && !(readyTitle && readyCost && upgradeButton.interactable));
                pageTitle.text = vi ? "NÂNG CẤP" : MenuLanguage.Text("Upgrades").ToUpperInvariant();
                actionTitle.text = vi ? "NÂNG CẤP" : MenuLanguage.Text("Upgrade").ToUpperInvariant();
                if (readyTitle) readyTitle.text = actionTitle.text;
                if (readyCost) readyCost.text = selectedCost.text;
                maxLabel.text = vi ? "Đã đạt cấp tối đa" : MenuLanguage.Text("MAX LEVEL");
                sectionTitle.text = vi ? "Chỉ số vĩnh viễn" : MenuLanguage.Text("Permanent Upgrades");
                feedback.text = "";
                if (quote == UpgradePurchaseResult.InsufficientFunds && cost != null)
                {
                    var wallet = GameController.CurrenciesManager.GetCurrency(cost.CurrencyId, false);
                    int missing = Mathf.Max(0, cost.Amount - wallet.Amount);
                    feedback.text = vi ? $"Thiếu {missing:N0} vàng" : $"{missing:N0} {cost.CurrencyId} needed";
                }
                else if (quote == UpgradePurchaseResult.Invalid) feedback.text = MenuLanguage.Text("Upgrade unavailable. Please check the current level.");
                BindStats(now, preview, hasNext, vi);
                return;
            }
            float[] before = { now.Total.AttackDamageStat.Value, now.Total.MaxHPStat.Value, now.Total.CriticalChance, now.Total.MovementSpeedStat.Value, now.Total.AttackSpeedStat.Value };
            float[] after = { preview.Total.AttackDamageStat.Value, preview.Total.MaxHPStat.Value, preview.Total.CriticalChance, preview.Total.MovementSpeedStat.Value, preview.Total.AttackSpeedStat.Value };
            for (int i = 0; i < currentStats.Length; i++)
            {
                var unit = i == 2 ? "%" : "";
                currentStats[i].text = before[i].ToString("0.##") + unit;
                nextStats[i].text = Mathf.Approximately(before[i], after[i]) ? "" : "> " + after[i].ToString("0.##") + unit;
            }
        }
        private static readonly string[] Labels = { "ATK", "HP", "CRIT", "SPEED", "ASPD", "Dodge", "Damage reduction" };
        private static readonly string[] ViLabels = { "Công", "Máu", "Chí mạng", "Tốc độ", "Tốc đánh", "Né tránh", "Giảm sát thương" };
        private static readonly string[] ViEffectNames = { "Tăng sát thương", "Tăng máu tối đa", "Tăng tỉ lệ chí mạng", "Tăng tốc di chuyển", "Tăng tốc đánh", "Tăng tỉ lệ né", "Giảm sát thương nhận" };
        private static readonly string[] EnEffectNames = { "Attack damage", "Max health", "Critical chance", "Move speed", "Attack speed", "Dodge chance", "Damage reduction" };
        private void BindStats(ArmoryStatsSnapshot now, ArmoryStatsSnapshot preview, bool next, bool vi)
        {
            int focus = selected.data.UpgradeType switch
            {
                UpgradeType.BaseHp => 1, UpgradeType.CritChance => 2, UpgradeType.MoveSpeed => 3,
                UpgradeType.AttackSpeed => 4, UpgradeType.DodgeChance => 5, UpgradeType.Shield => 6, _ => 0
            };
            string Label(int index) => vi ? ViLabels[index] : MenuLanguage.Text(Labels[index]);
            string Value(ArmoryStatsSnapshot snapshot, int index)
            {
                var stats = snapshot.Total;
                var value = index switch
                {
                    1 => stats.MaxHPStat.Value, 2 => stats.CriticalChance, 3 => stats.MovementSpeedStat.Value,
                    4 => stats.AttackSpeedStat.Value, 5 => stats.DodgeChancePercent,
                    6 => (1 - stats.DamageReduction.Value) * 100, _ => stats.AttackDamageStat.Value
                };
                return value.ToString(index == 0 ? "0.00" : "0.##", System.Globalization.CultureInfo.GetCultureInfo(vi ? "vi-VN" : "en-US"))
                    + (index == 2 || index >= 5 ? "%" : "");
            }
            statName.text = Label(focus);
            if (vi) selectedDescription.text = ViEffectNames[focus];
            else if (MenuLanguage.Code == "en") selectedDescription.text = EnEffectNames[focus];
            statBefore.text = next ? Value(now, focus) + "  →" : "";
            statAfter.text = Value(preview, focus);
            for (int k = 0, i = 0; k < statCaptions.Length; k++, i++)
            {
                if (i == focus) i++;
                statCaptions[k].text = Label(i);
                currentStats[k].text = Value(now, i);
            }
        }
        public static string Effect(UpgradeData data, int level)
        {
            if (data == null || data.LevelsCount == 0) return "--";
            float value = level < 0 ? data.InitialValue : data.GetLevel(Mathf.Min(level, data.LevelsCount - 1)).Value;
            switch (data.UpgradeType)
            {
                case UpgradeType.MorePower: case UpgradeType.BaseHp: case UpgradeType.AttackSpeed: case UpgradeType.MoveSpeed:
                    if (level < 0) value = 1;
                    return "+" + ((value - 1) * 100).ToString("0.##") + "%";
                case UpgradeType.Revive: return "+" + value.ToString("0");
                default: return "+" + value.ToString("0.##") + "%";
            }
        }
        private void OnDestroy()
        {
            MenuLanguage.Changed -= MarkDirty;
            PlayerProgression.Changed -= MarkDirty;
            SkillTree.Changed -= MarkDirty;
            foreach (var row in rows) if (row.data) row.data.onUpgradeLevelChanged -= OnUpgrade;
            foreach (var wallet in observedWallets) wallet.OnAmountChanged -= OnWallet;
            if (GameController.ArmoryManager != null)
            { GameController.ArmoryManager.OnItemEquipmentChanged -= MarkDirty; GameController.ArmoryManager.OnSelectedHeroChanged -= MarkDirty; }
            moveEasingCoroutine?.Stop(); alphaEasingCoroutine?.Stop();
        }
        private sealed class PreviewUpgrades : IUpgradesManager
        {
            private readonly IUpgradesManager source; private readonly UpgradeType type; private readonly int level;
            public PreviewUpgrades(IUpgradesManager source, UpgradeType type, int level) { this.source = source; this.type = type; this.level = level; }
            public int GetUpgradeLevel(UpgradeType value) => value == type ? level : source.GetUpgradeLevel(value);
            public bool IsUpgradeAquired(UpgradeType value) => GetUpgradeLevel(value) >= 0;
            public UpgradeData GetUpgradeData(UpgradeType value) => source.GetUpgradeData(value);
            public List<UpgradeData> GetAllUpgrades() => source.GetAllUpgrades();
            public void IncrementUpgradeLevel(UpgradeType value) => throw new InvalidOperationException("Read-only preview");
            public void OnStageLoaded() { } public void OnStageUnloaded() { }
        }
    }
}
