using MrX.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>One square of the tree. Every look is drawn in the prefab; this only picks which one shows.</summary>
    public sealed class SkillTreeNodeView : MonoBehaviour
    {
        [SerializeField] private string nodeId;
        [SerializeField] private Button button;
        [SerializeField, InspectorName("Viền đang chọn")] private GameObject selected;
        [Header("Khung")]
        [SerializeField, InspectorName("Đã nâng")] private GameObject learnedFrame;
        [SerializeField, InspectorName("Có thể học")] private GameObject emptyFrame;
        [SerializeField, InspectorName("Đang khóa")] private GameObject lockedFrame;
        [Header("Hình")]
        [SerializeField, InspectorName("Bình thường")] private Image icon;
        [SerializeField, InspectorName("Đang khóa")] private Image lockedIcon;
        [Header("Số cấp")]
        [SerializeField, InspectorName("Tối đa")] private TMP_Text maxedCount;
        [SerializeField, InspectorName("Đang nâng")] private TMP_Text learnedCount;
        [SerializeField, InspectorName("Có thể học")] private TMP_Text openCount;
        [SerializeField, InspectorName("Đang khóa")] private TMP_Text lockedCount;
        [Header("Tên")]
        [SerializeField, InspectorName("Đã nâng")] private TMP_Text learnedName;
        [SerializeField, InspectorName("Có thể học")] private TMP_Text openName;
        [SerializeField, InspectorName("Đang khóa")] private TMP_Text lockedName;
        [Header("Mũi tên dẫn tới ô này")]
        [SerializeField, InspectorName("Đã mở")] private GameObject openLink;
        [SerializeField, InspectorName("Chưa mở")] private GameObject closedLink;

        public string NodeId => nodeId;
        public Button Button => button;

        /// <param name="preview">Shows every square in color while the tree itself is still locked.</param>
        public void Show(SkillTreeNode node, bool isSelected, bool vietnamese, bool preview)
        {
            int rank = SkillTree.GetRank(node);
            bool open = preview || SkillTree.HasPrerequisite(node);
            bool learned = rank > 0;
            bool locked = !learned && !open;

            selected.SetActive(isSelected);
            learnedFrame.SetActive(learned);
            emptyFrame.SetActive(!learned && open);
            lockedFrame.SetActive(locked);
            icon.sprite = lockedIcon.sprite = node.Icon;
            icon.gameObject.SetActive(!locked);
            lockedIcon.gameObject.SetActive(locked);

            string count = rank + "/" + node.MaxRank;
            string label = node.GetName(vietnamese);
            Show(maxedCount, count, rank >= node.MaxRank);
            Show(learnedCount, count, learned && rank < node.MaxRank);
            Show(openCount, count, !learned && open);
            Show(lockedCount, count, locked);
            Show(learnedName, label, learned, false);
            Show(openName, label, !learned && open, false);
            Show(lockedName, label, locked, false);
            if (openLink != null) openLink.SetActive(open && !preview);
            if (closedLink != null) closedLink.SetActive(!open || preview);
        }

        // Counts sit on a small plate, so the plate is switched together with its text.
        private static void Show(TMP_Text text, string value, bool visible, bool withPlate = true)
        {
            text.text = value;
            (withPlate ? text.transform.parent : text.transform).gameObject.SetActive(visible);
        }
    }
}
