using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class RunRageBar : MonoBehaviour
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

        private enum DisplayState { Unset, Ready, NoMana, NoTarget, Cooldown, Unavailable }

        private DisplayState displayedState;
        private int displayedCooldown = -1;
        private int displayedBuff = -1;
        private int manaCost;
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
            manaCost = Mathf.Max(0, Mathf.CeilToInt(cost));
            skillNameLabel.text = string.IsNullOrWhiteSpace(skillName) ? "Hero Skill" : skillName;
            displayedState = DisplayState.Unset;
            gameObject.SetActive(true);
        }

        public void ShowState(float cooldownRemaining, float cooldownDuration, float buffRemaining,
            bool controlsAvailable, bool hasMana, bool hasTarget)
        {
            var state = cooldownRemaining > 0f || buffRemaining > 0f ? DisplayState.Cooldown
                : !controlsAvailable ? DisplayState.Unavailable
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
            statusLabel.text = state switch
            {
                DisplayState.Ready when vi && manaCost > 0 => $"{manaCost} nội lực",
                DisplayState.NoMana when vi => $"Cần {manaCost} nội lực",
                DisplayState.NoTarget when vi => "Ngoài tầm",
                DisplayState.Cooldown when vi && buffSeconds > 0 => $"Còn {buffSeconds} giây",
                DisplayState.Cooldown when buffSeconds > 0 => $"Buff {buffSeconds}s",
                DisplayState.NoMana => $"Need {manaCost} MP",
                DisplayState.NoTarget => "No target in range",
                DisplayState.Ready when manaCost > 0 => $"Ready · {manaCost} MP",
                DisplayState.Ready => "Ready",
                _ => string.Empty
            };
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
