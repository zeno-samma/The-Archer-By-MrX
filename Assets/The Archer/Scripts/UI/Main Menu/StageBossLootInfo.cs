using System.Collections.Generic;
using MrX.Enemy;
using MrX.Rewards;

namespace MrX.UI
{
    internal static class StageBossLootInfo
    {
        internal readonly struct Encounter
        {
            public readonly EnemyData Boss;
            public readonly WaveData Wave;
            public readonly HeroShardDrop ShardDrop;
            public readonly BossChestRewards Table;
            public readonly double TotalWeight;
            public readonly int CampaignNumber;

            public Encounter(EnemyData boss, WaveData wave, HeroShardDrop shardDrop, BossChestRewards table, double totalWeight,
                int campaignNumber)
            {
                Boss = boss;
                Wave = wave;
                ShardDrop = shardDrop;
                Table = table;
                TotalWeight = totalWeight;
                CampaignNumber = campaignNumber;
            }
        }

        public static List<Encounter> GetBosses(StageData stage, StageDifficulty difficulty, AbstractEnemiesDatabase enemies)
        {
            var bosses = new List<Encounter>();
            if (stage == null || enemies == null || difficulty > StageDifficulty.Hard) return bosses;

            for (int room = 0; room < stage.RoomsCount; room++)
            {
                var waves = stage.GetRoom(room)?.Waves;
                if (waves == null) continue;
                foreach (var wave in waves)
                {
                    if (wave?.EnemySpawns == null) continue;
                    foreach (var spawn in wave.EnemySpawns)
                    {
                        var table = spawn?.OverrideData?.BossChestRewards;
                        // Only stage-specific campaign pools replace the enemy's legacy item drops.
                        if (table == null || !table.useDifficultyPools || !table.overrideLegacyItemDrops ||
                            !table.IsValid(difficulty, out double totalWeight)) continue;
                        var enemy = enemies.GetEnemy(spawn.EnemyType);
                        if (enemy?.IsBoss != true) continue;

                        bosses.Add(new Encounter(enemy, wave, spawn.OverrideData.HeroShardDrop, table, totalWeight, stage.CampaignNumber));
                    }
                }
            }
            return bosses;
        }
    }
}
