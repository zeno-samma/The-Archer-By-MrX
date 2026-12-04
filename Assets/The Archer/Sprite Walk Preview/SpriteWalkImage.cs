using UnityEngine;
using UnityEngine.UI;

namespace MrX.SpritePreview
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Image))]
    public sealed class SpriteWalkImage : MonoBehaviour
    {
        private SpriteRenderer animatedSprite;
        private Image image;

        private void Awake()
        {
            animatedSprite = GetComponent<SpriteRenderer>();
            image = GetComponent<Image>();
        }

        private void LateUpdate()
        {
            if (image.sprite != animatedSprite.sprite) image.sprite = animatedSprite.sprite;
        }
    }
}
