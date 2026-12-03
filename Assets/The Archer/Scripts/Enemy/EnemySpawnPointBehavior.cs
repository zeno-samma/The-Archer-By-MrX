using MrX.Easing;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.Enemy
{
    public class EnemySpawnPointBehavior : MonoBehaviour
    {
        private const float NightmarePartnerSpawnDelay = 3f;
        [SerializeField] protected Transform visuals;
        [SerializeField] protected Float spawnDelay = 2;

        public EnemySpawnData Data { get; private set; }

        public UnityAction<EnemySpawnPointBehavior, EnemyBehavior> onEnemySpawned;

        public virtual void Init(EnemySpawnData spawnData)
        {
            Data = spawnData;

            transform.position = Data.TransformData.Position;
            transform.rotation = Data.TransformData.Rotation;
            transform.localScale = Data.TransformData.LocalScale;
            ShowSpawnMarker();
            EasingManager.DoAfter(spawnDelay, SpawnEnemy);
        }

        internal void InitNightmarePartner(EnemyType enemyType, Vector3 position, Quaternion rotation)
        {
            InitNightmareSpawn(enemyType, position, rotation, (float)spawnDelay + NightmarePartnerSpawnDelay, true);
        }

        internal void InitNightmareReinforcement(EnemyType enemyType, Vector3 position, Quaternion rotation, float warningDuration)
        {
            InitNightmareSpawn(enemyType, position, rotation, warningDuration, false);
        }

        private void InitNightmareSpawn(EnemyType enemyType, Vector3 position, Quaternion rotation, float delay, bool bossPartner)
        {
            Data = null;
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = Vector3.one;
            ShowSpawnMarker();
            EasingManager.DoAfter(delay, () =>
            {
                if (this == null || !isActiveAndEnabled) return;
                if (StageController.IsResultFinalized)
                {
                    onEnemySpawned = null;
                    gameObject.SetActive(false);
                    return;
                }

                var enemy = StageController.EnemiesSpawner.GetEnemy(enemyType);
                if (bossPartner) enemy.SpawnNightmarePartner(position, rotation);
                else enemy.Spawn(position, rotation, false);
                onEnemySpawned?.Invoke(this, enemy);
            });
        }

        private void ShowSpawnMarker()
        {
            visuals.localScale = Vector3.zero;
            visuals.DoLocalScale(Vector3.one, 0.2f).SetEasing(EasingType.SineOut);
        }

        protected virtual void SpawnEnemy()
        {
            var enemy = StageController.EnemiesSpawner.GetEnemy(Data.EnemyType);

            enemy.Spawn(Data);

            onEnemySpawned?.Invoke(this, enemy);
        }

        public virtual void Hide()
        {
            visuals.transform.DoLocalScale(Vector3.zero, 0.2f).SetEasing(EasingType.SineIn).SetOnFinish(() => gameObject.SetActive(false));
        }
    }
}
