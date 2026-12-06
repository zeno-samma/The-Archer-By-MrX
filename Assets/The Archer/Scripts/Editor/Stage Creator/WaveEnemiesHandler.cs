using MrX.Combat;
using MrX.Enemy;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
using EnemyDefinition = MrX.Enemy.EnemyData;

namespace MrX.StageCreator
{
    public class WaveEnemiesHandler
    {
        private readonly SceneSettings sceneSettings;

        public bool IsWaveLoaded { get; protected set; }
        public EnemiesDatabase EnemiesDatabase { get; protected set; }
        public ChestsDatabase ChestsDatabase { get; protected set; }

        protected List<EnemyData> Enemies { get; set; } = new List<EnemyData>();

        protected GUIStyle damageTextStyle;
        protected GUIStyle hpTextStyle;
        protected GUIStyle outlineTextStyle;

        public WaveEnemiesHandler(EnemiesDatabase enemiesDatabase, ChestsDatabase chestsDatabase)
        {
            EnemiesDatabase = enemiesDatabase;
            ChestsDatabase = chestsDatabase;
            sceneSettings = AssetDatabase.LoadAssetAtPath<SceneSettings>("Assets/The Archer/Scriptables/Scene Settings.asset");
        }

        #region Load
        public virtual void Load(SerializedProperty waveProperty)
        {

            var spawnsProperty = waveProperty.FindPropertyRelative("enemySpawns");
            LoadEnemies(spawnsProperty);

            var chestsProperty = waveProperty.FindPropertyRelative("chestSpawns");
            LoadChests(chestsProperty);

            IsWaveLoaded = true;
        }

        protected virtual void LoadEnemies(SerializedProperty enemySpawnsProperty)
        {
            Enemies.Clear();

            for (int i = 0; i < enemySpawnsProperty.arraySize; i++)
            {
                var spawnProperty = enemySpawnsProperty.GetArrayElementAtIndex(i);
                var spawn = new EnemySpawnData(spawnProperty);

                var definition = EnemiesDatabase.GetEnemy(spawn.EnemyType);
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(definition.Prefab);

                var dropOverride = GetOrAddOverrides(obj, spawn.OverrideData);

                obj.transform.Set(spawn.TransformData);
                Undo.ClearUndo(obj);

                Enemies.Add(new EnemyData
                {
                    behavior = obj.GetComponent<EnemyBehavior>(),
                    definition = definition,
                    overrides = dropOverride
                });
            }
        }

        protected virtual void LoadChests(SerializedProperty chestSpawnsProperty)
        {
            for (int i = 0; i < chestSpawnsProperty.arraySize; i++)
            {
                var chestSpawnProperty = chestSpawnsProperty.GetArrayElementAtIndex(i);
                var chestSpawn = new ChestSpawnData(chestSpawnProperty);

                var chestPrefab = ChestsDatabase.GetChestData(chestSpawn.ChestType).ChestPrefab;

                var obj = (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab);

                obj.transform.Set(chestSpawn.TransformData);
                Undo.ClearUndo(obj);
            }
        }
        #endregion

        public virtual void Save(SerializedProperty waveProperty)
        {
            var enemySpawns = new List<EnemySpawnData>();
            var chestSpawns = new List<ChestSpawnData>();

            var roomScene = SceneManager.GetActiveScene();
            var rootGameObjects = roomScene.GetRootGameObjects();
            for (int i = 0; i < rootGameObjects.Length; i++)
            {
                var child = rootGameObjects[i];

                if (child.TryGetComponent<EnemyBehavior>(out var enemy))
                {
                    PrefabInstanceStatus status = PrefabUtility.GetPrefabInstanceStatus(child);

                    if (status == PrefabInstanceStatus.Connected)
                    {
                        var prefab = PrefabUtility.GetCorrespondingObjectFromSource(child);
                        var enemyType = EnemiesDatabase.GetEnemyType(prefab);
                        var enemySpawn = new EnemySpawnData(enemyType, child.transform);

                        enemySpawns.Add(enemySpawn);
                    }
                    else if (status == PrefabInstanceStatus.NotAPrefab)
                    {
                        continue;
                    }
                }
                else if (child.TryGetComponent<ChestBehavior>(out var chest))
                {
                    PrefabInstanceStatus status = PrefabUtility.GetPrefabInstanceStatus(child);
                    if (status == PrefabInstanceStatus.Connected)
                    {
                        var prefab = PrefabUtility.GetCorrespondingObjectFromSource(child);
                        var chestType = ChestsDatabase.GetChestType(prefab);
                        var chestSpawn = new ChestSpawnData(chestType, child.transform);
                        chestSpawns.Add(chestSpawn);
                    }
                    else if (status == PrefabInstanceStatus.NotAPrefab)
                    {
                        continue;
                    }
                }
            }
            var enemyspawnsProperty = waveProperty.FindPropertyRelative("enemySpawns");

            enemyspawnsProperty.arraySize = enemySpawns.Count;
            for (int i = 0; i < enemySpawns.Count; i++)
            {
                enemySpawns[i].SaveToSerializedProperty(enemyspawnsProperty.GetArrayElementAtIndex(i));
            }

            var chestSpawnsProperty = waveProperty.FindPropertyRelative("chestSpawns");
            chestSpawnsProperty.arraySize = chestSpawns.Count;
            for (int i = 0; i < chestSpawns.Count; i++)
            {
                chestSpawns[i].SaveToSerializedProperty(chestSpawnsProperty.GetArrayElementAtIndex(i));
            }

            waveProperty.serializedObject.ApplyModifiedProperties();
        }

        public virtual void Delete(bool safe)
        {
            Selection.activeGameObject = null;
            Selection.objects = new Object[0];

            if (safe)
            {
                EditorApplication.delayCall += DeleteUnsafe;
            }
            else
            {
                DeleteUnsafe();
            }
        }

        public virtual void DeleteUnsafe()
        {
            var roomScene = SceneManager.GetActiveScene();
            var rootGameObjects = roomScene.GetRootGameObjects();
            for (int i = 0; i < rootGameObjects.Length; i++)
            {
                var child = rootGameObjects[i];

                if (child.TryGetComponent<EnemyBehavior>(out var enemy) || child.TryGetComponent<ChestBehavior>(out var chest))
                {
                    Undo.ClearUndo(child);
                    Object.DestroyImmediate(child);
                }
            }

            IsWaveLoaded = false;
        }

        public virtual void SpawnEnemy(GameObject prefab)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

            obj.transform.rotation = Quaternion.Euler(0, 180, 0); // Set default rotation to face the player
            Selection.activeGameObject = obj;

            var dropOverride = GetOrAddOverrides(obj);

            var definition = EnemiesDatabase.GetEnemy(EnemiesDatabase.GetEnemyType(prefab));
            Enemies.Add(new EnemyData
            {
                behavior = obj.GetComponent<EnemyBehavior>(),
                definition = definition?.Prefab == prefab ? definition : null,
                overrides = dropOverride
            });
        }

        private static EnemyOverridesBehavior GetOrAddOverrides(GameObject enemy, EnemyOverrideData data = null)
        {
            bool hasPrefabOverrides = enemy.TryGetComponent<EnemyOverridesBehavior>(out var overrides);
            if (!hasPrefabOverrides)
            {
                overrides = enemy.AddComponent<EnemyOverridesBehavior>();
                while (ComponentUtility.MoveComponentUp(overrides)) { }
            }

            if (data != null && (!hasPrefabOverrides || data.HasOverrides))
            {
                overrides.Init(data);
                PrefabUtility.RecordPrefabInstancePropertyModifications(overrides);
            }
            return overrides;
        }

        public virtual void SpawnChest(GameObject prefab)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            obj.transform.rotation = Quaternion.Euler(0, 180, 0); // Set default rotation to face the player
            Selection.activeGameObject = obj;
        }

        public virtual void OnSceneGUI(SceneView sceneView)
        {
            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();

            bool isPrefabStage = prefabStage != null;
            if (isPrefabStage) return;

            if (damageTextStyle == null)
            {
                damageTextStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                damageTextStyle.normal.textColor = Color.red;
            }

            if (outlineTextStyle == null)
            {
                outlineTextStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                outlineTextStyle.normal.textColor = Color.black;
            }

            if (hpTextStyle == null)
            {
                hpTextStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                hpTextStyle.normal.textColor = Color.green;
            }


            var stagePage = StageCreatorWindow.Instance.StagePage;
            var stage = stagePage.StageSerializedObject.targetObject as StageData;
            bool usePlayerLevel = stage != null && stage.ScaleEnemiesToPlayerLevel && stage.PcCombatProfile == null;
            int previewLevel = usePlayerLevel ? stagePage.EnemyPreviewLevel : stage?.EnemyPcLevel ?? 10;
            WuxingElement element = usePlayerLevel ? stagePage.EnemyPreviewElement : WuxingElement.None;
            var multipliers = usePlayerLevel
                ? stage.GetEnemyMultipliers(stage.UsesDifficulties ? stagePage.EnemyPreviewDifficulty : StageDifficulty.Basic,
                    stagePage.RoomIndex, stagePage.WaveIndex)
                : new Vector2(stagePage.CalculateDamageMultiplier(), stagePage.CalculateHPMultiplier());
            var statCurves = stage != null && stage.PcCombatProfile == null && sceneSettings != null
                ? sceneSettings.EnemyStatCurves : null;

            for (int i = 0; i < Enemies.Count; i++)
            {
                var data = Enemies[i];

                if (data == null || data.behavior == null ||
                    (data.overrides == null && !data.behavior.TryGetComponent<EnemyOverridesBehavior>(out data.overrides)))
                {
                    Enemies.RemoveAt(i);
                    i--;
                    continue;
                }


                bool isBoss = data.definition?.IsBoss == true;
                Float damage = data.behavior.BaseDamage;
                Float hp = data.behavior.BaseHP;
                if (data.definition != null && statCurves != null)
                {
                    PcEnemyStatsData.Baseline baseline;
                    bool hasBaseline = usePlayerLevel
                        ? statCurves.TryGetUnityBase(data.definition.EnemyType, isBoss, previewLevel, element, out baseline)
                        : statCurves.TryGetUnityBase(isBoss, previewLevel, element, out baseline);
                    if (hasBaseline)
                    {
                        var bonuses = data.definition.StatBonuses;
                        damage = bonuses.ApplyDamage(baseline.Damage);
                        hp = bonuses.ApplyHealth(baseline.Health);
                    }
                }

                var damageScale = multipliers.x * (isBoss && stage != null ? stage.BossDamageFactor : 1f);
                var hpScale = multipliers.y * (isBoss && stage != null ? stage.BossHpFactor : 1f);
                if (usePlayerLevel)
                {
                    damage = StageData.ResolveEnemyStatRange(damage * damageScale, data.overrides.Damage,
                        data.overrides.OverrideDamage, true, stage.EnemyAttackBonus, 0f);
                    hp = StageData.ResolveEnemyStatRange(hp * hpScale, data.overrides.HP,
                        data.overrides.OverrideHP, true, stage.EnemyHealthBonus, 1f);
                }
                else
                {
                    damage = data.overrides.OverrideDamage ? data.overrides.Damage : damage * damageScale;
                    hp = data.overrides.OverrideHP ? data.overrides.HP : hp * hpScale;
                }
                string damageText;
                if (damage.Type == PropertyType.Constant)
                {
                    damageText = damage.Value.ToString("F1");
                }
                else
                {
                    damageText = $"{damage.Min.ToString("F1")} - {damage.Max.ToString("F1")}";
                }

                string hpText;
                if (hp.Type == PropertyType.Constant)
                {
                    hpText = hp.Value.ToString("F1");
                }
                else
                {
                    hpText = $"{hp.Min.ToString("F1")} - {hp.Max.ToString("F1")}";
                }

                DrawLabel(damageText, damageTextStyle, data.behavior.transform.position);
                DrawLabel(hpText, hpTextStyle, data.behavior.transform.position - Camera.main.transform.up * 0.5f);
            }
        }

        protected void DrawLabel(string text, GUIStyle style, Vector3 position)
        {
            var camera = Camera.main.transform;
            var multiplier = 50f / (camera.position - position).sqrMagnitude;

            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    Handles.Label(position + camera.right * i * multiplier + camera.up * j * multiplier, text, outlineTextStyle);
                }
            }

            Handles.Label(position, text, style);
        }

        protected class EnemyData
        {
            public EnemyBehavior behavior;
            public EnemyDefinition definition;
            public EnemyOverridesBehavior overrides;
        }
    }
}
