using UnityEngine;

namespace MrX.Currency
{
    [System.Serializable]
    public class CurrencyData
    {
        [InspectorName("Mã loại tiền"), Tooltip("Được lưu trong hồ sơ người chơi nên không đổi sau khi phát hành.")]
        [SerializeField] string id;
        public string ID => id;

        [InspectorName("Tên")]
        [SerializeField] string name;
        public string Name => name;

        [InspectorName("Biểu tượng")]
        [SerializeField] Sprite icon;
        public Sprite Icon => icon;

        [InspectorName("Chỉ có ở ví lâu dài"), Tooltip("Bật thì loại tiền này không có ví tạm trong trận.")]
        [SerializeField] bool menuOnly;
        public bool MenuOnly => menuOnly;
    }
}
