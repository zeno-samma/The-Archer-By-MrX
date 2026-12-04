using MrX.Armory;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MrX.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class EquipmentTooltipSource : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Button button;
        private ItemData item;
        private ItemSaveData owned;

        private void Awake() => button = GetComponent<Button>();

        public void Bind(ItemData data, ItemSaveData saved)
        {
            if (data == item && saved == owned) return;
            if (button != null) Hide(button);
            item = data;
            owned = saved;
        }

        public void OnPointerEnter(PointerEventData args) => Show(item, owned, button, args);
        public void OnPointerExit(PointerEventData args) => Hide(button);
        private void OnDisable() => Hide(button);

        internal static void Show(ItemData data, ItemSaveData saved, Button source, PointerEventData args)
        {
            if (source == null || !source.IsInteractable() || !EquipmentTooltip.Supports(data) || saved == null) return;
            if (args is ExtendedPointerEventData input ? input.device is not Mouse : Mouse.current == null || args.pointerId >= 0) return;
            if (GameController.MainMenuScreenBehavior?.CurrentPage is MainMenuArmoryPageBehavior page)
                page.ShowEquipmentHover(data, saved, source, args.position, args.enterEventCamera);
        }

        internal static void Hide(Button source)
        {
            if (source != null && GameController.MainMenuScreenBehavior?.CurrentPage is MainMenuArmoryPageBehavior page)
                page.HideEquipmentHover(source);
        }
    }
}
