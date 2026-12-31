using System;
using System.Collections.Generic;
using System.Globalization;
using MrX.Currency;
using MrX.Localization;
using MrX.Progression;
using MrX.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>Second upgrade tier. Binds the skill tree to views drawn in the prefab.</summary>
    public sealed class SkillTreePanel : MonoBehaviour
    {
        [Serializable]
        public sealed class BranchHeader
        {
            public SkillBranch branch;
            public TMP_Text title, points;
        }

        [Serializable]
        public sealed class DetailLine
        {
            public GameObject root;
            public TMP_Text label, now, next;
            public GameObject arrow;
        }

        [SerializeField, InspectorName("Khối nội dung co giãn đều")] private RectTransform content;
        [SerializeField] private List<SkillTreeNodeView> nodes = new List<SkillTreeNodeView>();
        [SerializeField] private List<BranchHeader> branches = new List<BranchHeader>();
        [Header("Điểm")]
        [SerializeField] private TMP_Text pointsTitle;
        [SerializeField] private TMP_Text pointsLeft, pointsUsed;
        [SerializeField] private Button resetButton;
        [SerializeField] private GameObject resetIdle, resetConfirm;
        [SerializeField] private TMP_Text resetIdleLabel, resetConfirmLabel;
        [SerializeField, InspectorName("Nút đặt lại khi thiếu vàng")] private GameObject resetShort;
        [SerializeField] private TMP_Text resetShortLabel;
        [SerializeField, InspectorName("Hàng giá, ẩn khi miễn phí")] private GameObject resetIdlePriceRow, resetConfirmPriceRow;
        [SerializeField] private TMP_Text resetIdlePrice, resetConfirmPrice, resetShortPrice;
        [SerializeField, Min(1f), InspectorName("Chờ xác nhận đặt lại (giây)")] private float resetConfirmSeconds = 4f;
        [Header("Ô đang chọn")]
        [SerializeField] private Image detailIcon;
        [SerializeField] private TMP_Text detailName, detailLevel, detailDescription;
        [SerializeField] private List<DetailLine> lines = new List<DetailLine>();
        [SerializeField] private Button upgradeButton;
        [SerializeField] private GameObject upgradeReady, upgradeBlocked, upgradeMaximum;
        [SerializeField] private TMP_Text upgradeReadyLabel, upgradeBlockedLabel, upgradeMaximumLabel;
        [Header("Xem trước khi cây chưa mở")]
        [SerializeField, InspectorName("Hàng điểm, ẩn khi xem trước")] private GameObject pointsRow;
        [SerializeField, InspectorName("Bảng điều kiện")] private RectTransform previewBanner;
        [SerializeField] private SkillGoalView previewGoal;
        [SerializeField] private TMP_Text previewGainTitle, previewGain, previewGainUnit;
        [SerializeField] private Button previewBack;
        [SerializeField] private TMP_Text previewBackLabel;
        [SerializeField, Min(0f), InspectorName("Khoảng cách dưới bảng điều kiện")] private float previewGap = 12f;
        [SerializeField, Min(0f), InspectorName("Phần đầu khối nội dung được bảng che")] private float previewContentTop = 88f;

        /// <summary>The player leaves the preview and goes back to the permanent upgrades.</summary>
        public event Action BackRequested;

        internal GameObject PreviewFocus => previewBack.gameObject;

        private SkillTreeNode selected;
        private string selectedCell;
        private float resetConfirmUntil;
        private CurrencySave wallet;
        private bool vi, preview;

        private void Awake()
        {
            foreach (var view in nodes)
            {
                var captured = view;
                view.Button.onClick.AddListener(() => Select(captured.NodeId));
            }
            upgradeButton.onClick.AddListener(Upgrade);
            resetButton.onClick.AddListener(ResetPoints);
            previewBack.onClick.AddListener(LeavePreview);
        }

        private void OnEnable()
        {
            SkillTree.Changed += Refresh;
            MenuLanguage.Changed += Refresh;
            PlayerProgression.Changed += Refresh;
            GameController.ArmoryManager.OnSelectedHeroChanged += Refresh;
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnBackPressed;
            wallet = SkillTree.ResetWallet;
            if (wallet != null) wallet.OnAmountChanged += OnWalletChanged;
            resetConfirmUntil = 0f;
            Refresh();
        }

        private void OnDisable()
        {
            SkillTree.Changed -= Refresh;
            MenuLanguage.Changed -= Refresh;
            PlayerProgression.Changed -= Refresh;
            if (wallet != null) wallet.OnAmountChanged -= OnWalletChanged;
            wallet = null;
            if (GameController.ArmoryManager != null) GameController.ArmoryManager.OnSelectedHeroChanged -= Refresh;
            if (GameController.InputManager != null) GameController.InputManager.InputAsset.UI.Cancel.performed -= OnBackPressed;
        }

        private void OnWalletChanged(CurrencySave changed) => ShowResetButton();

        private void OnBackPressed(UnityEngine.InputSystem.InputAction.CallbackContext context) => LeavePreview();

        private void LeavePreview()
        {
            if (preview && CanPress) BackRequested?.Invoke();
        }

        private void OnRectTransformDimensionsChange() => Fit();

        // Squares stay square on every screen: the block scales as a whole.
        private void Fit()
        {
            if (content == null) return;
            var space = ((RectTransform)transform).rect.size;
            var size = content.rect.size;
            if (space.x <= 0f || space.y <= 0f || size.x <= 0f || size.y <= 0f) return;
            float scale = Mathf.Min(space.x / size.x, space.y / size.y), top = 0f;
            if (preview)
            {
                // The banner needs more room than the points row it replaces, so the tree below shrinks a little.
                previewBanner.localScale = Vector3.one * scale;
                float banner = (previewBanner.rect.height + previewGap) * scale;
                scale = Mathf.Min(scale, (space.y - banner) / (size.y - previewContentTop));
                top = banner - previewContentTop * scale;
            }
            content.localScale = Vector3.one * scale;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, -top);
        }

        private void Update()
        {
            if (resetConfirmUntil > 0f && Time.unscaledTime >= resetConfirmUntil)
            {
                resetConfirmUntil = 0f;
                ShowResetButton();
            }
        }

        private static bool CanPress => GameController.MainMenuScreenBehavior == null || GameController.MainMenuScreenBehavior.IsDockEnabled;

        private void Select(string cell)
        {
            selectedCell = cell;
            Refresh();
        }

        private void Upgrade()
        {
            if (selected == null || !CanPress) return;
            if (SkillTree.TryUpgrade(selected, SkillTree.GetRank(selected)) == SkillUpgradeResult.Success)
                GameController.AudioManager.PlayButtonClick();
        }

        private void ResetPoints()
        {
            if (!CanPress || SkillTree.QuoteReset(out _) != SkillResetResult.Ready) return;
            bool confirmed = resetConfirmUntil > 0f;
            resetConfirmUntil = confirmed ? 0f : Time.unscaledTime + resetConfirmSeconds;
            if (confirmed) SkillTree.ResetPoints();
            else ShowResetButton();
        }

        private void ShowResetButton()
        {
            var state = SkillTree.QuoteReset(out int missing);
            bool ready = state == SkillResetResult.Ready;
            if (!ready) resetConfirmUntil = 0f;
            bool confirming = resetConfirmUntil > 0f;
            resetButton.gameObject.SetActive(!preview && state != SkillResetResult.NothingSpent);
            resetButton.interactable = ready;
            resetIdle.SetActive(ready && !confirming);
            resetConfirm.SetActive(ready && confirming);
            resetShort.SetActive(!ready);

            int price = SkillTree.Database.ResetPrice.Amount;
            resetIdlePriceRow.SetActive(price > 0);
            resetConfirmPriceRow.SetActive(price > 0);
            resetIdlePrice.text = price.ToString("N0", Culture);
            resetConfirmPrice.text = "-" + price.ToString("N0", Culture);
            resetShortPrice.text = vi ? "Thiếu " + missing.ToString("N0", Culture) : missing.ToString("N0", Culture) + " needed";
        }

        public void Refresh()
        {
            var database = SkillTree.Database;
            if (database == null || SkillTree.Nodes.Count == 0) return;
            vi = MenuLanguage.Code == "vi";
            preview = !SkillTree.IsUnlocked;
            // The same square may hold another skill after the hero changed.
            selected = SkillTree.FindCell(selectedCell) ?? (preview ? FirstOf(SkillBranch.ArrowRain) : SkillTree.Nodes[0]);
            selectedCell = selected.Cell;
            pointsRow.SetActive(!preview);
            previewBanner.gameObject.SetActive(preview);
            Fit();

            foreach (var view in nodes)
            {
                var node = SkillTree.FindCell(view.NodeId);
                view.gameObject.SetActive(node != null);
                if (node != null) view.Show(node, node == selected, vi, preview);
            }

            foreach (var header in branches)
            {
                int spent = 0, total = 0, squares = 0;
                foreach (var node in SkillTree.Nodes)
                {
                    if (node.Branch != header.branch) continue;
                    spent += SkillTree.GetRank(node) * node.PointsPerRank;
                    total += node.MaxRank * node.PointsPerRank;
                    squares++;
                }
                header.title.text = BranchName(header.branch).ToUpper(Culture);
                header.points.text = preview ? squares + (vi ? " ô" : " skills") : $"{spent}/{total} " + (vi ? "điểm" : "points");
            }

            if (preview)
            {
                previewGoal.Show(SkillTree.Goal, vi);
                previewGainTitle.text = vi ? "Khi mở nhận" : "You will get";
                previewGain.text = SkillTree.PointsAtUnlock.ToString();
                previewGainUnit.text = vi ? "điểm kỹ năng" : "skill points";
                previewBackLabel.text = vi ? "Quay lại" : "Back";
            }

            pointsTitle.text = vi ? "Điểm còn lại" : "Points left";
            pointsLeft.text = SkillTree.AvailablePoints.ToString();
            pointsUsed.text = (vi ? "Đã dùng " : "Used ") + $"{SkillTree.SpentPoints}/{SkillTree.EarnedPoints} · " + LevelOrNextPoints();
            resetIdleLabel.text = vi ? "Đặt lại điểm" : "Reset points";
            resetConfirmLabel.text = vi ? "Chạm lần nữa" : "Tap again";
            resetShortLabel.text = resetIdleLabel.text;
            ShowResetButton();
            ShowDetails();
        }

        // With nothing left to buy, say which level brings the next points.
        private string LevelOrNextPoints()
        {
            if (!SkillTree.CanSpendPoints && !SkillTree.IsComplete && SkillTree.TryGetNextPoints(out int level, out int points))
                return (vi ? "Lên cấp " : "Reach Lv. ") + level + ": +" + Points(points);
            return (vi ? "Cấp " : "Lv. ") + PlayerProgression.Current.Level;
        }

        private static SkillTreeNode FirstOf(SkillBranch branch)
        {
            foreach (var node in SkillTree.Nodes)
                if (node.Branch == branch) return node;
            return SkillTree.Nodes[0];
        }

        private void ShowDetails()
        {
            int rank = SkillTree.GetRank(selected);
            bool isMax = rank >= selected.MaxRank;
            detailIcon.sprite = selected.Icon;
            detailName.text = selected.GetName(vi);
            detailLevel.text = (vi ? "Nhánh " + BranchName(selected.Branch) : BranchName(selected.Branch) + " branch") +
                (vi ? " · Cấp " : " · Lv. ") + rank + "/" + selected.MaxRank;
            detailDescription.text = selected.GetDescription(vi);

            ShowLine(0, EffectLabel(selected.Effect), EffectValue(rank), isMax ? null : EffectValue(rank + 1));
            if (selected.Effect == SkillNodeEffect.ArrowRainUnlock || selected.Effect == SkillNodeEffect.ArrowRainDamage)
            {
                float attack = ArmoryStatsSnapshot.Current().Total.AttackDamageStat.Value;
                ShowLine(1, (vi ? "Với Sức công hiện tại " : "With your Attack of ") + attack.ToString("N0", Culture),
                    (attack * ArrowRainMultiplier(rank)).ToString("N0", Culture),
                    isMax ? null : (attack * ArrowRainMultiplier(rank + 1)).ToString("N0", Culture));
            }
            else if (!ShowManaLine(1, rank, isMax))
            {
                ShowLine(1, vi ? "Mỗi cấp" : "Each level", Points(selected.PointsPerRank), null);
            }

            var required = SkillTree.Find(selected.PrerequisiteId);
            string unlocks = Unlocks(selected);
            if (required != null && !SkillTree.HasPrerequisite(selected))
                ShowLine(2, vi ? "Cần nâng tối đa trước" : "Max out first",
                    $"{required.GetName(vi)} {SkillTree.GetRank(required)}/{required.MaxRank}", null);
            else if (selected.Effect == SkillNodeEffect.ArrowRainDamage && ShowManaLine(2, rank, isMax)) { }
            else if (unlocks != null)
                ShowLine(2, vi ? $"Khi đủ {selected.MaxRank} cấp" : $"At level {selected.MaxRank}", (vi ? "Mở ô " : "Opens ") + unlocks, null);
            else
                ShowLine(2, null, null, null);

            var state = SkillTree.Quote(selected);
            bool ready = state == SkillUpgradeResult.Ready;
            upgradeButton.interactable = ready;
            upgradeReady.SetActive(ready);
            upgradeMaximum.SetActive(isMax);
            upgradeBlocked.SetActive(!ready && !isMax);
            upgradeReadyLabel.text = (rank == 0 ? (vi ? "HỌC" : "LEARN") : vi ? "NÂNG CẤP" : "UPGRADE") + " · " + Points(selected.PointsPerRank).ToUpper(Culture);
            upgradeMaximumLabel.text = vi ? "Đã đạt cấp tối đa" : "Max level";
            upgradeBlockedLabel.text = preview ? SkillTree.Goal.GetLockLabel(vi)
                : state == SkillUpgradeResult.NeedsPrerequisite ? (vi ? "Đang khóa" : "Locked")
                : vi ? $"Cần {Points(selected.PointsPerRank)}" : $"Needs {Points(selected.PointsPerRank)}";
        }

        /// <summary>What the skills this node improves cost now and after one more level.</summary>
        private bool ShowManaLine(int index, int rank, bool isMax)
        {
            string now = null, next = null;
            int skills = 0;
            foreach (var slot in new[] { HeroSkillSlot.First, HeroSkillSlot.Second })
            {
                if (!SkillTree.RaisesManaCost(selected, SkillTree.Hero, slot)) continue;
                float cost = SkillTree.GetManaCost(slot);
                now = Join(now, cost);
                next = Join(next, cost + SkillTree.GetManaCostPerRank(SkillTree.Hero, slot));
                skills++;
            }
            if (skills == 0) return false;
            ShowLine(index, skills > 1 ? (vi ? "Nội lực hai kỹ năng" : "Mana, both skills") : vi ? "Nội lực mỗi lần dùng" : "Mana per use",
                now, isMax ? null : next);
            return true;

            string Join(string text, float cost) => (text == null ? "" : text + " · ") + cost.ToString("0.#", Culture);
        }

        private void ShowLine(int index, string label, string now, string next)
        {
            var line = lines[index];
            line.root.SetActive(label != null);
            if (label == null) return;
            line.label.text = label;
            line.now.text = now;
            line.next.gameObject.SetActive(next != null);
            line.arrow.SetActive(next != null);
            if (next != null) line.next.text = next;
        }

        private CultureInfo Culture => CultureInfo.GetCultureInfo(vi ? "vi-VN" : "en-US");
        private string Points(int amount) => amount + (vi ? " điểm" : amount == 1 ? " point" : " points");

        private string Unlocks(SkillTreeNode node)
        {
            string names = null;
            foreach (var other in SkillTree.Nodes)
                if (other.PrerequisiteId == node.Id) names = names == null ? other.GetName(vi) : names + ", " + other.GetName(vi);
            return names;
        }

        private string BranchName(SkillBranch branch) => branch switch
        {
            SkillBranch.Dash => vi ? "Lướt" : "Dash",
            SkillBranch.ArrowRain => SkillTree.Database.FindBranch(SkillTree.Hero)?.GetName(vi) ?? (vi ? "Mưa Tên" : "Arrow Rain"),
            _ => vi ? "Bị động" : "Passive"
        };

        private float ArrowRainMultiplier(int rank)
        {
            var rain = SkillTree.Database.ArrowRain;
            if (selected.Effect == SkillNodeEffect.ArrowRainUnlock)
                return rank == 0 ? 0f : (rain.DamageMultiplier + SkillTree.GetBonus(SkillNodeEffect.ArrowRainDamage)) * SkillTree.SkillDamageMultiplier;
            return (rain.DamageMultiplier + rank * selected.ValuePerRank) * SkillTree.SkillDamageMultiplier;
        }

        private string EffectLabel(SkillNodeEffect effect) => effect switch
        {
            SkillNodeEffect.DashCooldown or SkillNodeEffect.ArrowRainCooldown => vi ? "Hồi chiêu" : "Cooldown",
            SkillNodeEffect.DashDistance => vi ? "Cự ly" : "Distance",
            SkillNodeEffect.DashStaminaCost => vi ? "Thể lực mỗi lần" : "Stamina cost",
            SkillNodeEffect.DashImmunity => vi ? "Miễn sát thương" : "Immune to damage",
            SkillNodeEffect.DashFirstShot => vi ? "Đòn đầu sau khi Lướt" : "First hit after a Dash",
            SkillNodeEffect.ArrowRainUnlock or SkillNodeEffect.ArrowRainDamage => vi ? "Sát thương" : "Damage",
            SkillNodeEffect.ArrowRainRadius => vi ? "Bán kính" : "Radius",
            SkillNodeEffect.ArrowRainPin => vi ? "Ghim chân quái thường" : "Pins normal enemies",
            SkillNodeEffect.MaxStamina => vi ? "Thể lực tối đa" : "Max stamina",
            SkillNodeEffect.StaminaRecovery => vi ? "Tốc độ hồi thể lực" : "Stamina recovery",
            SkillNodeEffect.ManaRecovery => vi ? "Tốc độ hồi nội lực" : "Mana recovery",
            SkillNodeEffect.SkillCooldown => vi ? "Hồi chiêu kỹ năng" : "Skill cooldown",
            SkillNodeEffect.SkillDamage => vi ? "Sát thương kỹ năng" : "Skill damage",
            SkillNodeEffect.KitTargets => vi ? "Số quái trúng đòn" : "Enemies hit",
            SkillNodeEffect.KitRadius => vi ? "Bán kính" : "Radius",
            SkillNodeEffect.KitDamage => vi ? "Sát thương" : "Damage",
            SkillNodeEffect.KitCooldown => vi ? "Hồi chiêu" : "Cooldown",
            SkillNodeEffect.KitStun => vi ? "Làm choáng quái thường" : "Stuns normal enemies",
            SkillNodeEffect.KitDuration => vi ? "Kéo dài" : "Duration",
            SkillNodeEffect.KitHeal => vi ? "Hồi máu tối đa" : "Heals max HP",
            SkillNodeEffect.KitAttackBonus => vi ? "Tăng Sức công" : "Attack bonus",
            _ => vi ? "Sát thương nhận" : "Damage taken"
        };

        // A Kit square that covers both skills shows only its own bonus, so it needs no skill here.
        private Player.HeroKitSkillData SelectedSkill
        {
            get
            {
                var hero = SkillTree.Hero;
                if (hero == null) return null;
                return (selected.Skill == HeroSkillSlot.Second ? hero.SecondSkill : hero.ActiveSkill) as Player.HeroKitSkillData;
            }
        }

        private string EffectValue(int rank)
        {
            float bonus = rank * selected.ValuePerRank;
            var dash = SkillTree.Database.Dash;
            var rain = SkillTree.Database.ArrowRain;
            string Number(float value) => value.ToString("0.##", Culture);
            string Seconds(float value) => Number(value) + (vi ? " giây" : " s");
            string Meters(float value) => Number(value) + " m";
            string Percent(string sign) => sign + Number(bonus * 100f) + "%";
            string Ratio(float value) => Number(value * 100f) + "%";
            var skill = SelectedSkill;
            return selected.Effect switch
            {
                SkillNodeEffect.DashCooldown => Seconds(dash.Cooldown - bonus),
                SkillNodeEffect.DashDistance => Meters(dash.Distance + bonus),
                SkillNodeEffect.DashStaminaCost => Number(dash.StaminaCost - bonus),
                SkillNodeEffect.DashImmunity or SkillNodeEffect.ArrowRainPin => Seconds(bonus),
                SkillNodeEffect.ArrowRainUnlock when rank == 0 => vi ? "Chưa có" : "None",
                SkillNodeEffect.ArrowRainUnlock => Number(ArrowRainMultiplier(rank)) + (vi ? " lần Sức công" : "× Attack"),
                SkillNodeEffect.ArrowRainDamage => Number(ArrowRainMultiplier(rank)) + (vi ? " lần" : "×"),
                SkillNodeEffect.ArrowRainRadius => Meters(rain.Radius + bonus),
                SkillNodeEffect.ArrowRainCooldown => Seconds(rain.Cooldown - bonus),
                SkillNodeEffect.MaxStamina => "+" + Number(bonus),
                SkillNodeEffect.KitTargets when skill => Number(skill.MaxTargets + bonus),
                SkillNodeEffect.KitRadius when skill => Meters(skill.Radius + bonus),
                SkillNodeEffect.KitCooldown when skill => Seconds(skill.Cooldown - bonus),
                SkillNodeEffect.KitStun when skill => Seconds(skill.Stun + bonus),
                SkillNodeEffect.KitDuration when skill => Seconds(skill.Duration + bonus),
                SkillNodeEffect.KitHeal when skill => Ratio(skill.HealFraction + bonus),
                SkillNodeEffect.KitAttackBonus when skill => "+" + Ratio(skill.AttackBonus + bonus),
                SkillNodeEffect.SkillCooldown or SkillNodeEffect.ArrowRainGuard => Percent(bonus > 0f ? "-" : ""),
                _ => Percent("+")
            };
        }
    }
}
