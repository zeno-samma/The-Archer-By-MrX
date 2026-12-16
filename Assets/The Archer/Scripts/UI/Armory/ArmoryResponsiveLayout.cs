using UnityEngine;
using UnityEngine.UI;
using MrX.UI.Armory;
using Screen = UnityEngine.Device.Screen;

namespace MrX.UI
{
    [DisallowMultipleComponent]
    public sealed class ArmoryResponsiveLayout : MonoBehaviour
    {
        [SerializeField] private Image backdrop;
        [SerializeField] private RectTransform hero;
        [SerializeField] private RectTransform stats;
        [SerializeField] private RectTransform inventory;

        // Compatibility for older prefab and scene instances.
        [SerializeField, HideInInspector] private RectTransform slots;
        [SerializeField, HideInInspector] private RectTransform inventoryViewport;
        [SerializeField, HideInInspector] private ArmoryDashboard dashboard;

        [Tooltip("Đặt nhóm ô trang bị giữa thanh chỉ số và túi. Kích thước và khoảng cách từng ô lấy từ prefab.")]
        [SerializeField] private bool slotsBelowStats;
        [SerializeField, Min(0)] private float slotRowPadding = 14f;
        [SerializeField] private float headerHeight = 215;
        [SerializeField] private float dockHeight = 232;
        [SerializeField] private float statsHeight = 145;
        [SerializeField] private float floorHeight = 112;
        [SerializeField, Range(0, 1)] private float floorOnSprite = .41f;
        [SerializeField, Range(0, 1)] private float showcaseFraction = .32f;
        [SerializeField] private Vector2 showcaseHeightRange = new Vector2(565, 765);

        private readonly Vector3[] corners = new Vector3[4];
        private RectTransform page;
        private Canvas rootCanvas;
        private Vector2 previousSize;
        private float previousPixelWidth;
        private float previousDpi;
        private bool applied;
        private bool childReferencesResolved;
        private RectTransform resolvedHero;
        private RectTransform resolvedInventory;
        private RectTransform resolvedSlots;
        private ArmoryHeroPanel resolvedHeroPanel;
        private ScrollRect resolvedInventoryScroll;
        private ArmoryDashboard resolvedDashboard;

        public RectTransform SlotGroup
        {
            get { ResolveChildReferences(); return resolvedSlots; }
        }

        public ScrollRect InventoryScroll
        {
            get { ResolveChildReferences(); return resolvedInventoryScroll; }
        }

        private void ResolveChildReferences()
        {
            if (childReferencesResolved && resolvedHero == hero && resolvedInventory == inventory) return;
            childReferencesResolved = true;
            resolvedHero = hero;
            resolvedInventory = inventory;

            resolvedDashboard = GetComponent<ArmoryDashboard>();
            if (!resolvedDashboard) resolvedDashboard = dashboard;

            resolvedHeroPanel = hero ? hero.GetComponentInChildren<ArmoryHeroPanel>(true) : null;
            resolvedSlots = resolvedHeroPanel ? resolvedHeroPanel.SlotGroup : null;
            if (!resolvedSlots || resolvedSlots == hero || !resolvedSlots.IsChildOf(hero))
                resolvedSlots = slots;

            resolvedInventoryScroll = resolvedDashboard ? resolvedDashboard.InventoryScroll : null;
            if (inventory && (!resolvedInventoryScroll || !resolvedInventoryScroll.transform.IsChildOf(inventory)))
            {
                resolvedInventoryScroll = inventoryViewport && inventoryViewport.IsChildOf(inventory)
                    ? inventoryViewport.GetComponent<ScrollRect>() : null;
                if (!resolvedInventoryScroll)
                    resolvedInventoryScroll = inventory.GetComponentInChildren<ScrollRect>(true);
            }
        }

        private void OnValidate()
        {
            applied = false;
        }

        private void OnEnable()
        {
            page = (RectTransform)transform;
            var canvas = GetComponentInParent<Canvas>();
            rootCanvas = canvas ? canvas.rootCanvas : null;
            childReferencesResolved = false;
            applied = false;
        }

        private void LateUpdate()
        {
            var scroll = InventoryScroll;
            var viewport = scroll && scroll.viewport ? scroll.viewport : inventoryViewport;
            if (!backdrop || !hero || !SlotGroup || !stats || !inventory || !viewport || !resolvedDashboard)
                return;

            Vector2 size = page.rect.size;
            if (size.x <= 0 || size.y <= 0) return;

            if (!applied || size != previousSize)
            {
                applied = true;
                previousSize = size;
                ApplyLayout(size);
                resolvedDashboard.MarkDirty();
            }

            viewport.GetWorldCorners(corners);
            var camera = rootCanvas && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
            float pixelWidth = Mathf.Abs(RectTransformUtility.WorldToScreenPoint(camera, corners[2]).x
                - RectTransformUtility.WorldToScreenPoint(camera, corners[0]).x);
            float dpi = Screen.dpi > 0 ? Screen.dpi : 160;
            if (pixelWidth > 0 && (pixelWidth != previousPixelWidth || dpi != previousDpi))
            {
                previousPixelWidth = pixelWidth;
                previousDpi = dpi;
                resolvedDashboard.SetColumns(Mathf.Clamp(Mathf.FloorToInt(pixelWidth * 160f / (48f * dpi)), 1, 5));
            }
        }

        public void ApplyLayout(Vector2 size)
        {
            var slotGroup = SlotGroup;
            if (!backdrop || !hero || !slotGroup || !stats || !inventory || size.x <= 0 || size.y <= 0) return;

            float showcaseHeight = Mathf.Clamp(size.y * showcaseFraction, showcaseHeightRange.x, showcaseHeightRange.y);
            float statsTop = size.y - showcaseHeight;
            float statsBottom = statsTop - statsHeight;
            float standY = statsTop + floorHeight;

            if (backdrop.sprite)
            {
                float height = size.x * backdrop.sprite.rect.height / backdrop.sprite.rect.width;
                float centerY = Mathf.Clamp(standY + height * (.5f - floorOnSprite),
                    size.y - height * .5f, statsTop + height * .5f);
                ResponsiveFrame.Place(backdrop.rectTransform, new Vector2(size.x * .5f, centerY),
                    new Vector2(size.x, height));
            }

            ResponsiveFrame.Place(hero, new Vector2(size.x * .5f, standY), hero.sizeDelta);
            Rect slotBounds = resolvedHeroPanel
                ? resolvedHeroPanel.GetAuthoredSlotBounds()
                : Rect.MinMaxRect(-385f, -11f, 385f, 367f);
            float availableHeight = showcaseHeight - headerHeight - 26f;
            float horizontalExtent = Mathf.Max(-slotBounds.xMin, slotBounds.xMax);
            float slotScale = Mathf.Clamp01((size.x * .5f - 16f) / Mathf.Max(1f, horizontalExtent));
            float slotOrigin;
            float inventoryTop = statsBottom - 14f;
            if (slotsBelowStats)
            {
                slotOrigin = statsBottom - slotRowPadding - slotBounds.yMax * slotScale;
                inventoryTop = slotOrigin + slotBounds.yMin * slotScale - slotRowPadding;
            }
            else
            {
                slotScale = Mathf.Min(slotScale, Mathf.Max(0, availableHeight) / Mathf.Max(1f, slotBounds.height));
                slotOrigin = Mathf.Clamp(standY,
                    statsTop + 18f - slotBounds.yMin * slotScale,
                    size.y - headerHeight - 8f - slotBounds.yMax * slotScale);
            }
            var slotOffset = new Vector2(0, slotOrigin - standY);
            slotGroup.anchoredPosition = slotOffset;
            slotGroup.localScale = Vector3.one * slotScale;

            ResponsiveFrame.Place(stats, new Vector2(size.x * .5f, statsTop - statsHeight * .5f),
                new Vector2(size.x - 40f, statsHeight));
            float inventoryHeight = Mathf.Max(1, inventoryTop - dockHeight);
            ResponsiveFrame.Place(inventory, new Vector2(size.x * .5f, dockHeight + inventoryHeight * .5f),
                new Vector2(size.x - 24f, inventoryHeight));
        }
    }
}
