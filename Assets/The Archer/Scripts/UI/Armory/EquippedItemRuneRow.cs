using MrX.Armory;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquippedItemRuneRow : MonoBehaviour
    {
        [SerializeField] private Image runeIcon;
        [SerializeField] private TMP_Text slotText, effectText, actionText;
        [SerializeField] private Button actionButton;
        [SerializeField] private GameObject lockedIndicator;

        internal Button ActionButton => actionButton;

        internal void Bind(int index, bool unlocked, bool nextSocket, string runeId, RuneData rune, string lockMessage)
        {
            bool occupied = unlocked && !string.IsNullOrEmpty(runeId);
            string name = occupied ? rune?.ShortName ?? "Rune unavailable" : unlocked ? "Empty" : "Locked";
            slotText.text = $"Socket {index + 1} · {name}";
            runeIcon.sprite = occupied ? rune?.Icon : null;
            runeIcon.gameObject.SetActive(runeIcon.sprite != null);
            if (lockedIndicator != null) lockedIndicator.SetActive(!unlocked);

            actionButton.interactable = unlocked || nextSocket;
            actionText.text = occupied ? "Remove" : unlocked ? "Inlay" : nextSocket ? "Unlock" : "Locked";
            effectText.text = lockMessage != null ? (index == 0 ? lockMessage : string.Empty) :
                occupied ? RuneAvailabilitySettings.IsBanned(rune)
                ? MenuLanguage.Text("Rune unavailable") : rune?.BonusDescription ?? string.Empty :
                unlocked ? "Choose a compatible rune" :
                nextSocket ? $"{EquipmentRuneSockets.GetHammerBalance():N0}/{EquipmentRuneSockets.GetUnlockHammerCost(index):N0} hammers" :
                "Unlock the previous socket first";
        }
    }
}
