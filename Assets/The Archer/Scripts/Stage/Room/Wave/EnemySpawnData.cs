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
        [SerializeField] protected EnemyType enemyType;
        public EnemyType EnemyType => enemyType;

        [SerializeField] protected TransformData transformData;
        public TransformData TransformData => transformData;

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
        [SerializeField] private HeroShardDefinition shard;
        [SerializeField, Min(0)] private int basicAmount;
        [SerializeField, Min(0)] private int intermediateAmount;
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
        [SerializeField] protected Rewards.BossChestRewards bossChestRewards;
        public Rewards.BossChestRewards BossChestRewards => bossChestRewards;
        [SerializeField] private HeroShardDrop heroShardDrop = new HeroShardDrop();
        public HeroShardDrop HeroShardDrop => heroShardDrop;
        [Tooltip("This drop will spawn in addition to the main drop of the enemy")]
        [SerializeField] protected List<EnemyDropData> additionalDrop = new List<EnemyDropData>();

        [Tooltip("This drop will override the main drop of the eney on DropType basis " +
            "(if there is a 'Heal' drop in the main enemy drop, but no 'Heal' drop in Drop Overrides, the enemy will still drop 'Heal')")]
        [SerializeField] protected List<EnemyDropData> dropOverrides = new List<EnemyDropData>();

        [Tooltip("This drop will remove drop from the main enemy drop")]
        [SerializeField] protected List<DropType> removeDrop = new List<DropType>();

        [Space]
        [SerializeField] protected bool overrideHP = false;
        [SerializeField] protected Float hp = 100;

        [SerializeField] protected bool overrideDamage = false;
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
