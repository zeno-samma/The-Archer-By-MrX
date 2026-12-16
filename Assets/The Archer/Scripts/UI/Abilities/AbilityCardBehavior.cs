using MrX.Audio;
using MrX.Easing;
using MrX.Extensions;
using MrX.Localization;
using System.Globalization;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MrX.Abilities.UI
{
    public class AbilityCardBehavior : MonoBehaviour
    {
        // Shader properties
        protected static readonly int _MaxAlphaV = Shader.PropertyToID("_MaxAlphaV");
        protected static readonly int _MinAlphaV = Shader.PropertyToID("_MinAlphaV");
        protected static readonly int _FlipAlpha = Shader.PropertyToID("_FlipAlpha");

        [SerializeField] protected Button button;

        [Space]
        [SerializeField] protected RectTransform cardBackRect;
        [SerializeField] protected RectTransform cardFrontRect;
        [SerializeField] protected CanvasGroup canvasGroup;
        [SerializeField] protected Image cardBackSideImage;

        [Space]
        [SerializeField] protected Image gradientImage;

        [Space]
        [SerializeField] protected List<Image> maskedImages;

        [Space]
        [SerializeField] protected Image iconImage;
        [SerializeField] protected Image cardBackImage;
        [SerializeField] protected Image nameBadgeImage;
        [SerializeField] protected TMP_Text nameText;
        [SerializeField] protected TMP_Text descriptionText;
        [SerializeField] private TMP_Text effectLead, effectValue, effectDetail;
        [SerializeField] private GameObject effectDivider;
        [SerializeField] private TMP_Text effectNote, effectGain, effectLoss, effectNext;
        [SerializeField] protected Transform upgradeIndicator;

        [Space]
        [SerializeField] protected Sprite cardBackSprite;
        [SerializeField] protected Sprite cardBackMovingSprite;

        [Header("Colors")]
        [SerializeField] protected List<RarityData> colorData;

        [Header("Animation Settings")]
        [SerializeField] protected AnimationCurve scaleCurve;
        [SerializeField] protected AnimationCurve backScaleCurve;
        [SerializeField] protected AnimationCurve frontScaleCurve;

        [Space]
        [SerializeField] protected float scaleDuration = 0.35f;
        [Tooltip("The bigger it is, the earlier scale will start")]
        [SerializeField] protected float scaleDelayReduction = 0.15f;

        [Space]
        [SerializeField] protected float backRotationDuration = 0.15f;
        [SerializeField] protected float frontRotationDuration = 0.2f;
        [Tooltip("The bigger it is, the earlier rotation will start")]
        [SerializeField] protected float rotationDelayReduction = 0.15f;

        [Space]
        [SerializeField] protected float gradientStretchDuration = 0.35f;
        [Tooltip("The bigger it is, the earlier stretching will start")]
        [SerializeField] protected float gradientStretchDelayReduction = 0.6f;

        [Space]
        [SerializeField] protected float hideDuration = 0.3f;

        [Space]
        [SerializeField] protected AudioData cardRevealedSound;
        [SerializeField] protected float cardRevealSoundDelay;

        public RectTransform RectTransform { get; protected set; }
        public RectTransform CardBackRect => cardBackRect;

        public CanvasGroup CanvasGroup => canvasGroup;

        public AbilityData AbilityData { get; protected set; }

        public event UnityAction<AbilityData> onAbilitySelected;

        public Selectable Selectable => button;

        protected Vector2 gradientOffsetMin;
        protected Vector2 gradientOffsetMax;

        protected IEasingCoroutine scaleEasingCoroutine;
        protected IEasingCoroutine backRotationEasingCoroutine;
        protected IEasingCoroutine frontRotationEasingCoroutine;
        protected IEasingCoroutine gradientStretchEasingCoroutine;

        public bool IsAnimationActive { get; protected set; }

        protected bool shouldShowUpgrade;

        protected virtual void Awake()
        {
            gradientOffsetMin = gradientImage.rectTransform.offsetMin;
            gradientOffsetMax = gradientImage.rectTransform.offsetMax;

            button.onClick.AddListener(OnAbilitySelected);

            RectTransform = GetComponent<RectTransform>();

            for (int i = 0; i < maskedImages.Count; i++)
            {
                // Create a new material instance for each masked image to avoid shared state issues
                var maskedImage = maskedImages[i];
                maskedImage.material = new Material(maskedImage.material);
            }
        }

        protected virtual void SetData(AbilityData data)
        {
            AbilityData = data;

            iconImage.sprite = data.Icon;
            nameText.text = data.Title;
            BindDescription(data);

            var rarityData = GetRarityData(data.Rarity);
            gradientImage.color = rarityData.GradientColor;
            cardBackImage.sprite = rarityData.CardBackSprite;
            nameBadgeImage.sprite = rarityData.NameBadgeSprite;

            shouldShowUpgrade = !data.IsRepeatedAbility && !data.IsEndgameAbility && StageController.AbilitiesManager.IsAbilityAquired(data.AbilityType);
        }

        private void BindDescription(AbilityData data)
        {
            bool vi = MenuLanguage.Code == "vi";
            bool supported = vi || MenuLanguage.Code == "en" || data is FourLeafCloverAbilityData or KillHealAbilityData;
            bool detailed = false;
            // Pooled cards can be reused for any rarity, level or language.
            if (effectDivider) effectDivider.SetActive(false);
            SetNoteVisibility(null, null);
            if (effectValue && effectLead && effectDetail)
            {
                if (supported && data.LevelsCount > 0)
                {
                    int index = data.IsRepeatedAbility || data.IsEndgameAbility ? 0 :
                        GameController.SaveManager.GetSave<AbilitiesSave>("Abilities Save").GetAbilityLevel(data.AbilityType) + 1;
                    index = Mathf.Clamp(index, 0, data.LevelsCount - 1);
                    detailed = BindEffect(data, index, vi);
                }
                effectLead.gameObject.SetActive(detailed && !string.IsNullOrEmpty(effectLead.text));
                effectValue.gameObject.SetActive(detailed);
                effectDetail.gameObject.SetActive(detailed && !string.IsNullOrEmpty(effectDetail.text));
            }
            descriptionText.gameObject.SetActive(!detailed);
            if (!detailed) descriptionText.text = data.Description;
        }

        private void SetNoteVisibility(TMP_Text amount, string text)
        {
            if (effectNote) effectNote.gameObject.SetActive(text != null);
            if (effectGain) effectGain.gameObject.SetActive(amount == effectGain);
            if (effectLoss) effectLoss.gameObject.SetActive(amount == effectLoss);
            if (effectNext) effectNext.gameObject.SetActive(amount == effectNext);
        }

        // Values are taken from the offered level, including upgrades and repeatable abilities.
        private bool BindEffect(AbilityData data, int index, bool vi)
        {
            var level = data.GetLevel(index);
            string T(string vietnamese, string english) => vi ? vietnamese : english;
            string N(float value)
            {
                var text = value.ToString("0.##", CultureInfo.InvariantCulture);
                return vi ? text.Replace('.', ',') : text;
            }
            string Percent(float factor) => N(factor * 100f) + "%";
            string Delta(float factor) => (factor > 1 ? "+" : "") + Percent(factor - 1);
            bool Lines(string first, string value, string last = "")
            {
                effectLead.text = first;
                effectValue.text = value;
                effectDetail.text = last;
                return true;
            }
            var damage = T("sát thương", "damage");
            var power = T("Sát thương", "Damage");
            var speed = T("tốc đánh", "attack speed");
            bool hasDetails = effectDivider && effectNote && effectGain && effectLoss && effectNext;
            bool Details(string lead, string value, string caption, string note, TMP_Text amount = null, string number = null)
            {
                effectDivider.SetActive(!string.IsNullOrEmpty(note));
                effectNote.text = note ?? string.Empty;
                if (amount) amount.text = number;
                SetNoteVisibility(amount, note);
                return Lines(lead, value, caption);
            }
            if (level is FourLeafCloverAbilityLevel clover)
            {
                // Luck is in percentage points. Upgrading replaces the active Clover bonus.
                var active = StageController.AbilitiesManager.GetAcquiredAbility(data.AbilityType) as FourLeafCloverAbilityBehavior;
                int raw = StageController.Player.Stats.ChanceToIncreaseRarity.Value;
                int current = Mathf.Clamp(raw, 0, 100);
                int after = Mathf.Clamp(raw - (active?.AbilityLevel.ChanceToIncreaseRarityPercent ?? 0)
                    + clover.ChanceToIncreaseRarityPercent, 0, 100);
                int gain = after - current;
                int dodge = clover.DodgeChancePercent - (active?.AbilityLevel.DodgeChancePercent ?? 0);
                string Signed(int points) => (points >= 0 ? "+" : "") + points + "%";
                string now = T($"May mắn {current}%", $"Luck now {current}%");
                string total = T($"Sau khi chọn {after}%", $"New luck {after}%");
                string evade = T("Né đòn ", "Dodge ") + Signed(dodge);
                return hasDetails
                    ? Details(now, Signed(gain), total, T("Cơ hội nâng\nbậc kỹ năng", "Chance to raise\nskill rarity") + "\n" + evade)
                    : Lines(now, Signed(gain), total + "\n" + evade);
            }
            if (level is KillToHealAbilityLevel heal)
            {
                string onKill = T("Khi hạ địch", "On kill");
                string chance = Percent(heal.HealChance);
                var player = StageController.Player;
                var run = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
                float limit = heal.GetWaveHealLimit(run, player.MaxHP);
                float multiplier = player.Stats.HealingStat.Value;
                float fraction = heal.MaxHealthProportionHeal * multiplier;
                string amount = N(heal.GetHealAmount(player.MaxHP, multiplier, limit)) + " HP";
                string rate = (fraction * 100f).ToString("0.####", CultureInfo.InvariantCulture) + "%";
                if (vi) rate = rate.Replace('.', ',');
                string cap = T("Tối đa mỗi đợt", "Max per wave") + $"\n{Percent(heal.MaxHealPerWaveFraction)} ({N(limit)} HP)";
                string restore = T("hồi ", "heal ") + amount;
                return hasDetails
                    ? Details(onKill, chance, restore, rate + T(" HP tối đa\n(làm tròn lên)\n", " max HP\n(rounded up)\n") + cap)
                    : Lines(onKill, chance + " " + restore, cap);
            }
            if (hasDetails)
            {
                TMP_Text Change(float multiplier) => multiplier < 1 ? effectLoss : effectGain;
                string Times(int n) => T($"{n} lần", n == 1 ? "Once" : $"{n} times");
                switch (level)
                {
                    case SniperAbilityLevel sniper when sniper.DistanceDamageMultiplierCurve != null && sniper.DistanceDamageMultiplierCurve.length > 0:
                        float max = 0;
                        foreach (var point in sniper.DistanceDamageMultiplierCurve.keys) max = Mathf.Max(max, point.value);
                        return Details(T("Sát thương tối đa", "Max damage"), Delta(max), "",
                            T("Bắn càng xa\nsát thương\ncàng cao", "More damage\nat longer range"));
                    case BouncyShotAbilityLevel bounce:
                        return Details(T("Nảy tường", "Wall bounce"), Times(bounce.BouncesCount), "",
                            T($"Mỗi lần nảy\ngiữ {Percent(bounce.EachBounceDamageMultiplier)}\nsát thương",
                              $"Retains {Percent(bounce.EachBounceDamageMultiplier)}\ndamage after\neach bounce"));
                    case BossSlayerAbilityLevel boss:
                        return Details(power, Delta(boss.DamageToBossesMultiplier), "",
                            T("Chỉ áp dụng\nkhi đánh trùm", "Only against\nbosses"));
                    case ComboAbilityLevel combo:
                        return Details(power, "×" + N(combo.AttackDamageMultiplierPerEnemyKilled), T("Mỗi lần hạ địch", "Per kill"),
                            T($"Tối đa ×{N(combo.MaxAttackDamageMultiplier)}\nDuy trì {N(combo.AbilityDuration)} giây",
                              $"Up to ×{N(combo.MaxAttackDamageMultiplier)}\nLasts {N(combo.AbilityDuration)} s"));
                    case MeteorStrikeAbilityLevel meteor:
                        return Details(power, Percent(meteor.MeteorDamageMultiplier), T("sức công", "attack power"),
                            T($"Mỗi {N(meteor.MeteorSpawnDelay)} giây\nchọn một địch\nngẫu nhiên",
                              $"Random target\nevery {N(meteor.MeteorSpawnDelay)} s"));
                    case ProtectorAbilityLevel guard:
                        return Details(T("Máu tối đa", "Max HP"), Delta(guard.MaxHPMultiplier), "",
                            T($"Trúng đòn\nbất tử {N(guard.InvincibilityDuration)} giây\nHồi {N(guard.InvincibilityCooldown)} giây",
                              $"Immune for {N(guard.InvincibilityDuration)} s\nwhen hit\n{N(guard.InvincibilityCooldown)} s cooldown"));
                    case MajorSwiftnessAbilityLevel swift:
                        return Details(T("Tốc đánh", "Attack speed"), Delta(swift.AttackSpeedMultiplier), "", T("Tốc chạy", "Move speed"),
                            Change(swift.MovementSpeedMultiplier), Delta(swift.MovementSpeedMultiplier));
                    case TraversingShotAbilityLevel through:
                        return Details("", T("Xuyên", "Pierce"), T("vật cản", "obstacles"), power,
                            Change(through.AttackDamageMultiplier), Delta(through.AttackDamageMultiplier));
                    case BullseyeAbilityLevel homing:
                        return Details("", T("Bám theo", "Track"), T("mục tiêu", "targets"), power,
                            Change(homing.AttackDamageMultiplier), Delta(homing.AttackDamageMultiplier));
                    case StrongAuraAbilityLevel aura:
                        return Details(T("Địch gần chịu", "Enemies in aura"), Delta(aura.EnemyDamageReceivedMultiplierInsideRadius),
                            T("sát thương", "damage taken"), T("Sức công", "Power"),
                            Change(aura.AttackDamageMultiplier), Delta(aura.AttackDamageMultiplier));
                    case MultiShotAbilityLevel multi:
                        return Details(T("Bắn thêm", "Extra shots"), T(Times(multi.AdditionalShotsCount), multi.AdditionalShotsCount.ToString()),
                            T("mỗi loạt", "per volley"),
                            Delta(multi.AttackDamageMultiplier) + " " + damage + "\n" + Delta(multi.AttackSpeedMultiplier) + " " + speed);
                    case MajorPowerBoostAbilityLevel boost:
                        if (index + 1 < data.LevelsCount && data.GetLevel(index + 1) is MajorPowerBoostAbilityLevel next)
                            return Details(power, "×" + N(boost.AttackDamageMultiplier), T("Cấp ", "Level ") + (index + 1),
                                T("Cấp tiếp theo", "Next level"), effectNext, "×" + N(next.AttackDamageMultiplier));
                        return Details(power, "×" + N(boost.AttackDamageMultiplier), T("Cấp ", "Level ") + (index + 1),
                            T("Cấp tối đa", "Max level"));
                }
            }
            // Older prefabs and the remaining skills retain their existing descriptions.
            switch (level)
            {
                case SniperAbilityLevel sniper when sniper.DistanceDamageMultiplierCurve != null && sniper.DistanceDamageMultiplierCurve.length > 0:
                    float peak = 0;
                    foreach (var key in sniper.DistanceDamageMultiplierCurve.keys) peak = Mathf.Max(peak, key.value);
                    return Lines(T("Theo khoảng cách", "At long range"), T("Tối đa ", "Up to ") + Delta(peak), damage);
                case BouncyShotAbilityLevel bounce:
                    return Lines(T($"Nảy {bounce.BouncesCount} lần", $"Bounces: {bounce.BouncesCount}"),
                        T("Giữ ", "Keeps ") + Percent(bounce.EachBounceDamageMultiplier), damage);
                case BossSlayerAbilityLevel boss:
                    return Lines(power, Delta(boss.DamageToBossesMultiplier), T("lên trùm", "vs bosses"));
                case ComboAbilityLevel combo:
                    return Lines(T("Mỗi lần hạ địch", "Per kill"), power + " ×" + N(combo.AttackDamageMultiplierPerEnemyKilled),
                        T("Tối đa ×", "Up to ×") + N(combo.MaxAttackDamageMultiplier));
                case MeteorStrikeAbilityLevel meteor:
                    return Lines(T($"Mỗi {N(meteor.MeteorSpawnDelay)} giây", $"Every {N(meteor.MeteorSpawnDelay)} s"),
                        Percent(meteor.MeteorDamageMultiplier), T("sức công", "attack power"));
                case ProtectorAbilityLevel guard:
                    return Lines(Delta(guard.MaxHPMultiplier) + T(" máu tối đa", " max HP"),
                        T($"Bất tử {N(guard.InvincibilityDuration)} giây", $"Immune {N(guard.InvincibilityDuration)} s"), T("khi trúng đòn", "when hit"));
                case MajorSwiftnessAbilityLevel swift:
                    return Lines(T("Tốc đánh", "Attack speed"), Delta(swift.AttackSpeedMultiplier), Delta(swift.MovementSpeedMultiplier) + T(" tốc chạy", " move speed"));
                case MinorSwiftnessAbilityLevel swift:
                    return Lines(T("Tốc đánh", "Attack speed"), Delta(swift.AttackSpeedMultiplier), Delta(swift.MovementSpeedMultiplier) + T(" tốc chạy", " move speed"));
                case TraversingShotAbilityLevel through:
                    return Lines(T("Xuyên vật cản", "Through walls"), Delta(through.AttackDamageMultiplier), damage);
                case BullseyeAbilityLevel homing:
                    return Lines(T("Đạn bám địch", "Homing shots"), Delta(homing.AttackDamageMultiplier), damage);
                case StrongAuraAbilityLevel aura:
                    return Lines(T("Địch trong vùng", "Enemies inside"), T("chịu thêm ", "take ") + Delta(aura.EnemyDamageReceivedMultiplierInsideRadius).TrimStart('+'),
                        Delta(aura.AttackDamageMultiplier) + T(" sức công", " power"));
                case MultiShotAbilityLevel multi:
                    return Lines(T($"Bắn thêm {multi.AdditionalShotsCount} lần", $"Extra shots: {multi.AdditionalShotsCount}"),
                        Delta(multi.AttackDamageMultiplier) + " " + damage, Delta(multi.AttackSpeedMultiplier) + " " + speed);
                case MajorPowerBoostAbilityLevel boost:
                    return Lines(power, "×" + N(boost.AttackDamageMultiplier));
                case MinorPowerBoostAbilityLevel boost:
                    return Lines(power, "×" + N(boost.AttackDamageMultiplier));
                default: return false;
            }
        }

        protected virtual void OnAbilitySelected()
        {
            GameController.AudioManager.PlayButtonClick();
            onAbilitySelected?.Invoke(AbilityData);
        }

        public virtual void SetAlphaParameters(float maxAlphaV, float minAlphaV, bool fipAlpha)
        {
            for (int i = 0; i < maskedImages.Count; i++)
            {
                // Set shader properties for each masked image
                var maskedImage = maskedImages[i];
                maskedImage.material.SetFloat(_MinAlphaV, minAlphaV);
                maskedImage.material.SetFloat(_MaxAlphaV, maxAlphaV);
                maskedImage.material.SetInt(_FlipAlpha, fipAlpha ? 1 : 0);
            }
        }

        public virtual void ShowHidden(float margin, bool moving = true)
        {
            ResetUI();

            // Set the card back image to the correct size based on the margin
            var aspect = cardBackRect.rect.size.x / cardBackRect.rect.size.y;
            cardBackRect.SetStretchedOffset(new Vector2(margin * aspect, margin), new Vector2(-margin * aspect, -margin));

            cardBackSideImage.sprite = moving ? cardBackMovingSprite : cardBackSprite;
        }

        public virtual void Init(AbilityData data, float duration, float delay = 0)
        {
            IsAnimationActive = true;
            button.enabled = false;

            SetData(data);

            cardFrontRect.SetStretchedOffset(Vector2.zero, Vector2.zero);

            cardBackSideImage.sprite = cardBackSprite;

            var offsetMin = cardBackRect.offsetMin;
            var offsetMax = cardBackRect.offsetMax;

            var scaleX = (RectTransform.sizeDelta.x - offsetMin.x + offsetMax.x) / RectTransform.sizeDelta.x;
            var scaleY = (RectTransform.sizeDelta.y - offsetMin.y + offsetMax.y) / RectTransform.sizeDelta.y;

            CardBackRect.SetStretchedOffset(Vector2.zero, Vector2.zero);

            transform.localScale = new Vector3(scaleX, scaleY, 1);

            scaleEasingCoroutine =
                transform.DoLocalScale(Vector3.one, scaleDuration)
                .SetDelay(duration - scaleDelayReduction + delay)
                .SetEasingCurve(scaleCurve)
                .SetUnscaledTime(true);

            // "Rotating" card back
            backRotationEasingCoroutine =
                cardBackRect.DoLocalEulerAngles(new Vector3(0, 90, 0), backRotationDuration)
                .SetDelay(duration - rotationDelayReduction + delay)
                .SetUnscaledTime(true)
                .SetEasingCurve(backScaleCurve)
                .SetOnFinish(OnCardBackScaledToZero);

            // "Rotating" card front
            frontRotationEasingCoroutine =
                cardFrontRect.DoLocalEulerAngles(Vector3.zero, frontRotationDuration)
                .SetDelay(duration - rotationDelayReduction + delay + backRotationDuration)
                .SetEasingCurve(frontScaleCurve)
                .SetUnscaledTime(true);

            // Scale the gradient image to its original size
            gradientStretchEasingCoroutine =
                gradientImage.rectTransform.DoStretchedOffset(gradientOffsetMin, gradientOffsetMax, gradientStretchDuration)
                .SetDelay(duration - gradientStretchDelayReduction + delay)
                .SetEasing(EasingType.CubicOut)
                .SetUnscaledTime(true)
                .SetOnFinish(OnGradientStretched);

            if (shouldShowUpgrade)
            {
                upgradeIndicator.gameObject.SetActive(true);
                upgradeIndicator.DoLocalScale(Vector3.one, 0.4f)
                    .SetUnscaledTime(true)
                    .SetEasing(EasingType.CubicOut);
            }

            EasingManager.DoAfter(cardRevealSoundDelay + delay, () => GameController.AudioManager.PlayAudio(cardRevealedSound)).SetUnscaledTime(true);
        }
        public virtual void ShowInstant(AbilityData data)
        {
            ResetUI();

            SetData(data);

            // Không xoay, không scale
            transform.localScale = Vector3.one;

            cardBackRect.gameObject.SetActive(false);
            cardFrontRect.gameObject.SetActive(true);

            cardFrontRect.localEulerAngles = Vector3.zero;
            cardBackRect.localEulerAngles = Vector3.zero;

            cardFrontRect.SetStretchedOffset(Vector2.zero, Vector2.zero);

            gradientImage.rectTransform.offsetMin = gradientOffsetMin;
            gradientImage.rectTransform.offsetMax = gradientOffsetMax;

            canvasGroup.alpha = 1f;

            if (shouldShowUpgrade)
            {
                upgradeIndicator.gameObject.SetActive(true);
                upgradeIndicator.localScale = Vector3.one;
            }

            IsAnimationActive = false;
            button.enabled = false;
        }
        public virtual void ChangeAbilityInstant(AbilityData data)
        {
            button.enabled = false;
            IsAnimationActive = false;

            if (data == null)
            {
                HideInstant();
                return;
            }

            ShowInstant(data);
        }
        public virtual void HideInstant()
        {
            button.enabled = false;

            IsAnimationActive = false;

            canvasGroup.alpha = 0f;

            gameObject.SetActive(false);
        }
        public virtual void ChangeAbility(AbilityData newAbilityData, float delay)
        {
            StartCoroutine(ChangeAbilityCoroutine(newAbilityData, delay));
        }

        protected IEnumerator ChangeAbilityCoroutine(AbilityData newAbilityData, float delay)
        {
            button.enabled = false;
            IsAnimationActive = true;

            yield return new WaitForSecondsRealtime(delay);

            if (shouldShowUpgrade)
            {
                upgradeIndicator.gameObject.SetActive(true);
                upgradeIndicator.DoLocalScale(new Vector3(0, 0.6f, 1f), 0.3f)
                    .SetUnscaledTime(true)
                    .SetEasing(EasingType.CubicIn);
            }

            yield return cardFrontRect.DoLocalEulerAngles(new Vector3(0, 90, 0), 0.15f)
                .SetEasingCurve(frontScaleCurve)
                .SetUnscaledTime(true);

            cardBackRect.gameObject.SetActive(true);
            cardFrontRect.gameObject.SetActive(false);

            SetData(newAbilityData);

            cardBackRect.eulerAngles = new Vector3(0, 90, 0);
            yield return cardBackRect.DoLocalEulerAngles(new Vector3(0, -90, 0), 0.3f)
                .SetUnscaledTime(true)
                .SetEasingCurve(backScaleCurve);

            cardBackRect.gameObject.SetActive(false);
            cardFrontRect.gameObject.SetActive(true);

            if (shouldShowUpgrade)
            {
                upgradeIndicator.gameObject.SetActive(true);
                upgradeIndicator.DoLocalScale(Vector3.one, 0.4f)
                    .SetUnscaledTime(true)
                    .SetEasing(EasingType.CubicOut);
            }

            yield return cardFrontRect.DoLocalEulerAngles(Vector3.zero, 0.2f)
                .SetEasingCurve(frontScaleCurve)
                .SetUnscaledTime(true);

            IsAnimationActive = false;
        }

        protected virtual void OnCardBackScaledToZero()
        {
            cardBackRect.gameObject.SetActive(false);
            cardFrontRect.gameObject.SetActive(true);
        }

        protected virtual void OnGradientStretched()
        {
            IsAnimationActive = false;
        }

        public virtual void EnableButton()
        {
            button.enabled = true;
        }

        public void Hide(float delay, float disableDelay)
        {
            button.enabled = false;

            cardFrontRect.DoStretchedOffset(new Vector2(0, -300), new Vector2(0, -300), hideDuration).SetDelay(delay).SetUnscaledTime(true).SetEasing(EasingType.SineIn);
            canvasGroup.DoAlpha(0, hideDuration - 0.1f).SetDelay(delay + 0.1f).SetUnscaledTime(true).SetOnFinish(() => Disable(disableDelay));
        }

        protected virtual void Disable(float delay = 0)
        {
            EasingManager.DoAfter(delay, () =>
            {
                gameObject.SetActive(false);
                cardFrontRect.SetStretchedOffset(Vector2.zero, Vector2.zero);
            });
        }

        protected virtual void ResetUI()
        {
            cardBackRect.gameObject.SetActive(true);
            cardFrontRect.gameObject.SetActive(false);

            gradientImage.rectTransform.offsetMin = Vector2.zero;
            gradientImage.rectTransform.offsetMax = Vector2.zero;

            canvasGroup.alpha = 0;

            cardBackRect.localEulerAngles = Vector3.zero;
            cardFrontRect.localEulerAngles = new Vector3(0, 90, 0);

            button.enabled = false;

            upgradeIndicator.gameObject.SetActive(false);
            upgradeIndicator.localScale = new Vector3(0, 0.6f, 1);
        }

        protected virtual RarityData GetRarityData(AbilityRarity rarity)
        {
            foreach (var data in colorData)
            {
                if (data.Rarity == rarity)
                {
                    return data;
                }
            }
            return null;
        }

        [System.Serializable]
        protected class RarityData
        {
            [SerializeField] protected AbilityRarity rarity;
            [SerializeField] protected Sprite cartBackSprite;
            [SerializeField] protected Sprite nameBadgeSprite;
            [SerializeField] protected Color gradientColor;

            public AbilityRarity Rarity => rarity;
            public Color GradientColor => gradientColor;
            public Sprite CardBackSprite => cartBackSprite;
            public Sprite NameBadgeSprite => nameBadgeSprite;
        }
    }
}
