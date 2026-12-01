using MrX.Armory;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class RuneEquipmentBadge : MonoBehaviour
    {
        [SerializeField] private Image icon;

        public static RuneEquipmentBadge CreateFor(RectTransform parent)
        {
            var prefab = Resources.Load<GameObject>("Rune Equipment Badge");
            if (prefab == null || !prefab.TryGetComponent(out RuneEquipmentBadge view)) return null;

            return Instantiate(view, parent, false);
        }

        public void Bind(RuneData rune)
        {
            icon.sprite = rune == null
                ? null
                : GameController.ArmoryManager?.GetItemTypeData(rune.TargetSlot.ToItemType())?.ItemTypeIcon;
            gameObject.SetActive(icon.sprite != null);
        }
    }
}
