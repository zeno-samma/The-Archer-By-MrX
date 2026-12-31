using MrX.Development;
using MrX.Drop;
using MrX.Enemy;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace MrX
{
    [System.Serializable]
    public class EnemySpawnData
    {
        [InspectorName("Loại quái")]
        [SerializeField] protected EnemyType enemyType;
        public EnemyType EnemyType => enemyType;

        [InspectorName("Vị trí, góc xoay và tỉ lệ")]
        [SerializeField] protected TransformData transformData;
        public TransformData TransformData => transformData;

        [InspectorName("Thiết lập riêng cho con quái này")]
        [SerializeField] protected EnemyOverrideData overrideData;
        public EnemyOverrideData OverrideData => overrideData;

        internal EnemySpawnData(EnemyType type, Vector3 position, float health, float damage)
        {
            enemyType = type;
            transformData = new TransformData(position);
            overrideData = new EnemyOverrideData(health, damage);
        }

        public EnemySpawnData(EnemyType enemyType, Transform instanceTransform)
        {
            this.enemyType = enemyType;
            transformData = new TransformData(instanceTransform);
            var components = instanceTransform.GetComponents<EnemyOverridesBehavior>();
            if (components.Length == 0)
            {
                overrideData = new EnemyOverrideData();
            }
            else if (components.Length == 1)
            {
                overrideData = new EnemyOverrideData(components[0]);
            }
            else
            {
                overrideData = ResolveDuplicateOverrides(components, instanceTransform.name);
            }
        }

        private static EnemyOverrideData ResolveDuplicateOverrides(EnemyOverridesBehavior[] components, string enemyName)
        {
            var empty = new EnemyOverrideData();
            var emptySettings = JsonUtility.ToJson(empty);
            EnemyOverrideData configured = null;
            string configuredSettings = null;
            foreach (var component in components)
            {
                var settings = new EnemyOverrideData(component);
                var serialized = JsonUtility.ToJson(settings);
                if (serialized == emptySettings) continue;

                if (configured == null)
                {
                    configured = settings;
                    configuredSettings = serialized;
                }
                else if (serialized != configuredSettings)
                {
                    throw new System.InvalidOperationException(
                        $"Cannot save {enemyName}: Enemy Overrides components have conflicting settings.");
                }
            }

            return configured ?? empty;
        }

#if UNITY_EDITOR
        public EnemySpawnData(SerializedProperty property)
        {
            enemyType = (EnemyType)property.FindPropertyRelative("enemyType").intValue;

            transformData = new TransformData(property.FindPropertyRelative("transformData"));

            overrideData = new EnemyOverrideData(property.FindPropertyRelative("overrideData"));

        }

        public static implicit operator EnemySpawnData(SerializedProperty property)
        {
            return new EnemySpawnData(property);
        }

        public virtual void SaveToSerializedProperty(SerializedProperty property)
        {
            property.FindPropertyRelative("enemyType").intValue = (int)enemyType;
            transformData.SaveToSerializedProperty(property.FindPropertyRelative("transformData"));
            overrideData.SaveToSerializedProperty(property.FindPropertyRelative("overrideData"));
        }
#endif
    }

    [System.Serializable]
    public sealed class HeroShardDrop
    {
        [InspectorName("Loại thẻ hero")]
        [SerializeField] private HeroShardDefinition shard;
        [InspectorName("Số thẻ ở X-1 Cơ bản")]
        [SerializeField, Min(0)] private int basicAmount;
        [InspectorName("Số thẻ ở X-2 Trung bình")]
        [SerializeField, Min(0)] private int intermediateAmount;
        [InspectorName("Số thẻ ở X-3 Khó")]
        [SerializeField, Min(0)] private int hardAmount;

        public HeroShardDefinition Shard => shard;

        public HeroShardDrop() { }

        public int GetAmount(StageDifficulty difficulty)
        {
            return Mathf.Max(0, difficulty switch
            {
                StageDifficulty.Basic => basicAmount,
                StageDifficulty.Intermediate => intermediateAmount,
                StageDifficulty.Hard => hardAmount,
                _ => 0
            });
        }

#if UNITY_EDITOR
        public HeroShardDrop(SerializedProperty property)
        {
            shard = property.FindPropertyRelative("shard").objectReferenceValue as HeroShardDefinition;
            basicAmount = property.FindPropertyRelative("basicAmount").intValue;
            intermediateAmount = property.FindPropertyRelative("intermediateAmount").intValue;
            hardAmount = property.FindPropertyRelative("hardAmount").intValue;
        }

        public void SaveToSerializedProperty(SerializedProperty property)
        {
            property.FindPropertyRelative("shard").objectReferenceValue = shard;
            property.FindPropertyRelative("basicAmount").intValue = basicAmount;
            property.FindPropertyRelative("intermediateAmount").intValue = intermediateAmount;
            property.FindPropertyRelative("hardAmount").intValue = hardAmount;
        }
#endif
    }

    [System.Serializable]
    public class EnemyOverrideData
    {
        [InspectorName("Bảng thưởng boss riêng"), Tooltip("Ưu tiên hơn bảng thưởng trong Enemies Database. Để trống thì dùng bảng mặc định.")]
        [SerializeField] protected Rewards.BossChestRewards bossChestRewards;
        public Rewards.BossChestRewards BossChestRewards => bossChestRewards;
        [InspectorName("Thẻ hero rơi thêm")]
        [SerializeField] private HeroShardDrop heroShardDrop = new HeroShardDrop();
        public HeroShardDrop HeroShardDrop => heroShardDrop;
        [InspectorName("Vật phẩm rơi cộng thêm"), Tooltip("Rơi thêm bên cạnh các vật phẩm gốc của quái.")]
        [SerializeField] protected List<EnemyDropData> additionalDrop = new List<EnemyDropData>();

        [InspectorName("Vật phẩm rơi thay thế"), Tooltip("Thay phần rơi gốc cùng loại. Loại mà quái vốn không có thì không được thêm vào, các loại khác giữ nguyên.")]
        [SerializeField] protected List<EnemyDropData> dropOverrides = new List<EnemyDropData>();

        [InspectorName("Loại vật phẩm không rơi"), Tooltip("Bỏ các loại này khỏi phần rơi gốc của quái.")]
        [SerializeField] protected List<DropType> removeDrop = new List<DropType>();

        [InspectorName("Đặt máu riêng"), Tooltip("Bật để dùng số ở ô Hp bên dưới thay cho máu gốc.")]
        [Space]
        [SerializeField] protected bool overrideHP = false;
        [InspectorName("Máu riêng"), Tooltip("Chỉ dùng khi bật ô Override HP.")]
        [SerializeField] protected Float hp = 100;

        [InspectorName("Đặt sát thương riêng"), Tooltip("Bật để dùng số ở ô Damage bên dưới thay cho sát thương gốc.")]
        [SerializeField] protected bool overrideDamage = false;
        [InspectorName("Sát thương riêng"), Tooltip("Chỉ dùng khi bật ô Override Damage.")]
        [SerializeField] protected Float damage = 1;

        public List<EnemyDropData> AdditionalDrop => additionalDrop;
        public List<EnemyDropData> DropOverrides => dropOverrides;
        public List<DropType> RemoveDrop => removeDrop;

        public bool OverrideHP => overrideHP;
        public Float HP => hp;
        public bool OverrideDamage => overrideDamage;
        public Float Damage => damage;

        public bool HasOverrides => bossChestRewards != null || heroShardDrop?.Shard != null || overrideHP || overrideDamage ||
            additionalDrop?.Count > 0 || dropOverrides?.Count > 0 || removeDrop?.Count > 0;

        public EnemyOverrideData() { }

        internal EnemyOverrideData(float health, float damage)
        {
            overrideHP = overrideDamage = true;
            hp = health;
            this.damage = damage;
        }

        public EnemyOverrideData(EnemyOverridesBehavior overridesBehavior)
        {
            bossChestRewards = overridesBehavior.BossChestRewards;
            heroShardDrop = overridesBehavior.HeroShardDrop ?? new HeroShardDrop();
            additionalDrop = overridesBehavior.AdditionalDrop;
            dropOverrides = overridesBehavior.DropOverrides;
            removeDrop = overridesBehavior.RemoveDrop;

            overrideHP = overridesBehavior.OverrideHP;
            hp = overridesBehavior.HP;

            overrideDamage = overridesBehavior.OverrideDamage;
            damage = overridesBehavior.Damage;
        }

        public virtual float ApplyDamageOverride(Float baseDamage)
        {
            return overrideDamage ? damage : baseDamage;
        }

        public virtual float ApplyHPOverride(Float baseHP)
        {
            return overrideHP ? hp : baseHP;
        }

        internal Float ResolveScaledDamage(Float baseDamage, float stageBonus) =>
            StageData.ResolveEnemyStatRange(baseDamage, overrideDamage ? damage.Value : 0f, overrideDamage, true, stageBonus, 0f);

        internal Float ResolveScaledHealth(Float baseHealth, float stageBonus) =>
            StageData.ResolveEnemyStatRange(baseHealth, hp, overrideHP, true, stageBonus, 1f);

#if UNITY_EDITOR
        public EnemyOverrideData(SerializedProperty property)
        {
            bossChestRewards = property.FindPropertyRelative("bossChestRewards").objectReferenceValue as Rewards.BossChestRewards;
            heroShardDrop = new HeroShardDrop(property.FindPropertyRelative("heroShardDrop"));
            var additionalDropProperty = property.FindPropertyRelative("additionalDrop");
            var dropOverridesProperty = property.FindPropertyRelative("dropOverrides");
            var removeDropProperty = property.FindPropertyRelative("removeDrop");
            var overrideHPProperty = property.FindPropertyRelative("overrideHP");
            var hpProperty = property.FindPropertyRelative("hp");
            var overrideDamageProperty = property.FindPropertyRelative("overrideDamage");
            var damageProperty = property.FindPropertyRelative("damage");

            additionalDrop = new List<EnemyDropData>(additionalDropProperty.arraySize);
            for (int i = 0; i < additionalDropProperty.arraySize; i++)
            {
                var dropProperty = additionalDropProperty.GetArrayElementAtIndex(i);
                additionalDrop.Add(new EnemyDropData(dropProperty));
            }

            dropOverrides = new List<EnemyDropData>(dropOverridesProperty.arraySize);
            for (int i = 0; i < dropOverridesProperty.arraySize; i++)
            {
                var dropProperty = dropOverridesProperty.GetArrayElementAtIndex(i);
                dropOverrides.Add(new EnemyDropData(dropProperty));
            }

            removeDrop = new List<DropType>(removeDropProperty.arraySize);
            for (int i = 0; i < removeDropProperty.arraySize; i++)
            {
                var dropProperty = removeDropProperty.GetArrayElementAtIndex(i);
                removeDrop.Add((DropType)dropProperty.intValue);
            }

            overrideHP = overrideHPProperty.boolValue;
            hp = new Float(hpProperty);

            overrideDamage = overrideDamageProperty.boolValue;
            damage = new Float(damageProperty);
        }

        public virtual void SaveToSerializedProperty(SerializedProperty property)
        {
            property.FindPropertyRelative("bossChestRewards").objectReferenceValue = bossChestRewards;
            (heroShardDrop ?? new HeroShardDrop()).SaveToSerializedProperty(property.FindPropertyRelative("heroShardDrop"));
            var additionalDropProperty = property.FindPropertyRelative("additionalDrop");
            var dropOverridesProperty = property.FindPropertyRelative("dropOverrides");
            var removeDropProperty = property.FindPropertyRelative("removeDrop");
            var overrideHPProperty = property.FindPropertyRelative("overrideHP");
            var hpProperty = property.FindPropertyRelative("hp");
            var overrideDamageProperty = property.FindPropertyRelative("overrideDamage");
            var damageProperty = property.FindPropertyRelative("damage");

            additionalDropProperty.arraySize = additionalDrop.Count;
            for (int i = 0; i < additionalDrop.Count; i++)
            {
                additionalDrop[i].SaveToSerializedProperty(additionalDropProperty.GetArrayElementAtIndex(i));
            }

            dropOverridesProperty.arraySize = dropOverrides.Count;
            for (int i = 0; i < dropOverrides.Count; i++)
            {
                dropOverrides[i].SaveToSerializedProperty(dropOverridesProperty.GetArrayElementAtIndex(i));
            }

            removeDropProperty.arraySize = removeDrop.Count;
            for (int i = 0; i < removeDrop.Count; i++)
            {
                removeDropProperty.GetArrayElementAtIndex(i).intValue = (int)removeDrop[i];
            }

            overrideHPProperty.boolValue = overrideHP;
            hp.SaveToSerializedProperty(hpProperty);
            overrideDamageProperty.boolValue = overrideDamage;
            damage.SaveToSerializedProperty(damageProperty);
        }
#endif
    }
}
