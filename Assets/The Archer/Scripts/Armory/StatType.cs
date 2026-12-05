namespace MrX
{
    public enum StatType
    {
        Damage,
        HP,
        AttackSpeed,
        MovementSpeed,
        HPRecovery,
        CriticalChance,
        DamageReduction,
        Accuracy,
        LifeRegeneration,
        [UnityEngine.InspectorName("Hồi thể lực mỗi 5 giây")]
        StaminaRecoveryPerFiveSeconds = 9,
        [UnityEngine.InspectorName("Vật công (%)")]
        PhysicalAttackPercent = 10,
        [UnityEngine.InspectorName("Tấn công ngoại")]
        BasePhysicalAttack = 11,
        [UnityEngine.InspectorName("Tấn công nội")]
        BaseMagicAttack = 12,
        [UnityEngine.InspectorName("Điểm né tránh")]
        DodgeRating = 13,
        [UnityEngine.InspectorName("Kháng hỏa")]
        FireResistance = 14,
        [UnityEngine.InspectorName("Kháng băng")]
        ColdResistance = 15,
        [UnityEngine.InspectorName("Kháng độc")]
        PoisonResistance = 16,
        [UnityEngine.InspectorName("Kháng lôi")]
        LightningResistance = 17,
        [UnityEngine.InspectorName("Kháng vật lý")]
        PhysicalResistance = 18,
    }
}
