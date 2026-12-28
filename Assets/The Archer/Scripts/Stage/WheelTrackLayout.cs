using MrX.Enemy;
using UnityEngine;

namespace MrX
{
    internal static class WheelTrackLayout
    {
        internal static StageData Create(StageData source)
        {
            // Keep the desert art, music, camera, navigation and wave icon. No campaign
            // chest, currency, XP, shuffling or enemy drops belong to these encounters.
            var icon = source.GetRoom(0).Waves[0].Icon;
            return source.CloneForTutorial(
                new TutorialWave(icon, Slime(0, 140)),
                new TutorialWave(icon, Plant(1, 650)),
                new TutorialWave(icon, Slime(-2, 220), Slime(2, 220), Plant(5, 510)));
        }

        private static EnemySpawnData Slime(float x, float health) =>
            new EnemySpawnData(EnemyType.TinySlime, new Vector3(x, 0f, -1f), health, 6f);

        private static EnemySpawnData Plant(float z, float health) =>
            new EnemySpawnData(EnemyType.Plant, new Vector3(0f, 0f, z), health, 24f);

        private sealed class TutorialWave : WaveData
        {
            internal TutorialWave(Sprite waveIcon, params EnemySpawnData[] enemies)
            {
                icon = waveIcon;
                enemySpawns.AddRange(enemies);
            }
        }
    }
}
