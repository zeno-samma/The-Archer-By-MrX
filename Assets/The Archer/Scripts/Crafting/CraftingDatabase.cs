using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Crafting
{
    public enum CraftingMaterial
    {
        Iron = 0, Crystal = 1, Scroll = 2, Leather = 3, Wood = 4,
        [InspectorName("Đá cường hoá cấp 1 (RefinementEssence)")] RefinementEssence = 5,
        EnhancementStone2 = 6, EnhancementStone3, EnhancementStone4, EnhancementStone5, EnhancementStone6,
        EnhancementStone7, EnhancementStone8, EnhancementStone9, EnhancementStone10, EnhancementStone11, EnhancementStone12,
        BoundEnhancementStone1 = 17, BoundEnhancementStone2, BoundEnhancementStone3, BoundEnhancementStone4,
        BoundEnhancementStone5, BoundEnhancementStone6, BoundEnhancementStone7, BoundEnhancementStone8,
        BoundEnhancementStone9, BoundEnhancementStone10, BoundEnhancementStone11, BoundEnhancementStone12
    }
    public enum CraftingLootSource { Enemy = 0, Boss = 1, Chest = 2 }
    public enum CraftResult { Ready, Success, AlreadyOwned, MissingFragments, MissingMaterials, InvalidRecipe, Busy, InventoryFull }
    [Serializable] public class MaterialCost { public CraftingMaterial material; [Min(1)] public int amount = 1; }
    [Serializable] public class CraftingRecipe
    {
        public bool enabled;
        [Min(0)] public int requiredFragments = 30;
        public List<MaterialCost> materials = new List<MaterialCost>
        {
            new MaterialCost { material = CraftingMaterial.Iron, amount = 10 },
            new MaterialCost { material = CraftingMaterial.Wood, amount = 5 },
            new MaterialCost { material = CraftingMaterial.Leather, amount = 2 }
        };
        public int Cost(CraftingMaterial type)
        { if (materials != null) foreach (var cost in materials) if (cost != null && cost.material == type) return cost.amount; return 0; }
        public bool IsValid()
        {
            if (!enabled || requiredFragments < 0 || materials == null || materials.Count < 1) return false;
            var seen = new HashSet<CraftingMaterial>();
            foreach (var cost in materials)
            {
                if (cost == null || cost.amount < 1 || !Enum.IsDefined(typeof(CraftingMaterial), cost.material) || !seen.Add(cost.material)) return false;
            }
            return true;
        }
    }
    [Serializable] public class CraftingMaterialData { public CraftingMaterial material; public string title; public Sprite icon; }
    [Serializable] public class CraftingLootSettings
    {
        [Range(0, 100)] public float chance = 12;
        [Range(0, 1)] public float fragmentProbability = .5f;
        [Min(1)] public int minimumAmount = 1;
        [Min(1)] public int maximumAmount = 1;
    }
    public struct CraftingLoot
    { public bool isFragment; public string itemId; public CraftingMaterial material; public int amount; }

    [CreateAssetMenu(menuName = "MrX Studio/Crafting/Database", fileName = "Crafting Database")]
    public class CraftingDatabase : ScriptableObject
    {
        public const string ResourcePath = "Crafting Database";
        public GameObject dropPrefab;
        public GameObject bossChestPrefab;
        public Rewards.BossChestRewards defaultBossRewards;
        [Min(0)] public int initialPoolSize = 12;
        [HideInInspector] public CraftingLootSettings enemy = new CraftingLootSettings { chance = 0 };
        [HideInInspector] public CraftingLootSettings boss = new CraftingLootSettings { chance = 0 };
        [HideInInspector] public CraftingLootSettings chest = new CraftingLootSettings { chance = 0 };
        public List<CraftingMaterialData> materials = new List<CraftingMaterialData>
        {
            new CraftingMaterialData { material = CraftingMaterial.Iron, title = "Iron" },
            new CraftingMaterialData { material = CraftingMaterial.Wood, title = "Wood" },
            new CraftingMaterialData { material = CraftingMaterial.Leather, title = "Leather" }
        };
        [Tooltip("Icons for grades 2 through 12. Both binding states use the same art for a grade.")]
        [SerializeField] private Sprite[] higherGradeStoneIcons = new Sprite[11];
        [SerializeField] private CraftingMaterialData refinementEssence = new CraftingMaterialData
        {
            material = CraftingMaterial.RefinementEssence,
            title = "Enhancement Stone"
        };

        public CraftingLootSettings Settings(CraftingLootSource source) => source == CraftingLootSource.Boss ? boss : source == CraftingLootSource.Chest ? chest : enemy;
        public CraftingMaterialData Material(CraftingMaterial type)
        {
            if (type == CraftingMaterial.RefinementEssence) return refinementEssence;
            foreach (var data in materials)
                if (data != null && data.material == type) return data;
            int index = (int)type - (int)CraftingMaterial.RefinementEssence;
            var stones = Armory.EquipmentEnhancementRules.Stones;
            if (index > 0 && index < stones.Count)
            {
                var stone = stones[index];
                int spriteIndex = stone.Grade - 2;
                var sprite = higherGradeStoneIcons != null && spriteIndex >= 0 && spriteIndex < higherGradeStoneIcons.Length
                    ? higherGradeStoneIcons[spriteIndex] : null;
                return new CraftingMaterialData
                {
                    material = type,
                    title = stone.IsBound ? $"Grade {stone.Grade} Bound Enhancement Stone" : $"Grade {stone.Grade} Enhancement Stone",
                    icon = sprite != null ? sprite : refinementEssence?.icon
                };
            }
            return null;
        }
    }
}
