using MrX.Armory;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI.Armory
{
    public class ItemCardBehavior : ArmoryCardBehavior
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
            base.Clear();

            if (SaveData != null)
            {
                SaveData.OnItemLevelChanged -= OnItemLevelChanged;
            }
        }

        protected override void OnButtonClicked()
        {
            if (ItemData == null || SaveData == null) return;

            var screen = GameController.MainMenuScreenBehavior;
            if (screen == null) return;
            if (screen.CurrentPage is MainMenuArmoryPageBehavior armoryPage)
            {
                if (SaveData.IsEquipped)
                    armoryPage.OpenEquipmentSlot(ItemData.RuneTargetSlot, -1, button);
                else
                    armoryPage.OpenBagItem(ItemData, SaveData, button);
                return;
            }

            screen.ExpandedItemPopup.Show(ItemData, SaveData);
        }

        [System.Serializable]
        protected class ItemTypeData
        {
            public ItemType itemType;
            public Sprite iconSprite;
        }
    }
}
