using System;
using System.Collections.Generic;
using System.Globalization;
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
        [SerializeField, Min(1f), InspectorName("Chờ xác nhận đặt lại (giây)")] private float resetConfirmSeconds = 4f;
        [Header("Ô đang chọn")]
        [SerializeField] private Image detailIcon;
        [SerializeField] private TMP_Text detailName, detailLevel, detailDescription;
        [SerializeField] private List<DetailLine> lines = new List<DetailLine>();
        [SerializeField] private Button upgradeButton;
        [SerializeField] private GameObject upgradeReady, upgradeBlocked, upgradeMaximum;
        [SerializeField] private TMP_Text upgradeReadyLabel, upgradeBlockedLabel, upgradeMaximumLabel;

        private SkillTreeNode selected;
        private float resetConfirmUntil;
        private bool vi;

        private void Awake()
        {
            foreach (var view in nodes)
            {
                var captured = view;
                view.Button.onClick.AddListener(() => Select(captured.NodeId));
            }
            upgradeButton.onClick.AddListener(Upgrade);
            resetButton.onClick.AddListener(ResetPoints);
        }

        private void OnEnable()
        {
            SkillTree.Changed += Refresh;
            MenuLanguage.Changed += Refresh;
            PlayerProgression.Changed += Refresh;
            resetConfirmUntil = 0f;
            Fit();
            Refresh();
        }

        private void OnDisable()
        {
            SkillTree.Changed -= Refresh;
            MenuLanguage.Changed -= Refresh;
            PlayerProgression.Changed -= Refresh;
        }

        private void OnRectTransformDimensionsChange() => Fit();

        // Squares stay square on every screen: the block scales as a whole.
        private void Fit()
        {
            if (content == null) return;
            var space = ((RectTransform)transform).rect.size;
            var size = content.rect.size;
            if (space.x <= 0f || space.y <= 0f || size.x <= 0f || size.y <= 0f) return;
            content.localScale = Vector3.one * Mathf.Min(space.x / size.x, space.y / size.y);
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

        private void Select(string id)
        {
            selected = SkillTree.Database.Find(id);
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
            if (!CanPress || SkillTree.SpentPoints == 0) return;
            bool confirmed = resetConfirmUntil > 0f;
            resetConfirmUntil = confirmed ? 0f : Time.unscaledTime + resetConfirmSeconds;
            if (confirmed) SkillTree.ResetPoints();
            else ShowResetButton();
        }

        private void ShowResetButton()
        {
            resetIdle.SetActive(resetConfirmUntil <= 0f);
            resetConfirm.SetActive(resetConfirmUntil > 0f);
        }

        public void Refresh()
        {
            var database = SkillTree.Database;
            if (database == null || database.Nodes.Count == 0) return;
            vi = MenuLanguage.Code == "vi";
            if (selected == null) selected = database.Nodes[0];

            foreach (var view in nodes)
            {
                var node = database.Find(view.NodeId);
                view.gameObject.SetActive(node != null);
                if (node != null) view.Show(node, node == selected, vi);
            }

            foreach (var header in branches)
            {
                int spent = 0, total = 0;
                foreach (var node in database.Nodes)
                {
                    if (node.Branch != header.branch) continue;
                    spent += SkillTree.GetRank(node) * node.PointsPerRank;
                    total += node.MaxRank * node.PointsPerRank;
                }
                header.title.text = BranchName(header.branch).ToUpper(Culture);
                header.points.text = $"{spent}/{total} " + (vi ? "điểm" : "points");
            }

            pointsTitle.text = vi ? "Điểm còn lại" : "Points left";
            pointsLeft.text = SkillTree.AvailablePoints.ToString();
            pointsUsed.text = (vi ? "Đã dùng " : "Used ") + $"{SkillTree.SpentPoints}/{SkillTree.EarnedPoints} · " +
                (vi ? "Cấp " : "Lv. ") + PlayerProgression.Current.Level;
            resetIdleLabel.text = vi ? "Đặt lại điểm" : "Reset points";
            resetConfirmLabel.text = vi ? "Chạm lần nữa" : "Tap again";
            resetButton.gameObject.SetActive(SkillTree.SpentPoints > 0);
            ShowResetButton();
            ShowDetails();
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
            else
            {
                ShowLine(1, vi ? "Mỗi cấp" : "Each level", Points(selected.PointsPerRank), null);
            }

            var required = SkillTree.Database.Find(selected.PrerequisiteId);
            string unlocks = Unlocks(selected);
            if (required != null && !SkillTree.HasPrerequisite(selected))
                ShowLine(2, vi ? "Cần nâng tối đa trước" : "Max out first",
                    $"{required.GetName(vi)} {SkillTree.GetRank(required)}/{required.MaxRank}", null);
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
            upgradeBlockedLabel.text = state == SkillUpgradeResult.NeedsPrerequisite ? (vi ? "Đang khóa" : "Locked")
                : vi ? $"Cần {Points(selected.PointsPerRank)}" : $"Needs {Points(selected.PointsPerRank)}";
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
            foreach (var other in SkillTree.Database.Nodes)
                if (other.PrerequisiteId == node.Id) names = names == null ? other.GetName(vi) : names + ", " + other.GetName(vi);
            return names;
        }

        private string BranchName(SkillBranch branch) => branch switch
        {
            SkillBranch.Dash => vi ? "Lướt" : "Dash",
            SkillBranch.ArrowRain => vi ? "Mưa Tên" : "Arrow Rain",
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
            SkillNodeEffect.DashFirstShot => vi ? "Phát bắn đầu" : "First shot",
            SkillNodeEffect.ArrowRainUnlock or SkillNodeEffect.ArrowRainDamage => vi ? "Sát thương" : "Damage",
            SkillNodeEffect.ArrowRainRadius => vi ? "Bán kính" : "Radius",
            SkillNodeEffect.ArrowRainPin => vi ? "Ghim chân quái thường" : "Pins normal enemies",
            SkillNodeEffect.MaxStamina => vi ? "Thể lực tối đa" : "Max stamina",
            SkillNodeEffect.StaminaRecovery => vi ? "Tốc độ hồi thể lực" : "Stamina recovery",
            SkillNodeEffect.ManaRecovery => vi ? "Tốc độ hồi nội lực" : "Mana recovery",
            SkillNodeEffect.SkillCooldown => vi ? "Hồi chiêu kỹ năng" : "Skill cooldown",
            SkillNodeEffect.SkillDamage => vi ? "Sát thương kỹ năng" : "Skill damage",
            _ => vi ? "Sát thương nhận" : "Damage taken"
        };

        private string EffectValue(int rank)
        {
            float bonus = rank * selected.ValuePerRank;
            var dash = SkillTree.Database.Dash;
            var rain = SkillTree.Database.ArrowRain;
            string Number(float value) => value.ToString("0.##", Culture);
            string Seconds(float value) => Number(value) + (vi ? " giây" : " s");
            string Meters(float value) => Number(value) + " m";
            string Percent(string sign) => sign + Number(bonus * 100f) + "%";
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
                SkillNodeEffect.SkillCooldown or SkillNodeEffect.ArrowRainGuard => Percent(bonus > 0f ? "-" : ""),
                _ => Percent("+")
            };
        }
    }
}
