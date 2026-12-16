using MrX.Easing;
using MrX.Extensions;
using MrX.UI;
using TMPro;
using UnityEngine;

namespace MrX
{
    public class HealthbarBehavior : MonoBehaviour
    {
        [SerializeField] protected SpriteGroup spriteGroup;

        [Space]
        [SerializeField] protected Transform maskTransform;
        [SerializeField] protected Transform whiteMaskTransform;
        [SerializeField] protected Transform invincibilityMaskTransform;

        [Space]
        [SerializeField] protected float maskMaxPosition;
        [SerializeField] protected float maskMaxScale;

        [Space]
        [SerializeField] protected float invincibilityMaxPosition;
        [SerializeField] protected float invincibilityMaxScale;

        [Space]
        [SerializeField] protected TMP_Text hpText;
        [SerializeField] private bool showMaxHP;
        [SerializeField] private SpriteRenderer elementBadge;

        [Space]
        [SerializeField] protected float whiteMaskDuration = 0.3f;
        [SerializeField] protected AnimationCurve whiteMaskCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        public float MaxHP { get; protected set; }
        public float HP { get; protected set; }
        public WuxingElement Element { get; private set; }

        // Dung de thong ke HP thuc te, khong phai gia tri HP lam tron de hien thi.
        public event System.Action<float> OnHPDamaged;
        public event System.Action<float> OnHPAdded;

        public bool IsZero => HP <= 0;
        public bool IsMax => HP >= MaxHP;

        protected bool autoShowOnChaned;
        protected bool autoHideWhenMax;

        protected IEasingCoroutine showHideCoroutine;
        protected IEasingCoroutine whiteMaskCoroutine;

        protected bool isShown = false;

        protected float maskT;

        protected InvincibilityData invincibilityData;

        // Resuming an encounter is neither healing nor a hit.
        internal void RestoreBossHealth(float fraction)
        {
            if (!(fraction > 0f && fraction < 1f)) return;
            maskT = fraction;
            HP = MaxHP * fraction;
            Redraw();
        }

        public virtual void Init(float maxHP)
        {
            MaxHP = maxHP;
            HP = MaxHP;

            maskT = 1f;

            Redraw();
        }

        public void SetElement(WuxingElement element)
        {
            Element = element;
            if (elementBadge == null) return;

            bool visible = WuxingEncounter.IsElement(element);
            var color = WuxingUiText.BadgeColor(element);
            color.a = elementBadge.color.a;
            elementBadge.color = color;
            elementBadge.transform.parent.gameObject.SetActive(visible);
        }

        protected virtual void LateUpdate()
        {
            transform.forward = Camera.main.transform.forward;

            if (whiteMaskCoroutine.ExistsAndActive() || invincibilityData != null)
            {
                Redraw();
            }
        }

        public virtual void SetInvincibilityData(InvincibilityData data)
        {
            invincibilityData = data;

            Redraw();
        }

        public virtual void SetAutoShowOnChanged(bool value)
        {
            autoShowOnChaned = value;
        }

        public virtual void SetAutoHideWhenMax(bool value)
        {
            autoHideWhenMax = value;
            if (HP == MaxHP) ForceHide();
        }

        public virtual int AddHP(float value)
        {
            if (value < 0)
            {
                return Subtract(-value);
            }

            float telemetryHPBefore = HP;
            var displayedHP = Mathf.CeilToInt(HP);

            HP += value;
            if (HP > MaxHP)
            {
                HP = MaxHP;
                if (autoHideWhenMax) Hide();
            }

            var addedHP = Mathf.CeilToInt(HP) - displayedHP;

            whiteMaskCoroutine.StopIfExists();
            whiteMaskCoroutine = EasingManager.DoFloat(maskT, HP / MaxHP, whiteMaskDuration, (value) => maskT = value).SetEasingCurve(whiteMaskCurve).SetOnFinish(Redraw);

            Redraw();

            float actualHPAdded = Mathf.Max(0f, HP - telemetryHPBefore);
            if (actualHPAdded > 0f) OnHPAdded?.Invoke(actualHPAdded);

            return addedHP;
        }

        public virtual int AddPercentage(float percent)
        {
            var hpAmount = MaxHP * percent / 100f;

            return AddHP(hpAmount);
        }

        public virtual int Subtract(float value)
        {
            // Debug.Log($"Trừ {value:f2} HP from {HP:f2} HP");
            if (value < 0)
            {
                return AddHP(-value);
            }

            float telemetryHPBefore = HP;
            var displayedHP = Mathf.CeilToInt(HP);

            HP -= value;

            whiteMaskCoroutine.StopIfExists();

            if (HP <= 0)
            {
                HP = 0;
                Hide();
            }
            else
            {
                if (autoShowOnChaned && !isShown) Show();

                whiteMaskCoroutine.StopIfExists();
                whiteMaskCoroutine = EasingManager.DoFloat(maskT, HP / MaxHP, whiteMaskDuration, (value) => maskT = value).SetEasingCurve(whiteMaskCurve).SetOnFinish(Redraw);

                Redraw();
            }

            var subtructedHP = displayedHP - Mathf.CeilToInt(HP);

            // Debug.Log($"Trừ {subtructedHP} HP");

            float actualHPRemoved = Mathf.Max(0f, telemetryHPBefore - HP);
            if (actualHPRemoved > 0f) OnHPDamaged?.Invoke(actualHPRemoved);

            return subtructedHP;
        }

        public virtual void ResetHP(float duration = 0)
        {
            maskT = 1;

            if (duration > 0)
            {
                EasingManager.DoFloat(0, MaxHP, duration, (hp) =>
                {
                    HP = hp;
                    Redraw();
                });

                Show();
            }
            else
            {
                HP = MaxHP;
                Redraw();
            }
        }

        public virtual int ChangeMaxHP(float newMaxHP, bool scaleHP = true)
        {
            var oldMaxHP = MaxHP;
            MaxHP = newMaxHP;

            var addedHP = 0;
            if (scaleHP)
            {
                var scaleFactor = newMaxHP / oldMaxHP;

                var newHP = HP * scaleFactor;

                addedHP = AddHP(newHP - HP);
            }
            else
            {
                HP = Mathf.Min(HP, MaxHP);
                whiteMaskCoroutine.StopIfExists();
                maskT = HP / MaxHP;
                Redraw();
            }

            return addedHP;
        }

        public virtual void Redraw()
        {
            var t = HP / MaxHP;
            maskTransform.localPosition = Vector3.left * maskMaxPosition * (1 - t);
            maskTransform.localScale = maskTransform.localScale.SetX(maskMaxScale * t);

            whiteMaskTransform.localPosition = Vector3.left * maskMaxPosition * (1 - maskT);
            whiteMaskTransform.localScale = whiteMaskTransform.localScale.SetX(maskMaxScale * maskT);

            if (hpText != null)
            {
                int displayedHP = Mathf.CeilToInt(HP);
                hpText.text = showMaxHP ? $"{displayedHP}/{Mathf.CeilToInt(MaxHP)}" : displayedHP.ToString();
            }

            if (invincibilityMaskTransform != null)
            {
                if (invincibilityData != null)
                {
                    if (invincibilityData.duration <= 0)
                    {
                        invincibilityMaskTransform.localPosition = Vector3.zero;
                        invincibilityMaskTransform.localScale = maskTransform.localScale.SetX(invincibilityMaxScale);
                    }
                    else
                    {
                        var time = Time.time - invincibilityData.startTime;
                        t = time / invincibilityData.duration;

                        invincibilityMaskTransform.localPosition = Vector3.left * invincibilityMaxPosition * (t);
                        invincibilityMaskTransform.localScale = maskTransform.localScale.SetX(invincibilityMaxScale * (1 - t));
                    }
                }
                else
                {
                    invincibilityMaskTransform.localPosition = Vector3.left * invincibilityMaxPosition;
                    invincibilityMaskTransform.localScale = maskTransform.localScale.SetX(0);
                }
            }
        }

        public virtual void Show()
        {
            Redraw();

            isShown = true;

            showHideCoroutine.StopIfExists();
            showHideCoroutine = spriteGroup.DoAlpha(1f, 0.3f).SetEasing(EasingType.SineOut);
        }

        public virtual void Hide()
        {
            isShown = false;

            showHideCoroutine.StopIfExists();
            showHideCoroutine = spriteGroup.DoAlpha(0f, 0.3f).SetEasing(EasingType.SineOut);
        }

        public virtual void ForceHide()
        {
            isShown = false;

            showHideCoroutine.StopIfExists();
            spriteGroup.SetAlpha(0);
        }
    }
}
