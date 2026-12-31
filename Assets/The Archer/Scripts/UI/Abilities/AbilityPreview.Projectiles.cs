using MrX.Localization;
using UnityEngine;

namespace MrX.Abilities.UI
{
    internal sealed partial class AbilityPreview
    {
        private bool BindProjectiles()
        {
            string kept = T("Giữ mỗi lần", "Per bounce");
            float side = strike == null ? 1f : strike.SidePower;
            string per = ByWeapon(T("Công mỗi mũi", "Per arrow"), T("Công mỗi tàn lửa", "Per ember"), T("Công mỗi lưỡi nhỏ", "Per small blade"));
            switch (Level)
            {
                case BouncyShotAbilityLevel x:
                    int bounces = stats.ArrowBounceCountStat.Value;
                    int target = bounces + x.BouncesCount - ((Previous as BouncyShotAbilityLevel)?.BouncesCount ?? 0);
                    string label = T("Bật tường", "Wall bounces");
                    Row(label, N(bounces), N(target));
                    float retention = stats.ArrowBounceDamageStat.Value * x.EachBounceDamageMultiplier /
                        ((Previous as BouncyShotAbilityLevel)?.EachBounceDamageMultiplier ?? 1);
                    Add(kept, P(retention));
                    if (target > 1) Add(T("Sau lần cuối","After last bounce"),P(Mathf.Pow(retention,target)));
                    return Show(label, Pair(N(bounces),N(target)),T("lần",""),kept,P(retention)+" "+Damage,"",
                        T("Mỗi lần bật tường giữ một phần sát thương ngay trước đó.", "Each bounce retains a fraction of the damage just before impact."));
                case RearShotAbilityLevel x:
                    var rear = Previous as RearShotAbilityLevel;
                    return AddArrows(ByWeapon(T("Bắn về sau","Rear arrows"), T("Rơi gần bạn","Near you"), T("Phóng về sau","Rear blades")),stats.RearArrowsCountStat.Value,x.BackArrowsCount-(rear?.BackArrowsCount??0),
                        x.BackArrowsDamageMultiplier*side,(rear?.BackArrowsDamageMultiplier??1)*side,stats.RearArrowDamageStat.StableValue*side);
                case DiagonalShotAbilityLevel x:
                    var diag = Previous as DiagonalShotAbilityLevel;
                    return AddArrows(ByWeapon(T("Chéo mỗi bên","Per side"), T("Rơi mỗi bên","Per side"), T("Chéo mỗi bên","Per side")),stats.DiagonalArrowsCountStat.Value,x.DiagonalArrowsCount-(diag?.DiagonalArrowsCount??0),
                        x.DiagonalArrowsDamageMultiplier*side,(diag?.DiagonalArrowsDamageMultiplier??1)*side,stats.DiagonalArrowDamageStat.StableValue*side);
                case FrontProjectileAbilityLevel x:
                    var front = Previous as FrontProjectileAbilityLevel;
                    return AddArrows(ByWeapon(T("Mũi bắn thẳng","Front arrows"), T("Cầu lửa","Fireballs"), T("Lưỡi đao trước","Front blades")),stats.FrontArrowsCountStat.Value,x.AdditionalFrontArrowsCount-(front?.AdditionalFrontArrowsCount??0),
                        x.FrontArrowsDamageMultiplier,front?.FrontArrowsDamageMultiplier??1,stats.FrontArrowDamageStat.StableValue,true);
                case SniperAbilityLevel x when x.DistanceDamageMultiplierCurve.length > 0:
                    var end = End(x.DistanceDamageMultiplierCurve);
                    Row(Damage,P(x.DistanceDamageMultiplierCurve.Evaluate(0)),P(end.value));
                    Add(T(ByWeapon("Quãng đường","Khoảng cách"),"Distance"),N(end.time));
                    return Show(ByWeapon(T("Bắn càng xa","Long shots"), T("Quái càng xa","Far targets")),Delta(end.value),T("tối đa","maximum"),
                        ByWeapon(T("Sau ","After ")+N(end.time)+T(" đơn vị bay"," units"), T("Từ ","From ")+N(end.time)+T(" đơn vị"," units")),"","",
                        ByWeapon(
                            T("Đạn bay càng xa càng mạnh. Cần đủ tầm bắn để đạt mức tối đa.", "Damage grows with distance traveled. Reaching the maximum requires enough range."),
                            T("Quái ở càng xa bạn, cầu lửa càng mạnh. Cần đủ tầm đánh để đạt mức tối đa.", "Fireballs hit harder the farther the target is from you. Reaching the maximum requires enough range."),
                            T("Quái ở càng xa bạn, lưỡi đao càng mạnh. Cần đủ tầm đánh để đạt mức tối đa.", "Blades hit harder the farther the target is from you. Reaching the maximum requires enough range.")));
                case QuickShotAbilityLevel x:
                    string rate = Change(Rate,Speed,x.AttackSpeedMultiplier);
                    Change(Power,Attack,x.AttackDamageMultiplier);
                    // Spells and blades ignore arrow size and spread.
                    if (strike != null)
                        return Show(Rate,Delta(x.AttackSpeedMultiplier),rate,"","", Power+" "+Delta(x.AttackDamageMultiplier),
                            T("Đánh nhanh hơn nhưng từng đòn yếu hơn.", "Faster attacks, but each hit is weaker."));
                    string size = T("Cỡ đạn","Shot size");
                    Change(size,stats.ArrowSizeStat.Value,x.ArrowSizeMultiplier);
                    Add(T("Góc tản thêm","Extra spread"),N(x.ArrowSpreadAngle)+"°",-1);
                    return Show(Rate,Delta(x.AttackSpeedMultiplier),rate,"","", Power+" "+Delta(x.AttackDamageMultiplier)+"\n"+size+" "+Delta(x.ArrowSizeMultiplier),
                        T("Đánh nhanh hơn nhưng từng mũi nhỏ và yếu hơn. Độ lệch thực tế còn tùy độ chính xác.", "Faster attacks with smaller, weaker arrows. Final spread depends on accuracy."));
                case CloseCombatAbilityLevel x:
                    string range = Change(T(ByWeapon("Tầm bắn","Tầm đánh"),"Range"),Range,x.ArrowRangeMultiplier);
                    Change(Power,Attack,x.AttackDamageMultiplier);
                    Change(Rate,Speed,x.AttackSpeedMultiplier);
                    return Show(T(ByWeapon("Tầm bắn còn","Tầm đánh còn"),"Range left"),P(x.ArrowRangeMultiplier),range+T(" đơn vị"," units"),"",
                        Power+" "+Delta(x.AttackDamageMultiplier)+"\n"+Rate+" "+Delta(x.AttackSpeedMultiplier),"",
                        T(ByWeapon("Bạn phải tới gần địch hơn để bắn trúng. Tầm bắn hiển thị theo đơn vị trong phòng.",
                            "Bạn phải tới gần địch hơn để đánh trúng. Tầm đánh hiển thị theo đơn vị trong phòng."), "Move closer to hit your target. Range is shown in room units."));
                case PiercingStrikeAbilityLevel x:
                    return SpecialShot(T("Xuyên địch","Piercing"), x.ArrowDamageMultiplier,
                        T("Đạn đi xuyên địch và tiếp tục bay. Điểm tách đạn có thể thay đổi.", "Shots pass through enemies. This can change where they split."));
                case TraversingShotAbilityLevel x:
                    return SpecialShot(T("Xuyên vật cản","Through cover"),x.AttackDamageMultiplier,
                        T("Đạn có thể xuyên vật cản trong phòng. Tường bao vẫn chặn đạn.", "Shots pass through obstacles inside the room. Boundary walls still block them."));
                case BullseyeAbilityLevel x:
                    return SpecialShot(T("Bám địch","Homing"),x.AttackDamageMultiplier,
                        T("Đạn đổi hướng khi bay nhưng vẫn có thể trượt.", "Shots turn toward enemies but can still miss."));
                case RicochetAbilityLevel x:
                    var prev = Previous as RicochetAbilityLevel;
                    int current = stats.ArrowRicochetCountStat.Value;
                    int count = current + x.ArrowRicochetCount - (prev?.ArrowRicochetCount ?? 0);
                    float balance = strike == null ? 1f : strike.BouncePower;
                    float kept0 = stats.ArrowRicochetDamageStat.Value * balance;
                    float keep = kept0 * x.EachRicochetDamageMultiplier / (prev?.EachRicochetDamageMultiplier ?? 1);
                    Row(T("Số lần nảy","Ricochets"),N(current),N(count));
                    Row(kept,current>0?P(kept0):"—",P(keep));
                    return Show(T("Nảy sang địch","Ricochets"), Pair(N(current),N(count)),T("lần",""),kept,P(keep)+" "+Damage,"",
                        strike == null
                            ? T("Cần có địch khác ở gần. Mỗi lần nảy giữ một phần sát thương của lần trúng trước.", "Requires another nearby target. Each ricochet retains a fraction of the last hit.")
                            : T($"Nảy sang địch chưa trúng trong {N(strike.BounceRange)} m. Mỗi lần nảy giữ một phần sát thương của lần trước.", $"Jumps to an enemy not hit yet within {N(strike.BounceRange)} m. Each jump retains a fraction of the last hit."));
                case SplitShotAbilityLevel x:
                    string piece = P(x.SplitArrowDamageMultiplier * (strike == null ? 1f : strike.ShardPower));
                    Add(ByWeapon(T("Mũi phụ","Split arrows"), T("Tàn lửa","Embers"), T("Lưỡi nhỏ","Small blades")), N(x.SplitArrowsCount));
                    Add(per,piece);
                    return Show(ByWeapon(T("Khi đạn tách","On split"), T("Khi nổ","On impact"), T("Khi trúng","On first hit")), N(x.SplitArrowsCount),
                        ByWeapon(T("mũi phụ","extra " + EnglishNoun(x.SplitArrowsCount, "arrow")), T("tàn lửa",EnglishNoun(x.SplitArrowsCount, "ember")), T("lưỡi nhỏ","small " + EnglishNoun(x.SplitArrowsCount, "blade"))),per,piece,"",
                        ByWeapon(
                            T("Tách khi hết lượt nảy và không xuyên tiếp, hoặc chạm tường khi hết lượt bật. Mỗi mũi phải trúng riêng.", "Splits after the last ricochet if it cannot pierce, or on a wall after the last bounce. Each arrow must hit separately."),
                            T("Cầu lửa chính nổ thì tàn lửa văng ra xung quanh. Mỗi tàn lửa trúng một địch nằm ngoài vụ nổ.", "Embers fly outward when the main fireball lands. Each one hits a single enemy outside the blast."),
                            T("Lưỡi đao chính trúng địch đầu tiên thì văng ra lưỡi nhỏ xung quanh. Mỗi lưỡi trúng một địch khác.", "Small blades fly outward from the first enemy the main blade hits. Each one hits a single other enemy.")));
                case FlyingWeaponAbilityLevel x:
                    Change(Power,Attack,x.AttackDamageMultiplier);
                    Change(Rate,Speed,x.AttackSpeedMultiplier);
                    return Show(T("Tự bắn","Auto-fire"),T("Khi chạy","While moving"),"","","",Power+" "+Delta(x.AttackDamageMultiplier)+"\n"+Rate+" "+Delta(x.AttackSpeedMultiplier),
                        T("Vũ khí tự bắn khi di chuyển nếu có địch trong tầm.", "Your weapon fires automatically while you move if a target is in range."));
                case MultiShotAbilityLevel x:
                    int shots = stats.MultishotStat.Value + 1;
                    Row(ByWeapon(T("Phát mỗi loạt","Shots per volley"), T("Lượt mỗi đòn","Casts per attack"), T("Lượt mỗi nhát","Waves per swing")),N(shots),N(shots+x.AdditionalShotsCount));
                    Change(Power,Attack,x.AttackDamageMultiplier);
                    Change(Rate,Speed,x.AttackSpeedMultiplier);
                    return Show(ByWeapon(T("Bắn liên tiếp","Burst fire"), T("Rơi liên tiếp","Repeat cast"), T("Phóng liên tiếp","Repeat wave")),
                        "+"+x.AdditionalShotsCount+(strike == null ? T(" phát"," " + EnglishNoun(x.AdditionalShotsCount, "shot")) : T(" lượt"," more")),
                        ByWeapon(T("mỗi loạt","per volley"), T("mỗi đòn","per attack"), T("mỗi nhát","per swing")),"","",
                        Power+" "+Delta(x.AttackDamageMultiplier)+"\n"+Rate+" "+Delta(x.AttackSpeedMultiplier),
                        strike == null
                            ? T("Bắn thêm phát nối tiếp. Mỗi phát đều chịu mức giảm sức công.", "Extra shots fire in sequence. Each shot is affected by the attack penalty.")
                            : T("Cả đòn đánh lặp lại ngay sau đó. Mỗi lượt đều chịu mức giảm sức công.", "The whole attack repeats right after. Each repeat is affected by the attack penalty."));
                case FreezeAbilityLevel x:
                    Add(T("Đóng băng","Freeze"),Seconds(x.EffectDuration));
                    Direct(x.ArrowDamageMultiplier);
                    return Show(T("Có thể đóng băng","Freeze duration"),Seconds(x.EffectDuration),"","","",DirectLabel(x.ArrowDamageMultiplier),
                        T("Thời gian đóng băng thực tế còn tùy kháng của địch.", ByWeapon("The initial arrow hit", "The initial hit") + " deals less damage. Enemy resistance can shorten the freeze."));
                case ShockAbilityLevel x:
                    Add(T("Sát thương lan","Spread"),P(x.ShockSpreadDamageMultiplier));
                    return Element(T("Sét","Shock"),x.EffectDuration,x.EffectDamageMultiplier,x.EffectDamageInterval,x.ArrowDamageMultiplier,
                        T("Lan ","Spread ")+P(x.ShockSpreadDamageMultiplier),T("Bán kính lan ","Spread radius ")+N(x.ShockSpreadRadius)+". ");
                case PoisonAbilityLevel x:
                    Row(T("Công của địch","Enemy attack"),P(1),P(x.TargetDamageReductionMultiplier));
                    return Element(T("Độc","Poison"),x.EffectDuration,x.EffectDamageMultiplier,x.EffectDamageInterval,x.ArrowDamageMultiplier,Weak(x.TargetDamageReductionMultiplier),"");
                case IgniteAbilityLevel x:
                    return Element(T("Đốt","Burn"),x.EffectDuration,x.EffectDamageMultiplier,x.EffectDamageInterval,x.ArrowDamageMultiplier,"","");
                case MeteorStrikeAbilityLevel x: return Meteor(x.MeteorSpawnDelay,x.MeteorDamageMultiplier);
                case UltimateMeteorAbilityLevel x: return Meteor(x.MeteorSpawnDelay,x.MeteorDamageMultiplier);
                case MeteorRainAbilityLevel x:
                    string times = "";
                    foreach (var type in Data.Prerequisites)
                    {
                        float delay = StageController.AbilitiesManager.GetAcquiredAbility(type) switch
                        {
                            MeteorStrikeAbilityBehavior meteor => meteor.AbilityLevel.MeteorSpawnDelay,
                            UltimateMeteorAbilityBehavior meteor => meteor.AbilityLevel.MeteorSpawnDelay,
                            _ => 0
                        };
                        if (delay <= 0) continue;
                        delay *= stats.MeteorSpawnDelayStat.Value;
                        float next = delay * x.MeteorSpawnDelayMultiplier;
                        Row(MenuLanguage.Text(StageController.AbilitiesManager.AbilitiesDatabase.GetAbility(type).Title),Seconds(delay),Seconds(next));
                        times = Pair(N(delay),N(next)) + T(" giây","s");
                    }
                    if (Rows.Count==0) Row(Cooldown,P(1),P(x.MeteorSpawnDelayMultiplier));
                    return Show(T("Chờ thiên thạch","Meteor delay"), Delta(x.MeteorSpawnDelayMultiplier),"",times,"","",
                        T("Thiên thạch rơi thường xuyên hơn. Sát thương mỗi lần rơi giữ nguyên.", "Meteors fall more frequently. Damage per impact stays the same."));
                case IgniteEnhancementAbilityLevel x: return ElementBoost(T("Lửa","Fire"),x.IgniteDamageMultiplier,x.ArrowSpeedMultiplier);
                case PoisonEnhancementAbilityLevel x: return ElementBoost(T("Độc","Poison"),x.PoisonDamageMultiplier,x.ArrowSpeedMultiplier);
                case ShockEnhancementAbilityLevel x: return ElementBoost(T("Sét","Shock"),x.ShockDamageMultiplier,x.ArrowSpeedMultiplier);
                case FreezeEnhancementAbilityLevel x: return ElementBoost(T("Băng","Ice"),x.FreezeDamageMultiplier,x.ArrowSpeedMultiplier);
            }
            return false;
        }

        private bool AddArrows(string title, int count, int added, float factor, float old, float damage, bool front=false)
        {
            int next = count + added;
            float after = damage * factor / old;
            string each = ByWeapon(T("Công mỗi mũi","Per arrow"), T("Công mỗi quả","Per fireball"), T("Công mỗi lưỡi","Per blade"));
            Row(title,N(count),N(next));
            Row(ByWeapon(T("Hệ số mỗi mũi","Per-arrow factor"), T("Hệ số mỗi quả","Per-fireball factor"), T("Hệ số mỗi lưỡi","Per-blade factor")),count==0?"—":P(old),P(factor),count>0 && factor<old?-1:1);
            Row(each,count==0?"—":A(damage),A(after),count>0 && after<damage?-1:1);
            if (front) Row(T("Nếu trúng đủ","All hits"),A(damage * count),A(after * next),after * next<damage * count?-1:1);
            string coefficient = count==0 ? P(factor) : Pair(P(old),P(factor));
            return Show(title,Pair(N(count),N(next)),"+"+N(added)+ByWeapon(T(" mũi mỗi loạt"," per volley"), T(" quả mỗi đòn"," per attack"), T(" lưỡi mỗi nhát"," per swing")),each,
                factor>=old||count==0?coefficient:"", factor<old&&count>0?coefficient:"",
                front ? ByWeapon(
                          T("Hệ số áp dụng cho cả hàng, kể cả mũi gốc. Tổng giả sử mọi mũi cùng trúng, trước chí mạng và phòng thủ của địch.", "Affects the entire row including the original arrow. The total assumes all arrows hit, before crits and defense."),
                          T("Quả thêm rơi xuống địch gần mục tiêu, nếu không có thì rơi vào chính mục tiêu. Hệ số áp dụng cho cả quả gốc.", "Extra fireballs land on enemies near the target, or on the target itself if it is alone. The factor also applies to the original."),
                          T("Các lưỡi bay song song. Hệ số áp dụng cho cả lưỡi gốc. Tổng giả sử mọi lưỡi cùng trúng, trước chí mạng và phòng thủ của địch.", "Blades fly side by side. The factor also applies to the original. The total assumes all blades hit, before crits and defense."))
                      : ByWeapon(
                          T("Chỉ các mũi theo hướng này dùng hệ số trên. Đạn thẳng giữ nguyên.", "Only arrows in this direction use this factor. Forward shots are unchanged."),
                          T("Chỉ rơi xuống địch khác ở phía đó, trong tầm đánh. Cầu lửa gốc giữ nguyên.", "Only lands on another enemy on that side, within range. The original fireball is unchanged."),
                          T("Trúng địch nằm ngoài đường bay của lưỡi phía trước. Lưỡi phía trước giữ nguyên.", "Hits enemies outside the path of the front blade. The front blade is unchanged.")));
        }

        private bool SpecialShot(string name,float factor,string hint)
        {
            string pair = Change(Power,Attack,factor);
            return Show(T("Đường đạn","Shot type"),name,"",pair,"",Power+" "+Delta(factor),hint);
        }

        private string DirectLabel(float factor) => T(ByWeapon("Đạn trực tiếp ","Đòn trực tiếp "),"Hit damage ") + Delta(factor);
        private void Direct(float factor) => Row(T(ByWeapon("Đạn trực tiếp","Đòn trực tiếp"),"Hit damage"),P(1),P(factor),-1);

        private bool Element(string name,float duration,float amount,float interval,float direct,string bonus,string note)
        {
            Add(Every(interval),P(amount));
            Add(Duration,Seconds(duration));
            Direct(direct);
            return Show(name+" · "+Seconds(duration),P(amount),Every(interval),"",bonus,DirectLabel(direct),
                note+T("Mỗi nhịp tính theo sát thương đòn kích hoạt. Số nhịp thực còn tùy kháng và thời gian hiệu lực.", "Hit damage applies to the initial " + ByWeapon("arrow", "hit") + ". Each tick scales with that hit. Resistance and duration can reduce the number of ticks."));
        }

        private bool Meteor(float delay,float factor)
        {
            delay *= stats.MeteorSpawnDelayStat.Value;
            Add(Damage,A(Attack*factor));
            Add(Cooldown,Seconds(delay));
            return Show(T("Thiên thạch","Meteor"),P(factor),T("Sức công","of ATK"),Every(delay),T("Địch ngẫu nhiên","Random enemy"),"",
                T("Rơi gần một địch ngẫu nhiên. Chỉ mục tiêu trong vùng va chạm mới nhận sát thương.", "Falls near a random enemy. Only targets inside the impact area take damage."));
        }

        private bool ElementBoost(string name,float damage,float speed)
        {
            string flight = T("Tốc độ đạn","Shot speed");
            Row(name,P(1),P(damage));
            // Spells and blades ignore arrow speed.
            if (strike != null)
                return Show(Damage+" · "+name, Delta(damage),"","","","", T("Chỉ tăng sát thương đúng hệ.", "Boosts the matching element only."));
            Row(flight,Times(1),Times(speed));
            return Show(Damage+" · "+name, Delta(damage),"",flight+" · "+name,Times(speed),"",
                T("Chỉ tăng sát thương đúng hệ. Đạn có nhiều hệ dùng tốc độ cao nhất. Các hệ số tốc độ không cộng dồn.",
                  "Boosts the matching element. Shots with multiple elements use the highest speed factor only."));
        }
    }
}
