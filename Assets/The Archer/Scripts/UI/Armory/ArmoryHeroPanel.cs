using MrX.Armory;
using MrX.Easing;
using MrX.Extensions;
using MrX.Pool;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace MrX.UI.Armory
{
    public class ArmoryHeroPanel : MonoBehaviour
    {
        [SerializeField] protected HeroPreviewBehavior heroPreviewBehavior;

        [Space]
        [SerializeField] protected GameObject itemCardPrefab;
        [SerializeField] protected RectTransform cardsParent;

        [Space]
        [SerializeField] protected RectTransform statsPanelRect;
        [SerializeField] private bool showCompactStats = true;
        [SerializeField] protected ScalingLabelBehavior damageLabel;
        [SerializeField] protected ScalingLabelBehavior hpLabel;

        [Space]
        [SerializeField] protected List<SlotData> slots;

        protected List<ItemCardBehavior> equippedCards = new List<ItemCardBehavior>();

        protected PoolComponent<ItemCardBehavior> cardsPool;

        protected float statsPanelPadding;
        protected float statsPanelSpacing;
        private bool isInitialized;
        [SerializeField] private bool useAuthoredSlotScale;
        private Vector3[] authoredSlotScales;
        private MainMenuArmoryPageBehavior armoryPage;

        internal RectTransform SlotGroup
        {
            get
            {
                if (slots == null) return null;
                foreach (var slot in slots)
                    if (slot != null && slot.SlotRect) return slot.SlotRect.parent as RectTransform;
                return null;
            }
        }

        internal Rect GetAuthoredSlotBounds()
        {
            var bounds = new Rect();
            bool hasBounds = false;
            foreach (var slot in slots)
            {
                if (slot?.SlotRect == null) continue;
                var rect = slot.SlotRect.rect;
                rect.position += (Vector2)slot.SlotRect.localPosition;
                if (!hasBounds)
                {
                    bounds = rect;
                    hasBounds = true;
                    continue;
                }

                bounds.min = Vector2.Min(bounds.min, rect.min);
                bounds.max = Vector2.Max(bounds.max, rect.max);
            }
            return bounds;
        }

        private EntityId debugPanelId;

        private void Awake()
        {
            debugPanelId = GetEntityId();
        }
        private void OnDestroy()
        {
            if (isInitialized)
                foreach (var slot in slots) slot?.BindEmptyButton(null);

            if (GameController.ArmoryManager != null)
            {
                GameController.ArmoryManager.OnItemEquipmentChanged
                    -= OnItemEquipmentChanged;

                GameController.ArmoryManager.OnSelectedHeroChanged
                    -= OnSelectedHeroChanged;
            }
        }
        protected virtual void Start()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;
            armoryPage = GetComponentInParent<MainMenuArmoryPageBehavior>();
            cardsPool = new PoolComponent<ItemCardBehavior>(itemCardPrefab, slots.Count, cardsParent);
            foreach (var slot in slots) slot?.BindEmptyButton(armoryPage);

            if (useAuthoredSlotScale)
                authoredSlotScales = slots.Select(slot =>
                    slot?.SlotRect != null ? slot.SlotRect.localScale : Vector3.one).ToArray();

            if (!showCompactStats) return;

            statsPanelSpacing = hpLabel.RectTransform.anchoredPosition.x - damageLabel.RectTransform.anchoredPosition.x - damageLabel.Width;
            statsPanelPadding = (statsPanelRect.sizeDelta.x - damageLabel.Width - hpLabel.Width - statsPanelSpacing) / 2f;
            // DebugPanel("START");
        }

        public virtual void Init()
        {
            // Stage Start can reach this panel before its own Start callback.
            EnsureInitialized();
            // DebugPanel("INIT");
            heroPreviewBehavior.Clear();
            heroPreviewBehavior.Show();

            GameController.ArmoryManager.OnItemEquipmentChanged += OnItemEquipmentChanged;
            GameController.ArmoryManager.OnSelectedHeroChanged += OnSelectedHeroChanged;
            // Debug.Log($"[HERO SUBSCRIBE] ID: {debugPanelId} | Frame: {Time.frameCount}");
            // GameController.ArmoryManager.OnItemEquipmentChanged -= OnItemEquipmentChanged;
            // GameController.ArmoryManager.OnSelectedHeroChanged -= OnSelectedHeroChanged;


            InitSlots();

            RecalculateStats();

            SetSlotsScale(1f);
        }
        private void DebugEquipment(string state)
        {
            foreach (var slot in slots)
            {
                var item = GameController.ArmoryManager
                    .GetEquippedItemData(slot.Position);

                // Debug.Log(
                //     $"[EQUIPMENT] {state}" +
                //     $" | Panel: {GetEntityId()}" +
                //     $" | Type: {slot.ItemType}" +
                //     $" | Item: {(item != null ? item.Id.ToString() : "NULL")}" +
                //     $" | Frame: {Time.frameCount}"
                // );
            }
        }

        private IEnumerator DebugNextFrame()
        {
            yield return null;
            // DebugEquipment("NEXT FRAME");
        }
        protected virtual void OnSelectedHeroChanged()
        {
            RecalculateStats();
        }

        protected virtual void OnItemEquipmentChanged()
        {
            // Debug.Log("[EQUIP] EVENT RECEIVED");
            // Debug.Log($"[EQUIP CALLBACK] ID: {debugPanelId} | Alive: {this != null}");
            // DebugEquipment("BEFORE REFRESH");
            InitSlots();

            RecalculateStats();
            // DebugEquipment("AFTER REFRESH");
            StartCoroutine(DebugNextFrame());
        }
        private void DebugPanel(string action)
        {
            int destroyed = 0;

            foreach (var card in equippedCards)
            {
                if (card == null)
                    destroyed++;
            }

            // Debug.Log(
            //     $"[HERO PANEL] {action}" +
            //     $" | Name: {name}" +
            //     $" | ID: {GetEntityId()}" +
            //     $" | Frame: {Time.frameCount}" +
            //     $" | Active: {gameObject.activeInHierarchy}" +
            //     $" | Pool: {(cardsPool == null ? "NULL" : "OK")}" +
            //     $" | Cards: {equippedCards.Count}" +
            //     $" | Destroyed: {destroyed}" +
            //     $" | CardsParentID: {(cardsParent != null ? cardsParent.GetEntityId() : 0)}"
            // );
        }
        protected virtual void RecalculateStats()
        {
            if (!showCompactStats) return;
            var totals = ArmoryStatsSnapshot.Current().Total;
            damageLabel.SetAmount((int)totals.AttackDamageStat.Value);
            hpLabel.SetAmount((int)totals.MaxHPStat.Value);

            statsPanelRect.SetSizeDeltaX(damageLabel.Width + hpLabel.Width + statsPanelSpacing + statsPanelPadding * 2f);
            damageLabel.RectTransform.SetAnchoredPositionX(statsPanelPadding);
            hpLabel.RectTransform.SetAnchoredPositionX(damageLabel.RectTransform.anchoredPosition.x + damageLabel.Width + statsPanelSpacing);
        }

        protected virtual void InitSlots()
        {
            ClearSlots();

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot?.SlotRect == null) continue;
                var data = GameController.ArmoryManager.GetEquippedItemData(slot.Position);
                slot.SetEmpty(data == null);
                if (data != null)
                {
                    var card = cardsPool.GetEntity();
                    var itemSave = GameController.ArmoryManager.GetEquippedItemSave(slot.Position);

                    card.SetData(data, itemSave);
                    // // --- BẮT ĐẦU DEBUG ---
                    // Debug.Log($"[DEBUG] Slot: {slot.SlotRect.name} | AnchoredPos: {slot.SlotRect.anchoredPosition} | WorldPos: {slot.SlotRect.position} | SizeDelta: {slot.SlotRect.sizeDelta}");
                    card.RectTransform.anchoredPosition = slot.SlotRect.anchoredPosition;
                    card.RectTransform.sizeDelta = slot.SlotRect.sizeDelta;
                    card.transform.position = slot.SlotRect.position;
                    // Debug.Log($"[DEBUG] Card sau khi gán -> AnchoredPos: {card.RectTransform.anchoredPosition} | WorldPos: {card.transform.position}");
                    // // --- KẾT THÚC DEBUG ---
                    equippedCards.Add(card);
                    if (useAuthoredSlotScale)
                        card.RectTransform.localScale = Vector3.one * (slot.SlotRect.lossyScale.x / cardsParent.lossyScale.x);

                }

                // A full-size empty button replaces the old overlay. Equipped cards open sockets in the tooltip.
                if (slot.EmptyButton || armoryPage == null || !EquipmentRuneSockets.IsValidSlot(slot.Position)) continue;
                if (slot.RuneIndicators == null) slot.RuneIndicators = EquipmentRuneIndicators.CreateFor(cardsParent);
                if (slot.RuneIndicators == null) continue;
                slot.RuneIndicators.Bind(slot.Position, data == null, armoryPage.OpenEquipmentSlot);
                slot.RuneIndicators.transform.SetAsLastSibling();
                slot.AlignRuneIndicators(cardsParent);
            }
        }

        protected IEasingCoroutine slotsScaleEasingCoroutine;
        protected float slotsScale = 1f;
        public virtual void ShowSlots()
        {
            slotsScaleEasingCoroutine.StopIfExists();

            slotsScaleEasingCoroutine = EasingManager.DoFloat(slotsScale, 1, 0.2f, SetSlotsScale).SetEasing(EasingType.CubicOut);
        }

        protected virtual void SetSlotsScale(float value)
        {
            slotsScale = value;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot?.SlotRect == null) continue;
                slot.SlotRect.localScale = (useAuthoredSlotScale ? authoredSlotScales[i] : Vector3.one) * value;
                slot.AlignRuneIndicators(cardsParent);
            }

            for (int i = 0; i < equippedCards.Count; i++)
            {
                var card = equippedCards[i];
                if (useAuthoredSlotScale)
                {
                    var slot = slots.Find(candidate => candidate?.SlotRect != null &&
                        GameController.ArmoryManager.GetEquippedItemData(candidate.Position) == card.ItemData);
                    if (slot != null)
                        card.RectTransform.localScale = Vector3.one * (slot.SlotRect.lossyScale.x / cardsParent.lossyScale.x);
                }
                else
                {
                    card.RectTransform.localScale = Vector3.one * value;
                }
            }
        }

        public virtual void HideSlots()
        {
            slotsScaleEasingCoroutine.StopIfExists();

            slotsScaleEasingCoroutine = EasingManager.DoFloat(slotsScale, 0, 0.2f, SetSlotsScale).SetEasing(EasingType.CubicIn);
        }

        public virtual void CalculateNavigation(Selectable firstCard)
        {
            if (equippedCards.Count == 0)
            {
                return;
            }

            for (int i = 0; i < equippedCards.Count; i++)
            {
                var card = equippedCards[i];

                var topCards = equippedCards.Where(c => c.RectTransform.position.y > card.RectTransform.position.y)
                    .OrderBy(c => Mathf.Abs(c.RectTransform.position.y - card.RectTransform.position.y) * 10 + Mathf.Abs(c.RectTransform.position.x - card.RectTransform.position.x))
                    .FirstOrDefault();

                var leftCard = equippedCards
                    .FindAll(c => c.RectTransform.position.x < card.RectTransform.position.x)
                    .OrderBy(c => Mathf.Abs(card.RectTransform.position.x - c.RectTransform.position.x) * 10 + Mathf.Abs(c.RectTransform.position.y - card.RectTransform.position.y))
                    .FirstOrDefault();

                var rightCard = equippedCards
                    .FindAll(c => c.RectTransform.position.x > card.RectTransform.position.x)
                    .OrderBy(c => Mathf.Abs(card.RectTransform.position.x - c.RectTransform.position.x) * 10 + Mathf.Abs(c.RectTransform.position.y - card.RectTransform.position.y))
                    .FirstOrDefault();

                var bottomCards = equippedCards
                    .FindAll(c => c.RectTransform.position.y < card.RectTransform.position.y)
                    .OrderBy(c => Mathf.Abs(card.RectTransform.position.y - c.RectTransform.position.y) * 10 + Mathf.Abs(c.RectTransform.position.x - card.RectTransform.position.x))
                    .FirstOrDefault();

                var leftSelectable = leftCard != null ? leftCard.Selectable : null;
                var socketSlot = slots.Find(candidate => candidate?.RuneIndicators != null &&
                    GameController.ArmoryManager.GetEquippedItemData(candidate.Position) == card.ItemData);
                var rightSelectable = socketSlot?.RuneIndicators.FirstButton ??
                    (rightCard != null ? rightCard.Selectable : null);
                var upSelectable = topCards != null ? topCards.Selectable : null;
                var downSelectable = bottomCards != null ? bottomCards.Selectable : firstCard;

                card.SetNavigation(leftSelectable, rightSelectable, upSelectable, downSelectable);
            }
        }

        public virtual Selectable GetLowestSelectable()
        {
            if (equippedCards.Count == 0)
            {
                var empty = slots.FirstOrDefault(slot => slot?.EmptyButton != null && slot.EmptyButton.isActiveAndEnabled);
                if (empty != null) return empty.EmptyButton;
                return slots.Where(slot => slot?.RuneIndicators != null && slot.RuneIndicators.isActiveAndEnabled)
                    .OrderBy(slot => slot.SlotRect.position.y).FirstOrDefault()?.RuneIndicators.FirstButton;
            }

            equippedCards.Sort(PositionsComparator);

            return equippedCards[0].Selectable;
        }

        protected virtual int PositionsComparator(ItemCardBehavior card1, ItemCardBehavior card2)
        {
            var compareY = card1.RectTransform.position.y.CompareTo(card2.RectTransform.position.y);

            if (compareY != 0)
            {
                return compareY;
            }

            return card1.RectTransform.position.x.CompareTo(card2.RectTransform.position.x);
        }

        public virtual void Clear()
        {
            // DebugPanel("CLEAR SLOTS");
            heroPreviewBehavior.Clear();

            ClearSlots();
            foreach (var slot in slots)
                if (slot?.RuneIndicators != null) slot.RuneIndicators.gameObject.SetActive(false);
            // Debug.Log($"[HERO UNSUBSCRIBE CLEAR] ID: {debugPanelId} | Frame: {Time.frameCount}");
            GameController.ArmoryManager.OnItemEquipmentChanged -= OnItemEquipmentChanged;
            GameController.ArmoryManager.OnSelectedHeroChanged -= OnSelectedHeroChanged;
        }

        protected virtual void ClearSlots()
        {
            // DebugPanel("CLEAR SLOTS");
            foreach (var card in equippedCards)
            {
                card.gameObject.SetActive(false);
                card.Clear();
            }

            equippedCards.Clear();
        }

        [System.Serializable]
        protected class SlotData
        {
            [SerializeField] protected EquipmentSlot itemType;
            [SerializeField] protected RectTransform slotRect;
            [SerializeField] private TMP_Text emptyLabel;
            [SerializeField] private Image emptyFrame;
            [SerializeField] private Button emptyButton;
            private MainMenuArmoryPageBehavior page;

            public Button EmptyButton => emptyButton;

            public void BindEmptyButton(MainMenuArmoryPageBehavior owner)
            {
                if (!emptyButton) return;
                emptyButton.onClick.RemoveListener(OpenEmptySlot);
                page = owner;
                if (page) emptyButton.onClick.AddListener(OpenEmptySlot);
            }

            private void OpenEmptySlot()
            {
                if (page) page.OpenEquipmentSlot(itemType, -1, emptyButton);
            }

            public EquipmentSlot Position => itemType;
            public RectTransform SlotRect => slotRect;
            public TMP_Text EmptyLabel => emptyLabel;

            public void SetEmpty(bool empty)
            {
                if (emptyLabel != null) emptyLabel.gameObject.SetActive(empty);
                if (emptyFrame != null) emptyFrame.enabled = empty;
                if (emptyButton) emptyButton.enabled = empty;
            }
            public EquipmentRuneIndicators RuneIndicators { get; set; }

            public void AlignRuneIndicators(RectTransform parent)
            {
                if (RuneIndicators == null || Mathf.Approximately(parent.lossyScale.x, 0f)) return;
                var rect = (RectTransform)RuneIndicators.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.sizeDelta = slotRect.rect.size;
                rect.position = slotRect.TransformPoint(slotRect.rect.center);
                rect.localScale = Vector3.one * (slotRect.lossyScale.x / parent.lossyScale.x);
            }
        }
    }
}
