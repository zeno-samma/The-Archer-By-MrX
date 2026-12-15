using System;
using System.Globalization;
using MrX.Armory;
using MrX.Localization;
using MrX.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MrX.UI
{
    // Browsing a portrait never selects a hero in the save. The existing details page does that.
    public sealed class HeroShowcase : MonoBehaviour
    {
        [Serializable]
        public sealed class Card
        {
            public Button button;
            public Image portrait;
            public GameObject focus, tick, padlock;
            public TMP_Text name, usingLabel, lockedLabel, availableLabel;
            [NonSerialized] public HeroData hero;
            [NonSerialized] public UnityAction handler;
        }

        [SerializeField] private Card[] cards;
        [SerializeField] private Button details;
        [SerializeField] private Image portrait, skillIcon, shardIcon;
        [SerializeField] private GameObject skill, shard, locked, otherAura, normalAura;
        [SerializeField] private TMP_Text nameLabel, level, role, title, detailLabel;
        [SerializeField] private TMP_Text[] labels, values;
        [SerializeField] private TMP_Text skillName, skillEffect, mana, cooldown, shardName, progress, requirement;
        public Button Details => details;
        private Action<HeroData> choose;
        private static readonly StatType[] Stats = { StatType.Damage, StatType.HP, StatType.CriticalChance, StatType.MovementSpeed };
        private static string Word(string en,string vi,string es,string pt,string fr) => MenuLanguage.Code switch
            { "vi"=>vi, "es"=>es, "pt"=>pt, "fr"=>fr, _=>en };
        private static string Number(float v) => v.ToString("0.##",CultureInfo.InvariantCulture)
            .Replace('.', MenuLanguage.Code=="en" ? '.' : ',');
        private static string Level(int index) => Word("Level","Cấp","Nivel","Nível","Niv.")+" "+index;
        internal static string LockInfo(HeroData h) => h.UnlockAccountLevel > 0
            ? Word("Account level ","Cấp tài khoản ","Nivel de cuenta ","Nível de conta ","Niveau de compte ")+h.UnlockAccountLevel
            : h.UnlockAccountLevel<0 ? Word("Currently unavailable","Chưa thể mở khóa","No disponible","Indisponível","Indisponible") : MenuLanguage.Text("Locked");

        internal void Bind(ArmoryManager armory, HeroData hero, Action<HeroData> preview)
        {
            choose = preview;
            var available=armory.GetAllHeroDataList();
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                card.button.gameObject.SetActive(i<available.Count);
                if(i>=available.Count) continue;
                card.hero=available[i];
                if(card.handler==null)
                {
                    card.handler=()=>choose?.Invoke(card.hero);
                    card.button.onClick.AddListener(card.handler);
                }
                bool equipped=armory.EquippedHero==card.hero;
                bool blocked=!equipped && armory.GetHeroSave(card.hero.Id)?.IsUnlocked!=true;
                card.portrait.sprite=card.hero.Icon;
                card.name.text=card.hero.Name;
                card.focus.SetActive(card.hero==hero);
                card.tick.SetActive(equipped);
                card.padlock.SetActive(blocked);
                card.usingLabel.gameObject.SetActive(equipped);
                card.lockedLabel.gameObject.SetActive(blocked);
                card.availableLabel.gameObject.SetActive(!equipped && !blocked);
                card.usingLabel.text=Word("In use","Đang dùng","En uso","Em uso","Équipé");
                card.lockedLabel.text=card.hero.UnlockAccountLevel<0 ?
                    Word("Unavailable","Tạm khóa","Bloqueado","Bloqueado","Bloqué") : MenuLanguage.Text("Locked");
                card.availableLabel.text=Word("Available","Đã mở","Disponible","Disponível","Disponible");
            }

            var save=armory.GetHeroSave(hero.Id);
            int index=Mathf.Clamp(save?.Level??0,0,hero.HeroLevelCount-1);
            bool mage=hero.Class==HeroClass.Mage;
            var data=hero.GetHeroLevel(index);
            portrait.sprite=hero.Icon;
            normalAura.SetActive(!mage);
            otherAura.SetActive(mage);
            title.text="HEROES";
            detailLabel.text=Word("DETAILS","CHI TIẾT","DETALLES","DETALHES","DÉTAILS");
            nameLabel.text=MenuLanguage.Text(hero.Name);
            level.text=Level(index+1);
            role.text=mage ? Word("Area magic","Phép thuật diện rộng","Magia de área","Magia em área","Magie de zone") :
                hero.Class==HeroClass.Ranger ? Word("Ranged attack","Tấn công tầm xa","Ataque a distancia","Ataque à distância","Attaque à distance") :
                data.HeroRarity.ToString();
            labels[0].text=Word("Attack","Công","Ataque","Ataque","Attaque");
            labels[1].text=Word("HP","Máu","Vida","Vida","PV");
            labels[2].text=Word("Crit","Chí mạng","Crítico","Crítico","Critique");
            labels[3].text=Word("Speed","Tốc độ","Velocidad","Velocidade","Vitesse");
            for(int i=0;i<Stats.Length;i++) values[i].text=Number(data.GetStatValue(Stats[i]))+(i==2?"%":"");
            var active=hero.ActiveSkill;
            skill.SetActive(active);
            if(active)
            {
                skillIcon.sprite=active.Icon;
                skillName.text=active.DisplayName;
                skillEffect.text=active is RangerFurySkillData ranger ?
                    string.Format(Word("Rapid fire for {0}s.","Bắn liên tục trong {0} giây.","Disparo rápido de {0}s.","Disparo rápido por {0}s.","Tir rapide pendant {0}s."),Number(ranger.Duration))
                    : active is MageIceOrbSkillData ? Word("Deals area damage.","Gây sát thương diện rộng.","Inflige daño de área.","Causa dano em área.","Dégâts de zone.") : "";
                mana.text=Number(active.ManaCost)+" MP";
                cooldown.text=string.Format(Word("Cooldown {0}s","Hồi {0} giây","Recarga {0}s","Recarga {0}s","Recharge {0}s"),Number(active.Cooldown));
            }
            bool owned=save?.IsUnlocked==true;
            locked.SetActive(!owned);
            shard.SetActive(owned);
            if(owned)
            {
                shardIcon.sprite=hero.Shard ? hero.Shard.Icon : hero.Icon;
                shardName.text=Word("Hero cards","Thẻ anh hùng","Cartas de héroe","Cartas de herói","Cartes de héros");
                progress.text=index>=hero.HeroLevelCount-1 ? "MAX" : $"{save.Shards} / {save.ShardsToUpgrade}";
            }
            else requirement.text=LockInfo(hero);
        }

        private void OnDestroy()
        {
            choose=null;
            if(cards==null)return;
            foreach(var c in cards) if(c?.button && c.handler!=null)c.button.onClick.RemoveListener(c.handler);
        }
    }
}
