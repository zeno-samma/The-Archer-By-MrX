using MrX.Rewards;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    [DefaultExecutionOrder(50)]
    public sealed class StageLuckyRewards : MonoBehaviour
    {
        [SerializeField] private Button wheelButton, chestButton;
        [SerializeField] private LuckyRewardsPopup wheelPopup;
        [SerializeField] private EquipmentChestPopup chestPopup;
        public LuckyRewardsService Service { get; private set; }
        public EquipmentChestService ChestService { get; private set; }

        private void Start()
        {
            Service = new LuckyRewardsService(GameController.CurrenciesManager, GameController.SaveManager,
                new LuckyRewardDelivery(GameController.ArmoryManager, GameController.CurrenciesManager));
            ChestService = new EquipmentChestService(GameController.CurrenciesManager, GameController.SaveManager,
                GameController.ArmoryManager);
            wheelButton.onClick.AddListener(OpenWheel);
            chestButton.onClick.AddListener(OpenChest);
        }

        private void OnDestroy()
        {
            if (wheelButton) wheelButton.onClick.RemoveListener(OpenWheel);
            if (chestButton) chestButton.onClick.RemoveListener(OpenChest);
        }

        private void OpenWheel()
        {
            if (Service != null && CanOpen()) wheelPopup.Show(Service);
        }

        private void OpenChest()
        {
            if (ChestService != null && chestPopup && CanOpen()) chestPopup.Show(ChestService);
        }

        private static bool CanOpen()
        {
            var screen = GameController.MainMenuScreenBehavior;
            return screen != null && screen.IsDockEnabled && screen.CurrentPageType == MainMenuPageType.Stages;
        }
    }
}
