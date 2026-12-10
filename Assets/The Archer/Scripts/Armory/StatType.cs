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
        [UnityEngine.InspectorName("Nội lực tối đa (MaxMana)")]
        MaxMana = 19,
        [UnityEngine.InspectorName("Tấn công ngoại tối thiểu (BasePhysicalAttackMin)")]
        BasePhysicalAttackMin = 20,
        [UnityEngine.InspectorName("Tấn công ngoại tối đa (BasePhysicalAttackMax)")]
        BasePhysicalAttackMax = 21,
        [UnityEngine.InspectorName("Tấn công nội tối thiểu (BaseMagicAttackMin)")]
        BaseMagicAttackMin = 22,
        [UnityEngine.InspectorName("Tấn công nội tối đa (BaseMagicAttackMax)")]
        BaseMagicAttackMax = 23,
        [UnityEngine.InspectorName("Vật công ngoại (PhysicalAttack)")]
        PhysicalAttack = 24,
        [UnityEngine.InspectorName("Vật công nội (MagicAttack)")]
        MagicAttack = 25,
        [UnityEngine.InspectorName("Vật công nội (%) (MagicAttackPercent)")]
        MagicAttackPercent = 26,
        [UnityEngine.InspectorName("Phản đòn cận chiến (%) (MeleeReflectPercent)")]
        MeleeReflectPercent = 27,
        [UnityEngine.InspectorName("Hồi sinh lực theo chu kỳ (LifeRecoveryPerInterval)")]
        LifeRecoveryPerInterval = 28,
        [UnityEngine.InspectorName("Hồi nội lực theo chu kỳ (ManaRecoveryPerInterval)")]
        ManaRecoveryPerInterval = 29,
        [UnityEngine.InspectorName("Thể lực tối đa (MaxStamina)")]
        MaxStamina = 30,
        [UnityEngine.InspectorName("Tốc độ xuất chiêu hệ ngoại công (PhysicalAttackSpeedRating)")]
        PhysicalAttackSpeedRating = 31,
        [UnityEngine.InspectorName("Giảm thời gian bị bỏng (BurnDurationReduction)")]
        BurnDurationReduction = 32,
        [UnityEngine.InspectorName("Giảm thời gian bị suy yếu (WeakenDurationReduction)")]
        WeakenDurationReduction = 33,
        [UnityEngine.InspectorName("Giảm thời gian bị làm chậm (SlowDurationReduction)")]
        SlowDurationReduction = 34,
        [UnityEngine.InspectorName("Giảm thời gian bị thương (HurtDurationReduction)")]
        HurtDurationReduction = 35,
        [UnityEngine.InspectorName("Giảm thời gian bị choáng (StunDurationReduction)")]
        StunDurationReduction = 36,
        [UnityEngine.InspectorName("Kháng tất cả")]
        AllResistance = 37,
        [UnityEngine.InspectorName("Tỷ lệ sinh lực tối đa (%)")]
        MaxLifePercent = 38,
        [UnityEngine.InspectorName("Tỷ lệ nội lực tối đa (%)")]
        MaxManaPercent = 39,
        [UnityEngine.InspectorName("Sát thương nhận chuyển thành nội lực (%)")]
        DamageTakenToManaPercent = 40,
        [UnityEngine.InspectorName("Tấn công cơ bản của vũ khí")]
        WeaponBaseAttack = 41,
        [UnityEngine.InspectorName("Phát huy tấn công cơ bản của vũ khí (%)")]
        WeaponBaseAttackPercent = 42,
        [UnityEngine.InspectorName("Sát thương chí mạng (%)")]
        CriticalDamageBonusPercent = 43,
        [UnityEngine.InspectorName("Hiệu suất hồi phục sinh lực (%)")]
        LifeRecoveryEfficiencyPercent = 44,
        [UnityEngine.InspectorName("Hiệu suất hồi phục nội lực (%)")]
        ManaRecoveryEfficiencyPercent = 45,
        [UnityEngine.InspectorName("Giảm sát thương chí mạng nhận vào (%)")]
        CriticalDamageTakenReductionPercent = 46,
        [UnityEngine.InspectorName("Xác suất bị thương (HurtChanceReduction)")]
        HurtChanceReduction = 47,
        [UnityEngine.InspectorName("Xác suất bị làm chậm (SlowChanceReduction)")]
        SlowChanceReduction = 48,
        [UnityEngine.InspectorName("Xác suất bị bỏng (BurnChanceReduction)")]
        BurnChanceReduction = 49,
        [UnityEngine.InspectorName("Xác suất bị choáng (StunChanceReduction)")]
        StunChanceReduction = 50,
        [UnityEngine.InspectorName("Xác suất bị suy yếu (WeakenChanceReduction)")]
        WeakenChanceReduction = 51,
    }
}
