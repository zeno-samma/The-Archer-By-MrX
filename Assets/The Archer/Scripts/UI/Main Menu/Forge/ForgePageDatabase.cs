using MrX.Armory;
using TMPro;
using UnityEngine;

namespace MrX.UI
{
    [CreateAssetMenu(menuName = "MrX Studio/Forge/Page Database", fileName = "Forge Page Database")]
    public class ForgePageDatabase : ScriptableObject
    {
        public const string ResourcePath = "Forge Page Database";
        [InspectorName("Dữ liệu trang bị")]
        public ArmoryDatabase armory;
        [InspectorName("Hình ô")]
        public Sprite slotSprite;
        [InspectorName("Vật liệu của ô")]
        public Material slotMaterial;
        [InspectorName("Biểu tượng Lò Rèn")]
        public Sprite forgeIcon;
        [InspectorName("Biểu tượng đồng vàng")]
        public Sprite coinIcon;
        [InspectorName("Biểu tượng cài đặt")]
        public Sprite settingsIcon;
        [InspectorName("Hình nút rèn")]
        public Sprite forgeButtonSprite;
        [InspectorName("Hình nút bị khóa")]
        public Sprite disabledButtonSprite;
        [InspectorName("Hình tròn")]
        public Sprite circleSprite;
        [InspectorName("Phông chữ")]
        public TMP_FontAsset font;
        [InspectorName("Hình cái đe"), Tooltip("Để trống thì dùng hình búa có sẵn.")]
        public Sprite anvilIllustration;
    }
}
