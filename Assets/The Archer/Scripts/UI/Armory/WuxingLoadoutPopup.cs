using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class WuxingLoadoutPopup : MonoBehaviour
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Button[] choices;
        [SerializeField] private GameObject[] selectedIndicators;

        private InputAction cancel;
        private MainMenuScreenBehavior menu;
        private Action onChanged;
        private Button opener;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            for (int index = 0; index < choices.Length; index++)
            {
                var element = (WuxingElement)(index + 1);
                choices[index].onClick.AddListener(() => Select(element));
            }
        }

        public void Open(Button source, Action changed)
        {
            if (gameObject.activeSelf) return;
            menu = GameController.MainMenuScreenBehavior;
            if (menu == null || !menu.IsDockEnabled) return;
            opener = source;
            onChanged = changed;
            menu.DisableDock();
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += OnCancel;
            int selectedIndex = RefreshSelection();
            EventSystem.current?.SetSelectedGameObject(choices[selectedIndex].gameObject);
        }

        public void Close() => gameObject.SetActive(false);

        private void OnCancel(InputAction.CallbackContext _) => Close();

        private void OnDisable()
        {
            if (cancel != null) cancel.performed -= OnCancel;
            cancel = null;
            if (menu != null) menu.EnableDock();
            menu = null;
            if (opener != null && opener.isActiveAndEnabled)
                EventSystem.current?.SetSelectedGameObject(opener.gameObject);
            opener = null;
            onChanged = null;
        }

        private void Select(WuxingElement element)
        {
            if (WuxingLoadoutSave.Load().TrySet(element)) onChanged?.Invoke();
            RefreshSelection();
        }

        private int RefreshSelection()
        {
            int selectedIndex = (int)WuxingLoadoutSave.Load().Element - 1;
            for (int index = 0; index < selectedIndicators.Length; index++)
                selectedIndicators[index].SetActive(index == selectedIndex);
            return selectedIndex;
        }
    }
}
