using System.Collections.Generic;
using System.Globalization;
using MrX.Localization;
using MrX.Player;
using MrX.Weapon;
using UnityEngine;

namespace MrX.Abilities.UI
{
    // Read-only snapshot shared by the selector and its detail sheet. Never sample combat RNG here.
    internal sealed partial class AbilityPreview
    {
        internal readonly struct Comparison
        {
            public readonly string Label, Before, After;
            public readonly int Tone;

            public Comparison(string label, string before, string after, int tone)
            {
                Label = label;
                Before = before;
                After = after;
                Tone = before == after ? 0 : tone;
            }
        }

        public readonly List<Comparison> Rows = new List<Comparison>(4);
        public readonly AbilityData Data;
        public readonly bool Vi;
        public readonly int Rank;
        public readonly bool Capped;
        private readonly AbilityLevel Level, Previous;
        private readonly PlayerStatsHandler stats;
        private readonly float MaxHP, HP;
        // Null for the bow. Spells and blades use their own words on arrow cards.
        private readonly StrikeWeaponBehavior strike;
        // Cards last the whole run, so compare them without short effects such as Ranger Fury.
        private float Attack => stats.AttackDamageStat.StableValue;
        private float Speed => stats.AttackSpeedStat.StableValue;
        private float MoveSpeed => stats.MovementSpeedStat.StableValue;
        private float Dodge => stats.DodgeChancePercent;
        private float Crit => stats.StableCriticalChance;
        private float Range => stats.ArrowRangeStat.Value;
        private float Healing => stats.HealingStat.Value;
        public string Lead, Value, Caption, Note, Gain, Loss, Explanation;
        public string Badge => Capped ? T("Tối đa", "Max") : Rank > 1
            ? T("Cấp ", "Lv. ") + Pair((Rank - 1).ToString(), Rank.ToString()) : "";
        public string Title => MenuLanguage.Text(Data.Title);
        public string Status => string.IsNullOrEmpty(Badge) ? T("Mới", "New") : Badge;

        private AbilityPreview(AbilityData data, int current)
        {
            Data = data;
            Vi = MenuLanguage.Code == "vi";
            var player = StageController.Player;
            stats = player.Stats;
            strike = player.Weapon as StrikeWeaponBehavior;
            MaxHP = player.MaxHP;
            HP = player.HP;
            // IncreaseAbilityLevel advances repeatables too. Endgame rewards can be granted again.
            Capped = current >= data.LevelsCount - 1 && data.LevelsCount > 1;
            int next = Mathf.Clamp(current + 1, 0, data.LevelsCount - 1);
            Rank = next + 1;
            Level = data.GetLevel(next);
            Previous = next > 0 ? data.GetLevel(next - 1) : null;
        }

        public static AbilityPreview Create(AbilityData data)
        {
            if (!data || data.LevelsCount == 0 || !StageController.Player) return null;
            var manager = StageController.AbilitiesManager;
            var current = manager.IsAbilityAquired(data.AbilityType)
                ? GameController.SaveManager.GetSave<AbilitiesSave>("Abilities Save").GetAbilityLevel(data.AbilityType) : -1;
            var preview = new AbilityPreview(data, current);
            return preview.Bind() ? preview : null;
        }

        private bool Bind()
        {
            if (Capped)
            {
                Row(T("Cấp kỹ năng", "Skill level"), Rank.ToString(), Rank.ToString());
                return Show(T("Đã tối đa", "Max level"), T("Cấp ", "Lv. ") + Rank, "", T("Không tăng thêm", "No extra gain"), "", "",
                    T("Chọn lại không tăng chỉ số. Hãy cân nhắc thẻ khác.", "Choosing this card again gives no further bonus."));
            }
            return BindProjectiles() || BindHero() || BindCompanions() || BindPassives();
        }

        internal string T(string vi, string en) => Vi ? vi : en;
        private string ByWeapon(string arrow, string strikes) => strike == null ? arrow : strikes;
        private string ByWeapon(string arrow, string spell, string blade) => strike == null ? arrow : strike.CastsSpells ? spell : blade;
        internal static string Number(float n, bool vi)
        {
            var text = n.ToString("0.##", CultureInfo.InvariantCulture);
            return vi ? text.Replace('.', ',') : text;
        }

        private string N(float n) => Number(n, Vi);
        private static string A(float attack) => StatNumber.Attack(attack).ToString(CultureInfo.InvariantCulture);
        private static string H(float health) => StatNumber.Health(health).ToString(CultureInfo.InvariantCulture);
        private static int HealthGain(float before, float after) => StatNumber.Health(after) - StatNumber.Health(before);
        private string Stat(string label, float n) => label == Power || label == PeakPower ? A(n) : label == Health ? H(n) : N(n);
        private static string EnglishNoun(int count, string singular) => count == 1 ? singular : singular + "s";
        private string P(float v) => N(v * 100f) + "%";
        private string Points(float n) => N(n) + "%";
        private string Times(float n) => "×" + N(n);
        private string Delta(float v) => (v > 1f ? "+" : "") + P(v - 1f);
        private string Pair(string a, string b) => a + " → " + b;
        private string Seconds(float s) => N(s) + T(" giây", "s");
        private string Power => T("Sức công", "Attack");
        private string PeakPower => T("Công tối đa", "Max attack");
        private string Health => T("HP tối đa", "Max HP");
        private string Rate => T("Tốc đánh", "Atk speed");
        private string Move => T("Tốc chạy", "Move speed");
        private string Duration => T("Thời gian", "Duration");
        private string Damage => T("Sát thương", "Damage");
        private string Chance => T("Xác suất", "Chance");
        private string Cooldown => T("Thời gian chờ", "Cooldown");
        private string Every(float seconds) => T("Mỗi ", "Every ") + Seconds(seconds);
        private void Row(string label, string before, string after, int tone = 1)
            => Rows.Add(new Comparison(label, before, after, tone));
        private void Add(string label, string amount, int tone = 1) => Row(label, "—", amount, tone);
        private string Change(string label, float before, float factor)
        {
            string start = Stat(label, before), after = Stat(label, before * factor);
            Row(label, start, after, factor >= 1 ? 1 : -1);
            return Pair(start, after);
        }

        // Keep the main trade-off readable without repeating the table as a row of numbers.
        public string Summary()
        {
            if (Capped) return T("Đã đạt cấp tối đa. Chọn lại không tăng sức mạnh.", "Already at max level. No extra gain.");
            switch (Level)
            {
                case FrontProjectileAbilityLevel x:
                    int added = x.AdditionalFrontArrowsCount - ((Previous as FrontProjectileAbilityLevel)?.AdditionalFrontArrowsCount ?? 0);
                    string share = P(x.FrontArrowsDamageMultiplier);
                    return ByWeapon(
                        T($"Thêm {added} mũi bắn thẳng. Mỗi mũi gây {share} sát thương.",
                            $"Fire {added} extra forward {EnglishNoun(added, "arrow")}. Each forward arrow deals {share} of normal damage."),
                        T($"Mỗi đòn rơi thêm {added} cầu lửa. Mỗi quả gây {share} sát thương.",
                            $"Drop {added} extra {EnglishNoun(added, "fireball")} per attack. Each one deals {share} of normal damage."),
                        T($"Phóng thêm {added} lưỡi đao song song. Mỗi lưỡi gây {share} sát thương.",
                            $"Throw {added} extra parallel {EnglishNoun(added, "blade")}. Each one deals {share} of normal damage."));
                case FourLeafCloverAbilityLevel _:
                    return T($"May mắn {Value}. Tăng cả khả năng né đòn.", $"Luck {Value}. Also improves your dodge chance.");
                case CloseCombatAbilityLevel _:
                    return T(ByWeapon($"Tầm bắn còn {Value}. Đổi lại, bạn bắn nhanh và mạnh hơn.",
                            $"Tầm đánh còn {Value}. Đổi lại, bạn đánh nhanh và mạnh hơn."),
                        $"Range drops to {Value}. You attack faster and hit harder.");
                case KillToHealAbilityLevel x:
                    return T($"Khi hạ địch, có {P(x.HealChance)} cơ hội hồi {Value.TrimStart('+')}.",
                        $"{P(x.HealChance)} chance to restore {Value.TrimStart('+')} per kill.");
                case MultiShotAbilityLevel x:
                    int extra = x.AdditionalShotsCount;
                    return ByWeapon(
                        T($"Bắn thêm {extra} phát mỗi loạt. Sức công và tốc đánh đều giảm.",
                            $"Fire {extra} extra {EnglishNoun(extra, "shot")} per volley. Damage per shot and attack speed decrease."),
                        T($"Mỗi đòn rơi thêm {extra} lượt cầu lửa. Sức công và tốc đánh đều giảm.",
                            $"Cast {extra} more {EnglishNoun(extra, "time")} per attack. Damage per cast and attack speed decrease."),
                        T($"Mỗi nhát phóng thêm {extra} lượt lưỡi đao. Sức công và tốc đánh đều giảm.",
                            $"Throw {extra} more {EnglishNoun(extra, "wave")} per swing. Damage per wave and attack speed decrease."));
                case ComboAbilityLevel x:
                    return T($"Mỗi lần hạ địch nhân sức công với {N(x.AttackDamageMultiplierPerEnemyKilled)}. Tối đa {Times(x.MaxAttackDamageMultiplier)}.",
                        $"Each kill multiplies attack by {N(x.AttackDamageMultiplierPerEnemyKilled)}, up to {Times(x.MaxAttackDamageMultiplier)}.");
                case CriticalStrikeAbilityLevel _:
                    return T("Tăng cả tỉ lệ chí mạng và sát thương khi đánh chí mạng.", "Increases both critical chance and critical damage.");
                case FlyingWeaponAbilityLevel _:
                    return T("Bạn có thể vừa chạy vừa bắn. Sức công và tốc đánh đều giảm.", "Fire while moving, but deal less damage and attack more slowly.");
                case QuickShotAbilityLevel _:
                    return ByWeapon(
                        T($"Tốc đánh {Value}. Đổi lại, sức công và cỡ đạn đều giảm.", $"Attack speed {Value}. Your shots are smaller and weaker."),
                        T($"Tốc đánh {Value}. Đổi lại, sức công giảm.", $"Attack speed {Value}. Each hit is weaker."));
                case BouncyShotAbilityLevel _:
                    return T($"Đạn bật lại khi gặp tường. Mỗi lần bật giữ {Rows[1].After} sát thương.",
                        $"Arrows retain {Rows[1].After} of their damage after each wall bounce.");
                case TrifectaAbilityLevel _:
                    return T("Tăng đồng thời sức công, tốc đánh và HP tối đa.", "Increases attack, attack speed and max HP together.");
                case GnomeFormAbilityLevel _:
                    return T("Cơ thể nhỏ hơn. Tốc đánh, tốc chạy và né đòn đều tăng.", "Become smaller and gain attack speed, move speed and dodge.");
                case TitanFormAbilityLevel _:
                    return T("Tăng sức công và HP tối đa nhưng cơ thể lớn hơn và chạy chậm hơn.", "Gain attack damage and max HP, but grow larger and move more slowly.");
                case HealAbilityLevel _:
                case CommonHealAbilityLevel _:
                case RareHealAbilityLevel _:
                case MysticHealAbilityLevel _:
                case LegendaryHealAbilityLevel _:
                    return HP >= MaxHP ? T("HP đã đầy. Chọn thẻ này sẽ không hồi thêm máu.", "HP is full. This card will not restore any HP.")
                        : T($"Bạn còn thiếu {HealthGain(HP, MaxHP)} HP. Thực nhận {Value} HP.", $"Missing {HealthGain(HP, MaxHP)} HP. Restores {Value.TrimStart('+')} HP.");
                default:
                    return Lead + "  " + Value + (string.IsNullOrEmpty(Caption) ? "" : "\n" + Caption);
            }
        }

        private bool Show(string lead, string value, string caption, string note, string gain, string loss, string explanation)
        {
            Lead = lead;
            Value = value;
            Caption = caption;
            Note = note;
            Gain = gain;
            Loss = loss;
            Explanation = explanation;
            return true;
        }
    }
}
