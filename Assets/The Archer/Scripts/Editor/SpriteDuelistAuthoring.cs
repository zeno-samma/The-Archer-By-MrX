using System;
using MrX.Drop;
using MrX.Enemy;
using MrX.StatusEffects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MrX.EditorTools
{
    public static class SpriteDuelistAuthoring
    {
        public const string PrefabPath = "Assets/The Archer/Prefabs/Enemies/Simple Enemies/Sprite Duelist.prefab";
        private const string DonorPath = "Assets/The Archer/Prefabs/Enemies/Skeletons/Skeleton Minion.prefab";
        private const string ArtPath = "Assets/The Archer/Sprites/Sprites Sheet/enemy192";
        private const string ShadowPath = "Assets/The Archer/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprite/Demo/Demo_Character/Character_Shadow01.png";
        private const string HealthbarPath = "Assets/The Archer/Prefabs/Enemies/Enemy Healthbar.prefab";
        private const float HealthbarHeight = 2.9f;
        private const string SpawnMenu = "Tools/MrX Studio/Enemies/Spawn Sprite Duelist in Current Room";
        private static readonly int[] LocomotionDirections = { 5, 6, 7, 8, 1, 2, 3, 4 };
        // The combat stance faces forward in source folder 08.
        private static readonly int[] CombatDirections = { 4, 5, 6, 7, 8, 1, 2, 3 };
        private static readonly (string Property, string Folder, int Frames, float Interval)[] Clips =
        {
            ("idle", "Idle", 12, .09f),
            ("combatIdle", "Idle_Combat", 12, .09f),
            ("walk", "Walk", 16, .06f),
            ("attack", "Attack_01", 15, .07f),
            ("attack2", "Attack_02", 15, .07f),
            ("hit", "Hurt", 6, .06f),
            ("death", "Death", 16, .08f),
        };

        [MenuItem("Tools/MrX Studio/Enemies/Create or Update Sprite Duelist Prefab")]
        private static void BuildFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Build);
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Leave Play Mode before authoring the enemy prefab.");

            ImportFrames();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = CreatePrefab();
            else
            {
                var root = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    var component = root.GetComponent<DirectionalSpriteAnimator>();
                    var renderer = (SpriteRenderer)new SerializedObject(component)
                        .FindProperty("spriteRenderer").objectReferenceValue;
                    ConfigureSpriteAnimator(component, renderer);
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            Register(prefab);
            Selection.activeGameObject = prefab;
        }

        [MenuItem(SpawnMenu)]
        private static void SpawnInCurrentRoomFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(SpawnInCurrentRoom);
        public static void SpawnInCurrentRoom()
        {
            if (!CanSpawn()) return;
            var player = StageController.Player;
            for (int i = 0; i < 8; i++)
            {
                var direction = Quaternion.Euler(0, 45f * i, 0) * Vector3.forward;
                var sample = player.Position + direction * 4f;
                if (!NavMesh.SamplePosition(sample, out var point, 1.15f, NavMesh.AllAreas)) continue;
                var enemy = StageController.Room.SpawnAdditionalEnemy(EnemyType.SpriteDuelist, point.position,
                    Quaternion.LookRotation(-direction));
                Selection.activeGameObject = enemy.gameObject;
                return;
            }

            Debug.LogWarning("Could not find a spot on the current room's NavMesh for Sprite Duelist.");
        }

        [MenuItem(SpawnMenu, true)]
        private static bool CanSpawn() => Application.isPlaying && StageController.Room != null && StageController.Room.IsLoaded &&
            StageController.Player != null && StageController.Player.IsAlive &&
            StageController.EnemiesSpawner?.EnemiesDatabase.GetEnemy(EnemyType.SpriteDuelist) != null;

        private static GameObject CreatePrefab()
        {
            var donor = Require<GameObject>(DonorPath).GetComponent<SkeletonEnemyBehavior>();
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer < 0) throw new InvalidOperationException("Missing Enemy layer.");
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("Sprite Duelist") { layer = enemyLayer };
                SceneManager.MoveGameObjectToScene(root, preview);
                var rigidbody = root.AddComponent<Rigidbody>();
                rigidbody.useGravity = false;
                rigidbody.isKinematic = true;
                var collider = root.AddComponent<CapsuleCollider>();
                collider.isTrigger = true;
                collider.center = new Vector3(0, .85f, 0);
                collider.height = 1.7f;
                collider.radius = .39f;

                var agent = root.AddComponent<NavMeshAgent>();
                agent.enabled = false;
                agent.radius = .43f;
                agent.height = 1.75f;
                agent.speed = 2.85f;
                agent.acceleration = 32f;
                agent.stoppingDistance = 1.1f;
                agent.updateRotation = false;
                var navigation = new SerializedObject(root.AddComponent<NavmeshNavigationHandler>());
                navigation.FindProperty("navmeshAgent").objectReferenceValue = agent;
                navigation.ApplyModifiedPropertiesWithoutUndo();

                var graphics = CreateChild(root.transform, "Graphics");
                var renderer = ConfigureGraphics(graphics);
                var spriteAnimator = root.AddComponent<DirectionalSpriteAnimator>();
                ConfigureSpriteAnimator(spriteAnimator, renderer);
                var status = ConfigureStatusEffects(root, donor, renderer, spriteAnimator, out var renderers);
                var health = (GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(HealthbarPath), root.transform);
                health.transform.localPosition = Vector3.up * HealthbarHeight;

                var source = new SerializedObject(donor);
                var donorWarning = (SkeletonAttackWarning)source.FindProperty("warning").objectReferenceValue;
                var warning = Object.Instantiate(donorWarning.gameObject, root.transform, false).GetComponent<SkeletonAttackWarning>();
                warning.name = "Sword Attack Warning";

                var duelist = new SerializedObject(root.AddComponent<SpriteDuelistEnemyBehavior>());
                duelist.FindProperty("enemyCollider").objectReferenceValue = collider;
                duelist.FindProperty("navigationHandler").objectReferenceValue = navigation.targetObject;
                duelist.FindProperty("graphicsObject").objectReferenceValue = graphics.gameObject;
                duelist.FindProperty("healthbar").objectReferenceValue = health.GetComponent<HealthbarBehavior>();
                duelist.FindProperty("statusEffectsHandler").objectReferenceValue = status;
                duelist.FindProperty("renderersHandler").objectReferenceValue = renderers;
                duelist.FindProperty("spriteAnimator").objectReferenceValue = spriteAnimator;
                duelist.FindProperty("warning").objectReferenceValue = warning;
                duelist.FindProperty("useHitRimEffect").boolValue = false;
                duelist.FindProperty("useKnockback").boolValue = false;
                duelist.FindProperty("baseHealth").FindPropertyRelative("value").floatValue = 95;
                duelist.FindProperty("baseDamage").FindPropertyRelative("value").floatValue = 7.5f;
                foreach (string field in new[] { "targetRingPrefab", "getHitSound", "deathSound", "attackSound" })
                    duelist.FindProperty(field).objectReferenceValue = source.FindProperty(field).objectReferenceValue;
                duelist.ApplyModifiedPropertiesWithoutUndo();

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (prefab == null) throw new InvalidOperationException("Could not save Sprite Duelist.");
                return prefab;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static SpriteRenderer ConfigureGraphics(Transform graphics)
        {
            var sprite = CreateChild(graphics, "Directional Sprite").gameObject.AddComponent<SpriteRenderer>();
            sprite.spriteSortPoint = SpriteSortPoint.Pivot;

            var shadow = CreateChild(graphics, "Ground Shadow").gameObject.AddComponent<SpriteRenderer>();
            shadow.sprite = Require<Sprite>(ShadowPath);
            shadow.color = new Color(.08f, .13f, .15f, .65f);
            shadow.sortingOrder = -1;
            var bounds = shadow.sprite.bounds.size;
            shadow.transform.localScale = new Vector3(1.03f / bounds.x, .48f / bounds.y, 1f);
            shadow.transform.localPosition = new Vector3(0, .02f, 0);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            return sprite;
        }

        private static string FramePath(string folder, int direction, int frame) =>
            $"{ArtPath}/{folder}/huong_{direction:00}/frame_{frame:0000}.png";

        private static void ImportFrames()
        {
            var footPivot = new Vector2(.5f, .33125f);
            var settings = new TextureImporterSettings();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var clip in Clips)
                foreach (int direction in LocomotionDirections)
                for (int frame = 1; frame <= clip.Frames; frame++)
                {
                    string path = FramePath(clip.Folder, direction, frame);
                    if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                        throw new InvalidOperationException($"Missing enemy192 frame: {path}");

                    importer.ReadTextureSettings(settings);
                    if (importer.textureType == TextureImporterType.Sprite &&
                        importer.spriteImportMode == SpriteImportMode.Single &&
                        importer.spritePixelsPerUnit == 62f &&
                        settings.spriteAlignment == (int)SpriteAlignment.Custom &&
                        settings.spritePivot == footPivot) continue;

                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.spritePixelsPerUnit = 62f;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = footPivot;
                    settings.spriteGenerateFallbackPhysicsShape = false;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        private static void ConfigureSpriteAnimator(DirectionalSpriteAnimator component, SpriteRenderer renderer)
        {
            renderer.sprite = Require<Sprite>(FramePath("Idle", 1, 1));
            var data = new SerializedObject(component);
            data.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            foreach (var clip in Clips)
            {
                var sourceDirections = clip.Property is "idle" or "walk" ? LocomotionDirections : CombatDirections;
                var animation = data.FindProperty(clip.Property);
                animation.FindPropertyRelative("frameSeconds").floatValue = clip.Interval;
                var directions = animation.FindPropertyRelative("directions");
                directions.arraySize = sourceDirections.Length;
                for (int direction = 0; direction < sourceDirections.Length; direction++)
                {
                    var frames = directions.GetArrayElementAtIndex(direction).FindPropertyRelative("frames");
                    frames.arraySize = clip.Frames;
                    for (int frame = 0; frame < frames.arraySize; frame++)
                        frames.GetArrayElementAtIndex(frame).objectReferenceValue = Require<Sprite>(
                            FramePath(clip.Folder, sourceDirections[direction], frame + 1));
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static StatusEffectsHandler ConfigureStatusEffects(GameObject root, EnemyBehavior donor, SpriteRenderer sprite,
            DirectionalSpriteAnimator animator, out DirectionalSpriteRenderers renderers)
        {
            renderers = root.AddComponent<DirectionalSpriteRenderers>();
            var display = new SerializedObject(renderers);
            display.FindProperty("spriteAnimator").objectReferenceValue = animator;
            var items = display.FindProperty("renderers");
            items.arraySize = 1;
            items.GetArrayElementAtIndex(0).objectReferenceValue = sprite;
            display.ApplyModifiedPropertiesWithoutUndo();

            var status = root.AddComponent<StatusEffectsHandler>();
            var source = (StatusEffectsHandler)new SerializedObject(donor).FindProperty("statusEffectsHandler").objectReferenceValue;
            EditorUtility.CopySerialized(source, status);
            var bound = new SerializedObject(status);
            bound.FindProperty("renderersHandler").objectReferenceValue = renderers;
            bound.ApplyModifiedPropertiesWithoutUndo();
            return status;
        }

        private static void Register(GameObject prefab)
        {
            var asset = EnemiesDatabase.LoadTrialDatabase();
            if (asset == null) throw new InvalidOperationException("Missing the Trial Enemies Database.");
            if (asset.GetEnemy(EnemyType.SpriteDuelist) != null) return;

            var data = new SerializedObject(asset);
            var entries = data.FindProperty("enemies");
            entries.arraySize++;
            var entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("enemyType").intValue = (int)EnemyType.SpriteDuelist;
            entry.FindPropertyRelative("name").stringValue = "Sprite Duelist (2.5D)";
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("isBoss").boolValue = false;
            entry.FindPropertyRelative("bossChestRewards").objectReferenceValue = null;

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
            amount.FindPropertyRelative("value").intValue = 2;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        private static Transform CreateChild(Transform parent, string name)
        {
            var child = new GameObject(name) { layer = parent.gameObject.layer };
            SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static T Require<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ??
            throw new InvalidOperationException($"Missing asset {path}.");
    }
}
