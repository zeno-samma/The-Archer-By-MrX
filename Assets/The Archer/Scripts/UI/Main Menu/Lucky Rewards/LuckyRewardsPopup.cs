using System;
using System.Collections;
using System.Collections.Generic;
using MrX.Localization;
using MrX.Rewards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class LuckyRewardsPopup : MonoBehaviour
    {
        [Serializable]
        private sealed class MilestoneView
        {
            public GameObject root, earned;
            public Image icon, frame;
            public TMP_Text threshold, amount;
        }

        [SerializeField] private LuckyRewardTable table;
        [SerializeField] private bool isWheel;
        [SerializeField] private TMP_Text heading, walletText, costText, status, resultTitle, resultAmount;
        [SerializeField] private Image resultIcon;
        [SerializeField] private Button purchaseButton, closeButton, continueButton;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private RectTransform wheelDisc, chestIllustration;
        [SerializeField] private Transform prizeContent;
        [SerializeField] private LuckyPrizeView prizePrefab;
        [SerializeField] private LuckyWheelSlice slicePrefab;
        [SerializeField] private List<LuckyPrizeView> prizePool = new List<LuckyPrizeView>();
        [SerializeField] private List<LuckyWheelSlice> slicePool = new List<LuckyWheelSlice>();

        [SerializeField] private GameObject detailsPanel, rulesPanel, ratesPanel, wheelPanel, eventPanel, milestoneBonus;
        [SerializeField] private TMP_Text timeText, spinCountText, adLabel, rulesText, detailsHeading, milestonesHeading;
        [SerializeField] private TMP_Text rulesLabel, ratesLabel, resultHeading, continueLabel, milestoneBonusTitle, milestoneBonusAmount;
        [SerializeField] private Button watchAdButton, detailsButton, closeDetailsButton, rulesTab, ratesTab;
        [SerializeField] private Image milestoneProgress, milestoneBonusIcon;
        [SerializeField] private List<MilestoneView> milestoneViews = new List<MilestoneView>();

        private readonly Dictionary<int, float> winningAngles = new Dictionary<int, float>();
        private LuckyRewardsService service;
        private CurrencySave gems;
        private RewardedAdSession rewardedAd;
        private InputAction cancelAction;
        private Coroutine animationRoutine;
        private bool wired, animating, ownsDock, adInProgress;
        private long receiptSequence;
        private float nextEventRefresh;
        private GameObject previousSelection;

        private bool HasWheelEvent => isWheel && table.wheelEvent != null && table.wheelEvent.enabled;
        private bool DetailsOpen => detailsPanel && detailsPanel.activeSelf;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            if (purchaseButton) purchaseButton.onClick.AddListener(Purchase);
            closeButton.onClick.AddListener(Hide);
            continueButton.onClick.AddListener(Continue);
            if (watchAdButton) watchAdButton.onClick.AddListener(WatchAd);
            if (detailsButton) detailsButton.onClick.AddListener(OpenDetails);
            if (closeDetailsButton) closeDetailsButton.onClick.AddListener(CloseDetails);
            if (rulesTab) rulesTab.onClick.AddListener(ShowRules);
            if (ratesTab) ratesTab.onClick.AddListener(ShowRates);
        }

        public void Show(LuckyRewardsService rewards)
        {
            if (ownsDock) return;
            Wire();
            service = rewards;
            previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            GetComponent<Canvas>().overrideSorting = true;
            ownsDock = true;
            GameController.MainMenuScreenBehavior.DisableDock();

            if (purchaseButton) purchaseButton.gameObject.SetActive(!table.IsAdOnly);
            if (table.IsAdOnly && walletText) walletText.transform.parent.gameObject.SetActive(false);
            gems = table.IsAdOnly ? null : GameController.CurrenciesManager.GetCurrency("gem", false);
            if (gems != null) gems.OnAmountChanged += OnWallet;
            service.Changed += OnChanged;
            cancelAction = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancelAction != null) cancelAction.performed += OnCancel;
            MenuLanguage.Changed += OnLanguage;
            if (HasWheelEvent && rewardedAd == null)
            {
                rewardedAd = new RewardedAdSession(table.wheelEvent.androidRewardedAdUnitId, "LuckyWheel", allowEditorPreview: true);
                rewardedAd.Changed += OnChanged;
                rewardedAd.Prepare();
            }

            if (detailsPanel) detailsPanel.SetActive(false);
            if (wheelPanel) wheelPanel.SetActive(true);
            if (eventPanel) eventPanel.SetActive(HasWheelEvent);
            resultPanel.SetActive(false);
            animating = false;
            OnLanguage();
            if (service.Save.HasUnseen) DisplayReceipt(service.Save.lastReceipt);
            else
            {
                AlignRestingWheel();
                Focus(DefaultFocus());
            }
        }

        private void Update()
        {
            if (!ownsDock || !HasWheelEvent || Time.unscaledTime < nextEventRefresh) return;
            nextEventRefresh = Time.unscaledTime + 1;
            rewardedAd?.Prepare();
            Refresh();
        }

        private void OnLanguage()
        {
            heading.text = Translate(table.title);
            Set(detailsHeading, "Wheel details");
            Set(milestonesHeading, "Milestone rewards");
            Set(rulesLabel, "Rules");
            Set(ratesLabel, "Drop Rates");
            Set(resultHeading, "Reward Received");
            Set(continueLabel, "Continue");
            BindPrizes();
            if (DetailsOpen) ShowDetailsTab(ratesPanel.activeSelf);
            if (resultPanel.activeSelf && service.Save.HasUnseen)
                BindReceipt(service.Save.lastReceipt);
            Refresh();
        }

        private void BindPrizes()
        {
            winningAngles.Clear();
            int count = 0;
            if (table.IsValid(out _))
            {
                bool Visible(LuckyPrize prize) => prize != null && prize.enabled && prize.weight > 0 && service.IsPrizeAvailable(prize);
                double total = 0;
                int activeCount = 0;
                foreach (var prize in table.prizes)
                {
                    if (!Visible(prize)) continue;
                    total += prize.weight;
                    activeCount++;
                }
                float visualFraction = activeCount > 0 ? 1f / activeCount : 0;
                for (int i = 0; i < table.prizes.Count; i++)
                {
                    var prize = table.prizes[i];
                    if (!Visible(prize)) continue;
                    // Both dynamic lists instantiate authored views.
                    if (count >= prizePool.Count) prizePool.Add(Instantiate(prizePrefab, prizeContent));
                    var row = prizePool[count];
                    row.gameObject.SetActive(true);
                    var icon = PrizeIcon(prize);
                    var amount = AmountLabel(prize.minimumAmount, prize.maximumAmount);
                    row.icon.sprite = icon;
                    row.title.text = PrizeTitle(prize);
                    row.amount.text = amount;
                    row.odds.text = (prize.weight / total * 100).ToString("0.00") + "%";

                    float angle = count * visualFraction * 360;
                    winningAngles[i] = angle + visualFraction * 180;
                    if (isWheel)
                    {
                        if (count >= slicePool.Count) slicePool.Add(Instantiate(slicePrefab, wheelDisc));
                        var slice = slicePool[count];
                        slice.gameObject.SetActive(true);
                        slice.Bind(angle, visualFraction, icon, amount, count);
                        slice.SetWheelRotation(wheelDisc.localEulerAngles.z);
                    }
                    count++;
                }
            }

            for (int i = count; i < prizePool.Count; i++) prizePool[i].gameObject.SetActive(false);
            for (int i = count; i < slicePool.Count; i++) slicePool[i].gameObject.SetActive(false);
        }

        private Sprite PrizeIcon(LuckyPrize prize)
        {
            if (prize.icon) return prize.icon;
            if (prize.kind == LuckyRewardKind.Currency)
                return GameController.CurrenciesManager.GetCurrency(prize.currencyId, false)?.Data?.Icon;
            if (prize.kind == LuckyRewardKind.HeroShard) return prize.heroShard ? prize.heroShard.Icon : null;
            if (prize.item) return prize.item.Icon;
            return GameController.ArmoryManager.Crafting?.Database.Material(prize.material)?.icon;
        }

        private static string PrizeTitle(LuckyPrize prize)
        {
            if (!string.IsNullOrWhiteSpace(prize.title)) return Translate(prize.title);
            if (prize.item) return Translate(prize.item.ItemName + (prize.kind == LuckyRewardKind.Fragments ? " fragments" : ""));
            return Translate(prize.kind == LuckyRewardKind.Currency ? prize.currencyId : prize.material.ToString());
        }

        private void Refresh()
        {
            if (service == null || !ownsDock) return;
            if (!table.IsAdOnly)
            {
                if (walletText) walletText.text = gems != null ? gems.Amount.ToString("N0") : "0";
                if (costText) costText.text = Format("Open · {0} gems", table.price?.Amount ?? 0);
            }
            var state = table.IsAdOnly ? service.AdSpinState(table) : service.State(table);
            bool blocked = animating || adInProgress || resultPanel.activeSelf || DetailsOpen;
            if (purchaseButton) purchaseButton.interactable = !table.IsAdOnly && !blocked && state == LuckyPurchaseResult.Ready;
            closeButton.interactable = !adInProgress;
            if (detailsButton) detailsButton.interactable = !blocked;
            if (HasWheelEvent) RefreshEvent(blocked);

            bool canWatch = watchAdButton && watchAdButton.interactable;
            status.text = animating ? Translate("Revealing your reward...")
                : adInProgress ? Translate("Waiting for the ad reward…")
                : state == LuckyPurchaseResult.InvalidConfiguration || state == LuckyPurchaseResult.RewardUnavailable
                    ? Translate("Reward configuration unavailable.") : "";
            if (!blocked && !canWatch && string.IsNullOrEmpty(status.text))
            {
                if (HasWheelEvent)
                    status.text = Translate(service.WheelProgress(table).AdSpinsRemaining <= 0
                        ? "No ad spins left today." : "Ad not available yet.");
                if (state == LuckyPurchaseResult.InsufficientGems)
                    status.text += (string.IsNullOrEmpty(status.text) ? "" : " ") + Translate("Not enough gems.");
            }

            if (!blocked && purchaseButton && EventSystem.current && EventSystem.current.currentSelectedGameObject == purchaseButton.gameObject &&
                !purchaseButton.interactable)
                Focus(DefaultFocus());
        }

        private void RefreshEvent(bool blocked)
        {
            var progress = service.WheelProgress(table);
            var settings = table.wheelEvent;
            var remaining = progress.SeasonEndsAtUtc - DateTime.UtcNow;
            if (timeText) timeText.text = RemainingLabel(remaining);
            if (spinCountText) spinCountText.text = Format("Event spins: {0}", progress.Spins);
            if (adLabel)
            {
                adLabel.text = Format("Watch ad · {0}/{1}", progress.AdSpinsRemaining, settings.adSpinsPerDay);
            }

            if (watchAdButton) watchAdButton.interactable = !blocked && rewardedAd != null && rewardedAd.Ready &&
                service.AdSpinState(table) == LuckyPurchaseResult.Ready;
            int goal = 0;
            var milestones = settings.milestones;
            for (int i = 0; i < milestoneViews.Count; i++)
            {
                var view = milestoneViews[i];
                bool visible = i < milestones.Count && milestones[i]?.prize != null &&
                    (progress.IsEarned(milestones[i].spins) || service.IsPrizeAvailable(milestones[i].prize));
                view.root.SetActive(visible);
                if (!visible) continue;
                var milestone = milestones[i];
                goal = Mathf.Max(goal, milestone.spins);
                view.icon.sprite = PrizeIcon(milestone.prize);
                view.threshold.text = milestone.spins.ToString("N0");
                view.amount.text = AmountLabel(milestone.prize.minimumAmount, milestone.prize.maximumAmount);
                bool earned = progress.IsEarned(milestone.spins);
                view.earned.SetActive(earned);
                view.frame.color = earned ? new Color32(32, 101, 99, 255) : new Color32(30, 60, 100, 255);
            }
            if (milestoneProgress) milestoneProgress.fillAmount = goal > 0 ? (float)progress.Spins / goal : 0;
        }

        private static string RemainingLabel(TimeSpan remaining)
        {
            if (remaining.TotalDays >= 1)
                return Format("Event ends in {0}d {1}h", remaining.Days, remaining.Hours);
            if (remaining.TotalHours >= 1)
                return Format("Event ends in {0}h {1}m", remaining.Hours, remaining.Minutes);
            return Format("Event ends in {0}m", Mathf.Max(1, Mathf.CeilToInt((float)remaining.TotalMinutes)));
        }

        private void OpenDetails()
        {
            if (animating || adInProgress || resultPanel.activeSelf) return;
            detailsPanel.SetActive(true);
            if (wheelPanel) wheelPanel.SetActive(false);
            ShowRules();
            Refresh();
            Focus(rulesTab);
        }

        private void CloseDetails()
        {
            detailsPanel.SetActive(false);
            if (wheelPanel) wheelPanel.SetActive(true);
            Refresh();
            Focus(detailsButton);
        }

        private void ShowRules() => ShowDetailsTab(false);
        private void ShowRates() => ShowDetailsTab(true);

        private void ShowDetailsTab(bool rates)
        {
            rulesPanel.SetActive(!rates);
            ratesPanel.SetActive(rates);
            var inactive = new Color32(30, 60, 100, 255);
            var active = new Color32(48, 105, 161, 255);
            rulesTab.image.color = rates ? inactive : active;
            ratesTab.image.color = rates ? active : inactive;
            if (rulesText)
            {
                var settings = table.wheelEvent;
                int offset = HasWheelEvent ? settings.resetUtcOffsetHours : 0;
                string zone = offset == 0 ? "UTC" : "UTC" + (offset > 0 ? "+" : "−") + Mathf.Abs(offset);
                rulesText.text = (HasWheelEvent
                    ? Format("Watch a rewarded ad for one spin. Up to {0} ad spins refresh at midnight ({1}).", settings.adSpinsPerDay, zone) + "\n\n"
                    : "") +
                    (HasWheelEvent
                        ? Format("Milestone rewards are delivered automatically. Spin progress resets every {0} days.", settings.seasonDays) + "\n\n"
                        : "") + Translate("The wheel sectors have equal size. The table shows the actual odds.");
            }
        }

        private void OnWallet(CurrencySave wallet) => Refresh();
        private void OnChanged() => Refresh();

        private void Purchase()
        {
            if (table.IsAdOnly || animating || adInProgress || DetailsOpen || resultPanel.activeSelf ||
                service.State(table) != LuckyPurchaseResult.Ready) return;
            Reveal(service, false);
        }

        private void WatchAd()
        {
            if (animating || adInProgress || DetailsOpen || resultPanel.activeSelf || rewardedAd == null ||
                service.AdSpinState(table) != LuckyPurchaseResult.Ready) return;

            var rewardService = service;
            adInProgress = true;
            Refresh();
            if (!rewardedAd.TryShow(() =>
            {
                try { Reveal(rewardService, true); }
                finally { GameController.AchievementsManager?.RecordDaily(Achievements.DailyAchievementType.RewardedAds); }
            }, FinishAd)) FinishAd();
        }

        private void FinishAd()
        {
            adInProgress = false;
            if (!this)
            {
                ReleaseAd();
                return;
            }

            Refresh();
            if (ownsDock && !resultPanel.activeSelf && !animating) Focus(DefaultFocus());
        }

        private void Reveal(LuckyRewardsService rewardService, bool fromAd)
        {
            bool visible = this && ownsDock && service == rewardService;
            if (visible)
            {
                BindPrizes();
                animating = true;
                Refresh();
            }

            try
            {
                float selection = UnityEngine.Random.value;
                float amount = UnityEngine.Random.value;
                LuckyReceipt receipt;
                var state = fromAd
                    ? rewardService.TryAdSpin(table, selection, amount, out receipt)
                    : rewardService.TryPurchase(table, selection, amount, out receipt);
                if (!visible) return;
                if (state == LuckyPurchaseResult.Success) animationRoutine = StartCoroutine(Animate(receipt));
                else { animating = false; Refresh(); }
            }
            catch
            {
                if (visible)
                {
                    animating = false;
                    if (rewardService.Save.HasUnseen) DisplayReceipt(rewardService.Save.lastReceipt);
                    Refresh();
                }
                throw;
            }
        }

        private IEnumerator Animate(LuckyReceipt receipt)
        {
            float elapsed = 0;
            float duration = Mathf.Clamp(table.animationSeconds, .1f, 15);
            float from = wheelDisc ? wheelDisc.localEulerAngles.z : 0;
            float target = TryGetWinningAngle(receipt, out var middle) ? middle : from;
            float turn = from + 360 * 5 + Mathf.Repeat(target - from, 360);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1 - Mathf.Pow(1 - t, 4);
                if (isWheel && wheelDisc) SetWheelRotation(Mathf.LerpUnclamped(from, turn, eased));
                else if (chestIllustration) chestIllustration.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI * 10) * .045f * (1 - t));
                yield return null;
            }

            if (chestIllustration) chestIllustration.localScale = Vector3.one;
            animating = false;
            animationRoutine = null;
            DisplayReceipt(receipt);
        }

        private void SetWheelRotation(float angle)
        {
            wheelDisc.localEulerAngles = new Vector3(0, 0, angle);
            foreach (var slice in slicePool)
                if (slice.gameObject.activeSelf) slice.SetWheelRotation(angle);
        }

        private void AlignRestingWheel()
        {
            if (!wheelDisc || !isWheel) return;
            for (int i = 0; i < table.prizes.Count; i++)
            {
                if (!winningAngles.TryGetValue(i, out float first)) continue;
                SetWheelRotation(first);
                return;
            }
        }

        private bool TryGetWinningAngle(LuckyReceipt receipt, out float angle)
        {
            angle = 0;
            if (receipt.tableId != table.id || string.IsNullOrEmpty(receipt.prizeId)) return false;
            int index = table.prizes.FindIndex(prize => prize != null && prize.id == receipt.prizeId);
            return winningAngles.TryGetValue(index, out angle);
        }

        private void DisplayReceipt(LuckyReceipt receipt)
        {
            receiptSequence = receipt.sequence;
            if (wheelDisc && TryGetWinningAngle(receipt, out var target))
                SetWheelRotation(target);
            resultPanel.SetActive(true);
            if (wheelPanel) wheelPanel.SetActive(false);
            BindReceipt(receipt);
            Refresh();
            Focus(continueButton);
        }

        private void BindReceipt(LuckyReceipt receipt)
        {
            resultTitle.text = Translate(receipt.grant.DisplayTitle);
            resultAmount.text = AmountLabel(receipt.grant.amount, receipt.grant.amount) + "\n" +
                Translate(receipt.grant.queuedEquipment ? "Queued for your bag" : "Added to your inventory.");
            resultIcon.sprite = service.Delivery.Icon(receipt.grant);
            resultIcon.enabled = resultIcon.sprite != null;
            if (!milestoneBonus) return;
            var bonus = receipt.milestoneGrant;
            milestoneBonus.SetActive(receipt.milestoneSpins > 0 && bonus != null && bonus.amount > 0);
            if (!milestoneBonus.activeSelf) return;
            milestoneBonusTitle.text = Format("Milestone {0} spins", receipt.milestoneSpins);
            milestoneBonusAmount.text = Translate(bonus.DisplayTitle) + "  " + AmountLabel(bonus.amount, bonus.amount);
            milestoneBonusIcon.sprite = service.Delivery.Icon(bonus);
        }

        private void Continue()
        {
            if (!service.Acknowledge(receiptSequence)) return;
            resultPanel.SetActive(false);
            if (wheelPanel) wheelPanel.SetActive(true);
            Refresh();
            Focus(DefaultFocus());
        }

        private Button DefaultFocus() => watchAdButton && watchAdButton.interactable ? watchAdButton
            : purchaseButton && purchaseButton.interactable ? purchaseButton : detailsButton ? detailsButton : closeButton;

        public void Hide()
        {
            if (!adInProgress) gameObject.SetActive(false);
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            if (DetailsOpen) CloseDetails();
            else Hide();
        }

        private void OnDisable()
        {
            if (!ownsDock) return;
            if (animationRoutine != null) { StopCoroutine(animationRoutine); animationRoutine = null; }
            animating = false;
            if (gems != null) gems.OnAmountChanged -= OnWallet;
            if (service != null) service.Changed -= OnChanged;
            MenuLanguage.Changed -= OnLanguage;
            if (cancelAction != null) cancelAction.performed -= OnCancel;
            cancelAction = null;
            if (GameController.MainMenuScreenBehavior != null) GameController.MainMenuScreenBehavior.EnableDock();
            ownsDock = false;
            if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(previousSelection);
            previousSelection = null;
        }

        private void OnDestroy()
        {
            // The verified SDK callback still grants into the captured save if the menu is unloaded.
            if (!adInProgress) ReleaseAd();
        }

        private void ReleaseAd()
        {
            if (rewardedAd == null) return;
            rewardedAd.Changed -= OnChanged;
            rewardedAd.Dispose();
            rewardedAd = null;
        }

        private static string AmountLabel(int min, int max) => min == max ? "×" + min : "×" + min + "–" + max;
        private static string Translate(string key) => MenuLanguage.Text(key);
        private static string Format(string key, params object[] args) => string.Format(Translate(key), args);

        private static void Set(TMP_Text label, string key)
        {
            if (label) label.text = Translate(key);
        }

        private static void Focus(Button button)
        {
            if (EventSystem.current && button)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
