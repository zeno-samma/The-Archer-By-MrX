using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>Presentation over the existing scene panels; no second inventory or player instance.</summary>
    public sealed class ArmoryDashboard : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler
    {
        [SerializeField] private ArmoryDashboardDatabase art;
        [SerializeField] private RectTransform page, inventory, heroPanel, content, viewport;
        [SerializeField] private List<Cell> cells = new List<Cell>();
        private readonly List<ItemSaveData> observedItems = new List<ItemSaveData>();
        private readonly List<HeroSaveData> observedHeroes = new List<HeroSaveData>();
        [SerializeField] private List<TMP_Text> statValues = new List<TMP_Text>(), bonuses = new List<TMP_Text>();
        [SerializeField] private TMP_Text capacity, modalText, modalTitle;
        [SerializeField] private Image materialIcon;
        [SerializeField] private GameObject materialDisplay;
        // [SerializeField] private TMP_Text heroName;
        // [SerializeField] private TMP_Text heroLevel;
        [SerializeField] private RectTransform modal;
        [SerializeField] private ScrollRect scroll;
        internal ScrollRect InventoryScroll => scroll;
        [SerializeField] private Button expand, details, confirm, firstHero, filterButton;
        [SerializeField] private InventoryTypeFilters inventoryTypeFilters;
        [SerializeField] private CombatPowerBadge combatPower;
        [SerializeField] private TMP_Text fullCapacity;
        [SerializeField] private TMP_Text pendingLabel;
        [SerializeField] private GameObject fullBagAction;
        [SerializeField] private List<Button> heroButtons = new List<Button>();
        [SerializeField] private List<string> heroIds = new List<string>();
        private bool wired;
        private bool listening, dirty, expansionModal;
        private int quotedCapacity, firstRow = -1;
        private float cellSize, stride;
        private int entryCount;
        private ArmoryInventoryTabs inventoryTabs;
        private bool showingRunes;
        private RuneArmoryPopup runePopup;
        private InventoryWorkshopPopup workshopPopup;
        private CharacterStatsPopup characterStats;
        private bool showCapacity, showExpand;
        private readonly List<RuneData> visibleRunes = new List<RuneData>();
        private Cell hoveredCell;
        [SerializeField, Range(1, 5)] private int columns = 5;
        [SerializeField, Min(1)] private int preferredBagRows = 4;
        public void SetColumns(int value) { value = Mathf.Clamp(value, 1, 5); if (columns == value) return; columns = value; MarkDirty(); }
        private static readonly ItemType[] FilterTypes = (ItemType[])Enum.GetValues(typeof(ItemType));
        private ItemType? equipmentFilter, runeFilter;
        private TMP_Text filterLabel;
        private readonly List<ItemSaveData> visibleItems = new List<ItemSaveData>();
        private readonly List<InventoryStack> visibleStacks = new List<InventoryStack>();
        private sealed class InventoryStack { public string key, title; public Sprite icon; public long amount; }
        private float Scale => page.rect.width / 1672f;
        private static readonly Color Ink = new Color(.12f, .23f, .56f);
        private ArmoryManager Armory => GameController.ArmoryManager;

#if UNITY_EDITOR
        public void Build(RectTransform owner, RectTransform existingHero, ArmoryDashboardDatabase configuration)
        {
            page = owner; heroPanel = existingHero; art = configuration;
            var stats = (RectTransform)page.Find("Info Panel");
            inventory = (RectTransform)page.Find("Armory Panel");
            Place(stats, .52f, .54f, .95f, .87f); Place(inventory, .52f, .15f, .95f, .52f);
            Skin(stats.GetComponent<Image>());
            var statsBackground = (RectTransform)stats.Find("Background");
            var inventoryBackground = (RectTransform)inventory.Find("Background Image");
            Place(statsBackground, 0, 0, 1, 1); Place(inventoryBackground, 0, 0, 1, 1);
            Skin(statsBackground.GetComponent<Image>()); Skin(inventoryBackground.GetComponent<Image>());
            var header = stats.Find("Text (TMP)").GetComponent<TMP_Text>();
            Style(header, 32); Place(header.rectTransform, .06f, .8f, .62f, .98f);
            var main = (RectTransform)stats.Find("Main"); Place(main, .04f, .08f, .96f, .79f);
            var oldLayout = main.GetComponent<LayoutGroup>(); if (oldLayout) oldLayout.enabled = false;
            var mainImage = main.GetComponent<Image>(); if (mainImage) mainImage.enabled = false;
            var names = new[] { "Bot", "Bot (2)", "Bot (1)", "Bot (3)" };
            var labels = new[] { "ATK", "HP", "CRIT", "SPEED" };
            for (int i = 0; i < names.Length; i++)
            {
                var card = (RectTransform)main.Find(names[i]); int x = i % 2, y = i / 2;
                Place(card, x * .51f, y == 0 ? .53f : 0, x * .51f + .49f, y == 0 ? 1 : .47f);
                Skin(card.GetComponent<Image>(), new Color(.84f, .92f, 1));
                Place((RectTransform)card.Find("Image"), .05f, .17f, .27f, .83f);
                var label = card.Find("Text (TMP) (1)").GetComponent<TMP_Text>();
                label.text = labels[i]; Style(label, 20); Place(label.rectTransform, .34f, .58f, .95f, .94f);
                var value = card.Find("Text (TMP) (2)").GetComponent<TMP_Text>();
                Style(value, 32); Place(value.rectTransform, .34f, .12f, .65f, .59f); statValues.Add(value);
                var bonus = card.Find("Text (TMP) (3)").GetComponent<TMP_Text>();
                Style(bonus, 19); bonus.color = new Color(.05f, .57f, .18f);
                Place(bonus.rectTransform, .65f, .12f, .99f, .59f); bonuses.Add(bonus);
            }
            details = Button(stats, "Details", "DETAILS  >", .7f, .83f, .95f, .97f, ShowDetails);
            var oldMask = inventory.Find("Mask"); if (oldMask) oldMask.gameObject.SetActive(false);
            var oldHeader = inventory.Find("Text (TMP) (1)"); if (oldHeader) oldHeader.gameObject.SetActive(false);
            Text(inventory, "Title", "INVENTORY", 29, .05f, .84f, .48f, .99f);
            capacity = Text(inventory, "Capacity", "", 21, .54f, .85f, .76f, .99f);
            expand = Button(inventory, "Expand Bag", "+", .78f, .85f, .87f, .98f, ShowExpansion);
            filterButton = Button(inventory, "Filter", "ALL", .88f, .85f, .98f, .98f, null);
            viewport = Rect(inventory, "Inventory Viewport", .035f, .07f, .965f, .81f);
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 60 * Scale;
            scroll.viewport = viewport;
            content = Rect(viewport, "Content", 0, 1, 1, 1); content.pivot = new Vector2(.5f, 1);
            scroll.content = content; scroll.onValueChanged.AddListener(OnScroll);
            // Retain the real preview and the four slot types supported by the database.
            heroPanel.anchorMin = heroPanel.anchorMax = new Vector2(.285f, .40f);
            heroPanel.anchoredPosition = Vector2.zero; heroPanel.sizeDelta = Vector2.zero;
            heroPanel.localScale = Vector3.one * Scale * .75f;
            foreach (var name in new[] { "Stats Background", "Damage Label", "HP Label" })
            { var child = heroPanel.Find(name); if (child) child.gameObject.SetActive(false); }
            var levelBar = heroPanel.Find("Info_Ui"); if (levelBar) levelBar.gameObject.SetActive(false);
            // heroTitle = Text(page, "Hero Name and Level", "", 25, .17f, .83f, .41f, .9f);
            var footer = Rect(page, "Hero Selector", .13f, .15f, .47f, .28f); Skin(footer.gameObject.AddComponent<Image>());
            Text(footer, "Title", "SWITCH HERO", 20, .05f, .73f, .95f, 1);
            var heroes = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory.Heroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                var hero = heroes[i]; float width = .82f / Mathf.Max(3, heroes.Count);
                var button = Button(footer, "Hero " + hero.Id, "", .09f + i * width, .07f, .09f + (i + 1) * width - .025f, .73f,
                    () => GameController.MainMenuScreenBehavior.ExpandedHeroPopup.Show(hero, Armory.GetHeroSave(hero.Id)));
                var icon = Rect(button.transform, "Portrait", .08f, .08f, .92f, .92f).gameObject.AddComponent<Image>();
                icon.sprite = hero.Icon; icon.preserveAspect = true; icon.raycastTarget = false;
                heroButtons.Add(button); heroIds.Add(hero.Id);
                if (firstHero == null) firstHero = button;
            }
            var gem = page.Find("Gem"); if (gem) gem.gameObject.SetActive(false);
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < 36; i++) cells.Add(CreateCell());
            BakeModal();
        }

#endif
        private void Wire()
        {
            if (wired) return; wired = true;
            details.onClick.AddListener(ShowDetails); expand.onClick.AddListener(ShowExpansion);
            if (inventoryTypeFilters != null)
            {
                inventoryTypeFilters.SelectionChanged += SelectInventoryFilter;
                if (inventoryTypeFilters.HasPicker)
                    filterButton.onClick.AddListener(ToggleTypes);
                else if (filterButton != null) filterButton.gameObject.SetActive(false);
            }
            else if (filterButton != null)
            {
                filterLabel = filterButton.GetComponentInChildren<TMP_Text>(true);
                filterButton.onClick.AddListener(CycleInventoryFilter);
            }
            scroll.onValueChanged.AddListener(OnScroll);
            inventoryTabs = inventory.GetComponentInChildren<ArmoryInventoryTabs>(true);
            if (inventoryTabs != null)
            {
                inventoryTabs.SelectionChanged += SelectInventoryTab;
                inventoryTabs.WorkshopRequested += OpenWorkshop;
            }
            showCapacity = capacity.gameObject.activeSelf;
            showExpand = expand.gameObject.activeSelf;
            foreach (var cell in cells)
            {
                cell.CaptureDefaultFrame();
                if (cell.lockIcon != null) cell.lockIcon.gameObject.SetActive(false);
                cell.button.onClick.AddListener(() => OpenCell(cell));
            }
            for (int i = 0; i < heroButtons.Count; i++) { var id = heroIds[i]; heroButtons[i].onClick.AddListener(() => GameController.MainMenuScreenBehavior.ExpandedHeroPopup.Show(Armory.GetAllHeroDataList().Find(h => h.Id == id), Armory.GetHeroSave(id))); }
            modal.Find("Panel/Close").GetComponent<Button>().onClick.AddListener(CloseModal);
        }
        public void Show()
        {
            Wire(); gameObject.SetActive(true);
            if (!listening)
            {
                listening = true; Armory.OnInventoryChanged += MarkDirty; Armory.OnItemEquipmentChanged += MarkDirty;
                Armory.OnSelectedHeroChanged += MarkDirty; Armory.Bag.Changed += MarkDirty;
                EquipmentRuneSockets.Changed += OnRuneSocketsChanged;
                MenuLanguage.Changed += MarkDirty;
                if (Armory.Crafting != null) Armory.Crafting.Changed += MarkDirty;
                foreach (var upgrade in GameController.UpgradesManager.GetAllUpgrades()) upgrade.onUpgradeLevelChanged += OnUpgrade;
            }
            BindSaves(); Refresh();
        }
        public void Hide()
        {
            inventoryTypeFilters?.Close();
            ClearCellHover();
            if (runePopup != null) runePopup.Close();
            if (workshopPopup != null) workshopPopup.Close();
            CloseModal();
            if (listening)
            {
                listening = false; Armory.OnInventoryChanged -= MarkDirty; Armory.OnItemEquipmentChanged -= MarkDirty;
                Armory.OnSelectedHeroChanged -= MarkDirty; Armory.Bag.Changed -= MarkDirty;
                EquipmentRuneSockets.Changed -= OnRuneSocketsChanged;
                MenuLanguage.Changed -= MarkDirty;
                if (Armory.Crafting != null) Armory.Crafting.Changed -= MarkDirty;
                foreach (var upgrade in GameController.UpgradesManager.GetAllUpgrades()) upgrade.onUpgradeLevelChanged -= OnUpgrade;
            }
            UnbindSaves(); enabled = false;
        }
        private void BindSaves()
        {
            UnbindSaves(); observedItems.AddRange(Armory.GetItemSaveList());
            foreach (var item in observedItems) item.OnItemLevelChanged += OnItemLevel;
            foreach (var hero in Armory.GetAllHeroDataList())
            { var save = Armory.GetHeroSave(hero.Id); observedHeroes.Add(save); save.OnHeroLevelChanged += OnHeroLevel; }
        }
        private void UnbindSaves()
        {
            foreach (var item in observedItems) item.OnItemLevelChanged -= OnItemLevel;
            foreach (var hero in observedHeroes) hero.OnHeroLevelChanged -= OnHeroLevel;
            observedItems.Clear(); observedHeroes.Clear();
        }
        public void MarkDirty() { if (listening) { dirty = true; enabled = true; } }
        private void OnItemLevel(ItemSaveData item, int level) => MarkDirty();
        private void OnRuneSocketsChanged(EquipmentSlot slot) => MarkDirty();
        private void OnHeroLevel(HeroSaveData hero, int level) => MarkDirty();
        private void OnUpgrade(int level) => MarkDirty();
        private void LateUpdate() { if (dirty && listening) { dirty = false; BindSaves(); Refresh(); } }
        public void Focus(bool heroes = false)
        {
            var button = heroes ? firstHero : FirstCell() ?? inventoryTabs?.SelectedButton ?? details;
            // Switching to a gamepad can request focus in the same frame as Cancel.
            if (!heroes && inventoryTypeFilters && inventoryTypeFilters.HasPicker)
            {
                if (inventoryTypeFilters.isActiveAndEnabled) button = inventoryTypeFilters.SelectedButton;
                else if (filterButton && EventSystem.current && EventSystem.current.currentSelectedGameObject == filterButton.gameObject) return;
            }
            if (button && EventSystem.current) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        private Button FirstCell() =>
            cells.Count > 0 && cells[0].button.gameObject.activeInHierarchy && cells[0].button.interactable
                ? cells[0].button : null;

        private void SelectInventoryTab(bool runes)
        {
            inventoryTypeFilters?.Close();
            if (!listening || showingRunes == runes) return;
            showingRunes = runes;
            RefreshInventoryFromTop();
        }

        private void RefreshInventoryFromTop()
        {
            ClearCellHover();
            scroll.StopMovement();
            content.anchoredPosition = Vector2.zero;
            RefreshInventory();
        }

        private void OpenWorkshop(bool runes, Button source)
        {
            inventoryTypeFilters?.Close();
            ShowWorkshop(runes, source, null);
        }

        private void ToggleTypes()
        {
            if (!listening || GameController.MainMenuScreenBehavior?.IsDockEnabled != true) return;
            ClearCellHover();
            scroll.StopMovement();
            inventoryTypeFilters.Toggle();
        }

        private void OpenRuneFusion(RuneData primary)
        {
            runePopup.Close();
            ShowWorkshop(true, inventoryTabs?.WorkshopButton, primary);
        }

        private void ShowWorkshop(bool runes, Button source, RuneData primary)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (!listening || screen == null || !screen.IsDockEnabled || screen.CurrentPage?.transform != page) return;
            if (workshopPopup == null)
            {
                var prefab = Resources.Load<GameObject>(InventoryWorkshopPopup.ResourcePath);
                if (prefab == null || !prefab.TryGetComponent(out InventoryWorkshopPopup view)) return;
                workshopPopup = Instantiate(view, page, false);
            }
            workshopPopup.Open(runes, source, primary);
        }

        private void CycleInventoryFilter()
        {
            var current = showingRunes ? runeFilter : equipmentFilter;
            int index = current.HasValue ? Array.IndexOf(FilterTypes, current.Value) + 1 : 0;
            SelectInventoryFilter(index < FilterTypes.Length ? FilterTypes[index] : null);
        }

        private void SelectInventoryFilter(ItemType? next)
        {
            if (!listening || next == (showingRunes ? runeFilter : equipmentFilter)) return;
            if (showingRunes) runeFilter = next;
            else equipmentFilter = next;
            RefreshInventoryFromTop();
        }

        private void RefreshFilterLabel()
        {
            var filter = showingRunes ? runeFilter : equipmentFilter;
            if (inventoryTypeFilters != null) inventoryTypeFilters.Render(filter, showingRunes);
            if (filterLabel != null) filterLabel.text = MenuLanguage.Text(filter?.ToString() ?? "ALL");
        }

        private void OpenCell(Cell cell)
        {
            if (cell.rune != null)
            {
                if (runePopup == null)
                {
                    var prefab = Resources.Load<GameObject>("Rune Item Popup");
                    if (prefab == null || !prefab.TryGetComponent(out RuneArmoryPopup view)) return;
                    runePopup = Instantiate(view, page, false);
                    runePopup.RefineRequested += OpenRuneFusion;
                }
                runePopup.Open(cell.rune, cell.button);
            }
            else if (cell.item != null && !cell.item.IsEquipped &&
                     GameController.MainMenuScreenBehavior?.CurrentPage is MainMenuArmoryPageBehavior armoryPage)
                armoryPage.OpenBagItem(Armory.GetItemData(cell.item.Id), cell.item, cell.button);
            else if (cell.stack != null)
                ShowStack(cell.stack);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (!listening) return;
            if (eventData.dragging)
            {
                ClearCellHover();
                return;
            }
            var hit = eventData.pointerCurrentRaycast.gameObject;
            var button = hit != null ? hit.GetComponentInParent<Button>() : null;
            if (hoveredCell?.button != button)
            {
                ClearCellHover();
                if (button != null) hoveredCell = cells.Find(cell => cell.button == button);
            }
            if (hoveredCell?.item is { IsEquipped: false })
                EquipmentTooltipSource.Show(hoveredCell.itemData, hoveredCell.item, hoveredCell.button, eventData);
        }

        public void OnPointerExit(PointerEventData eventData) => ClearCellHover();

        private void ClearCellHover()
        {
            if (hoveredCell == null) return;
            EquipmentTooltipSource.Hide(hoveredCell.button);
            hoveredCell = null;
        }

        private void Refresh()
        {
            enabled = true;
            var oldStats = heroPanel.Find("Stats Background"); if (oldStats) oldStats.gameObject.SetActive(false);
            var snapshot = ArmoryStatsSnapshot.Current(); var t = snapshot.Total; var b = snapshot.HeroOnly;
            float[] values = { t.AttackDamageStat.Value, t.MaxHPStat.Value, t.CriticalChance, t.MovementSpeedStat.Value };
            float[] basic = { b.AttackDamageStat.Value, b.MaxHPStat.Value, b.CriticalChance, b.MovementSpeedStat.Value };
            for (int i = 0; i < 4; i++)
            {
                // Attack and health read as whole numbers, the same way they do during a run.
                if (i == 0) { values[i] = StatNumber.Attack(values[i]); basic[i] = StatNumber.Attack(basic[i]); }
                else if (i == 1) { values[i] = StatNumber.Health(values[i]); basic[i] = StatNumber.Health(basic[i]); }
                string unit = i == 2 ? "%" : ""; statValues[i].text = values[i].ToString("0.##") + unit;
                bonuses[i].text = "(" + (values[i] >= basic[i] ? "+" : "") + (values[i] - basic[i]).ToString("0.##") + unit + ")";
            }
            if (combatPower != null) combatPower.Show(t);
            RefreshInventory();
            enabled = false;
        }

        private void RefreshInventory()
        {
            var save = Armory.Bag.Save;
            // A filter left over from the previous visit could hide the new loot.
            if (listening && (showingRunes ? save.HasNewRunes : save.HasNewEquipment))
            {
                if (showingRunes) runeFilter = null;
                else equipmentFilter = null;
            }
            capacity.gameObject.SetActive(showCapacity);
            expand.gameObject.SetActive(showExpand && !showingRunes);
            RefreshFilterLabel();
            visibleRunes.Clear();
            visibleItems.Clear();
            visibleStacks.Clear();

            if (showingRunes)
            {
                int owned = 0;
                var targetSlot = runeFilter?.ToEquipmentSlot();
                foreach (var rune in RuneInventory.InBag(Armory.Bag.Save))
                {
                    owned++;
                    if (!targetSlot.HasValue || EquipmentRuneSockets.IsCompatible(targetSlot.Value, rune))
                        visibleRunes.Add(rune);
                }
                // Empty cells are padding for the grid, not a limit on Rune ownership.
                entryCount = Mathf.Max(ArmorySave.DefaultBagCapacity, visibleRunes.Count);
                capacity.text = targetSlot.HasValue
                    ? MenuLanguage.Text($"{visibleRunes.Count}/{owned} types")
                    : MenuLanguage.Text(owned == 1 ? "1 type" : $"{owned} types");
                if (fullCapacity) fullCapacity.gameObject.SetActive(false);
                if (fullBagAction) fullBagAction.SetActive(false);
            }
            else
            {
                entryCount = CollectEquipment();
            }

            Canvas.ForceUpdateCanvases();
            cellSize = viewport.rect.width / columns;
            stride = inventoryTypeFilters && inventoryTypeFilters.HasPicker
                ? Mathf.Clamp(viewport.rect.height / Mathf.Max(1, preferredBagRows), cellSize * .85f, cellSize)
                : cellSize;
            if (stride <= 0) return;

            content.sizeDelta = new Vector2(0, Mathf.Ceil(entryCount / (float)columns) * stride);
            var offset = content.anchoredPosition;
            offset.y = Mathf.Clamp(offset.y, 0, Mathf.Max(0, content.sizeDelta.y - viewport.rect.height));
            content.anchoredPosition = offset;
            firstRow = -1;
            RenderCells();
            if (listening && inventory.gameObject.activeInHierarchy && save.MarkInventorySeen(showingRunes))
                GameController.SaveManager.Save(false);
        }

        private void SetEquipmentCapacity(ArmorySave save)
        {
            int amount = save.UsedSlots, limit = save.BagCapacity;
            capacity.text = $"{amount}/{limit}";
            if (!fullCapacity) return;
            bool full = amount >= limit;
            fullCapacity.text = capacity.text;
            fullCapacity.gameObject.SetActive(showCapacity && full);
            capacity.gameObject.SetActive(showCapacity && !full);
            if (fullBagAction) fullBagAction.SetActive(showCapacity && full);
            if (!pendingLabel || !showCapacity || !full) return;

            // Old saves can group several copies in an entry. Skip unavailable items
            // just as ArmoryManager.ClaimPendingEquipment does.
            long waiting = 0;
            foreach (var entry in save.PendingEquipment)
                if (entry != null && entry.amount > 0 && Armory.GetItemData(entry.id))
                    waiting += entry.amount;
            pendingLabel.text = MenuLanguage.Text(waiting == 0 ? "Bag full" : $"{waiting} pending");
        }

        private int CollectEquipment()
        {
            var bag = Armory.Bag;
            SetEquipmentCapacity(bag.Save);
            expand.interactable = bag.NextCapacity > bag.Save.BagCapacity;
            foreach (var item in Armory.GetItemSaveList())
            {
                if (item.IsEquipped) continue;
                var data = Armory.GetItemData(item.Id);
                if (data != null && (equipmentFilter == null || data.ItemType == equipmentFilter)) visibleItems.Add(item);
            }
            visibleItems.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            if (equipmentFilter == null && Armory.Crafting != null)
            {
                var warehouse = Armory.Crafting.Service.Inventory;
                foreach (var item in Armory.Crafting.Service.Recipes)
                {
                    var key = Crafting.CraftingInventorySave.FragmentKey(item.Id); long amount = warehouse.Count(key);
                    if (amount > 0) visibleStacks.Add(new InventoryStack { key = key, title = item.ItemName + " fragments", icon = item.Icon, amount = amount });
                }
                foreach (var material in Armory.Crafting.Database.materials)
                {
                    if (material == null || material.material >= Crafting.CraftingMaterial.RefinementEssence) continue;
                    var key = Crafting.CraftingInventorySave.MaterialKey(material.material); long amount = warehouse.Count(key);
                    if (amount > 0) visibleStacks.Add(new InventoryStack { key = key, title = material.title, icon = material.icon, amount = amount });
                }
                foreach (var stone in EquipmentEnhancementRules.Stones)
                {
                    var key = Crafting.CraftingInventorySave.MaterialKey(stone.Material);
                    long amount = warehouse.Count(key);
                    if (amount <= 0) continue;
                    var material = Armory.Crafting.Database.Material(stone.Material);
                    visibleStacks.Add(new InventoryStack
                    {
                        key = key,
                        title = string.Format(MenuLanguage.Text(stone.IsBound ? "Grade {0} Bound Enhancement Stone" : "Grade {0} Enhancement Stone"), stone.Grade),
                        icon = material?.icon,
                        amount = amount
                    });
                }
            }
            return visibleItems.Count + visibleStacks.Count + bag.Save.BagCapacity - bag.Save.UsedSlots;
        }
#if UNITY_EDITOR
        private Cell CreateCell()
        {
            var button = Button(content, "Equipment Slot " + cells.Count, "", 0, 0, 0, 0, null);
            var cell = new Cell { button = button };
            cell.icon = Rect(button.transform, "Item or Empty Icon", .1f, .18f, .9f, .92f).gameObject.AddComponent<Image>();
            cell.icon.preserveAspect = true; cell.icon.raycastTarget = false;
            cell.label = button.GetComponentInChildren<TMP_Text>(); Place(cell.label.rectTransform, .05f, .02f, .95f, .25f);
            return cell;
        }
#endif
        private void OnScroll(Vector2 _)
        {
            ClearCellHover();
            RenderCells();
        }
        private void OnRectTransformDimensionsChange() { if (content != null) MarkDirty(); }
        private void RenderCells()
        {
            if (stride <= 0) return;
            int row = Mathf.Max(0, Mathf.FloorToInt(content.anchoredPosition.y / stride));
            if (row == firstRow) return; firstRow = row;
            ClearCellHover();
            for (int i = 0; i < cells.Count; i++)
            {
                var cell = cells[i]; int index = row * columns + i;
                cell.button.gameObject.SetActive(index < entryCount);
                if (index >= entryCount) continue;
                var rect = (RectTransform)cell.button.transform; rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
                rect.sizeDelta = Vector2.one * (stride - 9 * Scale);
                rect.anchoredPosition = new Vector2(index % columns * cellSize + (cellSize - stride) * .5f, -(index / columns) * stride);
                cell.item = index < visibleItems.Count ? visibleItems[index] : null;
                int stackIndex = index - visibleItems.Count;
                cell.stack = stackIndex >= 0 && stackIndex < visibleStacks.Count ? visibleStacks[stackIndex] : null;
                cell.rune = index < visibleRunes.Count ? visibleRunes[index] : null;
                bool empty = cell.item == null && cell.stack == null && cell.rune == null;
                var itemData = cell.item != null ? Armory.GetItemData(cell.item.Id) : null;
                cell.itemData = itemData;
                cell.button.interactable = !empty;
                var rarity = cell.rune != null ? GetRuneFrameRarity(cell.rune.Quality)
                    : itemData?.GetItemLevel(cell.item.Level)?.ItemRarity;
                Sprite frame = rarity.HasValue ? Armory.GetItemRarityData(rarity.Value)?.NarrowBorderBackground : null;
                bool separate = cell.runeIcon != null && cell.runeLabel != null;
                bool useRune = separate && cell.rune != null;
                cell.SetFrame(frame, !empty || separate);
                if (cell.rune != null && cell.runeBadge == null)
                    cell.runeBadge = RuneEquipmentBadge.CreateFor(rect);
                if (cell.runeBadge != null) cell.runeBadge.Bind(cell.rune);
                bool showRuneCount = useRune && cell.runePlate != null && cell.runeCount != null;
                if (cell.runePlate != null) cell.runePlate.SetActive(showRuneCount);
                var image = useRune ? cell.runeIcon : cell.icon;
                var label = useRune ? cell.runeLabel : cell.label;
                if (separate)
                {
                    cell.runeIcon.gameObject.SetActive(useRune);
                    cell.runeLabel.gameObject.SetActive(useRune);
                    if (cell.runeShade) cell.runeShade.SetActive(useRune);
                    cell.icon.gameObject.SetActive(!empty && !useRune);
                    cell.label.gameObject.SetActive(!empty && !useRune);
                    if (empty) continue;
                }
                else
                {
                    // The older page uses one adjustable view for items, runes and empty cells.
                    if (cell.rune != null)
                        Place(image.rectTransform, .23f, .30f, .93f, .92f);
                    else
                        Place(image.rectTransform, empty ? 0 : .1f, empty ? 0 : .18f,
                            empty ? 1 : .9f, empty ? 1 : .92f);
                    label.gameObject.SetActive(!empty);
                    Place(label.rectTransform, .05f, .02f, .95f, cell.rune != null ? .32f : .25f);
                }
                image.sprite = empty ? art.emptySlotIcon : cell.rune?.Icon ?? itemData?.Icon ?? cell.stack?.icon;
                image.enabled = image.sprite != null;
                label.text = cell.rune?.ShortName ?? (cell.item != null
                    ? (itemData?.EquipmentSet != null ? $"+{cell.item.Level}" : $"Lv.{cell.item.Level + 1}")
                    : cell.stack != null ? "× " + cell.stack.amount.ToString("N0") : "");
                if (cell.rune != null)
                {
                    if (MenuLanguage.Code == "vi")
                    {
                        if (cell.rune.BonusType == RuneBonusType.GoldGain) label.text = "Vàng/đợt";
                        if (cell.rune.BonusType == RuneBonusType.CombatExperience) label.text = "KN trận";
                    }
                    string count = $"×{Armory.Bag.Save.AvailableRuneAmount(cell.rune.Id):N0}";
                    if (showRuneCount) cell.runeCount.text = count;
                    else label.text += "\n" + count;
                }
            }
            var firstCell = FirstCell();
            var filter = inventoryTypeFilters != null && !inventoryTypeFilters.HasPicker ? inventoryTypeFilters.SelectedButton : filterButton;
            if (inventoryTabs != null)
                inventoryTabs.Render(showingRunes, firstCell, filter, inventoryTypeFilters != null && !inventoryTypeFilters.HasPicker);
            if (inventoryTypeFilters != null)
                inventoryTypeFilters.UpdateNavigation(firstCell, inventoryTabs?.WorkshopButton ?? inventoryTabs?.SelectedButton);
        }

        internal static Sprite GetRuneFrame(RuneData rune)
        {
            if (rune == null || GetRuneFrameRarity(rune.Quality) is not ItemRarityType rarity) return null;
            return GameController.ArmoryManager?.GetItemRarityData(rarity)?.NarrowBorderBackground;
        }

        private static ItemRarityType? GetRuneFrameRarity(RuneQuality quality) => quality switch
        {
            RuneQuality.Standard => ItemRarityType.Common,
            RuneQuality.Good => ItemRarityType.Uncommon,
            RuneQuality.Rare => ItemRarityType.Rare,
            RuneQuality.Mystic => ItemRarityType.Mystic,
            RuneQuality.Legendary => ItemRarityType.Legendary,
            RuneQuality.Mythic => ItemRarityType.Mythic,
            _ => null
        };

        private void ShowStack(InventoryStack stack)
        {
            CreateModal(stack.title); expansionModal = false;
            if (materialIcon != null && materialDisplay != null && stack.icon != null)
            {
                materialIcon.sprite = stack.icon;
                materialDisplay.SetActive(true);
            }
            modalText.text = "Owned: " + Armory.Crafting.Service.Inventory.Count(stack.key).ToString("N0");
        }
#if UNITY_EDITOR
        private void BakeModal()
        {
            modal = Rect(page, "Armory Modal", 0, 0, 1, 1); var shade = modal.gameObject.AddComponent<Image>(); shade.color = new Color(.02f, .06f, .18f, .72f);
            var panel = Rect(modal, "Panel", .25f, .18f, .75f, .86f); Skin(panel.gameObject.AddComponent<Image>());
            modalTitle = Text(panel, "Title", "PLAYER STATS", 30, .05f, .85f, .85f, .99f);
            Button(panel, "Close", "X", .88f, .87f, .98f, .98f, null);
            var view = Rect(panel, "Scroll View", .06f, .2f, .94f, .83f); view.gameObject.AddComponent<RectMask2D>();
            var scroller = view.gameObject.AddComponent<ScrollRect>(); scroller.horizontal = false; scroller.viewport = view; scroller.scrollSensitivity = 60 * Scale;
            var body = Rect(view, "Body", 0, 1, 1, 1); body.pivot = new Vector2(.5f, 1); scroller.content = body;
            modalText = Text(body, "Description", "All player stats", 21, 0, 0, 1, 1); modalText.alignment = TextAlignmentOptions.TopLeft;
            modalText.enableAutoSizing = false; modalText.textWrappingMode = TextWrappingModes.Normal;
            var fitter = body.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = body.gameObject.AddComponent<VerticalLayoutGroup>(); layout.childControlHeight = true; layout.childControlWidth = true; layout.childForceExpandHeight = false;
            confirm = Button(panel, "Confirm", "OK", .25f, .04f, .75f, .17f, null);
            modal.gameObject.SetActive(false);
        }
#endif
        private void CreateModal(string title)
        {
            CloseModal(); GameController.MainMenuScreenBehavior.DisableDock();
            if (materialDisplay != null) materialDisplay.SetActive(false);
            modal.gameObject.SetActive(true); modal.SetAsLastSibling(); modalTitle.text = title;
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnCancel;
            confirm.onClick.RemoveAllListeners(); confirm.onClick.AddListener(CloseModal);
            confirm.interactable = true; confirm.GetComponentInChildren<TMP_Text>().text = "OK";
            var close = modal.Find("Panel/Close").GetComponent<Button>();
            close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = confirm };
            confirm.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = close };
            modal.Find("Panel/Scroll View").GetComponent<ScrollRect>().verticalNormalizedPosition = 1;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(confirm.gameObject);
        }
        private void ShowDetails()
        {
            if (GameController.MainMenuScreenBehavior?.IsDockEnabled != true) return;
            if (characterStats == null)
            {
                var prefab = Resources.Load<CharacterStatsPopup>(CharacterStatsPopup.ResourcePath);
                if (prefab == null) return;
                characterStats = Instantiate(prefab, transform, false);
            }
            characterStats.Open(details);
        }
        private void ShowExpansion()
        {
            CreateModal("EXPAND EQUIPMENT BAG"); expansionModal = true; quotedCapacity = Armory.Bag.Save.BagCapacity;
            UpdateExpansion();
            confirm.onClick.RemoveAllListeners(); confirm.onClick.AddListener(() =>
            {
                var result = Armory.Bag.TryExpand(quotedCapacity);
                if (result == BagExpansionResult.Success) { CloseModal(); MarkDirty(); }
                else { quotedCapacity = Armory.Bag.Save.BagCapacity; UpdateExpansion(); }
            });
            GameController.CurrenciesManager.GetCurrency(art.expansionPrice.CurrencyId, false).OnAmountChanged += OnMoney;
        }
        private void OnMoney(CurrencySave wallet) { if (expansionModal) UpdateExpansion(); }
        private void UpdateExpansion()
        {
            var bag = Armory.Bag;
            modalText.text = "Capacity: " + bag.Save.BagCapacity + "  >  " + bag.NextCapacity + "\n\nCost: " + art.expansionPrice.Amount + " " + art.expansionPrice.CurrencyId + "\n\nBag slots are reserved for stored equipment. Equipped gear, materials and fragments are tracked separately.\n\n" + (bag.GetState() == BagExpansionResult.InsufficientFunds ? "Not enough gold." : "Stored overflow rewards are delivered after expansion.");
            confirm.GetComponentInChildren<TMP_Text>().text = "EXPAND"; confirm.interactable = bag.GetState() == BagExpansionResult.Ready;
        }
        public void CloseModal()
        {
            if (characterStats != null) characterStats.Close();
            if (!modal || !modal.gameObject.activeSelf) return;
            GameController.InputManager.InputAsset.UI.Cancel.performed -= OnCancel;
            if (expansionModal) GameController.CurrenciesManager.GetCurrency(art.expansionPrice.CurrencyId, false).OnAmountChanged -= OnMoney;
            expansionModal = false; modal.gameObject.SetActive(false);
            GameController.MainMenuScreenBehavior.EnableDock(); Focus();
        }
        private void OnCancel(UnityEngine.InputSystem.InputAction.CallbackContext context) => CloseModal();
        private void OnDestroy()
        {
            if (runePopup != null) runePopup.RefineRequested -= OpenRuneFusion;
            if (inventoryTypeFilters != null)
            {
                inventoryTypeFilters.SelectionChanged -= SelectInventoryFilter;
                if (filterButton && inventoryTypeFilters.HasPicker) filterButton.onClick.RemoveListener(ToggleTypes);
            }
            if (inventoryTabs != null)
            {
                inventoryTabs.SelectionChanged -= SelectInventoryTab;
                inventoryTabs.WorkshopRequested -= OpenWorkshop;
            }
            if (listening) Hide();
        }
        [Serializable]
        private sealed class Cell
        {
            public Button button;
            public Image icon, lockIcon, runeIcon;
            public TMP_Text runeLabel, runeCount;
            public GameObject runePlate, runeShade;
            public TMP_Text label;
            [NonSerialized] public ItemSaveData item;
            [NonSerialized] public ItemData itemData;
            [NonSerialized] public InventoryStack stack;
            [NonSerialized] public RuneData rune;
            [NonSerialized] public RuneEquipmentBadge runeBadge;

            private Sprite defaultFrame;
            private Material defaultMaterial;
            private Image.Type defaultFrameType;

            public void CaptureDefaultFrame()
            {
                var frame = button.image;
                defaultFrame = frame.sprite;
                defaultMaterial = frame.material;
                defaultFrameType = frame.type;
            }

            public void SetFrame(Sprite rarityFrame, bool occupied)
            {
                var frame = button.image;
                bool hasRarity = rarityFrame != null;
                frame.sprite = hasRarity ? rarityFrame : defaultFrame;
                frame.material = hasRarity ? null : defaultMaterial;
                frame.type = hasRarity ? Image.Type.Simple : defaultFrameType;
                frame.enabled = occupied;
            }
        }
#if UNITY_EDITOR
        private void Skin(Image image, Color? tint = null)
        { image.sprite = art.slotSprite; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 1.5f; image.material = art.slotMaterial; image.color = tint ?? new Color(.9f, .96f, 1); image.raycastTarget = false; }
        private TMP_Text Text(Transform parent, string name, string text, float size, float x, float y, float right, float top)
        { var label = Rect(parent, name, x, y, right, top).gameObject.AddComponent<TextMeshProUGUI>(); Style(label, size); label.text = text; return label; }
        private void Style(TMP_Text label, float size)
        { label.font = art.font; label.fontSize = size * Scale; label.enableAutoSizing = true; label.fontSizeMax = size * Scale; label.fontSizeMin = size * Scale * .65f; label.color = Ink; label.alignment = TextAlignmentOptions.MidlineLeft; label.raycastTarget = false; }
        private Button Button(Transform parent, string name, string text, float x, float y, float right, float top, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(parent, name, x, y, right, top); var image = rect.gameObject.AddComponent<Image>(); Skin(image); image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var label = Text(rect, "Label", text, 22, .05f, .05f, .95f, .95f); label.alignment = TextAlignmentOptions.Center;
            if (action != null) button.onClick.AddListener(action); return button;
        }
        private static RectTransform Rect(Transform parent, string name, float x, float y, float right, float top)
        { var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); Place(rect, x, y, right, top); return rect; }
#endif
        private static void Place(RectTransform rect, float x, float y, float right, float top)
        { rect.anchorMin = new Vector2(x, y); rect.anchorMax = new Vector2(right, top); rect.offsetMin = rect.offsetMax = Vector2.zero; rect.localScale = Vector3.one; }
    }
}
