using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class RunRageBar : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private Button castButton;
        [SerializeField] private Image icon;
        [SerializeField] private Material unavailableIconMaterial;
        [SerializeField] private Image cooldownRing;
        [SerializeField] private Image readyRim;
        [SerializeField] private Image dimOverlay;
        [SerializeField] private TMP_Text countdownLabel;
        [SerializeField] private TMP_Text skillNameLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField, InspectorName("Chữ báo thiếu (không bắt buộc)")] private TMP_Text shortageLabel;
        [SerializeField, InspectorName("Tốn thể lực thay vì nội lực")] private bool usesStamina;
        [SerializeField, InspectorName("Dùng ngay khi chạm")] private bool castOnPress;

        private enum DisplayState { Unset, Ready, NoMana, NoTarget, FullHealth, Cooldown, Unavailable }

        private DisplayState displayedState;
        private int displayedCooldown = -1;
        private int displayedBuff = -1;
        private int resourceCost;
        private Sprite defaultIcon;
        private Material readyIconMaterial;
        private bool defaultArtCaptured;
        private UnityAction castAction;

        public void Bind(string skillName, Sprite skillIcon, float cost, UnityAction onCast)
        {
            RemoveCastListener();
            castAction = onCast;
            castButton.onClick.AddListener(castAction);

            if (!defaultArtCaptured)
            {
                defaultIcon = icon.sprite;
                readyIconMaterial = icon.material;
                defaultArtCaptured = true;
            }

            icon.sprite = skillIcon != null ? skillIcon : defaultIcon;
            resourceCost = Mathf.Max(0, Mathf.CeilToInt(cost));
            skillNameLabel.text = string.IsNullOrWhiteSpace(skillName) ? "Hero Skill" : skillName;
            displayedState = DisplayState.Unset;
            gameObject.SetActive(true);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!castOnPress || eventData.button != PointerEventData.InputButton.Left || !castButton.interactable) return;
            // The press already casts, so releasing it must not cast again.
            eventData.eligibleForClick = false;
            castAction?.Invoke();
        }

        public void ShowState(float cooldownRemaining, float cooldownDuration, float buffRemaining,
            bool controlsAvailable, bool hasMana, bool hasTarget, bool needsWound = false)
        {
            var state = cooldownRemaining > 0f || buffRemaining > 0f ? DisplayState.Cooldown
                : !controlsAvailable ? DisplayState.Unavailable
                : needsWound ? DisplayState.FullHealth
                : !hasMana ? DisplayState.NoMana
                : !hasTarget ? DisplayState.NoTarget : DisplayState.Ready;
            bool ready = state == DisplayState.Ready;
            if (castButton.interactable != ready) castButton.interactable = ready;

            // Cover the joystick surface while cooling down, but give modals priority.
            if (castButton.targetGraphic.raycastTarget != controlsAvailable)
                castButton.targetGraphic.raycastTarget = controlsAvailable;

            bool stateChanged = state != displayedState;
            if (stateChanged)
            {
                icon.material = ready ? readyIconMaterial : unavailableIconMaterial;
                readyRim.enabled = ready;
                dimOverlay.enabled = !ready;
            }

            bool isCoolingDown = cooldownRemaining > 0f;
            cooldownRing.fillAmount = isCoolingDown && cooldownDuration > 0f
                ? 1f - Mathf.Clamp01(cooldownRemaining / cooldownDuration) : 0f;
            cooldownRing.enabled = isCoolingDown;

            int cooldownSeconds = Mathf.CeilToInt(cooldownRemaining);
            int buffSeconds = Mathf.CeilToInt(buffRemaining);
            if (!stateChanged && displayedCooldown == cooldownSeconds && displayedBuff == buffSeconds) return;

            displayedState = state;
            displayedCooldown = cooldownSeconds;
            displayedBuff = buffSeconds;
            countdownLabel.text = isCoolingDown ? cooldownSeconds.ToString() : string.Empty;
            bool vi = Localization.MenuLanguage.Code == "vi";
            string unit = vi ? (usesStamina ? "thể lực" : "nội lực") : usesStamina ? "SP" : "MP";
            string status = state switch
            {
                DisplayState.Ready when vi && resourceCost > 0 => $"{resourceCost} {unit}",
                DisplayState.NoMana when shortageLabel != null => vi ? $"Thiếu {unit}" : $"Need {resourceCost} {unit}",
                DisplayState.NoMana when vi => $"Cần {resourceCost} {unit}",
                DisplayState.NoTarget when vi => "Ngoài tầm",
                DisplayState.FullHealth => vi ? "Đầy máu" : "Full HP",
                DisplayState.Cooldown when vi && buffSeconds > 0 => $"Còn {buffSeconds} giây",
                DisplayState.Cooldown when buffSeconds > 0 => $"Buff {buffSeconds}s",
                DisplayState.Cooldown => vi ? "Đang hồi" : "Cooldown",
                DisplayState.NoMana => $"Need {resourceCost} {unit}",
                DisplayState.NoTarget => "No target in range",
                DisplayState.Ready when resourceCost > 0 => $"Ready · {resourceCost} {unit}",
                DisplayState.Ready => "Ready",
                _ => string.Empty
            };
            bool isShort = shortageLabel != null && state == DisplayState.NoMana;
            statusLabel.text = isShort ? string.Empty : status;
            if (shortageLabel != null) shortageLabel.text = isShort ? status : string.Empty;
        }

        public void Hide()
        {
            RemoveCastListener();
            if (castButton != null) castButton.interactable = false;
            gameObject.SetActive(false);
        }

        private void RemoveCastListener()
        {
            if (castAction == null) return;
            if (castButton != null) castButton.onClick.RemoveListener(castAction);
            castAction = null;
        }

        private void OnDestroy() => RemoveCastListener();
    }
}
