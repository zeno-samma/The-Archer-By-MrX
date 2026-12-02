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
            Data = null;
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = Vector3.one;
            ShowSpawnMarker();
            EasingManager.DoAfter((float)spawnDelay + NightmarePartnerSpawnDelay, () =>
            {
                if (this == null || !isActiveAndEnabled) return;
                if (StageController.IsResultFinalized)
                {
                    onEnemySpawned = null;
                    gameObject.SetActive(false);
                    return;
                }

                var enemy = StageController.EnemiesSpawner.GetEnemy(enemyType);
                enemy.SpawnNightmarePartner(position, rotation);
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
