using MrX.Easing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public class SmallRewardCard : MonoBehaviour
    {
        [SerializeField] protected Image iconImage;
        [SerializeField] protected TMP_Text amountText;
        [SerializeField] private bool showSingleAmount;
        [SerializeField] private string amountPrefix = "x";
        [SerializeField] private GameObject doubledBadge;

        public void SetIcon(Sprite icon)
        {
            iconImage.sprite = icon;
        }

        public void SetAmount(int amount)
        {
            amountText.gameObject.SetActive(amount > 1 || (showSingleAmount && amount == 1));
            amountText.text = amountPrefix + (showSingleAmount ? StageResultText.Number(amount) : amount.ToString());
        }

        public void SetDoubled(bool doubled)
        {
            if (doubledBadge != null) doubledBadge.SetActive(doubled);
        }

        public virtual void Show(float delay)
        {
            transform.localScale = new Vector3(0, 0.9f, 1f);
            transform.DoLocalScale(Vector3.one, 0.3f)
                .SetDelay(delay)
                .SetUnscaledTime(true)
                .SetEasing(EasingType.SineOut);
        }
    }
}
