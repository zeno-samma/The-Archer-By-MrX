using MrX.Audio;
using UnityEngine;

namespace MrX
{
    [CreateAssetMenu(fileName = "Status Effect Data", menuName = "MrX Studio/Effects/Effect Data")]
    public class StatusEffectData : ScriptableObject
    {
        [Header("Audio · Âm thanh")]
        [InspectorName("Âm thanh khi dính hiệu ứng")]
        [SerializeField] protected AudioData effectAppliedSound;
        [InspectorName("Âm thanh mỗi lần trừ máu")]
        [SerializeField] protected AudioData effectTickSound;
        [InspectorName("Âm thanh khi hết hiệu ứng")]
        [SerializeField] protected AudioData effectEndedSound;

        public AudioData EffectAppliedSound => effectAppliedSound;
        public AudioData EffectTickSound => effectTickSound;
        public AudioData EffectEndedSound => effectEndedSound;
    }
}
