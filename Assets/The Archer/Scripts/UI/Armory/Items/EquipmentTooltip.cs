using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Localization;
using MrX.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquipmentTooltip : MonoBehaviour
    {
        public const string ResourcePath = "Equipment/Equipment Tooltip";

        private enum Mode { Hover, Equip, Equipped, RewardPreview }

        [SerializeField] private RectTransform panel, viewport;
        [SerializeField] private CanvasGroup interaction;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Button backdrop, close, action;
        [SerializeField] private GameObject footer, equippedActions;
        [SerializeField] private Button unequip, enhance;
        [SerializeField] private TMP_Text actionLabel, unequipLabel;
        [SerializeField] private EquipmentDetailBody body;
        [SerializeField] private EquipmentRuneSocketPanel socketPanel;

        private readonly List<Button> socketButtons = new List<Button>(EquipmentRuneSockets.MaxSockets);
        private ItemData item;
        private ItemSaveData owned;
        private ArmoryManager armory;
        private MainMenuScreenBehavior menu;
        private Button opener;
        private Action continueAction;
        private InputAction cancel;
        private bool hover;
        private Mode mode;
        private bool changingEquipment;
        private Vector2 pointer;
        private Camera eventCamera;

        internal static bool Supports(ItemData item) => item != null && item.ItemLevelCount > 0;

        private void Awake()
        {
            backdrop.onClick.AddListener(Dismiss);
            close.onClick.AddListener(Dismiss);
            action.onClick.AddListener(Continue);
            unequip.onClick.AddListener(Unequip);
            enhance.onClick.AddListener(ContinueToNext);
        }

        internal bool OpenForEquip(ItemData data, ItemSaveData saved, Button source, Action onSlotOccupied)
            => OpenModal(data, saved, source, onSlotOccupied, Mode.Equip);

        internal bool OpenEquipped(ItemData data, ItemSaveData saved, Button source, Action onEnhance)
            => OpenModal(data, saved, source, onEnhance, Mode.Equipped);

        internal bool OpenRewardPreview(ItemData data, Button source)
        {
            if (gameObject.activeSelf || !Supports(data) || GameController.ArmoryManager is not ArmoryManager manager)
                return false;

            item = data;
            armory = manager;
            opener = source;
            hover = false;
            mode = Mode.RewardPreview;
            PlayerProgression.Changed += Refresh;
            Show();
            if (!gameObject.activeSelf) return false;
            EventSystem.current?.SetSelectedGameObject(close.gameObject);
            return true;
        }

        private bool OpenModal(ItemData data, ItemSaveData saved, Button source, Action next, Mode openMode)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (screen == null || (gameObject.activeSelf && !hover)) return false;
            if (openMode == Mode.Equip && (saved == null || saved.IsEquipped)) return false;
            if (openMode == Mode.Equipped && (saved == null || !saved.IsEquipped)) return false;
            Close();
            if (!Bind(data, saved, source, false)) return false;

            mode = openMode;
            continueAction = next;
            menu = screen;
            menu.DisableDock();
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += Cancel;
            PlayerProgression.Changed += Refresh;
            Show();
            if (gameObject.activeSelf)
                EventSystem.current?.SetSelectedGameObject((close.navigation.selectOnDown ?? close).gameObject);
            return true;
        }

        internal void ShowHover(ItemData data, ItemSaveData saved, Button source, Vector2 position, Camera camera)
        {
            if (gameObject.activeSelf && (!hover || opener == source)) return;
            Close();
            if (!Bind(data, saved, source, true)) return;
            mode = Mode.Hover;
            pointer = position;
            eventCamera = camera;
            Show();
        }

        private bool Bind(ItemData data, ItemSaveData saved, Button source, bool preview)
        {
            if (!Supports(data) || saved == null || saved.Id != data.Id ||
                GameController.ArmoryManager is not ArmoryManager manager ||
                saved.ResolveLevel(data, saved.Level) == null) return false;

            item = data;
            owned = saved;
            armory = manager;
            opener = source;
            hover = preview;
            return true;
        }

        private void Show()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            interaction.interactable = interaction.blocksRaycasts = !hover;
            backdrop.gameObject.SetActive(!hover);
            close.gameObject.SetActive(!hover);
            footer.SetActive(!hover);
            action.gameObject.SetActive(mode == Mode.Equip);
            equippedActions.SetActive(mode == Mode.Equipped);
            scroll.vertical = !hover;
            armory.OnItemEquipmentChanged += Refresh;
            armory.OnSelectedHeroChanged += Refresh;
            if (owned != null)
            {
                armory.OnInventoryChanged += CheckOwnership;
                owned.OnItemLevelChanged += ItemLevelChanged;
            }
            MenuLanguage.Changed += Refresh;
            Refresh();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            FitPanel();
            scroll.verticalNormalizedPosition = 1f;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (item != null && isActiveAndEnabled) FitPanel();
        }

        private void FitPanel()
        {
            var root = (RectTransform)transform;
            var bounds = root.rect.size;
            if (bounds.x <= 24f || bounds.y <= 24f) return;

            const float width = 704f;
            const float horizontalInset = 18f;
            float footerHeight = mode == Mode.Equipped
                ? ((RectTransform)equippedActions.transform).rect.height + 16f
                : 70f;
            float contentHeight = LayoutUtility.GetPreferredHeight(scroll.content);
            if (contentHeight <= 0) contentHeight = 1080f;
            float fullHeight = contentHeight + 32f + (hover ? 0f : footerHeight);
            float availableHeight = hover ? bounds.y - 24f : Mathf.Min(bounds.y - 24f, bounds.y * .8f);
            float scale = Mathf.Min(hover ? 1.15f : 1.42f, (bounds.x - 2f * horizontalInset) / width);
            scale = Mathf.Min(scale, availableHeight / (hover ? fullHeight : footerHeight + 100f));
            float height = Mathf.Min(fullHeight, availableHeight / scale);
            panel.localScale = new Vector3(scale, scale, 1f);
            panel.sizeDelta = new Vector2(width, height);
            var offset = viewport.offsetMin;
            viewport.offsetMin = new Vector2(offset.x, hover ? 16f : 16f + footerHeight);

            if (!hover || !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pointer, eventCamera, out var point))
            {
                panel.anchoredPosition = Vector2.zero;
                return;
            }

            var half = new Vector2(width * scale, height * scale) * .5f;
            float x = point.x + half.x + 24f;
            if (x + half.x > root.rect.xMax) x = point.x - half.x - 24f;
            panel.anchoredPosition = new Vector2(
                Mathf.Clamp(x, root.rect.xMin + half.x + 6f, root.rect.xMax - half.x - 6f),
                Mathf.Clamp(point.y, root.rect.yMin + half.y + 6f, root.rect.yMax - half.y - 6f));
        }

        internal void HideHover(Button source)
        {
            if (hover && opener == source) Close();
        }

        public void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void Continue()
        {
            if (mode != Mode.Equip || armory == null || item == null || owned == null || changingEquipment) return;
            if (owned.IsEquipped || !armory.GetItemSaveList().Contains(owned))
            {
                Close();
                return;
            }
            if (armory.GetItemEquipBlockReason(owned) != null)
            {
                Refresh();
                return;
            }
            if (armory.GetEquippedItemSave(item.RuneTargetSlot) != null)
            {
                ContinueToNext();
                return;
            }

            ChangeEquipment(true);
        }

        private void Unequip()
        {
            if (mode != Mode.Equipped || changingEquipment || socketPanel.IsPickerOpen || !IsStillEquipped()) return;
            ChangeEquipment(false);
        }

        private void ChangeEquipment(bool equip)
        {
            bool changed;
            changingEquipment = true;
            try
            {
                changed = armory.TrySetItemEquipped(owned, equip);
            }
            finally
            {
                changingEquipment = false;
            }

            if (changed)
            {
                GameController.AudioManager?.PlayButtonClick();
                Close();
            }
            else Refresh();
        }

        private void ContinueToNext()
        {
            if (mode == Mode.Equipped)
            {
                if (socketPanel.IsPickerOpen) return;
                if (!IsStillEquipped()) { Close(); return; }
            }
            var next = continueAction;
            Close();
            next?.Invoke();
        }

        private bool IsStillEquipped() =>
            armory != null && item != null && owned != null && armory.GetEquippedItemSave(item.RuneTargetSlot) == owned;

        private void OnDisable()
        {
            if (cancel != null) cancel.performed -= Cancel;
            PlayerProgression.Changed -= Refresh;
            MenuLanguage.Changed -= Refresh;
            if (armory != null)
            {
                armory.OnItemEquipmentChanged -= Refresh;
                armory.OnSelectedHeroChanged -= Refresh;
                armory.OnInventoryChanged -= CheckOwnership;
            }
            if (owned != null) owned.OnItemLevelChanged -= ItemLevelChanged;
            if (menu != null) menu.EnableDock();
            if ((menu != null || mode == Mode.RewardPreview) && opener != null && opener.IsActive() && opener.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(opener.gameObject);
            armory = null;
            menu = null;
            opener = null;
            cancel = null;
            continueAction = null;
            mode = Mode.Hover;
            eventCamera = null;
            item = null;
            owned = null;
        }

        private void Cancel(InputAction.CallbackContext _) => Dismiss();

        private void Dismiss()
        {
            if (mode != Mode.Equipped || !socketPanel.TryClosePicker()) Close();
        }

        private void ItemLevelChanged(ItemSaveData _, int level) => Refresh();

        private void CheckOwnership()
        {
            if (armory != null && !armory.GetItemSaveList().Contains(owned)) Close();
            else Refresh();
        }

        private void Refresh()
        {
            if (armory == null || item == null || changingEquipment) return;
            if (mode != Mode.RewardPreview && owned == null) return;
            if (mode == Mode.Equipped && !IsStillEquipped()) { Close(); return; }
            if (mode == Mode.Equip)
            {
                if (owned.IsEquipped)
                {
                    Close();
                    return;
                }
                if (armory.GetEquippedItemSave(item.RuneTargetSlot) != null)
                {
                    ContinueToNext();
                    return;
                }
            }
            bool bound = mode == Mode.RewardPreview ? body.BindRewardPreview(item, armory) :
                body.Bind(item, owned, armory, useCompactSetPieces: mode == Mode.Equipped);
            if (!bound)
            {
                Close();
                return;
            }

            BindActions();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            FitPanel();
        }

        private void BindActions()
        {
            if (mode == Mode.Hover) return;
            if (mode == Mode.RewardPreview)
            {
                SetNavigation(close);
                return;
            }
            var events = EventSystem.current;
            if (mode == Mode.Equipped)
            {
                BindEquippedActions(events);
                return;
            }

            string equipBlock = armory.GetItemEquipBlockReason(owned);
            action.interactable = equipBlock == null;
            actionLabel.text = Text(equipBlock ?? "Equip");
            close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = action.interactable ? action : null };
            SetNavigation(action, close);
            if (!action.interactable && events?.currentSelectedGameObject == action.gameObject)
                events.SetSelectedGameObject(close.gameObject);
        }

        private void BindEquippedActions(EventSystem events)
        {
            string blockReason = armory.GetItemUnequipBlockReason(owned);
            unequip.interactable = blockReason == null;
            unequipLabel.text = Text(blockReason ?? "Unequip");
            enhance.interactable = continueAction != null;

            socketPanel.Bind(item.RuneTargetSlot, (RectTransform)transform, previewLocked: true);
            socketButtons.Clear();
            socketPanel.CollectAvailableButtons(socketButtons);
            int count = socketButtons.Count;
            var firstAction = unequip.interactable ? unequip : close;
            var right = enhance.interactable ? enhance : firstAction;
            var left = unequip.interactable ? firstAction : right;
            var firstSocket = count == 0 ? left : socketButtons[0];
            var lastSocket = count == 0 ? right : socketButtons[count - 1];
            SetNavigation(close, down: firstSocket);
            for (int i = 0; i < count; i++)
            {
                SetNavigation(socketButtons[i], close, i < (count + 1) / 2 ? left : right,
                    i > 0 ? socketButtons[i - 1] : null, i < count - 1 ? socketButtons[i + 1] : null);
            }

            SetNavigation(unequip, firstSocket, right: enhance.interactable ? enhance : null);
            SetNavigation(enhance, lastSocket, left: unequip.interactable ? unequip : null);
            if (!unequip.interactable && events?.currentSelectedGameObject == unequip.gameObject)
                events.SetSelectedGameObject(right.gameObject);
        }

        private static void SetNavigation(Button button, Button up = null, Button down = null,
            Button left = null, Button right = null)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
                selectOnLeft = left,
                selectOnRight = right
            };
        }

        private static string Text(string value) => MenuLanguage.Text(value);
    }
}
