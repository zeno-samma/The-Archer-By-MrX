using UnityEngine;

namespace MrX.Abilities
{
    public enum AbilityType
    {
        // Weapon Abilities
        [InspectorName("Weapon_BouncyShot · Đạn bật tường")] Weapon_BouncyShot = 0,
        [InspectorName("Weapon_RearShot · Bắn về sau")] Weapon_RearShot = 1,
        [InspectorName("Weapon_Sniper · Bắn tỉa")] Weapon_Sniper = 2,
        [InspectorName("Weapon_QuickShot · Bắn nhanh")] Weapon_QuickShot = 3,
        [InspectorName("Weapon_CloseCombat · Cận chiến")] Weapon_CloseCombat = 4,
        [InspectorName("Weapon_PiercingStrike · Đạn xuyên địch")] Weapon_PiercingStrike = 5,
        [InspectorName("Weapon_FrontProjectile · Bắn thêm đạn thẳng")] Weapon_FrontProjectile = 6,
        [InspectorName("Weapon_Ricochet · Đạn nảy")] Weapon_Ricochet = 7,
        [InspectorName("Weapon_SplitShot · Đạn tách")] Weapon_SplitShot = 8,
        [InspectorName("Weapon_FlyingWeapon · Vũ khí bay")] Weapon_FlyingWeapon = 9,
        [InspectorName("Weapon_DiagonalShot · Bắn chéo")] Weapon_DiagonalShot = 10,
        [InspectorName("Weapon_TraversingShot · Đạn xuyên vật cản")] Weapon_TraversingShot = 11,
        [InspectorName("Weapon_Bullseye · Bắn trúng hồng tâm")] Weapon_Bullseye = 12,
        [InspectorName("Weapon_MultiShot · Bắn liên tiếp")] Weapon_MultiShot = 13,

        // Elemental Abilities
        [InspectorName("Elemental_Freeze · Đóng băng")] Elemental_Freeze = 14,
        [InspectorName("Elemental_Shock · Sét giật")] Elemental_Shock = 15,
        [InspectorName("Elemental_Ignite · Thiêu đốt")] Elemental_Ignite = 16,
        [InspectorName("Elemental_Poison · Trúng độc")] Elemental_Poison = 17,
        [InspectorName("Elemental_MeteorStrike · Thiên thạch giáng")] Elemental_MeteorStrike = 18,
        [InspectorName("Elemental_MeteorRain · Mưa thiên thạch")] Elemental_MeteorRain = 19,
        [InspectorName("Elemental_IgniteEnhancement · Tăng cường thiêu đốt")] Elemental_IgniteEnhancement = 20,
        [InspectorName("Elemental_PoisonEnhancement · Tăng cường độc")] Elemental_PoisonEnhancement = 21,
        [InspectorName("Elemental_ShockEnhancement · Tăng cường điện giật")] Elemental_ShockEnhancement = 22,
        [InspectorName("Elemental_FreezeEnhancement · Tăng cường đóng băng")] Elemental_FreezeEnhancement = 23,
        [InspectorName("Elemental_UltimateMeteor · Thiên thạch tối thượng")] Elemental_UltimateMeteor = 24,

        // Stat Abilities
        [InspectorName("Stat_MinorAttackSpeedBoost · Tăng nhẹ tốc đánh")] Stat_MinorAttackSpeedBoost = 25,
        [InspectorName("Stat_BossSlayer · Diệt trùm")] Stat_BossSlayer = 26,
        [InspectorName("Stat_MinorHealthBoost · Tăng nhẹ sinh lực")] Stat_MinorHealthBoost = 27,
        [InspectorName("Stat_MinorSpeedIncrease · Tăng nhẹ tốc di chuyển")] Stat_MinorSpeedIncrease = 28,
        [InspectorName("Stat_MinorPowerBoost · Tăng nhẹ sức công")] Stat_MinorPowerBoost = 29,
        [InspectorName("Stat_Starfall · Mưa sao")] Stat_Starfall = 30,
        [InspectorName("Stat_MinorSwiftness · Tăng nhẹ nhanh nhẹn")] Stat_MinorSwiftness = 31,
        [InspectorName("Stat_CriticalStrike · Đòn chí mạng")] Stat_CriticalStrike = 32,
        [InspectorName("Stat_LuckyCharm · Bùa may mắn")] Stat_LuckyCharm = 33,
        [InspectorName("Stat_FourLeafClover · Cỏ bốn lá")] Stat_FourLeafClover = 34,
        [InspectorName("Stat_MediumPower · Tăng vừa sức công")] Stat_MediumPower = 35,
        [InspectorName("Stat_TitanForm · Hóa khổng lồ")] Stat_TitanForm = 36,
        [InspectorName("Stat_GnomeForm · Hóa tí hon")] Stat_GnomeForm = 37,
        [InspectorName("Stat_MajorSwiftness · Tăng mạnh tốc đánh")] Stat_MajorSwiftness = 38,
        [InspectorName("Stat_MajorHealthBoost · Tăng mạnh sinh lực")] Stat_MajorHealthBoost = 39,
        [InspectorName("Stat_MajorPowerBoost · Tăng mạnh sức công")] Stat_MajorPowerBoost = 40,
        [InspectorName("Stat_Trifecta · Cường hóa bộ ba")] Stat_Trifecta = 41,

        // Spirit Abilities
        [InspectorName("Spirit_PoisonSpirit · Tinh linh độc")] Spirit_PoisonSpirit = 42,
        [InspectorName("Spirit_FireSpirit · Tinh linh lửa")] Spirit_FireSpirit = 43,
        [InspectorName("Spirit_ShockSpirit · Tinh linh sét")] Spirit_ShockSpirit = 44,
        [InspectorName("Spirit_FreezeSpirit · Tinh linh băng")] Spirit_FreezeSpirit = 45,
        [InspectorName("Spirit_SpiritEnhancement · Tăng cường tinh linh")] Spirit_SpiritEnhancement = 46,
        [InspectorName("Spirit_SpiritRage · Tinh linh cuồng nộ")] Spirit_SpiritRage = 47,
        [InspectorName("Spirit_SpiritLord · Tinh linh tối thượng")] Spirit_SpiritLord = 48,

        // Orb Abilities
        [InspectorName("Orb_VampiricOrbs · Quả cầu hút máu")] Orb_VampiricOrbs = 49,
        [InspectorName("Orb_IceOrbs · Quả cầu băng")] Orb_IceOrbs = 50,
        [InspectorName("Orb_FireOrbs · Quả cầu lửa")] Orb_FireOrbs = 51,
        [InspectorName("Orb_PoisonOrbs · Quả cầu độc")] Orb_PoisonOrbs = 52,
        [InspectorName("Orb_ShockOrbs · Quả cầu sét")] Orb_ShockOrbs = 53,
        [InspectorName("Orb_OrbEnhancement · Tăng cường quả cầu")] Orb_OrbEnhancement = 54,
        [InspectorName("Orb_LaserOrbs · Quả cầu laze")] Orb_LaserOrbs = 55,
        [InspectorName("Orb_UltimateOrbs · Quả cầu tối thượng")] Orb_UltimateOrbs = 56,

        // Defensive Abilities
        [InspectorName("Defence_KilltoHeal · Hạ địch hồi máu")] Defence_KilltoHeal = 57,
        [InspectorName("Defence_Heal · Hồi máu")] Defence_Heal = 58,
        [InspectorName("Defence_Protector · Hộ vệ")] Defence_Protector = 59,
        [InspectorName("Defence_PowerHeal · Hồi máu tăng sức mạnh")] Defence_PowerHeal = 60,
        [InspectorName("Defence_Cure · Hồi phục hoàn toàn")] Defence_Cure = 61,
        [InspectorName("Defence_HealEnhancement · Tăng cường hồi máu")] Defence_HealEnhancement = 62,
        [InspectorName("Defence_SecondChance · Cơ hội thứ hai")] Defence_SecondChance = 63,
        [InspectorName("Defence_StrongAura · Hào quang hộ thân")] Defence_StrongAura = 64,
        [InspectorName("Defence_SafetyBubble · Bong bóng bảo hộ")] Defence_SafetyBubble = 65,

        //Buff Abilities
        [InspectorName("Buff_RageStar · Sao cuồng nộ")] Buff_RageStar = 66,
        [InspectorName("Buff_PainfulPower · Sức mạnh từ thương tích")] Buff_PainfulPower = 67,
        [InspectorName("Buff_InvulnerabilityStar · Sao bất tử")] Buff_InvulnerabilityStar = 68,
        [InspectorName("Buff_Rage · Cuồng nộ")] Buff_Rage = 69,
        [InspectorName("Buff_Combo · Liên kích")] Buff_Combo = 70,
        [InspectorName("Buff_PerfectStance · Thế đứng hoàn hảo")] Buff_PerfectStance = 71,

        //Endgame Abilities
        [InspectorName("Endgame_CommonHeal · Hồi máu thường")] Endgame_CommonHeal = 72,
        [InspectorName("Endgame_RareHeal · Hồi máu hiếm")] Endgame_RareHeal = 73,
        [InspectorName("Endgame_MysticHeal · Hồi máu thần bí")] Endgame_MysticHeal = 74,
        [InspectorName("Endgame_LegendaryHeal · Hồi máu huyền thoại")] Endgame_LegendaryHeal = 75,
        [InspectorName("Endgame_CommonCoins · Vàng thường")] Endgame_CommonCoins = 76,
        [InspectorName("Endgame_RareCoins · Vàng hiếm")] Endgame_RareCoins = 77,
        [InspectorName("Endgame_MysticCoins · Vàng thần bí")] Endgame_MysticCoins = 78,
        [InspectorName("Endgame_LegendaryCoins · Vàng huyền thoại")] Endgame_LegendaryCoins = 79,

    }
}