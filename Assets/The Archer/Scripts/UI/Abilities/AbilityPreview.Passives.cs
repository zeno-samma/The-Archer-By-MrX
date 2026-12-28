using UnityEngine;

namespace MrX.Abilities.UI
{
    internal sealed partial class AbilityPreview
    {
        private bool BindPassives()
        {
            switch (Level)
            {
                case KillToHealAbilityLevel x:
                    var run = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
                    float cap = x.GetWaveHealLimit(run, MaxHP);
                    float amount = x.GetHealAmount(MaxHP, Healing, cap);
                    string quota = T("Trần mỗi đợt","Wave limit");
                    Add(Chance, P(x.HealChance));
                    Add(T("Mỗi lần hồi", "Per heal"), N(amount) + " HP");
                    Add(quota, N(cap) + " HP");
                    Add(T("Còn trong đợt", "Left this wave"), N(Mathf.Max(0,cap - run.KillToHealHPThisWave)) + " HP", 0);
                    return Show(T("Hạ địch","On kill"), "+" + N(amount) + " HP", P(x.HealChance) + T(" cơ hội"," chance"),
                        T("Tối đa","Up to"), N(cap) + T(" HP mỗi đợt"," HP per wave"), "",
                        T($"Hồi {P(x.MaxHealthProportionHeal)} HP tối đa của bạn sau thưởng hồi, làm tròn lên. Trần bằng {P(x.MaxHealPerWaveFraction)} HP tối đa đầu đợt, làm tròn lên. Chỉ tính phần thực hồi.",
                          $"Restores {P(x.MaxHealthProportionHeal)} of your max HP, rounded up after healing bonuses. Wave cap is {P(x.MaxHealPerWaveFraction)} of starting max HP, rounded up. Only actual healing counts."));
                case ProtectorAbilityLevel x:
                    string hp = Change(Health, MaxHP, x.MaxHPMultiplier);
                    Add(T("Bất tử","Invulnerable"), Seconds(x.InvincibilityDuration));
                    Add(Cooldown, Seconds(x.InvincibilityCooldown));
                    return Show(Health,Delta(x.MaxHPMultiplier),hp,T("Khi mất HP","After losing HP"),T("Bất tử ","Immune ") + Seconds(x.InvincibilityDuration),
                        T("Chờ ","Wait ") + Seconds(x.InvincibilityCooldown),
                        T("Đòn kích hoạt vẫn làm mất máu. Hết bất tử mới bắt đầu tính thời gian chờ.", "The triggering hit still hurts. Cooldown starts after invulnerability ends."));
                case PowerHealAbilityLevel x:
                    return Pickup(x.Chance, Power, Attack, x.AttackDamageMultiplier);
                case CureAbilityLevel x:
                    float healed = Mathf.Min(MaxHP - HP, MaxHP * Healing * x.MaxHealthProportionHeal);
                    Row(T("HP hiện tại","Current HP"),H(HP),H(HP + healed));
                    Change(Health, MaxHP, x.MaxHPMultiplier);
                    return Show(T("Hồi trước","Heal first"), "+" + HealthGain(HP, HP + healed) + " HP", T("rồi tăng trần","then raise cap"),
                        Health + " " + Delta(x.MaxHPMultiplier), H(HP + healed) + " / " + H(MaxHP * x.MaxHPMultiplier) + " HP", "",
                        T("Hồi theo giới hạn cũ trước khi tăng HP tối đa. Phần HP mới cần được hồi thêm.", "You heal before your max HP increases. The extra HP starts empty."));
                case HealEnhancementAbilityLevel x:
                    Change(Health, MaxHP, x.MaxHPMultiplier);
                    Change(T("Hiệu suất hồi","Healing"), Healing, x.HealingMultiplier);
                    return Show(Health, Delta(x.MaxHPMultiplier), "", "", T("Hồi máu ","Healing ") + Delta(x.HealingMultiplier),"",
                        T("Tăng lượng hồi máu nhận được. Giữ nguyên HP hiện tại.", "Increases incoming healing. Current HP stays the same."));
                case SecondChanceAbilityLevel x:
                    ChangeRevives(x.RevivesCount);
                    return Show(T("Khi bị hạ","On defeat"), "+" + x.RevivesCount, T("hồi sinh",EnglishNoun(x.RevivesCount, "revive")), T("Trong lượt này","This run"),"","",
                        T("Thêm cơ hội tiếp tục sau khi bị hạ.", "Adds another chance after defeat."));
                case StrongAuraAbilityLevel x:
                    Change(Power, Attack, x.AttackDamageMultiplier);
                    Row(T("Địch nhận","Enemy takes"),P(1),P(x.EnemyDamageReceivedMultiplierInsideRadius));
                    Add(T("Khi bước vào","On entry"), P(x.EnemyDamageMultiplierWhenEntering) + T(" công"," ATK"));
                    Add(T("Bán kính","Radius"), N(x.AbilityRadius));
                    return Show(T("Địch trong vùng","Enemies inside"), Delta(x.EnemyDamageReceivedMultiplierInsideRadius), T("sát thương nhận","damage taken"),
                        T("Vào vùng chịu\n","On entry\n") + P(x.EnemyDamageMultiplierWhenEntering) + T(" sức công"," ATK"),"",Power+" "+Delta(x.AttackDamageMultiplier),
                        T("Địch chịu một đòn khi bước vào hào quang và nhận thêm sát thương khi ở trong vùng.", "Enemies take one hit on entering the aura, then take increased damage while inside."));
                case SafetyBubbleAbilityLevel x:
                    Add(T("Đòn được chặn","Hits blocked"),N(x.HitsToDisableProtection));
                    return Show(T("Lá chắn","Shield"),N(x.HitsToDisableProtection) + T(" đòn"," " + EnglishNoun(x.HitsToDisableProtection, "hit")),"",T("Làm mới khi\nsang phòng","Resets in the\nnext room"),"","",
                        T("Không làm mới khi sang đợt quái tiếp theo trong cùng phòng.", "Does not refresh between waves in the same room."));
                case RageStarAbilityLevel x:
                    Change(Rate, Speed, x.AttackSpeedMultiplier);
                    string crit = ChanceChange(T("Chí mạng","Crit"), Crit, x.CritChangeIncreasePercent);
                    return Star(x.StarSpawnInterval, x.AbilityDuration, Delta(x.AttackSpeedMultiplier), Rate, T("Chí mạng ","Crit ") + crit);
                case PainfulPowerAbilityLevel x:
                    string atk = Change(Power, Attack, x.AttackDamageMultiplier);
                    Add(Duration, Seconds(x.AbilityDuration));
                    return Show(T("Khi mất máu","After a hit"), Delta(x.AttackDamageMultiplier),Power,Seconds(x.AbilityDuration),atk,"",
                        T("Trúng đòn mất HP sẽ kích hoạt. Trúng thêm làm mới thời gian, không cộng dồn sức công.", "Losing HP to a hit triggers this bonus. Further hits refresh the timer without stacking damage."));
                case InvulnerabilityStarAbilityLevel x:
                    return Star(x.StarSpawnInterval, x.AbilityDuration, Seconds(x.AbilityDuration), T("bất tử","invulnerable"), "");
                case RageAbilityLevel x:
                    Change(Power, Attack, x.AttackDamageMultiplier);
                    Change(Rate, Speed, x.AttackSpeedMultiplier);
                    string threshold = N(Mathf.Floor(MaxHP * x.AbilityStartHpProportion)) + " HP";
                    Add(T("Ngưỡng HP","Threshold"),threshold,0);
                    return Show("HP ≤ " + P(x.AbilityStartHpProportion),Delta(x.AttackDamageMultiplier),Power,T("Tối đa ","At most ") + threshold,Rate+" "+Delta(x.AttackSpeedMultiplier),"",
                        T("Bảng thể hiện chỉ số khi kích hoạt. Hồi vượt ngưỡng sẽ mất cả hai hiệu ứng.", "Shown while active. Healing above the threshold removes both boosts."));
                case ComboAbilityLevel x:
                    Change(Power, Attack, x.AttackDamageMultiplierPerEnemyKilled);
                    Change(PeakPower, Attack, x.MaxAttackDamageMultiplier);
                    Add(Duration,Seconds(x.AbilityDuration));
                    return Show(T("Mỗi lần hạ địch","Per kill"),Times(x.AttackDamageMultiplierPerEnemyKilled),Power,
                        T("Giữ ","Lasts ") + Seconds(x.AbilityDuration), T("Tối đa ","Up to ") + Times(x.MaxAttackDamageMultiplier),"",
                        T("Mỗi lần hạ địch nhân sức công và làm mới thời gian. Hết địch hoặc hết giờ sẽ mất chuỗi.", "Each kill multiplies attack and refreshes the timer. The chain ends on timeout or when no enemies remain."));
                case PerfectStanceAbilityLevel x when x.TimeDamageMultiplierCurve.length > 0 && x.TimeAttackSpeedMultiplierCurve.length > 0:
                    var damage = End(x.TimeDamageMultiplierCurve);
                    var speed = End(x.TimeAttackSpeedMultiplierCurve);
                    Change(Power, Attack, damage.value);
                    Change(Rate, Speed, speed.value);
                    string at = Seconds(Mathf.Max(damage.time, speed.time));
                    Add(T("Đạt tối đa","Time to max"),at);
                    return Show(T("Đứng yên","Stand still"), Delta(damage.value), T("công tối đa","max attack"),T("Đạt sau ","After ") + at,
                        Rate + " " + Delta(speed.value), T("Mất khi di chuyển","Resets on move"),
                        T("Cả hai chỉ số tăng dần khi đứng yên. Bảng thể hiện mức tối đa, di chuyển sẽ mất ngay.", "Both stats build up while standing still. The table shows peak values. Moving resets them."));
                case HealAbilityLevel x: return Heal(x.HealingProportion);
                case CommonHealAbilityLevel x: return Heal(x.HealingProportion);
                case RareHealAbilityLevel x: return Heal(x.HealingProportion);
                case MysticHealAbilityLevel x: return Heal(x.HealingProportion);
                case LegendaryHealAbilityLevel x: return Heal(x.HealingProportion);
                case CommonCoinsAbilityLevel x: return Coins(x.AmountOfCoins);
                case RareCoinsAbilityLevel x: return Coins(x.AmountOfCoins);
                case MysticCoinsAbilityLevel x: return Coins(x.AmountOfCoins);
                case LegendaryCoinsAbilityLevel x: return Coins(x.AmountOfCoins);
            }
            return false;
        }

        private static Keyframe End(AnimationCurve curve) => curve[curve.length - 1];

        private void ChangeRevives(int amount)
            => Row(T("Hồi sinh", "Revives"), N(stats.RevivesStat.Value), N(stats.RevivesStat.Value + amount));

        private bool Star(float wait, float duration, string value, string caption, string extra)
        {
            float interval = wait * stats.StarSpawnIntervalMultiplierStat.Value;
            Add(Duration, Seconds(duration));
            Add(T("Chu kỳ sao", "Star interval"), Seconds(interval));
            return Show(T("Nhặt sao","Collect a star"),value,caption,Every(interval),extra == "" ? "" : extra + "\n" + Seconds(duration),"",
                T("Phải nhặt sao để kích hoạt. Thời gian chờ sao mới khác với thời gian hiệu lực.", "Collect the star to trigger its effect. Spawn interval and effect duration are separate."));
        }

        private bool Heal(Float proportion)
        {
            // Accessing Float.Value would roll a second, unrelated random amount.
            float HealAt(float f) => Mathf.Min(Mathf.Max(0, MaxHP - HP), MaxHP * f * Healing);
            float min = HealAt(proportion.Min), max = HealAt(proportion.Max);
            string Span(string a, string b) => a == b ? a : a + "–" + b;
            Row(T("HP hiện tại","Current HP"),H(HP),Span(H(HP + min), H(HP + max)));
            Row(Health,H(MaxHP),H(MaxHP),0);
            return Show(T("Hồi ngay","Heal now"),"+" + Span(HealthGain(HP, HP + min).ToString(), HealthGain(HP, HP + max).ToString()), "HP",
                Span(N(proportion.Min * 100),N(proportion.Max * 100)) + "% " + Health,"","",
                T("Đã tính thưởng hồi máu và giới hạn ở lượng máu còn thiếu.", "Includes healing bonuses and is capped by missing HP."));
        }

        private bool Coins(int amount)
        {
            Add(T("Vàng trong lượt","Run gold"), "+" + amount);
            return Show(T("Nhận ngay","Gain now"), "+" + amount,T("vàng","gold"),T("Vào ví trong lượt","Run wallet"),"","",
                T("Cộng vào số vàng của lượt chơi này.", "Adds gold to your current run."));
        }
    }
}
