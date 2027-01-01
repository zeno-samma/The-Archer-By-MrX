using System;
using System.Collections.Generic;
using System.Globalization;
using MrX.Armory;
using MrX.Localization;
using MrX.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    // Browsing with the arrows never selects a hero in the save. Only the choose button does that.
    public sealed class HeroShowcase : MonoBehaviour
    {
        [Serializable]
        public sealed class StatRow
        {
            public TMP_Text label, value, betterAmount, worseAmount;
            public GameObject better, worse;
            public GameObject[] bars;
        }

        [Serializable]
        public sealed class Trait
        {
            public GameObject root;
            public TMP_Text label;
        }

        [Serializable]
        public sealed class SkillRow
        {
            public Image icon, hiddenIcon;
            public TMP_Text name, effect, cost;
            // Shown while the hero cannot use this skill yet. Empty on a row that is never locked.
            public Image lockedIcon;
            public TMP_Text lockedCost;
        }

        [Header("Duyệt hero")]
        [SerializeField] private Button previous;
        [SerializeField] private Button next;
        [SerializeField] private GameObject[] pages, currentPages;

        [Header("Hero")]
        [SerializeField] private Button details;
        [SerializeField] private Image portrait;
        [Tooltip("Bóng đen thay cho ảnh khi hero bị che. Màu và viền chỉnh trên đối tượng này.")]
        [SerializeField] private Image hiddenPortrait;
        [SerializeField] private GameObject otherAura, normalAura;
        [SerializeField] private TMP_Text nameLabel, level, role, difficulty, title;

        [Header("Chỉ số")]
        [SerializeField] private TMP_Text statsTitle;
        [SerializeField] private TMP_Text comparison;
        [SerializeField] private StatRow[] stats;

        [Header("Ưu điểm và nhược điểm")]
        [SerializeField] private GameObject traits;
        [SerializeField] private TMP_Text strengthsTitle, weaknessesTitle;
        [SerializeField] private Trait[] strengths, weaknesses;

        [Header("Kỹ năng")]
        [SerializeField] private GameObject skill;
        [SerializeField] private Image skillIcon, hiddenSkillIcon;
        [SerializeField] private TMP_Text skillName, skillEffect, mana, cooldown;
        [Tooltip("Hiện thay khối trên khi hero có hai kỹ năng riêng.")]
        [SerializeField] private GameObject twoSkills;
        [SerializeField] private SkillRow[] skillRows;

        [Header("Thẻ anh hùng")]
        [SerializeField] private GameObject shard;
        [SerializeField] private GameObject locked;
        [SerializeField] private Image shardIcon, shardFill;
        [SerializeField] private TMP_Text shardName, progress, requirement, upgradeLabel;
        [SerializeField] private Button upgrade;

        [Header("Mở khóa bằng thẻ")]
        [Tooltip("Hiện thay khối Khóa khi hero còn khóa và mở được bằng thẻ.")]
        [SerializeField] private GameObject unlockCards;
        [SerializeField] private Image unlockIcon, hiddenUnlockIcon, unlockFill;
        [SerializeField] private TMP_Text unlockCaption, unlockProgress, unlockLabel;
        [Tooltip("Chỉ hiện khi đã đủ thẻ.")]
        [SerializeField] private Button unlock;

        [Header("Nút chọn hero")]
        [SerializeField] private Button choose;
        [SerializeField] private GameObject usingState, lockedState;
        [SerializeField] private TMP_Text chooseLabel, usingLabel, lockedLabel;

        public Button Previous => previous;
        public Button Next => next;
        public Button Details => details;
        public Button Upgrade => upgrade;
        public Button Choose => choose;
        public Button Unlock => unlock;

        private static readonly StatType[] Stats =
        {
            StatType.Damage, StatType.HP, StatType.AttackSpeed, StatType.MovementSpeed, StatType.CriticalChance
        };

        private const string Unknown="???";
        private static string Word(string en,string vi,string es,string pt,string fr) => MenuLanguage.Code switch
            { "vi"=>vi, "es"=>es, "pt"=>pt, "fr"=>fr, _=>en };
        private static string Number(float v) => v.ToString("0.##",CultureInfo.InvariantCulture)
            .Replace('.', MenuLanguage.Code=="en" ? '.' : ',');
        private static string Level(int index) => Word("Level","Cấp","Nivel","Nível","Niv.")+" "+index;
        internal static string LockInfo(HeroData h) => h.UnlockAccountLevel > 0
            ? Word("Account level ","Cấp tài khoản ","Nivel de cuenta ","Nível de conta ","Niveau de compte ")+h.UnlockAccountLevel
            : h.UnlockCards>0 ? CardGoal(h)
            : h.UnlockAccountLevel<0 ? Word("Currently unavailable","Chưa thể mở khóa","No disponible","Indisponível","Indisponible") : MenuLanguage.Text("Locked");

        private static string CardGoal(HeroData h) => string.Format(Word("Collect {0} cards to unlock","Gom đủ {0} thẻ để mở khóa",
            "Reúne {0} cartas para desbloquear","Reúna {0} cartas para desbloquear","Réunis {0} cartes pour débloquer"),h.UnlockCards);

        internal void Bind(ArmoryManager armory, HeroData hero)
        {
            var save=armory.GetHeroSave(hero.Id);
            int index=Mathf.Clamp(save?.Level??0,0,hero.HeroLevelCount-1);
            bool mage=hero.Class==HeroClass.Mage;
            bool owned=save?.IsUnlocked==true;
            bool hidden=!owned && hero.HideWhileLocked;
            var data=hero.GetHeroLevel(index);

            BindPages(armory.GetAllHeroDataList(),hero);
            ShowImage(portrait,hiddenPortrait,hero.Icon,hidden);
            details.interactable=!hidden;
            normalAura.SetActive(!mage);
            otherAura.SetActive(mage);
            title.text="HEROES";
            nameLabel.text=hidden ? Unknown : MenuLanguage.Text(hero.Name);
            level.text=hidden ? Unknown : Level(index+1);
            role.text=hidden ? Unknown : mage ? Word("Area magic","Phép diện rộng","Magia de área","Magia em área","Magie de zone") :
                hero.Class is HeroClass.Knight or HeroClass.Guardian ? Word("Melee","Cận chiến","Cuerpo a cuerpo","Corpo a corpo","Mêlée") :
                hero.Class==HeroClass.Ranger ? Word("Ranged attack","Tấn công tầm xa","Ataque a distancia","Ataque à distância","Attaque à distance") :
                data.HeroRarity.ToString();
            difficulty.text=Difficulty(hero.Profile.Difficulty,hidden);

            BindStats(hero,data,index,armory.EquippedHero,hidden);
            if(hidden) traits.SetActive(false);
            else BindTraits(hero.Profile);
            BindSkills(hero,hidden);
            BindCards(hero,save,index,owned);
            BindUnlock(hero,save,hidden);
            BindChoice(armory,hero,save,owned);
        }

        private static void ShowImage(Image normal, Image silhouette, Sprite sprite, bool hidden)
        {
            normal.sprite=silhouette.sprite=sprite;
            normal.enabled=!hidden;
            silhouette.gameObject.SetActive(hidden);
        }

        private void BindPages(List<HeroData> heroes, HeroData hero)
        {
            bool several=heroes.Count>1;
            previous.gameObject.SetActive(several);
            next.gameObject.SetActive(several);
            for(int i=0;i<pages.Length;i++)
            {
                pages[i].SetActive(several && i<heroes.Count);
                currentPages[i].SetActive(i<heroes.Count && heroes[i]==hero);
            }
        }

        private void BindStats(HeroData hero, HeroLevel data, int index, HeroData equipped, bool hidden)
        {
            statsTitle.text=Word("Stats","Chỉ số","Atributos","Atributos","Stats");
            // Both heroes are read at the same level, so the difference comes from the hero alone.
            var other=!hidden && equipped && equipped!=hero
                ? equipped.GetHeroLevel(Mathf.Clamp(index,0,equipped.HeroLevelCount-1)) : null;
            comparison.text=equipped==hero ? Word("Hero in use","Hero đang dùng","Héroe en uso","Herói em uso","Héros équipé") :
                other==null ? "" : string.Format(Word("Compared with {0} at level {1}","So với {0}, cùng cấp {1}","Comparado con {0}, nivel {1}",
                    "Comparado com {0}, nível {1}","Comparé à {0}, niveau {1}"),MenuLanguage.Text(equipped.Name),index+1);

            for(int i=0;i<stats.Length;i++)
            {
                var row=stats[i];
                var stat=Stats[i];
                string unit=stat==StatType.CriticalChance ? "%" : "";
                float value=data.GetStatValue(stat);
                row.label.text=Caption(stat);
                row.value.text=hidden ? Unknown : Number(value)+(stat==StatType.AttackSpeed ? Word("/s","/giây","/s","/s","/s") : unit);
                int filled=hidden ? 0 : hero.Profile.GetBars(stat);
                for(int bar=0;bar<row.bars.Length;bar++) row.bars[bar].SetActive(bar<filled);

                float difference=other==null ? 0f : value-other.GetStatValue(stat);
                bool visible=Mathf.Abs(difference)>=0.005f;
                row.better.SetActive(visible && difference>0f);
                row.worse.SetActive(visible && difference<0f);
                if(visible) (difference>0f ? row.betterAmount : row.worseAmount).text=Number(Mathf.Abs(difference))+unit;
            }
        }

        private void BindTraits(HeroProfile profile)
        {
            strengthsTitle.text=Word("Strengths","Ưu điểm","Ventajas","Vantagens","Points forts");
            weaknessesTitle.text=Word("Weaknesses","Nhược điểm","Desventajas","Desvantagens","Points faibles");
            int count=BindTraits(strengths,profile.Strengths)+BindTraits(weaknesses,profile.Weaknesses);
            traits.SetActive(count>0);
        }

        private static int BindTraits(Trait[] rows, IReadOnlyList<HeroProfileLine> lines)
        {
            int count=Mathf.Min(rows.Length,lines?.Count??0);
            for(int i=0;i<rows.Length;i++)
            {
                rows[i].root.SetActive(i<count);
                if(i<count) rows[i].label.text=lines[i].Text;
            }
            return count;
        }

        private void BindSkills(HeroData hero, bool hidden)
        {
            var active=hero.ActiveSkill;
            var second=hero.SecondSkill;
            skill.SetActive(active && !second);
            twoSkills.SetActive(active && second);
            if(!active) return;
            if(!second)
            {
                ShowImage(skillIcon,hiddenSkillIcon,active.Icon,hidden);
                skillName.text=hidden ? Unknown : active.DisplayName;
                skillEffect.text=hidden ? "" : Effect(active);
                mana.text=hidden ? Unknown : Mana(hero,Skills.HeroSkillSlot.First);
                cooldown.text=hidden ? Unknown : Cooldown(active);
                return;
            }
            BindSkillRow(skillRows[0],active,Mana(hero,Skills.HeroSkillSlot.First),hidden,false);
            BindSkillRow(skillRows[1],second,Mana(hero,Skills.HeroSkillSlot.Second),hidden,!hidden && !Skills.SkillTree.IsSecondSkillOpen(hero));
        }

        private static void BindSkillRow(SkillRow row, HeroSkillData data, string mana, bool hidden, bool locked)
        {
            ShowImage(row.icon,row.hiddenIcon,data.Icon,hidden);
            if(row.lockedIcon)
            {
                row.icon.enabled=!hidden && !locked;
                row.lockedIcon.sprite=data.Icon;
                row.lockedIcon.gameObject.SetActive(locked);
            }
            if(row.lockedCost)
            {
                row.cost.gameObject.SetActive(!locked);
                row.lockedCost.gameObject.SetActive(locked);
                if(locked) row.lockedCost.text=Word("Opens with Skill Upgrades","Mở cùng Nâng cấp kỹ năng","Se abre con Mejoras de habilidad",
                    "Abre com Melhorias de habilidade","S'ouvre avec Améliorations");
            }
            row.name.text=hidden ? Unknown : data.DisplayName;
            row.effect.text=hidden ? "" : Effect(data);
            row.cost.text=hidden ? "" : mana+"  ·  "+Cooldown(data);
        }

        private static string Mana(HeroData hero, Skills.HeroSkillSlot slot) => Number(Skills.SkillTree.GetManaCost(hero,slot))+" MP";
        private static string Cooldown(HeroSkillData data) => string.Format(
            Word("Cooldown {0}s","Hồi {0} giây","Recarga {0}s","Recarga {0}s","Recharge {0}s"),Number(data.Cooldown));

        private static string Effect(HeroSkillData data) => data switch
            {
                RangerFurySkillData fury => string.Format(fury.DamageMultiplier>1f ?
                    Word("Rapid fire for {0}s,\ndamage +{1}%.","Bắn liên tục trong {0} giây,\nsát thương tăng {1}%.","Disparo rápido de {0}s,\ndaño +{1}%.",
                        "Disparo rápido por {0}s,\ndano +{1}%.","Tir rapide pendant {0}s,\ndégâts +{1}%.") :
                    Word("Rapid fire for {0}s.","Bắn liên tục trong {0} giây.","Disparo rápido de {0}s.","Disparo rápido por {0}s.","Tir rapide pendant {0}s."),
                    Number(fury.Duration),Number((fury.DamageMultiplier-1f)*100f)),
                MageIceOrbSkillData orb => string.Format(Word("Explodes in an area\nfor {0}× attack damage.","Nổ lan, sát thương\ngấp {0} lần Sức công.",
                    "Explota en área\ncon {0}× de ataque.","Explode em área\ncom {0}× de ataque.","Explose en zone,\n{0}× l'attaque."),Number(orb.DamageMultiplier)),
                HeroKitSkillData kit => kit.GetDescription(),
                _ => ""
            };

        private void BindCards(HeroData hero, HeroSaveData save, int index, bool owned)
        {
            locked.SetActive(!owned && !save.CanCollectUnlockCards(hero));
            shard.SetActive(owned);
            bool max=index>=hero.HeroLevelCount-1;
            upgrade.gameObject.SetActive(owned && !max);
            if(!owned)
            {
                requirement.text=LockInfo(hero);
                return;
            }
            shardIcon.sprite=hero.Shard && hero.Shard.Icon ? hero.Shard.Icon : hero.Icon;
            shardName.text=Word("Hero cards","Thẻ anh hùng","Cartas de héroe","Cartas de herói","Cartes de héros");
            progress.text=max ? "MAX" : $"{save.Shards} / {save.ShardsToUpgrade}";
            shardFill.fillAmount=max ? 1f : Mathf.Clamp01((float)save.Shards/Mathf.Max(1,save.ShardsToUpgrade));
            upgradeLabel.text=Word("Upgrade","Nâng cấp","Mejorar","Melhorar","Améliorer");
        }

        private void BindUnlock(HeroData hero, HeroSaveData save, bool hidden)
        {
            bool collecting=save.CanCollectUnlockCards(hero);
            unlockCards.SetActive(collecting);
            if(!collecting) return;
            ShowImage(unlockIcon,hiddenUnlockIcon,!hidden && hero.Shard && hero.Shard.Icon ? hero.Shard.Icon : hero.Icon,hidden);
            unlockCaption.text=CardGoal(hero);
            unlockProgress.text=$"{save.Shards} / {hero.UnlockCards}";
            unlockFill.fillAmount=Mathf.Clamp01((float)save.Shards/hero.UnlockCards);
        }

        private void BindChoice(ArmoryManager armory, HeroData hero, HeroSaveData save, bool owned)
        {
            bool ready=save.CanUnlockWithCards(hero);
            bool equipped=armory.EquippedHero==hero;
            bool available=owned && !equipped;
            string blocked=available ? armory.GetHeroSelectionBlockReason(hero.Id) : null;
            usingState.SetActive(equipped);
            lockedState.SetActive(!equipped && !owned && !ready);
            unlock.gameObject.SetActive(ready);
            unlockLabel.text=Word("Unlock","Mở khóa","Desbloquear","Desbloquear","Débloquer");
            choose.gameObject.SetActive(available);
            choose.interactable=available && blocked==null;
            usingLabel.text=Word("In use","Đang dùng","En uso","Em uso","Équipé");
            lockedLabel.text=save.CanCollectUnlockCards(hero) ? string.Format(Word("{0} more cards needed","Cần thêm {0} thẻ",
                "Faltan {0} cartas","Faltam {0} cartas","Encore {0} cartes"),hero.UnlockCards-save.Shards) :
                hero.UnlockAccountLevel<0 ? Word("Unavailable","Tạm khóa","Bloqueado","Bloqueado","Bloqué") : LockInfo(hero);
            chooseLabel.text=blocked!=null ? MenuLanguage.Text(blocked) :
                string.Format(Word("Choose {0}","Chọn {0}","Elegir {0}","Escolher {0}","Choisir {0}"),MenuLanguage.Text(hero.Name));
        }

        private static string Caption(StatType stat) => stat switch
        {
            StatType.Damage => Word("Attack","Sức công","Ataque","Ataque","Attaque"),
            StatType.HP => Word("HP","Máu","Vida","Vida","PV"),
            StatType.AttackSpeed => Word("Attack speed","Tốc độ đánh","Vel. de ataque","Vel. de ataque","Vit. d'attaque"),
            StatType.MovementSpeed => Word("Move speed","Tốc độ chạy","Vel. de movimiento","Vel. de movimento","Vit. de course"),
            _ => Word("Crit","Chí mạng","Crítico","Crítico","Critique")
        };

        private static string Difficulty(HeroDifficulty value, bool hidden)
        {
            string text=hidden ? Unknown : value switch
            {
                HeroDifficulty.Easy => Word("Easy","Dễ","Fácil","Fácil","Facile"),
                HeroDifficulty.Hard => Word("Hard","Khó","Difícil","Difícil","Difficile"),
                _ => Word("Medium","Vừa","Media","Média","Moyenne")
            };
            return Word("Difficulty: ","Độ khó: ","Dificultad: ","Dificuldade: ","Difficulté : ")+text;
        }
    }
}
