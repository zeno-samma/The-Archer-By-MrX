using MrX.Currency;
using TMPro;
using UnityEngine;

namespace MrX.UI
{
    [CreateAssetMenu(menuName = "MrX Studio/Armory/Dashboard", fileName = "Armory Dashboard Database")]
    public class ArmoryDashboardDatabase : ScriptableObject
    {
        public const string ResourcePath = "Armory Dashboard Database";
        [InspectorName("Số ô mỗi lần mở rộng túi")]
        [Min(1)] public int expansionSlots = 10;
        [InspectorName("Số ô túi tối đa")]
        [Min(40)] public int maximumCapacity = 200;
        [InspectorName("Giá mỗi lần mở rộng")]
        public Price expansionPrice = new Price("gold", 100);
        [InspectorName("Hình ô")]
        public Sprite slotSprite;
        [InspectorName("Hình ô trống")]
        public Sprite emptySlotIcon;
        [InspectorName("Hình ổ khóa")]
        public Sprite lockIcon;
        [InspectorName("Hình nút xanh")]
        public Sprite blueButton;
        [InspectorName("Hình nút vàng")]
        public Sprite yellowButton;
        [InspectorName("Hình nút xám")]
        public Sprite grayButton;
        [InspectorName("Vật liệu của ô")]
        public Material slotMaterial;
        [InspectorName("Phông chữ")]
        public TMP_FontAsset font;
    }
}
