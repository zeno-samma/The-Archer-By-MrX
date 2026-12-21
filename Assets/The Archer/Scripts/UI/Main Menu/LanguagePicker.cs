using System.Collections.Generic;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class LanguagePicker : MonoBehaviour
    {
        [SerializeField] private Button openButton, closeButton;
        [SerializeField] private Button[] choices;
        [SerializeField] private TMP_Text currentLabel;
        [SerializeField] private GameObject panel;
        private readonly Dictionary<string, (Button Button, UnityAction Click)> bindings = new();
        private bool ownsDock;
        private GameObject previous;

        private void Start()
        {
            if (openButton == null || closeButton == null || panel == null || choices == null) return;

            MenuLanguage.Initialize();
            foreach (var choice in choices)
            {
                if (choice == null) continue;
                // The menu prefabs name each button after its language code.
                string code = choice.name;
                if (!MenuLanguage.IsSupported(code))
                {
                    choice.gameObject.SetActive(false);
                    continue;
                }

                if (bindings.ContainsKey(code)) continue;
                UnityAction click = () => { MenuLanguage.Select(code); Close(); };
                bindings.Add(code, (choice, click));
                choice.onClick.AddListener(click);
            }

            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            MenuLanguage.Changed += Refresh;
            Refresh();
        }

        public void Open()
        {
            var menu = GameController.MainMenuScreenBehavior;
            if (menu == null || !menu.IsDockEnabled || menu.CurrentPageType != MainMenuPageType.Stages ||
                panel == null || panel.activeSelf || bindings.Count == 0) return;

            previous = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            ownsDock = true;
            menu.DisableDock();
            panel.SetActive(true);
            (menu.CurrentPage as MainMenuStagesPageBehavior)?.SetLanguageModalInput(true);
            GameController.InputManager.InputAsset.UI.Cancel.performed += Cancel;
            if (EventSystem.current)
            {
                if (!bindings.TryGetValue(MenuLanguage.Code, out var selected) || selected.Button == null)
                    bindings.TryGetValue("en", out selected);
                EventSystem.current.SetSelectedGameObject(selected.Button != null ? selected.Button.gameObject : closeButton.gameObject);
            }
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false); if (!ownsDock) return; ownsDock = false;
            if (GameController.InputManager != null) GameController.InputManager.InputAsset.UI.Cancel.performed -= Cancel;
            if (GameController.MainMenuScreenBehavior != null) GameController.MainMenuScreenBehavior.EnableDock();
            if (GameController.MainMenuScreenBehavior != null) (GameController.MainMenuScreenBehavior.CurrentPage as MainMenuStagesPageBehavior)?.SetLanguageModalInput(false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(previous != null && previous.activeInHierarchy ? previous : openButton.gameObject);
        }
        private void Cancel(InputAction.CallbackContext _) { Close(); }

        private void Refresh()
        {
            if (currentLabel != null) currentLabel.text = MenuLanguage.Code.ToUpperInvariant();

            foreach (var binding in bindings)
            {
                var button = binding.Value.Button;
                if (button == null) continue;
                var focus = button.transform.Find("Image_Focus");
                if (focus != null) focus.gameObject.SetActive(binding.Key == MenuLanguage.Code);
            }
        }

        private void OnDisable() { Close(); }

        private void OnDestroy()
        {
            MenuLanguage.Changed -= Refresh;
            if (openButton != null) openButton.onClick.RemoveListener(Open);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            foreach (var binding in bindings.Values)
                if (binding.Button != null) binding.Button.onClick.RemoveListener(binding.Click);
        }
    }
}
