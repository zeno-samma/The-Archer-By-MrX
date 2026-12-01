using UnityEngine;

namespace MrX.UI
{
    [AddComponentMenu("")]
    public sealed class HeroRunePanel : MonoBehaviour
    {
        // Older menu scenes still contain the authored Hero Rune panel.
        private void Awake() => gameObject.SetActive(false);
    }
}
