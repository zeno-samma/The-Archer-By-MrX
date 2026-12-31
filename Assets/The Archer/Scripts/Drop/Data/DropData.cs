using UnityEngine;

namespace MrX.Drop
{
    [System.Serializable]
    public class DropData
    {
        public DropData() { }
        public DropData(DropType type, GameObject prefab, int poolSize)
        {
            dropType = type; this.prefab = prefab; initialPoolSize = poolSize;
            canPickUpManually = true; waveEndAutomaticPickUp = true; roomEndAutomaticPickUp = true;
        }
        [InspectorName("Loại vật phẩm rơi")]
        [SerializeField] protected DropType dropType;
        public DropType DropType => dropType;

        [InspectorName("Mô hình")]
        [SerializeField] protected GameObject prefab;
        public GameObject Prefab => prefab;

        [InspectorName("Số bản tạo sẵn"), Tooltip("Tạo trước để không khựng khi rơi nhiều.")]
        [SerializeField] protected int initialPoolSize = 10;
        public int InitialPoolSize => initialPoolSize;

        [InspectorName("Chạm vào để nhặt")]
        [SerializeField] protected bool canPickUpManually;

        [InspectorName("Tự nhặt khi xong đợt")]
        [Tooltip("This drop is picked up automatically when the wave is finished")]
        [SerializeField] protected bool waveEndAutomaticPickUp;

        [InspectorName("Tự nhặt khi xong phòng"), Tooltip("Tự nhặt sau đợt cuối của phòng.")]
        [SerializeField] protected bool roomEndAutomaticPickUp;

        public bool CanPickUpManually => canPickUpManually;
        public bool WaveEndAutomaticPickUp => waveEndAutomaticPickUp;
        public bool RoomEndAutomaticPickUp => roomEndAutomaticPickUp;
    }
}
