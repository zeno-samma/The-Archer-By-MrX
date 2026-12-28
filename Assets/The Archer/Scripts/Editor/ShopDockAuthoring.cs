using MrX.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class ShopDockAuthoring
    {
        private const string ScenePath = "Assets/The Archer/Scenes/Main Menu.unity";
        private const string DockPath = "Assets/The Archer/Prefabs/UI/Dock.prefab";
        private const string ShopPagePath = MenuPrefabAuthoring.Folder + "/Shop Page.prefab";
        private const string ShopDockPath = MenuPrefabAuthoring.Folder + "/Shop Dock Item.prefab";
        internal const string ShopIconPath = "Assets/The Archer/Sprites/UI/Main Menu/ui_dock_shop_market.png";

        [MenuItem("Tools/MrX Studio/Shop/Apply Shop Icon")]
        private static void ApplyShopIconFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(ApplyShopIcon);
        public static void ApplyShopIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(ShopIconPath);
            if (!icon) throw new System.InvalidOperationException("The Shop icon is missing.");
            var root = PrefabUtility.LoadPrefabContents(ShopDockPath);
            try
            {
                var tab = new SerializedObject(root.GetComponent<MainMenuDockItemBehavior>());
                var image = (UnityEngine.UI.Image)tab.FindProperty("iconImage").objectReferenceValue;
                image.sprite = icon;
                if (!PrefabUtility.SaveAsPrefabAsset(root, ShopDockPath))
                    throw new System.InvalidOperationException("Could not update the Shop dock prefab.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Tools/MrX Studio/Shop/Install Shop in Main Menu")]
        private static void InstallFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Install);
        public static void Install()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != ScenePath)
                throw new System.InvalidOperationException("Open Main Menu in Edit Mode before installing the Shop.");

            var pagePrefab = AssetDatabase.LoadAssetAtPath<MainMenuPageBehavior>(ShopPagePath);
            if (!pagePrefab || pagePrefab.PageType != MainMenuPageType.Shop)
                throw new System.InvalidOperationException("Build the Shop Page prefab first.");
            var tabPrefab = GetOrCreateDockItem();

            var screens = Object.FindObjectsByType<MainMenuScreenBehavior>(FindObjectsInactive.Include);
            int registered = 0;
            foreach (var screen in screens)
            {
                if (screen.gameObject.scene != scene) continue;
                InstallForScreen(screen, pagePrefab, tabPrefab);
                registered++;
            }

            if (registered == 0)
                throw new System.InvalidOperationException("No menu screens found in Main Menu.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("Failed to save the Shop registration.");
        }

        private static MainMenuDockItemBehavior GetOrCreateDockItem()
        {
            var existing = AssetDatabase.LoadAssetAtPath<MainMenuDockItemBehavior>(ShopDockPath);
            if (existing) return existing;

            var dock = AssetDatabase.LoadAssetAtPath<GameObject>(DockPath);
            var forge = FindTab(dock.GetComponentInChildren<MainMenuDockBehavior>(true), MainMenuPageType.Forge);
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(ShopIconPath);
            if (!forge || !icon)
                throw new System.InvalidOperationException("The Shop needs a valid dock template and icon.");

            var tab = Object.Instantiate(forge);
            try
            {
                tab.Configure(MainMenuPageType.Shop, "SHOP", icon);
                tab.gameObject.SetActive(true);
                var saved = PrefabUtility.SaveAsPrefabAsset(tab.gameObject, ShopDockPath);
                if (!saved) throw new System.InvalidOperationException("Could not save the Shop Dock Item prefab.");
                return saved.GetComponent<MainMenuDockItemBehavior>();
            }
            finally { Object.DestroyImmediate(tab.gameObject); }
        }

        private static void InstallForScreen(MainMenuScreenBehavior screen, MainMenuPageBehavior pagePrefab,
            MainMenuDockItemBehavior tabPrefab)
        {
            var menu = new SerializedObject(screen);
            var dock = (MainMenuDockBehavior)menu.FindProperty("dockBehavior").objectReferenceValue;
            var template = FindTab(dock, MainMenuPageType.Forge) ?? FindTab(dock, MainMenuPageType.Stages);
            if (!template) throw new System.InvalidOperationException($"No dock row found for {screen.name}.");

            var shop = System.Array.Find(screen.GetComponentsInChildren<MainMenuPageBehavior>(true),
                page => page.PageType == MainMenuPageType.Shop);
            if (!shop)
            {
                var page = (GameObject)PrefabUtility.InstantiatePrefab(pagePrefab.gameObject, dock.transform.parent);
                shop = page.GetComponent<MainMenuPageBehavior>();
                shop.transform.SetSiblingIndex(dock.transform.GetSiblingIndex());
                var rect = (RectTransform)shop.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            AddOnce(menu.FindProperty("pages"), shop);
            menu.ApplyModifiedPropertiesWithoutUndo();

            var tab = FindTab(dock, MainMenuPageType.Shop);
            if (!tab)
            {
                var added = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab.gameObject, template.transform.parent);
                tab = added.GetComponent<MainMenuDockItemBehavior>();
                tab.transform.SetAsLastSibling();
            }
            var dockData = new SerializedObject(dock);
            AddOnce(dockData.FindProperty("dockItems"), tab);
            dockData.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(dock);
        }

        private static MainMenuDockItemBehavior FindTab(MainMenuDockBehavior dock, MainMenuPageType page) =>
            System.Array.Find(dock.GetComponentsInChildren<MainMenuDockItemBehavior>(true), item => item.PageType == page);

        private static void AddOnce(SerializedProperty array, Object item)
        {
            for (int i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == item) return;
            array.arraySize++;
            array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = item;
        }
    }
}
