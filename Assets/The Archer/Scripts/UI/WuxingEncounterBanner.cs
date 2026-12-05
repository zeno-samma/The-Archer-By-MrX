using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class WuxingEncounterBanner : MonoBehaviour
    {
        [SerializeField] private TMP_Text title, details;
        [SerializeField] private Button fightButton;
        [SerializeField] private Image bossIcon;
        [SerializeField] private Sprite[] elementIcons;

        private void Awake() => fightButton.onClick.AddListener(Continue);

        public void Show()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);

            var boss = WuxingEncounter.BossElement;
            var active = WuxingEncounter.CombatElement;
            bossIcon.sprite = WuxingUiText.Icon(elementIcons, boss);
            title.text = $"Boss element: {WuxingUiText.Name(boss)}";
            int dealtPercent = Mathf.RoundToInt(WuxingEncounter.GetDamageMultiplier(active, boss) * 100);
            int takenPercent = Mathf.RoundToInt(WuxingEncounter.GetDamageMultiplier(boss, active) * 100);
            details.text = $"{WuxingUiText.Name(active)} · Dealt {dealtPercent}% · Taken {takenPercent}%";
            EventSystem.current?.SetSelectedGameObject(fightButton.gameObject);
        }

        private void Continue()
        {
            gameObject.SetActive(false);
            WuxingEncounter.ConfirmPreview();
        }
    }
}
