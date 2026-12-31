using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Armory Database", menuName = "MrX Studio/Armory/Armory Database")]
    public class ArmoryDatabase : ScriptableObject
    {
        [InspectorName("Tất cả trang bị")]
        [SerializeField] protected List<ItemData> items;
        [InspectorName("Tất cả hero"), Tooltip("Thứ tự này cũng là thứ tự lướt ở trang Anh hùng.")]
        [SerializeField] protected List<HeroData> heroes;
        [InspectorName("Màu và khung theo độ hiếm")]
        [SerializeField] protected List<ItemRarityData> itemRarities;
        [InspectorName("Biểu tượng loại trang bị")]
        [SerializeField] protected List<ItemTypeData> itemTypes;
        [InspectorName("Hoạt ảnh theo cặp hero và vũ khí"), Tooltip("Cặp nào thiếu ở đây thì hero không dùng được vũ khí đó.")]
        [SerializeField] protected WeaponAnimationSetDataList weaponAnimationSetData;

        public int ItemsCount => items.Count;
        public List<ItemData> Items => items;

        public int HeroesCount => heroes.Count;
        public List<HeroData> Heroes => heroes;

        public int ItemRaritiesCount => itemRarities.Count;
        public List<ItemRarityData> ItemRarities => itemRarities;

        public int ItemTypesCount => itemTypes.Count;
        public List<ItemTypeData> ItemTypes => itemTypes;

        public virtual List<ItemData> GetItems(ItemType itemType)
        {
            return items.Where(item => item.ItemType == itemType).ToList();
        }

        public virtual ItemData GetItem(string id)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if(items[i].Id == id) return items[i];  
            }

            return null;
        }

        public virtual HeroData GetHero(string id)
        {
            return heroes.FirstOrDefault(hero => hero.Id == id);
        }

        public virtual HeroData GetDefaultHero()
        {
            var defaultHero = heroes.FirstOrDefault(hero => hero.IsDefaultHero);

            if(defaultHero != null) return defaultHero;

            defaultHero = heroes.FirstOrDefault(hero => hero.IsUnlockedByDefault);

            if(defaultHero != null) return defaultHero;

            Debug.LogError("No default hero found in the database.");
            return heroes[0];
        }

        public virtual WeaponAnimationsSet GetWeaponAnimationsSet(string heroId, string weaponId)
        {
            var set = weaponAnimationSetData.Sets.FirstOrDefault(s => s.WeaponId == weaponId && s.HeroId == heroId);
            
            if (set == null)
            {
                Debug.LogError($"No weapon animation set found for hero '{heroId}' and weapon '{weaponId}'.");
                return null;
            }

            return set.AnimationsSet;
        }

        internal bool HasWeaponAnimations(string heroId, string weaponId) => weaponAnimationSetData?.Sets != null &&
            weaponAnimationSetData.Sets.Any(set => set != null && set.HeroId == heroId &&
                set.WeaponId == weaponId && set.AnimationsSet != null);

        public virtual ItemRarityData GetItemRarityData(ItemRarityType rarityType)
        {
            return itemRarities.FirstOrDefault(rarity => rarity.RarityType == rarityType);
        }

        public virtual ItemTypeData GetItemTypeData(ItemType itemType)
        {
            return itemTypes.FirstOrDefault(type => type.ItemType == itemType);
        }

        protected virtual void OnValidate()
        {
            for(int i = 0; i < items.Count - 1; i++)
            {
                if (items[i] == null) continue;
                for(int j = i + 1; j < items.Count; j++)
                {
                    if (items[j] == null) continue;
                    if (items[i].Id == items[j].Id)
                    {
                        items[j].RecalculateId();
                    }
                }
            }

            for(int i = 0; i < heroes.Count - 1; i++)
            {
                if (heroes[i] == null) continue;
                for(int j = i + 1; j < heroes.Count; j++)
                {
                    if (heroes[j] == null) continue;
                    if (heroes[i].Id == heroes[j].Id)
                    {
                        heroes[j].RecalculateId();
                    }
                }
            }

            weaponAnimationSetData.Validate(this);
        }

#if UNITY_EDITOR
        public virtual void AddClonedHero(HeroData newHero, HeroData originalHero)
        {
            heroes.Add(newHero);
            weaponAnimationSetData.AddClonedHero(newHero, originalHero);
        }
#endif
    }

    [System.Serializable]
    public class ItemRarityData
    {
        [InspectorName("Độ hiếm")]
        [SerializeField] protected ItemRarityType rarityType;

        [InspectorName("Màu chính")]
        [Space]
        [SerializeField] protected Color mainColor;
        [InspectorName("Màu phụ")]
        [SerializeField] protected Color secondaryColor;

        [InspectorName("Khung nền rộng")]
        [Space]
        [SerializeField] protected Sprite wideBorderBackground;
        [InspectorName("Khung nền hẹp")]
        [SerializeField] protected Sprite narrowBorderBackground;

        public ItemRarityType RarityType => rarityType;

        public Color MainColor => mainColor;
        public Color SecondaryColor => secondaryColor;

        public Sprite WideBorderBackground => wideBorderBackground;
        public Sprite NarrowBorderBackground => narrowBorderBackground;
    }

    [System.Serializable]
    public class ItemTypeData
    {
        [InspectorName("Loại trang bị")]
        [SerializeField] protected ItemType itemType;
        [InspectorName("Biểu tượng")]
        [SerializeField] protected Sprite itemTypeIcon;

        public ItemType ItemType => itemType;
        public Sprite ItemTypeIcon => itemTypeIcon;
    }
}
