using MrX.Easing;
using MrX.Localization;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public class BossfightProgressbarBehavior : MonoBehaviour
    {
        [SerializeField] protected RectMask2D rectMask;
        [SerializeField] protected CanvasGroup canvasGroup;
        [SerializeField] protected TMP_Text bossNameText;
        [SerializeField] private Image elementBadge;
        [SerializeField] private TMP_Text elementName;
        [SerializeField] private GameObject[] elementMarks;
        [Header("Tower encounter")]
        [SerializeField] private MayaTowerView towerMap;
        [SerializeField] private GameObject standardIcon, towerHeader;
        [SerializeField] private Image towerPortrait;
        [SerializeField] private TMP_Text towerFloor, towerName;
        private WuxingElement displayedElement;

        protected List<HealthbarBehavior> healthbars = new List<HealthbarBehavior>();

        private void OnEnable() => MenuLanguage.Changed += RefreshElementLabel;
        private void OnDisable() => MenuLanguage.Changed -= RefreshElementLabel;

        private void RefreshElementLabel()
        {
            if (!elementName || !WuxingEncounter.IsElement(displayedElement)) return;
            var key = displayedElement == WuxingElement.Wood && MenuLanguage.Code != "en"
                ? "Wood element" : WuxingUiText.Name(displayedElement);
            elementName.text = (MenuLanguage.Code == "vi" ? "Hệ " : "") + MenuLanguage.Text(key);
        }

        public void ShowEncounter(string name, WuxingElement element)
        {
            if (!elementName && WuxingEncounter.IsElement(element))
                name += $" (Element: {WuxingUiText.Name(element)})";
            SetElement(element);
            Show(name);
        }

        public virtual void Show(string bossName)
        {
            bool tower = StageController.IsTowerRun && towerMap && towerHeader;
            if (towerHeader) towerHeader.SetActive(tower);
            if (standardIcon) standardIcon.SetActive(!tower);
            bossNameText.gameObject.SetActive(!tower);
            if (tower)
            {
                var floor = MayaTowerView.ActiveFloor;
                towerFloor.text = floor.Label;
                towerName.text = bossName;
                towerPortrait.sprite = towerMap.BossPortrait(floor.Boss);
            }
            else bossNameText.text = bossName;

            gameObject.SetActive(true);
            canvasGroup.alpha = 0f;
            canvasGroup.DoAlpha(1f, 0.3f);
        }

        internal void ShowTowerCast(string vietnamese, string english)
        {
            if (StageController.IsTowerRun && towerName && towerHeader && towerHeader.activeSelf)
                towerName.text = MenuLanguage.Code == "vi" ? vietnamese : english;
        }

        internal void ShowEnraged()
        {
            if (bossNameText) bossNameText.text = MrX.Localization.MenuLanguage.Code == "vi" ? "CUỒNG NỘ" : "ENRAGED";
        }

        public virtual void Hide()
        {
            canvasGroup.DoAlpha(0f, 0.3f).SetOnFinish(() =>
            {
                gameObject.SetActive(false);
                Clear();
            });
        }

        public virtual void AddHealthbar(HealthbarBehavior healthbar)
        {
            healthbars.Add(healthbar);
            RefreshElementBadge();
        }

        private void Update()
        {
            if (healthbars.Count > 0)
            {
                var maxHP = 0f;
                var hp = 0f;
                for (int i = 0; i < healthbars.Count; i++)
                {
                    var healthbar = healthbars[i];

                    maxHP += healthbar.MaxHP;
                    hp += healthbar.HP;
                }

                RefreshElementBadge();

                if (maxHP == 0)
                {
                    SetProgress(0);
                }
                else
                {
                    SetProgress(hp / maxHP);
                }
            }
        }

        protected virtual void Clear()
        {
            healthbars.Clear();
            SetElement(WuxingElement.None);
        }

        private void RefreshElementBadge()
        {
            if (elementBadge == null) return;

            foreach (var healthbar in healthbars)
            {
                if (healthbar.IsZero || !WuxingEncounter.IsElement(healthbar.Element)) continue;

                if (displayedElement != healthbar.Element) SetElement(healthbar.Element);
                return;
            }

            if (displayedElement != WuxingElement.None) SetElement(WuxingElement.None);
        }

        private void SetElement(WuxingElement element)
        {
            displayedElement = element;
            if (!elementBadge) return;
            bool visible = WuxingEncounter.IsElement(element);
            elementBadge.transform.parent.gameObject.SetActive(visible);
            if (!visible) return;
            RefreshElementLabel();
            if (elementMarks != null && elementMarks.Length > 0)
            {
                for (int i = 0; i < elementMarks.Length; i++)
                    if (elementMarks[i]) elementMarks[i].SetActive(i + 1 == (int)element);
            }
            else elementBadge.color = WuxingUiText.BadgeColor(element);
        }

        protected virtual void SetProgress(float progress)
        {
            Vector4 padding = rectMask.padding;
            padding.z = rectMask.rectTransform.rect.width * (1 - progress);
            rectMask.padding = padding;
        }
    }
}
