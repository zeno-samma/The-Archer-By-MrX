using MrX.Projectile;

namespace MrX.Abilities.UI
{
    internal sealed partial class AbilityPreview
    {
        private string Freeze(float seconds) => T("Đóng băng ", "Freeze ") + Seconds(seconds);
        private string Weak(float factor) => T("Công địch ", "Enemy ATK ") + Delta(factor);
        private string Spread(float factor, float radius) => T("Lan ", "Spread ") + P(factor) + "\n" + T("Bán kính ", "Radius ") + N(radius);
        private string Tick(float amount, float interval) => P(amount) + T(" mỗi ", " every ") + Seconds(interval);
        private string Periodic(float amount, float interval, float duration) => Tick(amount, interval) + T(" trong ", " for ") + Seconds(duration) + ".";

        private bool BindCompanions()
        {
            switch (Level)
            {
                case PoisonSpiritAbilityLevel x:
                    return Spirit(x.SpiritDamageMultiplier,x.SpiritAttackDelay,Weak(x.TargetDamageReductionMultiplier),
                        T("Độc gây ", "Poison deals ") + Periodic(x.EffectDamageMultiplier, x.EffectDamageInterval, x.EffectDuration),x.EffectDuration);
                case FireSpiritAbilityLevel x:
                    return Spirit(x.SpiritDamageMultiplier,x.SpiritAttackDelay, T("Đốt ","Burn ") + Seconds(x.EffectDuration),
                        T("Lửa gây ", "Fire deals ") + Periodic(x.EffectDamageMultiplier,x.EffectDamageInterval,x.EffectDuration),x.EffectDuration);
                case ShockSpiritAbilityLevel x:
                    return Spirit(x.SpiritDamageMultiplier,x.SpiritAttackDelay,Spread(x.ShockSpreadDamageMultiplier,x.ShockSpreadRadius),
                        T("Sét gây ", "Shock deals ") + Periodic(x.EffectDamageMultiplier,x.EffectDamageInterval,x.EffectDuration),x.EffectDuration);
                case FreezeSpiritAbilityLevel x:
                    return Spirit(x.SpiritDamageMultiplier,x.SpiritAttackDelay,Freeze(x.EffectDuration),
                        T("Địch có thể kháng đóng băng.", "Targets may resist freezing."),x.EffectDuration);
                case SpiritLordAbilityLevel x:
                    return Spirit(x.SpiritDamageMultiplier,x.SpiritAttackDelay,T("Địch gần nhất","Nearest enemy"),"");
                case SpiritEnhancementAbilityLevel x:
                    return CompanionBoost(x.SpiritsDamageMultiplier,false);
                case SpiritRageAbilityLevel x:
                    Row(Cooldown,P(1),P(x.SpiritsAttackDelayMultiplier));
                    Row(Damage,P(1),P(x.SpiritsDamageMultiplier),-1);
                    return Show(Cooldown,Delta(x.SpiritsAttackDelayMultiplier),T("giữa hai phát","between shots"),"",
                        "",Damage+" "+Delta(x.SpiritsDamageMultiplier),T("Tinh linh bắn thường xuyên hơn nhưng từng viên yếu hơn.", "Your spirit fires more often, but each hit is weaker."));
                case OrbEnhancementAbilityLevel x:
                    return CompanionBoost(x.OrbsDamageMultiplier,true);
                case VampiricOrbsAbilityLevel x:
                    return Orbs(x.OrbDamageMultiplier,T("Hệ số hồi ","Healing ") + Times(x.VampirismMultiplier),
                        T("Hồi theo sát thương va chạm.", "Healing scales with contact damage."));
                case IceOrbsAbilityLevel x:
                    return Orbs(x.OrbDamageMultiplier,Freeze(x.EffectDuration),T("Địch có thể kháng đóng băng.","Targets may resist freezing."));
                case FireOrbsAbilityLevel x:
                    return Orbs(x.OrbDamageMultiplier,T("Đốt ","Burn ")+Seconds(x.EffectDuration)+"\n"+Tick(x.EffectDamageMultiplier,x.EffectDamageInterval),
                        T("Đốt theo sát thương va chạm, ","Burn scales with contact damage, ")+Periodic(x.EffectDamageMultiplier,x.EffectDamageInterval,x.EffectDuration));
                case PoisonOrbsAbilityLevel x:
                    return Orbs(x.OrbDamageMultiplier,Weak(x.TargetDamageReductionMultiplier)+"\n"+Seconds(x.EffectDuration),
                        T("Độc tính theo sát thương va chạm, ","Poison scales with contact damage, ")+Periodic(x.EffectDamageMultiplier,x.EffectDamageInterval,x.EffectDuration));
                case ShockOrbsAbilityLevel x:
                    return Orbs(x.OrbDamageMultiplier,Spread(x.ShockSpreadDamageMultiplier,x.ShockSpreadRadius),
                        T("Sét tính theo sát thương va chạm, ","Shock scales with contact damage, ")+Periodic(x.EffectDamageMultiplier,x.EffectDamageInterval,x.EffectDuration));
                case LaserOrbsAbilityLevel x:
                    Add(T("Tia laze","Beam"), P(x.LaserDamageMultiplier) + T(" công"," ATK"));
                    return Orbs(x.OrbDamageMultiplier, T("Tia ","Beam ")+P(x.LaserDamageMultiplier)+T(" công"," ATK")+"\n"+
                        T("Bật ","On ")+Seconds(x.LaserActiveDuration)+"\n"+T("Nghỉ ","Off ")+Seconds(x.LaserDisabledDuration),
                        T("Tia và quả cầu gây sát thương riêng khi trúng.", "Beam and contact damage are separate hits."));
                case UltimateOrbsAbilityLevel x:
                    return Orbs(x.OrbDamageMultiplier,T("Xoay ngược","Reverse orbit"),T("Tính riêng mỗi lần chạm địch.", "Each orb hit deals damage separately."));
            }
            return false;
        }

        private bool Spirit(float factor, float delay, string effect, string explanation, float duration = 0)
        {
            Add(T("Công mỗi phát","Per shot"),A(Attack * factor));
            Add(T("Chu kỳ bắn","Shot interval"),Seconds(delay));
            if (duration > 0) Add(Duration,Seconds(duration));
            return Show(T("Mỗi phát bắn","Per shot"),P(factor),T("Sức công","of ATK"),Every(delay),effect,"",
                (string.IsNullOrEmpty(explanation) ? "" : explanation + " ") + T("Tinh linh bắn địch gần. Chỉ chọn một loại tinh linh trong lượt.", "Your spirit fires at a nearby enemy. Only one spirit type per run."));
        }

        private bool Orbs(float factor, string effect, string explanation)
        {
            int count = Data.Prefab.GetComponentsInChildren<OrbProjectileBehavior>(true).Length;
            if (count > 0) Add(T("Số quả cầu", "Orbs"),N(count));
            Add(T("Mỗi lần chạm","Per contact"),P(factor)+T(" công"," ATK"));
            return Show(count > 0 ? N(count) + T(" quả cầu"," " + EnglishNoun(count, "orb")) : T("Vòng xoay","Orbit"), P(factor), T("công mỗi chạm","ATK per hit"),effect,"","",
                explanation + T(" Chỉ chọn một loại vòng trong lượt.", " Only one orb type per run."));
        }

        private bool CompanionBoost(float factor, bool orbs)
        {
            Row(T("Hệ số sát thương","Damage factor"), Times(1),Times(factor));
            return Show(orbs ? T("Công quả cầu","Orb damage") : T("Công tinh linh","Spirit damage"),
                orbs ? Delta(factor) : Times(factor), orbs ? T("mỗi lần chạm","per contact") : T("mỗi phát","per shot"),
                orbs ? T("Tính cả tia laze","Includes lasers") : T("Cần tinh linh","Requires a spirit"),"","",
                orbs ? T("Tăng sát thương cho vòng đang có, kể cả tia laze.", "Boosts your current orbs and their lasers.") :
                       T("Chỉ áp dụng cho tinh linh đang có.", "Applies to your current spirit only."));
        }
    }
}
