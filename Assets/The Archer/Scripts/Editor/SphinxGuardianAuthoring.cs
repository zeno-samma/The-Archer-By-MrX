using System;
using System.Linq;
using MrX.Audio;
using MrX.Drop;
using MrX.Enemy;
using MrX.Rewards;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace MrX.EditorTools
{
    internal static class SphinxGuardianAuthoring
    {
        public const string PrefabPath = "Assets/The Archer/Prefabs/Enemies/Bosses/Sphinx Guardian.prefab";
        public const string PaintedAtlasFolder = "Assets/The Archer/Sprites/Sprites Sheet/Sphinx Guardian/Painted";
        private const string ChestPath = "Assets/The Archer/Scriptables/Boss Chest Rewards/Default Boss Chest.asset";

        private static readonly (string Property, string Atlas, int FrameCount, float FrameSeconds, int ImpactFrame)[] Animations =
        {
            ("idle", "Idle", 1, .18f, 0),
            ("combatIdle", "CombatIdle", 1, .13f, 0),
            ("walk", "Walk", 4, .18f, 0),
            ("attack", "Attack_01", 4, .12f, 2),
            ("attack2", "Attack_02", 4, .14f, 2),
            ("hit", "Hurt", 4, .068f, 0),
            ("death", "Death", 4, .14f, 0),
        };

        [MenuItem("Tools/MrX Studio/Enemies/Create or Update Sphinx Guardian Prefab")]
        private static void BuildFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Build);
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before updating the Sphinx Guardian prefab.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var root = PrefabUtility.LoadPrefabContents(prefab == null ? SpriteDuelistAuthoring.PrefabPath : PrefabPath);
            try
            {
                var animator = root.GetComponent<DirectionalSpriteAnimator>();
                BindAnimations(animator);
                if (prefab == null) ConfigureBoss(root);
                prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (prefab == null) throw new InvalidOperationException("Could not save the Sphinx Guardian prefab.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            Register(prefab);
            Selection.activeGameObject = prefab;
        }

        private static void ConfigureBoss(GameObject root)
        {
            root.name = "Sphinx Guardian";
            var duelist = root.GetComponent<SpriteDuelistEnemyBehavior>();
            var source = new SerializedObject(duelist);
            var boss = new SerializedObject(root.AddComponent<SphinxGuardianEnemyBehavior>());
            foreach (string field in new[]
            {
                "enemyCollider", "navigationHandler", "renderersHandler", "statusEffectsHandler",
                "healthbar", "graphicsObject", "targetRingPrefab", "spawnSound", "getHitSound",
                "deathSound", "spriteAnimator", "warning", "useHitRimEffect", "useKnockback",
            })
                boss.CopyFromSerializedProperty(source.FindProperty(field));

            var strikeAudio = source.FindProperty("attackSound").objectReferenceValue;
            boss.FindProperty("clawSound").objectReferenceValue = strikeAudio;
            boss.FindProperty("roarSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioData>(
                "Assets/The Archer/Scriptables/Audio/Enemies/Mask/Mask Wave Attack.asset");
            boss.FindProperty("impactParticlePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/The Archer/VFX/Enemies/Mask/vfx_mask_wave_hit.prefab");
            boss.FindProperty("baseHealth").FindPropertyRelative("value").floatValue = 1800f;
            boss.FindProperty("baseDamage").FindPropertyRelative("value").floatValue = 23f;
            boss.ApplyModifiedPropertiesWithoutUndo();

            var warning = (SkeletonAttackWarning)boss.FindProperty("warning").objectReferenceValue;
            warning.name = "Sphinx Attack Warning";
            foreach (var line in warning.GetComponentsInChildren<LineRenderer>(true))
            {
                line.startWidth = .085f;
                line.endWidth = .085f;
            }

            var capsule = root.GetComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.15f, 0f);
            capsule.height = 2.3f;
            capsule.radius = 1.05f;

            var agent = root.GetComponent<NavMeshAgent>();
            agent.radius = .78f;
            agent.height = 2.3f;
            agent.speed = 3.1f;
            agent.stoppingDistance = 2.25f;

            var healthbar = (HealthbarBehavior)boss.FindProperty("healthbar").objectReferenceValue;
            healthbar.transform.localPosition = Vector3.up * 4f;

            var shadow = root.transform.Find("Graphics/Ground Shadow");
            if (shadow != null)
                shadow.localScale = Vector3.Scale(shadow.localScale, new Vector3(2.6f, 2.8f, 1f));

            Object.DestroyImmediate(duelist);
        }

        private static void BindAnimations(DirectionalSpriteAnimator animator)
        {
            var data = new SerializedObject(animator);
            Sprite idleSouth = null;
            foreach (var animation in Animations)
            {
                string path = $"{PaintedAtlasFolder}/{animation.Atlas}.png";
                var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>()
                    .ToDictionary(sprite => sprite.name, StringComparer.Ordinal);
                var clip = data.FindProperty(animation.Property);
                clip.FindPropertyRelative("frameSeconds").floatValue = animation.FrameSeconds;
                clip.FindPropertyRelative("impactSpriteIndex").intValue = animation.ImpactFrame;
                var directions = clip.FindPropertyRelative("directions");
                directions.arraySize = 8;
                for (int i = 0; i < directions.arraySize; i++)
                {
                    var direction = (DirectionalSpriteAnimator.Direction)i;
                    var frames = directions.GetArrayElementAtIndex(i).FindPropertyRelative("frames");
                    frames.arraySize = animation.FrameCount;
                    for (int frame = 0; frame < animation.FrameCount; frame++)
                    {
                        string name = $"{direction}_{frame + 1:00}";
                        if (!sprites.TryGetValue(name, out var sprite))
                            throw new InvalidOperationException($"Missing Sphinx sprite '{name}' in {path}.");

                        frames.GetArrayElementAtIndex(frame).objectReferenceValue = sprite;
                        if (animation.Property == "idle" && name == "S_01") idleSouth = sprite;
                    }
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            var renderer = (SpriteRenderer)data.FindProperty("spriteRenderer").objectReferenceValue;
            renderer.sprite = idleSouth;
        }

        private static void Register(GameObject prefab)
        {
            var database = EnemiesDatabase.LoadTrialDatabase();
            if (database == null) throw new InvalidOperationException("Missing the Trial Enemies Database.");
            if (database.GetEnemy(EnemyType.SphinxGuardian) != null) return;

            var data = new SerializedObject(database);
            var entries = data.FindProperty("enemies");
            entries.arraySize++;
            var entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("enemyType").intValue = (int)EnemyType.SphinxGuardian;
            entry.FindPropertyRelative("name").stringValue = "Sphinx Guardian";
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("isBoss").boolValue = true;
            entry.FindPropertyRelative("bossChestRewards").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BossChestRewards>(ChestPath);

            var drops = entry.FindPropertyRelative("drops");
            drops.arraySize = 1;
            var drop = drops.GetArrayElementAtIndex(0);
            drop.FindPropertyRelative("dropType").intValue = (int)DropType.XPGem;
            drop.FindPropertyRelative("itemData").objectReferenceValue = null;
            var zones = drop.FindPropertyRelative("hpZones");
            zones.arraySize = 1;
            var zone = zones.GetArrayElementAtIndex(0);
            zone.FindPropertyRelative("chance").floatValue = 100f;
            zone.FindPropertyRelative("hp").floatValue = 1f;
            var amount = zone.FindPropertyRelative("dropAmount");
            amount.FindPropertyRelative("propertyType").intValue = 0;
            amount.FindPropertyRelative("value").intValue = 18;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(database);
        }
    }
}
