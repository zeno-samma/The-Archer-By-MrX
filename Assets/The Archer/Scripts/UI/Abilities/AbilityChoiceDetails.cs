using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.Abilities.UI
{
    [System.Serializable]
    internal sealed class AbilityChoiceDetails
    {
        [System.Serializable]
        private class Line
        {
            public GameObject root;
            public TMP_Text label, before, gain, loss, equal;

            public void Bind(AbilityPreview.Comparison row)
            {
                root.SetActive(true);
                label.text = row.Label;
                before.text = row.Before;
                gain.gameObject.SetActive(row.Tone > 0);
                loss.gameObject.SetActive(row.Tone < 0);
                equal.gameObject.SetActive(row.Tone == 0);
                var target = row.Tone > 0 ? gain : row.Tone < 0 ? loss : equal;
                target.text = row.After;
            }
        }

        [SerializeField] private TMP_Text hpLabel, hp, atkLabel, atk, speedLabel, speed, hint;
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_Text title, rank, summary, statLabel, currentLabel, afterLabel;
        [SerializeField] private TMP_Text noteTitle, note, backText, takeText;
        [SerializeField] private GameObject requirements;
        [SerializeField] private TMP_Text requirementHeading, requirementList;
        [SerializeField] private Image icon;
        [SerializeField] private Line[] lines;
        [SerializeField] private Button back, close, take;
        private AbilityCardBehavior card;
        internal bool IsOpen => overlay && overlay.activeSelf;
        internal bool Ready => overlay != null;

        internal void Init()
        {
            if (!Ready) return;
            overlay.SetActive(false);
            back.onClick.AddListener(Dismiss);
            close.onClick.AddListener(Dismiss);
            take.onClick.AddListener(Confirm);
        }

        internal void UpdateStats()
        {
            var player = StageController.Player;
            if (!Ready || !player) return;
            bool vi = MenuLanguage.Code == "vi";
            string N(float n) => AbilityPreview.Number(n,vi);
            hpLabel.text = vi ? "Sinh lực" : "Health";
            hp.text = StatNumber.Health(player.HP) + "/" + StatNumber.Health(player.MaxHP);
            atkLabel.text = vi ? "Sức công" : "Attack";
            // Leave out short effects such as Ranger Fury, otherwise the same build shows a different attack on every level-up.
            atk.text = StatNumber.Attack(player.Stats.AttackDamageStat.StableValue).ToString();
            speedLabel.text = vi ? "Tốc đánh" : "Atk speed";
            speed.text = N(player.Stats.AttackSpeedStat.StableValue) + (vi ? "/giây" : "/sec");
            hint.text = vi ? "Nhấn i để xem chi tiết    ·    Chạm thẻ để chọn" : "Tap i for details    ·    Tap a card to choose";
        }

        internal void Open(AbilityCardBehavior target, string rarity)
        {
            if (!Ready || IsOpen || target.Preview == null) return;
            var view = target.Preview;
            card = target;
            icon.sprite = view.Data.Icon;
            title.text = view.Title;
            rank.text = rarity + "  ·  " + view.Status;
            summary.text = view.Summary();
            var prerequisites = view.Data.Prerequisites;
            // All current skills with prerequisites use at most two comparison rows.
            bool showRequirements = prerequisites != null && prerequisites.Count > 0 && view.Rows.Count <= 2;
            requirements.SetActive(showRequirements);
            if (showRequirements)
            {
                requirementHeading.text = view.T("Cần một trong các kỹ năng", "Requires one of these skills");
                var database = StageController.AbilitiesManager.AbilitiesDatabase;
                requirementList.text = string.Join(" · ", prerequisites.ConvertAll(type =>
                {
                    var ability = database.GetAbility(type);
                    return ability ? MenuLanguage.Text(ability.Title) : type.ToString();
                }));
            }
            statLabel.text = view.T("Chỉ số","Stat");
            currentLabel.text = view.T("Hiện tại", "Current");
            afterLabel.text = view.T("Sau khi chọn", "After");
            for (int i = 0; i < lines.Length; i++)
            {
                if (i < view.Rows.Count) lines[i].Bind(view.Rows[i]);
                else lines[i].root.SetActive(false);
            }
            noteTitle.text = view.T("CÁCH HOẠT ĐỘNG", "HOW IT WORKS");
            note.text = view.Explanation;
            backText.text = view.T("QUAY LẠI", "BACK");
            takeText.text = view.T("CHỌN THẺ NÀY", "CHOOSE CARD");
            overlay.SetActive(true);
            Focus();
        }

        internal void Focus()
        {
            if (IsOpen && EventSystem.current) EventSystem.current.SetSelectedGameObject(back.gameObject);
        }

        private void Confirm()
        {
            var target = card;
            if (!IsOpen || !target || !target.Selectable.IsInteractable() || !target.Selectable.isActiveAndEnabled) return;
            Hide();
            target.SelectFromDetails();
        }

        private void Dismiss() => Hide(true);

        internal void Hide(bool restoreFocus = false)
        {
            if (!IsOpen) return;
            var target = card;
            card = null;
            overlay.SetActive(false);
            if (restoreFocus && target && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(target.Info.gameObject);
        }
    }
}
