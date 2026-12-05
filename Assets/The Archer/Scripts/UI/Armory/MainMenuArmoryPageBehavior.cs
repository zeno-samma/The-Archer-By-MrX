using MrX.Armory;
using MrX.Easing;
using MrX.Input;
using MrX.UI.Armory;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public class MainMenuArmoryPageBehavior : MainMenuPageBehavior
    {
        [Space]
        [SerializeField] protected ArmoryHeroPanel heroPanel;
        [SerializeField] protected ArmoryTabsPanel tabsPanel;
        [SerializeField] protected ItemsGridBehavior itemsGrid;
        [SerializeField] protected HeroesGridBehavior heroesGrid;
        [SerializeField] protected RectTransform armoryPanelRect;

        [Space]
        [SerializeField] protected ArmoryTabBehavior itemsTab;
        [SerializeField] protected ArmoryTabBehavior heroesTab;
        [SerializeField] private ArmoryDashboard dashboard;
        private WuxingGearControl wuxingGear;
        private EquippedItemDetailsPopup equippedDetails;
        private EquipmentEnhancementPopup equipmentEnhancement;
        private EquipmentComparisonPopup equipmentComparison;
        private EquipmentTooltip equipmentTooltip;

        internal void OpenEquipmentSlot(EquipmentSlot slot, int socketIndex, Button source)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (screen == null || screen.CurrentPage != this || !screen.IsDockEnabled) return;
            var armory = GameController.ArmoryManager;
            if (socketIndex < 0 && armory != null && armory.GetEquippedItemSave(slot) is ItemSaveData saved &&
                GetEquipmentTooltip() is EquipmentTooltip tooltip &&
                tooltip.OpenEquipped(armory.GetEquippedItemData(slot), saved, source,
                    () => OpenEquipmentEnhancement(slot, source))) return;
            OpenEquippedDetails(slot, socketIndex, source);
        }

        private void OpenEquipmentEnhancement(EquipmentSlot slot, Button source)
        {
            var armory = GameController.ArmoryManager;
            OpenEquipmentEnhancement(armory?.GetEquippedItemData(slot), armory?.GetEquippedItemSave(slot), source);
        }

        internal void OpenEquipmentEnhancement(ItemData item, ItemSaveData owned, Button source)
        {
            if (item == null || owned == null) return;
            if (equipmentEnhancement == null)
            {
                var prefab = Resources.Load<GameObject>(EquipmentEnhancementPopup.ResourcePath);
                if (prefab == null || !prefab.TryGetComponent(out EquipmentEnhancementPopup view)) return;
                equipmentEnhancement = Instantiate(view, transform, false);
            }
            equipmentEnhancement.Open(item, owned, source);
        }

        private void OpenEquippedDetails(EquipmentSlot slot, int socketIndex, Button source)
        {
            if (equipmentTooltip != null) equipmentTooltip.Close();
            if (equippedDetails == null)
            {
                var prefab = Resources.Load<GameObject>(EquippedItemDetailsPopup.ResourcePath);
                if (prefab == null || !prefab.TryGetComponent(out EquippedItemDetailsPopup view)) return;
                equippedDetails = Instantiate(view, transform, false);
            }

            equippedDetails.Open(slot, source, socketIndex, () => OpenEquipmentEnhancement(slot, source));
        }

        internal void OpenBagItem(ItemData item, ItemSaveData saved, Button source)
        {
            var screen = GameController.MainMenuScreenBehavior;
            var armory = GameController.ArmoryManager;
            if (screen == null || screen.CurrentPage != this || !screen.IsDockEnabled ||
                armory == null || item == null || saved == null || saved.Id != item.Id ||
                saved.IsEquipped || !armory.GetItemSaveList().Contains(saved) ||
                armory.GetResolvedItemLevel(item, saved.Level) == null) return;

            if (armory.GetEquippedItemSave(item.RuneTargetSlot) != null)
            {
                OpenComparison(item, saved, source);
                return;
            }

            GetEquipmentTooltip()?.OpenForEquip(item, saved, source, () => OpenBagItem(item, saved, source));
        }

        private void OpenComparison(ItemData item, ItemSaveData saved, Button source)
        {
            if (equipmentTooltip != null) equipmentTooltip.Close();
            if (equipmentComparison == null)
            {
                var prefab = Resources.Load<GameObject>(EquipmentComparisonPopup.ResourcePath);
                if (prefab == null || !prefab.TryGetComponent(out EquipmentComparisonPopup view)) return;
                equipmentComparison = Instantiate(view, transform, false);
            }

            equipmentComparison.Open(item, saved, source, () => OpenBagItem(item, saved, source));
        }

        internal void ShowEquipmentHover(ItemData item, ItemSaveData saved, Button source, Vector2 pointer, Camera eventCamera)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (screen == null || screen.CurrentPage != this || !screen.IsDockEnabled) return;
            GetEquipmentTooltip()?.ShowHover(item, saved, source, pointer, eventCamera);
        }

        internal void HideEquipmentHover(Button source)
        {
            if (equipmentTooltip != null) equipmentTooltip.HideHover(source);
        }

        private EquipmentTooltip GetEquipmentTooltip()
        {
            if (equipmentTooltip != null) return equipmentTooltip;
            var root = Resources.Load<GameObject>(EquipmentTooltip.ResourcePath);
            if (root == null || !root.TryGetComponent(out EquipmentTooltip prefab)) return null;
            equipmentTooltip = Instantiate(prefab, transform, false);
            return equipmentTooltip;
        }

        protected override void Start()
        {
            base.Start();

            tabsPanel.onHeroesTabSelected += OnHeroesTabSelected;
            tabsPanel.onItemsTabSelected += OnItemsTabSelected;

            GameController.MainMenuScreenBehavior.ExpandedHeroPopup.OnPopupHidden += OnHeroPopupHidden;

            GameController.ArmoryManager.OnItemEquipmentChanged += RecalculateSelection;
        }

        protected virtual void OnItemsTabSelected()
        {
            itemsGrid.SpawnLeft();
            itemsGrid.MoveCenter();

            heroesGrid.MoveRight();

            itemsGrid.Init();

            ResetSelection();
            heroPanel.ShowSlots();
        }

        protected virtual void OnHeroesTabSelected()
        {
            itemsGrid.MoveLeft();

            heroesGrid.SpawnRight();
            heroesGrid.MoveCenter();

            heroesGrid.Init();

            ResetSelection();
            heroPanel.HideSlots();
        }

        public virtual void OpenHeroesTab()
        {
            if (dashboard != null) { dashboard.Focus(true); return; }
            heroesGrid.gameObject.SetActive(true);
            tabsPanel.SelectHeroesTab();
        }

        public override void MoveCenter()//Sau khi click vào nút Armory thì sẽ thực hiện MoveCenter để hiển thị Armory
        {
            // Debug.Log("Click Armory");
            base.MoveCenter();
            if (wuxingGear == null && transform.Find("Stats Panel") is RectTransform stats)
            {
                var prefab = Resources.Load<GameObject>("Wuxing Gear Control");
                if (prefab != null && prefab.TryGetComponent(out WuxingGearControl view))
                    wuxingGear = Instantiate(view, stats, false);
            }
            if (wuxingGear != null) wuxingGear.Bind((RectTransform)transform);

            if (dashboard != null)
            {
                tabsPanel.gameObject.SetActive(false);
                itemsGrid.gameObject.SetActive(false); heroesGrid.gameObject.SetActive(false);
                heroPanel.Init(); heroPanel.ShowSlots(); dashboard.Show();
                return;
            }

            itemsTab.Init(true);
            heroesTab.Init(false);

            heroPanel.Init();
            itemsGrid.Init();
            heroesGrid.Init();

            itemsGrid.SpawnCenter();

            itemsGrid.gameObject.SetActive(true);
            heroesGrid.gameObject.SetActive(false);
            tabsPanel.Init();
            
            RecalculateSelection();//thực hiện tính toán lại các lựa chọn để đảm bảo rằng các nút điều hướng được thiết lập đúng cách.

            
        }

        protected virtual void RecalculateSelection()
        {
            if (dashboard != null) { dashboard.MarkDirty(); return; }
            EasingManager.DoNextFrame(() =>
            {
                var firstItem = itemsGrid.GetFirstItemSelectable();
                var lastEquipment = heroPanel.GetLowestSelectable();
                if (wuxingGear != null)
                    wuxingGear.LinkNavigation(lastEquipment, firstItem);

                heroPanel.CalculateNavigation(wuxingGear != null ? wuxingGear.Selectable : firstItem);
                itemsGrid.CalculateNavigation(wuxingGear != null ? wuxingGear.Selectable : lastEquipment);
                heroesGrid.CalculateNavigation(null);
            });
        }

        protected virtual void OnInputChanged(InputType prevInput, InputType newInput)
        {
            if (newInput == InputType.Gamepad)
            {
                ResetSelection();
            }
        }

        protected virtual void OnHeroPopupHidden()
        {
            if (dashboard != null) { dashboard.MarkDirty(); dashboard.Focus(true); return; }
            ResetSelection();
            heroesGrid.Init();
        }

        protected virtual void ResetSelection()
        {
            if (GameController.MainMenuScreenBehavior?.IsDockEnabled != true) return;
            if (dashboard != null) { dashboard.MarkDirty(); dashboard.Focus(); return; }
            var firstSelectable = itemsTab.IsSelected ? itemsGrid.GetFirstItemSelectable() : heroesGrid.GetFirstItemSelectable();

            if (firstSelectable != null)
            {
                EventSystem.current.SetSelectedGameObject(firstSelectable.gameObject);
            }
            else
            {
                var selectable = heroPanel.GetLowestSelectable();

                EventSystem.current.SetSelectedGameObject(selectable?.gameObject);
            }
        }

        public override void OnMoveFinished()///Sau khi kết thúc clear toàn bộ thông tin liên quan đến heropanel
        {
            // Debug.Log("Armory OnMoveFinished");
            base.OnMoveFinished();

            heroPanel.Clear();
            if (dashboard != null) { dashboard.Hide(); return; }
            itemsGrid.Clear();
            heroesGrid.Clear();
            tabsPanel.Clear();
        }
        protected override void OnMoveCenterFinished()
        {
            base.OnMoveCenterFinished();

            ResetSelection();

            GameController.InputManager.onInputChanged += OnInputChanged;
        }

        public override void MoveLeft()
        {
            CloseEquipmentPopups();
            if (wuxingGear != null) wuxingGear.Close();
            if (dashboard != null) dashboard.Hide();
            base.MoveLeft();

            GameController.InputManager.onInputChanged -= OnInputChanged;
        }

        public override void MoveRight()
        {
            CloseEquipmentPopups();
            if (wuxingGear != null) wuxingGear.Close();
            if (dashboard != null) dashboard.Hide();
            base.MoveRight();

            GameController.InputManager.onInputChanged -= OnInputChanged;
        }

        protected virtual void OnDestroy()
        {
            tabsPanel.onHeroesTabSelected -= OnHeroesTabSelected;
            tabsPanel.onItemsTabSelected -= OnItemsTabSelected;
            if (GameController.MainMenuScreenBehavior != null)
            {
                GameController.MainMenuScreenBehavior.ExpandedHeroPopup.OnPopupHidden -= OnHeroPopupHidden;
            }
            if (GameController.ArmoryManager != null) GameController.ArmoryManager.OnItemEquipmentChanged -= RecalculateSelection;
            if (GameController.InputManager != null) GameController.InputManager.onInputChanged -= OnInputChanged;
        }

        private void CloseEquipmentPopups()
        {
            if (equipmentTooltip != null) equipmentTooltip.Close();
            if (equippedDetails != null) equippedDetails.Close();
            if (equipmentComparison != null) equipmentComparison.Close();
        }
    }
}
