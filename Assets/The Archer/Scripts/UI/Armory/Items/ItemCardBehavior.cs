using MrX.Armory;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI.Armory
{
    public class ItemCardBehavior : ArmoryCardBehavior, IPointerEnterHandler, IPointerExitHandler
    {
        [Space]
        [SerializeField] protected Image itemTypeImage;
        [SerializeField] protected Image itemTypeBackgroundImage;

        [Space]
        [SerializeField] protected List<ItemTypeData> itemTypeDataList;
        [SerializeField] private bool useCompactLevelLabel;

        public ItemSaveData SaveData { get; protected set; }
        public ItemData ItemData { get; protected set; }
        public ItemLevel ItemLevel { get; protected set; }

        public RectTransform RectTransform { get; protected set; }

        protected override void Awake()
        {
            base.Awake();

            RectTransform = GetComponent<RectTransform>();
        }
        private void OnDestroy()
        {
            if (SaveData != null)
            {
                SaveData.OnItemLevelChanged -= OnItemLevelChanged;
            }
        }
        public virtual void SetData(ItemData data, ItemSaveData saveData)
        {
            if (data != ItemData || saveData != SaveData) EquipmentTooltipSource.Hide(button);
            if (SaveData != null)
            {
                SaveData.OnItemLevelChanged -= OnItemLevelChanged;
            }
            ItemData = data;
            SaveData = saveData;

            iconImage.sprite = data.Icon;

            ItemLevel = data.GetItemLevel(saveData.Level);

            BindLevel(saveData.Level);

            InitRarityVisuals(ItemLevel.ItemRarity);

            itemTypeImage.sprite = GetItemTypeSprite(data.ItemType);

            SaveData.OnItemLevelChanged += OnItemLevelChanged;
        }

        protected virtual void OnItemLevelChanged(ItemSaveData saveData, int level)
        {
            ItemLevel = ItemData.GetItemLevel(level);
            BindLevel(level);
            InitRarityVisuals(ItemLevel.ItemRarity);
        }

        private void BindLevel(int level)
        {
            if (ItemData.EquipmentSet != null)
            {
                levelText.text = $"+{level}";
                return;
            }
            int displayLevel = level + 1;
            levelText.text = useCompactLevelLabel ? $"Lv.{displayLevel}" : displayLevel.ToString();
        }

        protected override void InitRarityVisuals(ItemRarityType rarityType)
        {
            base.InitRarityVisuals(rarityType);

            itemTypeBackgroundImage.color = rarityBackgroundImage.color;
        }

        protected virtual Sprite GetItemTypeSprite(ItemType itemType)
        {
            for (int i = 0; i < itemTypeDataList.Count; i++)
            {
                if (itemTypeDataList[i].itemType == itemType)
                {
                    return itemTypeDataList[i].iconSprite;
                }
            }
            return GameController.ArmoryManager?.GetItemTypeData(itemType)?.ItemTypeIcon;
        }

        public override void Clear()
        {
            EquipmentTooltipSource.Hide(button);
            base.Clear();

            if (SaveData != null)
            {
                SaveData.OnItemLevelChanged -= OnItemLevelChanged;
            }
        }

        public void OnPointerEnter(PointerEventData args) => EquipmentTooltipSource.Show(ItemData, SaveData, button, args);
        public void OnPointerExit(PointerEventData args) => EquipmentTooltipSource.Hide(button);
        private void OnDisable() => EquipmentTooltipSource.Hide(button);

        protected override void OnButtonClicked()
        {
            if (ItemData == null || SaveData == null) return;

            if (GameController.MainMenuScreenBehavior?.CurrentPage is not MainMenuArmoryPageBehavior armoryPage) return;
            if (SaveData.IsEquipped)
                armoryPage.OpenEquipmentSlot(ItemData.RuneTargetSlot, -1, button);
            else
                armoryPage.OpenBagItem(ItemData, SaveData, button);
        }

        [System.Serializable]
        protected class ItemTypeData
        {
            [InspectorName("Loại trang bị")]
            public ItemType itemType;
            public Sprite iconSprite;
        }
    }
}
