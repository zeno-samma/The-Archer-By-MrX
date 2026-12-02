using MrX.Drop;
using System.Collections.Generic;
using UnityEngine;

namespace MrX
{
    [DisallowMultipleComponent]
    public class EnemyOverridesBehavior : MonoBehaviour
    {
        [SerializeField] protected Rewards.BossChestRewards bossChestRewards;
        public Rewards.BossChestRewards BossChestRewards => bossChestRewards;
        [InspectorName("Hero Card Drop")]
        [Tooltip("Guaranteed hero card drop for this boss. Set a difficulty's amount to zero to disable it.")]
        [SerializeField] private HeroShardDrop heroShardDrop = new HeroShardDrop();
        public HeroShardDrop HeroShardDrop => heroShardDrop;

        [Tooltip("Adds to the enemy's regular drops. Use Drop Overrides for boss equipment.")]
        [SerializeField] protected List<EnemyDropData> additionalDrop = new List<EnemyDropData>();

        [Tooltip("Replaces the enemy's drops of the same type. For boss equipment, each Item Chance sets its odds within the player's HP zone. " +
            "If the total is below 100%, the remainder means no chest. A total above 100% is normalized to one chest.")]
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

        public virtual void Init(EnemyOverrideData overrideData)
        {
            bossChestRewards = overrideData.BossChestRewards;
            heroShardDrop = overrideData.HeroShardDrop;
            additionalDrop = overrideData.AdditionalDrop;
            dropOverrides = overrideData.DropOverrides;
            removeDrop = overrideData.RemoveDrop;

            overrideHP = overrideData.OverrideHP;
            hp = overrideData.HP;

            overrideDamage = overrideData.OverrideDamage;
            damage = overrideData.Damage;
        }
    }
}
