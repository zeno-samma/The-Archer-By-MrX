using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using MrX.Progression;
using MrX.UI;
using MrX.UI.Armory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    [InitializeOnLoad]
    internal static class EquipmentSpritePlaytest
    {
        private const string MenuPath = "Tools/MrX Studio/Playtests/Equipment Sprite Effects";
        private const string MainMenu = "Assets/The Archer/Scenes/Main Menu.unity";
        private const string Folder = "Assets/Equipment Sprite Playtest/Editor/";
        private const string OverlayPath = Folder + "Equipment Sprite Overlay.prefab";
        private const string AtlasPath = Folder + "Equipment Sprite Frames.png";
        private const string ItemFolder = "Assets/The Archer/Scriptables/Armory/Items/Equipment Sets/ArcBorn Bosses/";
        private const string Active = "MrX.EquipmentSpritePlaytest.Active";
        private const string PreviousScene = "MrX.EquipmentSpritePlaytest.PreviousScene";
        private const int FramesPerTier = 16;
        private const int Tiers = 5;
        private const int FrameSize = 128;
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly FieldInfo BagCells = typeof(ArmoryDashboard).GetField("cells", PrivateInstance);
        private static readonly Type CellType = typeof(ArmoryDashboard).GetNestedType("Cell", BindingFlags.NonPublic);
        private static readonly FieldInfo CellButton = CellType.GetField("button");
        private static readonly FieldInfo CellItem = CellType.GetField("item");
        private static readonly FieldInfo CardIcon = typeof(ArmoryCardBehavior).GetField("iconImage", PrivateInstance);
        private static readonly Dictionary<Transform, RawImage> Overlays = new();
        private static readonly (string path, int level, bool equipped)[] Samples =
        {
            ("Stage 01 - Catus/Common/Sunwood Bow", 4, true),
            ("Stage 04 - Ancient Golem/Rare/Ancient Golem Boots - Rare", 8, true),
            ("Stage 08 - Skeleton Warrior/Common/Bone Vanguard Armor - Common", 12, true),
            ("Stage 09 - Skeleton Rogue/Uncommon/Bone Stalker Helm - Uncommon", 14, true),
            ("Stage 10 - Skeleton Mage/Rare/Bone Sovereign Necklace - Rare", 16, true),
            ("Stage 01 - Catus/Common/Sunhide Bracers", 4, false),
            ("Stage 04 - Ancient Golem/Rare/Ancient Golem Bow - Rare", 8, false),
            ("Stage 08 - Skeleton Warrior/Uncommon/Bone Vanguard Ring - Uncommon", 12, false),
            ("Stage 09 - Skeleton Rogue/Rare/Bone Stalker Armor - Rare", 14, false),
            ("Stage 10 - Skeleton Mage/Rare/Bone Sovereign Talisman - Rare", 16, false),
        };

        private static RawImage overlayPrefab;
        private static bool seeded, shown;
        private static double enteredPlay, seededAt, nextDraw;

        static EquipmentSpritePlaytest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Update;
        }

        [MenuItem(MenuPath, true)]
        private static bool CanStart() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetSceneByPath(MainMenu).isLoaded;

        [MenuItem(MenuPath)]
        private static void StartFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Start);
        private static void Start()
        {
            foreach (var sample in Samples) LoadItem(sample.path, sample.level);
            AuthorOverlay();
            Debug.Log(VerificationSession.Begin());
            SessionState.SetString(PreviousScene, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(Active, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenu);
            EditorApplication.EnterPlaymode();
        }

        private static void AuthorOverlay()
        {
            if (!(AssetImporter.GetAtPath(AtlasPath) is TextureImporter importer))
                throw new InvalidOperationException("The reviewed equipment sprite frames are missing.");
            if (importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None ||
                importer.textureCompression != TextureImporterCompression.Uncompressed || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = FrameSize * FramesPerTier;
                importer.SaveAndReimport();
            }
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            if (!atlas || atlas.width != FramesPerTier * FrameSize || atlas.height != Tiers * FrameSize)
                throw new InvalidOperationException("Unexpected dimensions for the reviewed equipment sprite frames.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(OverlayPath)) return;

            var root = new GameObject("Equipment Sprite Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            try
            {
                root.layer = LayerMask.NameToLayer("UI");
                var image = root.GetComponent<RawImage>();
                image.texture = atlas;
                image.raycastTarget = false;
                image.rectTransform.anchorMin = Vector2.zero;
                image.rectTransform.anchorMax = Vector2.one;
                image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
                if (!PrefabUtility.SaveAsPrefabAsset(root, OverlayPath))
                    throw new InvalidOperationException("Could not author the trial sprite overlay.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static ItemData LoadItem(string path, int level)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(ItemFolder + path + ".asset");
            if (!item || EquipmentEnhancementRules.MaximumLevel(item) < level)
                throw new InvalidOperationException($"Invalid trial item or level: {path} +{level}.");
            return item;
        }

        private static void Seed(MainMenuScreenBehavior menu, ArmoryManager armory)
        {
            var changeXp = typeof(PlayerProgression).GetMethod("ChangeDeveloperXp", BindingFlags.Static | BindingFlags.NonPublic);
            changeXp.Invoke(null, new object[] { PlayerXpCurve.MaxTotalXp, false });
            foreach (var (path, level, equipped) in Samples)
            {
                var item = LoadItem(path, level);
                if (!armory.IsItemUnlocked(item)) armory.UnlockItem(item);
                var saved = armory.GetItemSaveList().Single(entry => entry.Id == item.Id);
                saved.Level = level;
                if (saved.IsEquipped != equipped && !armory.TrySetItemEquipped(item.Id, equipped))
                    throw new InvalidOperationException($"Could not set the trial loadout for {item.ItemName}.");
            }
            if (!(menu.CurrentPage is MainMenuArmoryPageBehavior) && !menu.OpenPage(MainMenuPageType.Armory))
                throw new InvalidOperationException("Could not open the trial Armory.");
            overlayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OverlayPath).GetComponent<RawImage>();
            GameController.SaveManager.Save(false);
            seededAt = EditorApplication.timeSinceStartup;
            seeded = true;
        }

        private static void Update()
        {
            if (!EditorApplication.isPlaying || !SessionState.GetBool(Active, false) || (shown && EditorApplication.isPaused)) return;
            double now = EditorApplication.timeSinceStartup;
            if (now < nextDraw) return;
            nextDraw = now + .055;

            try
            {
                var menu = GameController.MainMenuScreenBehavior;
                var armory = GameController.ArmoryManager;
                if (!seeded)
                {
                    if (menu && menu.CurrentPage && menu.IsDockEnabled && armory && armory.EquippedHero && Time.frameCount >= 3)
                        Seed(menu, armory);
                    else if (now - enteredPlay > 25)
                        throw new InvalidOperationException("The isolated trial could not load the menu.");
                    return;
                }
                if (!menu || !(menu.CurrentPage is MainMenuArmoryPageBehavior page)) return;
                var dashboard = page.GetComponentInChildren<ArmoryDashboard>();
                if (!dashboard) return;

                int frame = Mathf.FloorToInt(Time.unscaledTime * 10) % FramesPerTier;
                int bag = 0, worn = 0;
                foreach (var cell in (IEnumerable)BagCells.GetValue(dashboard))
                {
                    var button = (Button)CellButton.GetValue(cell);
                    if (!button || !button.gameObject.activeInHierarchy) continue;
                    if (ShowFrame(button.transform, null, (ItemSaveData)CellItem.GetValue(cell), frame)) bag++;
                }
                foreach (var card in page.GetComponentsInChildren<ItemCardBehavior>())
                {
                    var icon = (Image)CardIcon.GetValue(card);
                    if (icon && ShowFrame(icon.transform.parent, icon.transform, card.SaveData, frame)) worn++;
                }

                if (!shown && bag >= 5 && worn >= 5 && now - seededAt > .72)
                {
                    shown = true;
                    Canvas.ForceUpdateCanvases();
                    EditorApplication.isPaused = true;
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    Debug.Log($"Equipment sprite playtest ready: {bag} items in the bag and {worn} equipped. Isolated profile.");
                }
                else if (!shown && now - seededAt > 15)
                    throw new InvalidOperationException($"Missing visible sprite trial items: bag={bag}, equipped={worn}.");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.ExitPlaymode();
            }
        }

        private static bool ShowFrame(Transform parent, Transform foreground, ItemSaveData item, int frame)
        {
            Overlays.TryGetValue(parent, out var image);
            int level = item?.Level ?? 0;
            if (level < 4)
            {
                if (image) image.enabled = false;
                return false;
            }
            if (!image)
            {
                int index = foreground ? foreground.GetSiblingIndex() : 0;
                image = UnityEngine.Object.Instantiate(overlayPrefab, parent, false);
                image.name = "Equipment Sprite Overlay";
                image.transform.SetSiblingIndex(index);
                Overlays[parent] = image;
            }

            int row = level >= 16 ? 4 : level >= 14 ? 3 : level >= 12 ? 2 : level >= 8 ? 1 : 0;
            float width = FramesPerTier * FrameSize;
            float height = Tiers * FrameSize;
            image.uvRect = new Rect((frame * FrameSize + .5f) / width, ((Tiers - row - 1) * FrameSize + .5f) / height,
                (FrameSize - 1) / width, (FrameSize - 1) / height);
            image.enabled = true;
            return true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Active, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                enteredPlay = EditorApplication.timeSinceStartup;
                nextDraw = 0;
            }
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                Overlays.Clear();
                seeded = shown = false;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(PreviousScene, ""));
            SessionState.EraseString(PreviousScene);
            SessionState.EraseBool(Active);
            Debug.Log(VerificationSession.End());
        }
    }
}
