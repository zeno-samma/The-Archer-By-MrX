using System;
using MrX.Armory;
using MrX.Easing;
using MrX.Localization;
using MrX.LoginGifts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>One day on the gift board. Every state is drawn in the prefab.</summary>
    public sealed class LoginGiftDayCard : MonoBehaviour
    {
        [Serializable]
        private sealed class Slot
        {
            public GameObject root;
            public Image icon;
            public TMP_Text amount;
        }

        [Serializable]
        private sealed class EquipmentView
        {
            public GameObject root;
            [InspectorName("Khung theo phẩm chất")] public Image frame;
            public Image icon;
            [InspectorName("Chữ loại và phẩm chất")] public TMP_Text kind;
            [InspectorName("Tên món, có thể để trống")] public TMP_Text title;
            [InspectorName("Ghi chú vũ khí, có thể để trống")] public TMP_Text note;
            [InspectorName("Ẩn khi đã nhận, có thể để trống")] public GameObject hiddenWhenClaimed;
            [InspectorName("Hình chỉ hiện khi không có trang bị")] public GameObject replacedArt;
        }

        [SerializeField, InspectorName("Ô thường")] private GameObject normal;
        [SerializeField] private TMP_Text normalLabel;
        [SerializeField, InspectorName("Ô hôm nay")] private GameObject today;
        [SerializeField] private TMP_Text todayLabel;
        [SerializeField, InspectorName("Lớp phủ đã nhận")] private GameObject claimed;
        [SerializeField] private TMP_Text claimedLabel;
        [SerializeField] private RectTransform claimedTick;
        [SerializeField, InspectorName("Các món quà")] private Slot[] slots = Array.Empty<Slot>();
        [SerializeField, InspectorName("Khi quà là trang bị")] private EquipmentView equipment = new EquipmentView();

        private IEasingCoroutine stamping;

        public void Show(int day, LoginGiftDay data, bool isToday, bool isClaimed, bool vi)
        {
            normal.SetActive(!isToday);
            today.SetActive(isToday);
            claimed.SetActive(isClaimed);
            normalLabel.text = vi ? $"Ngày {day}" : $"Day {day}";
            todayLabel.text = vi ? "Hôm nay" : "Today";
            claimedLabel.text = vi ? "Đã nhận" : "Claimed";

            bool isEquipment = data.Rewards.Count > 0 && data.Rewards[0].Kind == LoginGiftRewardKind.Equipment;
            equipment.root.SetActive(isEquipment);
            if (equipment.replacedArt) equipment.replacedArt.SetActive(!isEquipment);
            if (isEquipment) ShowEquipment(LoginGift.Resolve(data.Rewards[0]).Item, isClaimed, vi);

            for (int i = 0; i < slots.Length; i++)
            {
                bool used = !isEquipment && i < data.Rewards.Count;
                slots[i].root.SetActive(used);
                if (!used) continue;
                var grant = LoginGift.Resolve(data.Rewards[i]);
                slots[i].icon.sprite = grant.Icon;
                slots[i].amount.text = CombatPowerPopup.Number(grant.Amount, vi);
            }
        }

        private void ShowEquipment(ItemData item, bool isClaimed, bool vi)
        {
            var rarity = item.ItemLevels[0].ItemRarity;
            var rarityStyle = GameController.ArmoryManager?.GetItemRarityData(rarity);
            equipment.icon.sprite = item.Icon;
            equipment.frame.overrideSprite = rarityStyle?.NarrowBorderBackground;
            string kindName = MenuLanguage.Text(item.ItemType.ToString()), rarityName = MenuLanguage.Text(rarity.ToString());
            string color = ColorUtility.ToHtmlStringRGB(rarityStyle?.MainColor ?? Color.white);
            equipment.kind.text = $"<color=#{color}>" + (vi ? $"{kindName} {rarityName}" : $"{rarityName} {kindName}") + "</color>";
            if (equipment.title) equipment.title.text = MenuLanguage.Text(item.ItemName);
            if (equipment.note)
            {
                equipment.note.gameObject.SetActive(item.ItemType == ItemType.Weapon);
                equipment.note.text = vi ? "Đúng loại vũ khí của nhân vật đang dùng" : "Matches the hero you are using";
            }
            if (equipment.hiddenWhenClaimed) equipment.hiddenWhenClaimed.SetActive(!isClaimed);
        }

        public void PlayClaimed()
        {
            stamping.StopIfExists();
            claimedTick.localScale = Vector3.one * 1.8f;
            stamping = claimedTick.DoLocalScale(Vector3.one, 0.28f).SetEasing(EasingType.BackOut).SetUnscaledTime(true);
        }

        private void OnDisable()
        {
            stamping.StopIfExists();
            claimedTick.localScale = Vector3.one;
        }
    }
}
