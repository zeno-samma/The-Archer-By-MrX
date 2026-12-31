using MrX.Audio;
using MrX.Currency;
using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace MrX
{
    [System.Serializable]
    public class WaveData
    {
        [InspectorName("Quái xuất hiện")]
        [SerializeField] protected List<EnemySpawnData> enemySpawns = new List<EnemySpawnData>();
        public List<EnemySpawnData> EnemySpawns => enemySpawns;

        [InspectorName("Rương xuất hiện")]
        [SerializeField] protected List<ChestSpawnData> chestSpawns = new List<ChestSpawnData>();
        public List<ChestSpawnData> ChestSpawns => chestSpawns;

        [InspectorName("Nhóm xáo trộn đợt"), Tooltip("Các đợt cùng số được đổi chỗ ngẫu nhiên cho nhau. Đặt 0 để đợt đứng yên.")]
        [SerializeField] protected int groupId = 0;
        public int GroupId => groupId;

        [InspectorName("Kinh nghiệm cả đợt"), Tooltip("Tổng XP trong trận nhận được khi dọn xong đợt.")]
        [SerializeField] protected float waveDropExpericence;
        public float WaveDropExperience => waveDropExpericence;

        [Obsolete("Migrating to Rewards")]
        [SerializeField, HideInInspector] protected int waveDropGold;
        [Obsolete("Migrating to Rewards")]
        public int WaveDropGold => waveDropGold;

        [InspectorName("Tiền thưởng của đợt")]
        [SerializeField] protected List<Price> rewards = new List<Price>();
        public List<Price> Rewards => rewards;

        [InspectorName("Nghỉ riêng sau đợt này (giây)"), Tooltip("Số âm thì dùng ô Delay Between Waves của phòng.")]
        [SerializeField] protected float customWaveEndDelay = -1;
        public float CustomWaveEndDelay => customWaveEndDelay;

        [InspectorName("Biểu tượng đợt")]
        [SerializeField] protected Sprite icon;
        public Sprite Icon => icon;

        [InspectorName("Nhạc riêng của đợt"), Tooltip("Để trống thì giữ nhạc đang phát.")]
        [SerializeField] protected AudioData waveMusic;
        public AudioData WaveMusic => waveMusic;

        [InspectorName("Boss theo Ngũ Hành"), Tooltip("Bật để boss của đợt này có hệ Ngũ Hành ở các mức độ khó.")]
        [SerializeField] private bool useWuxingBoss;
        public bool UseWuxingBoss => useWuxingBoss;

        [SerializeField, HideInInspector] private bool replacesEvilChestEncounter;
        internal bool ReplacesEvilChestEncounter => replacesEvilChestEncounter;

        // Each played encounter needs its own identity for wave indexing and rewards.
        internal WaveData CopyForNightmare()
        {
            var copy = (WaveData)MemberwiseClone();
            copy.enemySpawns = new List<EnemySpawnData>(enemySpawns);
            copy.chestSpawns = new List<ChestSpawnData>(chestSpawns);
            copy.rewards = new List<Price>(rewards);
            return copy;
        }

#if UNITY_EDITOR

        public void SaveToSerializedProperty(SerializedProperty property)
        {
            if(enemySpawns == null) enemySpawns = new List<EnemySpawnData>();
            var enemySpawnsProperty = property.FindPropertyRelative("enemySpawns");
            enemySpawnsProperty.arraySize = enemySpawns.Count;
            for (int i = 0; i < enemySpawns.Count; i++)
            {
                enemySpawns[i].SaveToSerializedProperty(enemySpawnsProperty.GetArrayElementAtIndex(i));
            }

            if(chestSpawns == null) chestSpawns = new List<ChestSpawnData>();
            var chestSpawnsProperty = property.FindPropertyRelative("chestSpawns");
            chestSpawnsProperty.arraySize = chestSpawns.Count;
            for (int i = 0; i < chestSpawns.Count; i++)
            {
                chestSpawns[i].SaveToSerializedProperty(chestSpawnsProperty.GetArrayElementAtIndex(i));
            }

            var groupIdProperty = property.FindPropertyRelative("groupId");
            groupIdProperty.intValue = groupId;

            var waveDropExpericenceProperty = property.FindPropertyRelative("waveDropExpericence");
            waveDropExpericenceProperty.floatValue = waveDropExpericence;

            if(rewards == null) rewards = new List<Price>();
            var rewardsProperty = property.FindPropertyRelative("rewards");
            rewardsProperty.arraySize = rewards.Count;
            for (int i = 0; i < rewards.Count; i++)
            {
                rewards[i].SaveToSerializedProperty(rewardsProperty.GetArrayElementAtIndex(i));
            }

            var customWaveEndDelayProperty = property.FindPropertyRelative("customWaveEndDelay");
            customWaveEndDelayProperty.floatValue = customWaveEndDelay;

            var iconProperty = property.FindPropertyRelative("icon");
            iconProperty.objectReferenceValue = icon;

            var waveMusicProperty = property.FindPropertyRelative("waveMusic");
            waveMusicProperty.objectReferenceValue = waveMusic;
            property.FindPropertyRelative("useWuxingBoss").boolValue = useWuxingBoss;
            property.FindPropertyRelative("replacesEvilChestEncounter").boolValue = replacesEvilChestEncounter;
        }
#endif
    }
}
