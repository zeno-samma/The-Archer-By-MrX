using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Crafting
{
    public enum CraftingMaterial
    {
        [InspectorName("Iron · Sắt")] Iron = 0, [InspectorName("Crystal · Tinh thể (dữ liệu cũ)")] Crystal = 1, [InspectorName("Scroll · Cuộn giấy (dữ liệu cũ)")] Scroll = 2, [InspectorName("Leather · Da")] Leather = 3, [InspectorName("Wood · Gỗ")] Wood = 4,
        [InspectorName("RefinementEssence · Đá cường hóa cấp 1")] RefinementEssence = 5,
        [InspectorName("EnhancementStone2 · Đá cường hóa cấp 2")] EnhancementStone2 = 6, [InspectorName("EnhancementStone3 · Đá cường hóa cấp 3")] EnhancementStone3, [InspectorName("EnhancementStone4 · Đá cường hóa cấp 4")] EnhancementStone4, [InspectorName("EnhancementStone5 · Đá cường hóa cấp 5")] EnhancementStone5, [InspectorName("EnhancementStone6 · Đá cường hóa cấp 6")] EnhancementStone6,
        [InspectorName("EnhancementStone7 · Đá cường hóa cấp 7")] EnhancementStone7, [InspectorName("EnhancementStone8 · Đá cường hóa cấp 8")] EnhancementStone8, [InspectorName("EnhancementStone9 · Đá cường hóa cấp 9")] EnhancementStone9, [InspectorName("EnhancementStone10 · Đá cường hóa cấp 10")] EnhancementStone10, [InspectorName("EnhancementStone11 · Đá cường hóa cấp 11")] EnhancementStone11, [InspectorName("EnhancementStone12 · Đá cường hóa cấp 12")] EnhancementStone12,
        [InspectorName("BoundEnhancementStone1 · Đá cường hóa khóa cấp 1")] BoundEnhancementStone1 = 17, [InspectorName("BoundEnhancementStone2 · Đá cường hóa khóa cấp 2")] BoundEnhancementStone2, [InspectorName("BoundEnhancementStone3 · Đá cường hóa khóa cấp 3")] BoundEnhancementStone3, [InspectorName("BoundEnhancementStone4 · Đá cường hóa khóa cấp 4")] BoundEnhancementStone4,
        [InspectorName("BoundEnhancementStone5 · Đá cường hóa khóa cấp 5")] BoundEnhancementStone5, [InspectorName("BoundEnhancementStone6 · Đá cường hóa khóa cấp 6")] BoundEnhancementStone6, [InspectorName("BoundEnhancementStone7 · Đá cường hóa khóa cấp 7")] BoundEnhancementStone7, [InspectorName("BoundEnhancementStone8 · Đá cường hóa khóa cấp 8")] BoundEnhancementStone8,
        [InspectorName("BoundEnhancementStone9 · Đá cường hóa khóa cấp 9")] BoundEnhancementStone9, [InspectorName("BoundEnhancementStone10 · Đá cường hóa khóa cấp 10")] BoundEnhancementStone10, [InspectorName("BoundEnhancementStone11 · Đá cường hóa khóa cấp 11")] BoundEnhancementStone11, [InspectorName("BoundEnhancementStone12 · Đá cường hóa khóa cấp 12")] BoundEnhancementStone12
    }
    public enum CraftingLootSource { Enemy = 0, Boss = 1, Chest = 2 }
    public enum CraftResult { Ready, Success, AlreadyOwned, MissingFragments, MissingMaterials, InvalidRecipe, Busy, InventoryFull }
    [Serializable] public class MaterialCost { [InspectorName("Loại nguyên liệu")]
    public CraftingMaterial material; [InspectorName("Số lượng")]
    [Min(1)] public int amount = 1; }
    [Serializable] public class CraftingRecipe
    {
        [InspectorName("Bật công thức")]
        public bool enabled;
        [InspectorName("Số mảnh cần")]
        [Min(0)] public int requiredFragments = 30;
        [InspectorName("Nguyên liệu")]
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
    [Serializable] public class CraftingMaterialData { [InspectorName("Nguyên liệu")]
    public CraftingMaterial material; [InspectorName("Tên hiển thị")]
    public string title; [InspectorName("Biểu tượng")]
    public Sprite icon; }
    [Serializable] public class CraftingLootSettings
    {
        [InspectorName("Tỉ lệ rơi (%)")]
        [Range(0, 100)] public float chance = 12;
        [InspectorName("Tỉ lệ rơi ra mảnh trang bị")]
        [Range(0, 1)] public float fragmentProbability = .5f;
        [InspectorName("Số lượng ít nhất")]
        [Min(1)] public int minimumAmount = 1;
        [InspectorName("Số lượng nhiều nhất")]
        [Min(1)] public int maximumAmount = 1;
    }
    public struct CraftingLoot
    { public bool isFragment; public string itemId; public CraftingMaterial material; public int amount; }

    [CreateAssetMenu(menuName = "MrX Studio/Crafting/Database", fileName = "Crafting Database")]
    public class CraftingDatabase : ScriptableObject
    {
        public const string ResourcePath = "Crafting Database";
        [InspectorName("Mô hình nguyên liệu rơi")]
        public GameObject dropPrefab;
        [InspectorName("Mô hình rương boss")]
        public GameObject bossChestPrefab;
        [InspectorName("Bảng thưởng boss mặc định"), Tooltip("Dùng khi ải và boss đều không có bảng riêng.")]
        public Rewards.BossChestRewards defaultBossRewards;
        [InspectorName("Số bản tạo sẵn"), Tooltip("Tạo trước để không khựng khi rơi nhiều.")]
        [Min(0)] public int initialPoolSize = 12;
        [HideInInspector] public CraftingLootSettings enemy = new CraftingLootSettings { chance = 0 };
        [HideInInspector] public CraftingLootSettings boss = new CraftingLootSettings { chance = 0 };
        [HideInInspector] public CraftingLootSettings chest = new CraftingLootSettings { chance = 0 };
        [InspectorName("Các nguyên liệu")]
        public List<CraftingMaterialData> materials = new List<CraftingMaterialData>
        {
            new CraftingMaterialData { material = CraftingMaterial.Iron, title = "Iron" },
            new CraftingMaterialData { material = CraftingMaterial.Wood, title = "Wood" },
            new CraftingMaterialData { material = CraftingMaterial.Leather, title = "Leather" }
        };
        [InspectorName("Biểu tượng Đá cường hóa cấp 2 đến 12"), Tooltip("Đá thường và đá khóa cùng cấp dùng chung hình.")]
        [SerializeField] private Sprite[] higherGradeStoneIcons = new Sprite[11];
        [InspectorName("Đá cường hóa cấp 1")]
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
