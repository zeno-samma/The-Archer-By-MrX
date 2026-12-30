using System;
using MrX.Skills;
using TMPro;
using UnityEngine;

namespace MrX.UI
{
    /// <summary>
    /// The two conditions that open the skill tree. The goal card, the preview and the notice share this view.
    /// Both looks of a bar are drawn in the prefab; this only picks one and sets how far it is filled.
    /// </summary>
    public sealed class SkillGoalView : MonoBehaviour
    {
        [Serializable]
        private sealed class Condition
        {
            public TMP_Text label;
            [InspectorName("Đang làm")] public GameObject progress;
            [InspectorName("Đã xong")] public GameObject done;
            public TMP_Text progressCount, doneCount;
            [InspectorName("Phần đã đầy, co theo chiều ngang")] public RectTransform fill;

            public void Show(string name, int value, int target, bool isDone)
            {
                label.text = name;
                progress.SetActive(!isDone);
                done.SetActive(isDone);
                (isDone ? doneCount : progressCount).text = Mathf.Min(value, target) + "/" + target;
                fill.anchorMax = new Vector2(target > 0 ? Mathf.Clamp01((float)value / target) : 0f, fill.anchorMax.y);
            }
        }

        [SerializeField, InspectorName("Cấp tài khoản")] private Condition level;
        [SerializeField, InspectorName("Nâng tối đa chỉ số")] private Condition upgrades;
        [SerializeField, InspectorName("Dòng gợi ý, có thể để trống")] private TMP_Text hint;

        public void Show(SkillTreeGoal goal, bool vi)
        {
            level.Show(vi ? "Cấp tài khoản" : "Account level", goal.Level, goal.RequiredLevel, goal.LevelDone);
            upgrades.Show(vi ? "Nâng tối đa chỉ số" : "Max all stats", goal.Upgrades, goal.RequiredUpgrades, goal.UpgradesDone);
            if (hint != null) hint.text = goal.GetHint(vi);
        }
    }
}
