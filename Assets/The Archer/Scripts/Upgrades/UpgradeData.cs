using MrX.Currency;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.Upgrades
{
    [CreateAssetMenu(fileName = "Upgrade", menuName = "MrX Studio/Upgrades/Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        [SerializeField, HideInInspector] protected int dataVersion;
        public int DataVersion => dataVersion;

        [InspectorName("Mã nâng cấp"), Tooltip("Được lưu trong hồ sơ người chơi nên không đổi sau khi phát hành.")]
        [SerializeField] protected UpgradeType upgradeType;
        [InspectorName("Biểu tượng")]
        [SerializeField] protected Sprite icon;
        [InspectorName("Tên nâng cấp"), Tooltip("Tên gốc tiếng Anh. Tên tiếng Việt lấy từ bảng dịch theo tên này.")]
        [SerializeField] protected string title;
        [InspectorName("Mô tả")]
        [SerializeField, TextArea] protected string description;
        [InspectorName("Mẫu chữ chỉ số"), Tooltip("{0} là giá trị hiện tại, {1} là giá trị sau khi nâng.")]
        [SerializeField] protected string statsText;
        [InspectorName("Giá trị khi chưa mua"), Tooltip("Chỉ để hiển thị trong mô tả khi người chơi chưa nâng lần nào.")]
        [SerializeField] protected float initialValue = 0f;
        [InspectorName("Vật thể chạy hiệu ứng")]
        [SerializeField] protected GameObject prefab;
        [InspectorName("Cấp có sẵn cho hồ sơ"), Tooltip("-1 là chưa có, 0 là có sẵn cấp 1. Hồ sơ thấp hơn mức này được nâng lên khi vào game.")]
        [SerializeField] protected int devStartLevel = 0;

        public UpgradeType UpgradeType => upgradeType;
        public Sprite Icon => icon;
        public string Title => title;
        public string Description => description;
        public string StatsText => statsText;
        public float InitialValue => initialValue;
        public GameObject Prefab => prefab;

        public int DevStartLevel => devStartLevel;

        [InspectorName("Giá và chỉ số từng cấp")]
        [SerializeField] protected List<UpgradeLevel> levels;

        public int LevelsCount => levels.Count;

        public UpgradeLevel GetLevel(int id)
        {
            return levels[id];
        }

        public event UnityAction<int> onUpgradeLevelChanged;

        public virtual void SetLevel(int level)
        {
            onUpgradeLevelChanged?.Invoke(level);
        }
    }

    [System.Serializable]
    public class UpgradeLevel
    {
        [Obsolete("Migrating to Price")]
        [SerializeField, HideInInspector] protected int cost;
        [InspectorName("Giá")]
        [SerializeField] protected Price price;
        [InspectorName("Giá trị")]
        [SerializeField] float value;

        [Obsolete("Migrating to Price")]
        public int Cost => cost;
        public Price Price => price;
        public float Value => value;
    }
}