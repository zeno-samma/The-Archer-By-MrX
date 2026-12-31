using UnityEngine;

namespace MrX.Upgrades
{
    public enum UpgradeType
    {
        [InspectorName("CritChance · Tỉ lệ chí mạng")] CritChance = 0,
        [InspectorName("HPRecovery · Hồi phục sau đợt")] HPRecovery = 1,
        [InspectorName("BaseHp · Tăng sinh lực")] BaseHp = 2,
        [InspectorName("DodgeChance · Tỉ lệ né tránh")] DodgeChance = 3,
        [InspectorName("Shield · Giáp kiên cố")] Shield = 4,
        [InspectorName("Revive · Hồi sinh")] Revive = 5,
        [InspectorName("AttackSpeed · Đòn đánh nhanh")] AttackSpeed = 6,
        [InspectorName("MorePower · Bùng nổ sức mạnh")] MorePower = 7,
        [InspectorName("MoveSpeed · Tăng nhanh nhẹn")] MoveSpeed = 8,
    }
}