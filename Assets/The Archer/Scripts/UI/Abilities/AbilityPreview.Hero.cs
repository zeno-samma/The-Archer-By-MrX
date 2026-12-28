using UnityEngine;

namespace MrX.Abilities.UI
{
    internal sealed partial class AbilityPreview
    {
        private bool BindHero()
        {
            switch (Level)
            {
                case MinorAttackSpeedBoostAbilityLevel x:
                    return Boost(Rate, Speed, x.AttackSpeedMultiplier, (Previous as MinorAttackSpeedBoostAbilityLevel)?.AttackSpeedMultiplier);
                case MinorHealthBoostAbilityLevel x:
                    return Boost(Health, MaxHP, x.MaxHPMultiplier, (Previous as MinorHealthBoostAbilityLevel)?.MaxHPMultiplier);
                case MajorHealthBoostAbilityLevel x:
                    return Boost(Health, MaxHP, x.MaxHPMultiplier, (Previous as MajorHealthBoostAbilityLevel)?.MaxHPMultiplier);
                case MinorSpeedIncreaseAbilityLevel x:
                    return Boost(Move, MoveSpeed, x.MovementSpeedMultiplier, (Previous as MinorSpeedIncreaseAbilityLevel)?.MovementSpeedMultiplier);
                case MinorPowerBoostAbilityLevel x:
                    return Boost(Power, Attack, x.AttackDamageMultiplier, (Previous as MinorPowerBoostAbilityLevel)?.AttackDamageMultiplier);
                case MediumPowerAbilityLevel x:
                    return Boost(Power, Attack, x.AttackDamageMultiplier, (Previous as MediumPowerAbilityLevel)?.AttackDamageMultiplier);
                case MajorPowerBoostAbilityLevel x:
                    return Boost(Power, Attack, x.AttackDamageMultiplier, (Previous as MajorPowerBoostAbilityLevel)?.AttackDamageMultiplier);
                case BossSlayerAbilityLevel x:
                    float boss = stats.DamageToBossesMultiplierStat.Value;
                    Row(T("Đánh trùm","Against bosses"), P(boss), P(boss * x.DamageToBossesMultiplier));
                    return Show(T("Đánh trùm","Against bosses"), Delta(x.DamageToBossesMultiplier), Damage, T("Quái thường\ngiữ nguyên","No change vs.\nnormal enemies"), "", "",
                        T("Chỉ tăng sát thương khi mục tiêu là trùm.", "Only applies when the target is a boss."));
                case StarfallAbilityLevel x:
                    float factor = x.StarsSpawnIntervalMultiplier;
                    string next = "";
                    foreach (var type in Data.Prerequisites)
                    {
                        var active = StageController.AbilitiesManager.GetAcquiredAbility(type);
                        float wait = active switch
                        {
                            RageStarAbilityBehavior star => star.AbilityLevel.StarSpawnInterval,
                            InvulnerabilityStarAbilityBehavior star => star.AbilityLevel.StarSpawnInterval,
                            _ => 0
                        };
                        if (wait <= 0) continue;
                        wait *= stats.StarSpawnIntervalMultiplierStat.Value;
                        Row(T("Chu kỳ sao", "Star interval"), Seconds(wait), Seconds(wait * factor));
                        next = Pair(N(wait), N(wait * factor));
                    }
                    if (Rows.Count == 0) Row(Cooldown, P(1), P(factor));
                    return Show(T("Chờ sao","Star interval"), next == "" ? Delta(factor) : next, next == "" ? "" : T("giây","seconds"),
                        T("Phải nhặt sao","Collect a star"), Cooldown + " " + Delta(factor), "",
                        T("Sao xuất hiện nhanh hơn. Thời gian hiệu lực của mỗi sao giữ nguyên.", "Stars appear sooner. Their effects last just as long."));
                case MinorSwiftnessAbilityLevel x:
                    var old = Previous as MinorSwiftnessAbilityLevel;
                    return Swiftness(x.AttackSpeedMultiplier / (old?.AttackSpeedMultiplier ?? 1), x.MovementSpeedMultiplier / (old?.MovementSpeedMultiplier ?? 1));
                case MajorSwiftnessAbilityLevel x:
                    return Swiftness(x.AttackSpeedMultiplier, x.MovementSpeedMultiplier);
                case CriticalStrikeAbilityLevel x:
                    float mult = stats.CritDamageMultiplierStat.Value;
                    string chance = ChanceChange(T("Tỉ lệ chí mạng","Crit chance"), Crit, x.CritChanceIncreasePercent);
                    Row(T("Hệ số chí mạng","Crit multiplier"), Times(mult), Times(mult * x.CritDamageMultiplier));
                    return Show(T("Tỉ lệ chí mạng","Crit chance"), chance, "", T("Sát thương\nchí mạng","Critical damage"), Times(x.CritDamageMultiplier), "",
                        T("Nhân hệ số sát thương chí mạng hiện có. Đòn thường giữ nguyên.", "Scales your existing critical damage multiplier. Normal hits are unchanged."));
                case LuckyCharmAbilityLevel x:
                    return Pickup(x.Chance, Health, MaxHP, x.MaxHPMultiplier);
                case FourLeafCloverAbilityLevel x:
                    int raw = stats.ChanceToIncreaseRarity.Value;
                    var activeClover = StageController.AbilitiesManager.GetAcquiredAbility(Data.AbilityType) as FourLeafCloverAbilityBehavior;
                    int before = Mathf.Clamp(raw, 0, 100);
                    int after = Mathf.Clamp(raw - (activeClover?.AbilityLevel.ChanceToIncreaseRarityPercent ?? 0) + x.ChanceToIncreaseRarityPercent, 0, 100);
                    string luck = T("May mắn", "Luck");
                    Row(luck, Points(before), Points(after));
                    string dodge = ChanceChange(T("Né cơ bản", "Base dodge"), Dodge, x.DodgeChancePercent - (activeClover?.AbilityLevel.DodgeChancePercent ?? 0));
                    return Show(luck, Pair(Points(before), Points(after)), "+" + Points(after - before),
                        T("Có thể nâng cả\nbộ thẻ lên 1 bậc", "Chance to raise\nall cards a tier"), T("Né ", "Dodge ") + dodge, "",
                        T("Mỗi lần lên cấp, may mắn cho một cơ hội nâng độ hiếm của cả bộ thẻ. Tối đa 100%. Chọn lại giữ nguyên độ hiếm.",
                          "Each level-up gives you one chance to raise all cards by one tier. Luck caps at 100%. Rerolls keep the same tier."));
                case TitanFormAbilityLevel x:
                    string power = Change(Power, Attack, x.AttackDamageMultiplier);
                    Change(Health, MaxHP, x.MaxHPMultiplier);
                    Change(Move, MoveSpeed, x.MovementSpeedMultiplier);
                    SizeRow(x.PlayerSizeMultiplier);
                    return Show(Power, Delta(x.AttackDamageMultiplier), power, T("Cỡ người ","Size ") + Delta(x.PlayerSizeMultiplier),
                        Health + " " + Delta(x.MaxHPMultiplier), Move + " " + Delta(x.MovementSpeedMultiplier),
                        T("Cơ thể lớn hơn và di chuyển chậm hơn. Tăng HP tối đa không hồi máu.", "You grow larger and move more slowly. Raising max HP does not heal you."));
                case GnomeFormAbilityLevel x:
                    string speed = Change(Rate, Speed, x.AttackSpeedMultiplier);
                    Change(Move, MoveSpeed, x.MovementSpeedMultiplier);
                    string evade = ChanceChange(T("Né cơ bản","Base dodge"), Dodge, x.DodgeChancePercent);
                    SizeRow(x.PlayerSizeMultiplier);
                    return Show(Rate, Delta(x.AttackSpeedMultiplier), speed, T("Cỡ người ","Size ") + Delta(x.PlayerSizeMultiplier),
                        Move + " " + Delta(x.MovementSpeedMultiplier) + "\n" + T("Né ","Dodge ") + evade, "",
                        T("Né cơ bản được tính trước khi xét độ chính xác của địch.", "Base dodge is shown before enemy accuracy is taken into account."));
                case TrifectaAbilityLevel x:
                    Change(Power, Attack, x.AttackDamageMultiplier);
                    Change(Rate, Speed, x.AttackSpeedMultiplier);
                    Change(Health, MaxHP, x.MaxHPMultiplier);
                    return Show(Power, Delta(x.AttackDamageMultiplier), "", "", Rate + " " + Delta(x.AttackSpeedMultiplier) + "\n" + Health + " " + Delta(x.MaxHPMultiplier), "",
                        T("Cả ba chỉ số tăng cùng lúc. HP hiện tại giữ nguyên.", "All three stats rise together. Current HP is unchanged."));
            }
            return false;
        }

        private string ChanceChange(string name, float before, float extra)
        {
            string start = Points(Mathf.Clamp(before, 0, 100)), end = Points(Mathf.Clamp(before + extra, 0, 100));
            Row(name, start, end);
            return Pair(start, end);
        }

        private void SizeRow(float factor)
            => Row(T("Kích thước", "Size"), P(stats.SizeStat.Value), P(stats.SizeStat.Value * factor), 0);

        private bool Swiftness(float speed, float move)
        {
            string first = Change(Rate, Speed, speed);
            string second = Change(Move, MoveSpeed, move);
            return Show(Rate, Delta(speed), first, Move + " " + Delta(move), second, "",
                T("Tốc đánh và tốc chạy cùng tăng. Các số trên tính từ chỉ số hiện tại.", "Your attack speed and movement speed both increase."));
        }

        private bool Pickup(float chance, string name, float current, float factor)
        {
            Add(Chance, P(chance));
            Change(name, current, factor);
            return Show(T("Nhặt đồ hồi máu","Health pickup"), P(chance), T("cơ hội","chance"), T("Mỗi lần trúng","On success"), name + " " + Delta(factor), "",
                T("Ví dụ khi kích hoạt một lần. Phải nhặt vật phẩm hồi máu. Hồi khi hạ địch hoặc hết đợt không tính.",
                  "Shown for one activation. Requires a healing pickup. Healing on kill or at wave end does not trigger it."));
        }

        private bool Boost(string name, float current, float factor, float? previous)
        {
            float old = previous ?? 1f;
            if (old <= 0) return false;
            float relative = factor / old;
            string numbers = Change(name, current, relative);
            string bonus = T("Thưởng từ thẻ", "Card bonus");
            Row(bonus, Delta(old), Delta(factor));
            if (name == Health)
            {
                Row(T("HP hiện tại", "Current HP"), H(HP), H(HP), 0);
                return Show(name, numbers, "+" + HealthGain(current, current * relative) + " HP", T("Vẫn còn ", "Still at ") + H(HP) + " HP\n" + T("Không hồi máu","No healing"), "", "",
                    T("Tăng giới hạn HP. Phần HP mới cần được hồi thêm.", "Raises max HP without restoring any HP."));
            }
            // On a level-up, a relative percentage would contradict the card bonus next to it. Show the amount instead.
            string gain = previous == null ? Delta(factor) : "+" + (name == Power
                ? A(StatNumber.Attack(current * relative) - StatNumber.Attack(current)) : N(current * (relative - 1)));
            return Show(name, numbers, gain, bonus, Pair(Delta(old), Delta(factor)), "",
                T("Thưởng mới thay thưởng cũ của thẻ này. Chỉ số không tính các hiệu ứng tạm thời đang bật.",
                  "The new bonus replaces this card's previous one. Stats leave out temporary effects that are active."));
        }
    }
}
