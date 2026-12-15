using System.Globalization;
using MrX.Armory;
using MrX.Localization;
using MrX.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class MayaHeroDetails : MonoBehaviour
    {
        public Image portrait, magicPortrait, skillIcon, cardIcon, cardFill;
        public GameObject sunlight, magic, skill, cards, locked, actions, nextColumn;
        public GameObject abilityHeading;
        public TMP_Text heroName, summary, statsTitle, currentLevel, nextLevel;
        public TMP_Text skillName, effect, cost, cooldown, requirement, cardsLabel, count, hint;
        public TMP_Text[] labels, current, future;
        public Transform abilityRows;
        static readonly StatType[] Stats = { StatType.Damage, StatType.HP, StatType.AttackSpeed,
            StatType.CriticalChance, StatType.MovementSpeed };
        static readonly string[] Captions = { "ATK", "HP", "ATK Speed", "CRIT", "SPEED" };

        static string L(string value) => MenuLanguage.Text(value);
        static string Number(float value) => value.ToString("0.##",CultureInfo.InvariantCulture)
            .Replace('.', MenuLanguage.Code == "en" ? '.' : ',');
        static string Value(HeroLevel level, StatType stat) =>
            Number(level.GetStatValue(stat)) + (stat == StatType.CriticalChance ? "%" : "");

        public void Bind(HeroData hero, HeroSaveData save, int index, HeroLevel level, bool hasAbility)
        {
            bool mage = hero.Class == HeroClass.Mage;
            bool owned = save?.IsUnlocked == true;
            bool max = index >= hero.HeroLevelCount - 1;
            var activePortrait = mage ? magicPortrait : portrait;
            activePortrait.sprite = hero.Icon;
            magic.SetActive(mage);
            sunlight.SetActive(!mage);
            heroName.text = L(hero.Name);
            summary.text = L(level.HeroRarity.ToString()) + "  ·  " +
                (mage ? L("Area magic") : hero.Class == HeroClass.Ranger ? L("Ranged attack") : L(hero.Class.ToString()));
            statsTitle.text = L("Stats");
            currentLevel.text = L($"Lv. {index + 1}");
            nextColumn.SetActive(!max);
            var next = max ? null : hero.GetHeroLevel(index + 1);
            if (!max) nextLevel.text = L($"Lv. {index + 2}");
            for (int i = 0; i < Stats.Length; i++)
            {
                labels[i].text = L(Captions[i]);
                current[i].text = Value(level, Stats[i]);
                if (!max) future[i].text = Value(next, Stats[i]);
            }
            BindSkill(hero.ActiveSkill);
            abilityHeading.SetActive(!owned && hasAbility);
            cards.SetActive(owned);
            actions.SetActive(owned);
            locked.SetActive(!owned);
            hint.gameObject.SetActive(owned && !hasAbility);
            if (!owned)
            {
                requirement.text = HeroShowcase.LockInfo(hero);
                return;
            }

            cardIcon.sprite = hero.Shard && hero.Shard.Icon ? hero.Shard.Icon : hero.Icon;
            cardsLabel.text = L("Hero shard cards");
            count.text = max ? "MAX" : $"{save.Shards} / {save.ShardsToUpgrade}";
            cardFill.fillAmount = max ? 1f : Mathf.Clamp01((float)save.Shards / Mathf.Max(1,save.ShardsToUpgrade));
            int missing = save.ShardsToUpgrade - save.Shards;
            hint.text = max ? L("Maximum level reached") : missing > 0
                ? L($"Cards needed: {missing}") : L("Card requirement met");
        }

        void BindSkill(HeroSkillData data)
        {
            skill.SetActive(data);
            if (!data) return;
            skillIcon.sprite = data.Icon;
            skillName.text = L(data.DisplayName);
            cost.text = Number(data.ManaCost) + " MP";
            cooldown.text = L($"Cooldown {Number(data.Cooldown)}s");
            effect.text = data switch
            {
                RangerFurySkillData ranger => L($"Stand still to fire rapidly for {Number(ranger.Duration)}s."),
                MageIceOrbSkillData mage => L($"Area damage equal to {Number(mage.DamageMultiplier)}× attack."),
                _ => ""
            };
        }
    }
}