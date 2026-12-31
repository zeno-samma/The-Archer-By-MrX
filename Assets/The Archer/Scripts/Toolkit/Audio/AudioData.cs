using System.Collections.Generic;
using UnityEngine;

namespace MrX.Audio
{
    [CreateAssetMenu(fileName = "Audio Data", menuName = "MrX Studio/Audio/Data")]
    public class AudioData : ScriptableObject
    {
        [InspectorName("Nhóm âm lượng"), Tooltip("Theo thanh âm lượng nào trong Cài đặt.")]
        [SerializeField] protected AudioGroup audioGroup;
        [InspectorName("Kiểu âm thanh")]
        [SerializeField] protected AudioDataType audioDataType;
        [InspectorName("Khoảng cách tối thiểu giữa hai lần phát (giây)"), Tooltip("Đặt 0 là không giới hạn.")]
        [SerializeField] protected Float cooldown;
        [InspectorName("Các đoạn âm thanh")]
        [SerializeField] protected List<AudioSample> samples;

        [InspectorName("Đổi cao độ khi phát liên tiếp")]
        [SerializeField] protected bool isPitchCurveActive;
        [InspectorName("Đường cao độ"), Tooltip("Trục ngang là số lần phát liên tiếp, trục dọc là hệ số cao độ.")]
        [SerializeField] protected AnimationCurve pitchCurve;
        [InspectorName("Ngừng bao lâu thì về cao độ gốc (giây)")]
        [SerializeField] protected float pitchResetCooldown;
        [InspectorName("Rung máy khi phát")]
        [SerializeField] protected bool vibrateOnPlay;

        public AudioGroup AudioGroup => audioGroup;
        public AudioDataType AudioDataType => audioDataType;
        public float Cooldown => cooldown;
        public List<AudioSample> Samples => samples;

        public bool IsPitchCurveActive => isPitchCurveActive;
        public float PitchResetCooldown => pitchResetCooldown;

        public bool VibrateOnPlay => vibrateOnPlay;

        public virtual void Apply(AudioSource source, int counter)
        {
            if (samples == null || samples.Count == 0)
            {
                Debug.LogWarning($"There are no audio samples in the {name} Audio Data asset");

                return;
            }

            var pitchMultiplier = 1f;
            if (isPitchCurveActive)
            {
                pitchMultiplier = pitchCurve.Evaluate(counter - 1);
            }

            if (audioDataType == AudioDataType.Single)
            {
                samples[0].Apply(source, pitchMultiplier);
            }
            else
            {
                ApplyMulti(source, pitchMultiplier);
            }
        }

        protected virtual void ApplyMulti(AudioSource source, float pitchMultiplier)
        {
            var sumOfChances = 0f;
            for (int i = 0; i < samples.Count; i++)
            {
                sumOfChances += samples[i].Chance;
            }

            var random = Random.Range(0f, sumOfChances);

            var chance = 0f;
            for (int i = 0; i < samples.Count; i++)
            {
                chance += samples[i].Chance;

                if (random <= chance)
                {
                    samples[i].Apply(source, pitchMultiplier);
                    return;
                }
            }

            samples[^1].Apply(source, pitchMultiplier);
        }
    }

    [System.Serializable]
    public class AudioSample
    {
        [InspectorName("Đoạn âm thanh")]
        [SerializeField] protected AudioClip clip;
        [InspectorName("Âm lượng")]
        [SerializeField] protected Float volume = (1, 1);
        [InspectorName("Cao độ")]
        [SerializeField] protected Float pitch = (1, 1);
        [InspectorName("Trọng số được chọn"), Tooltip("Đoạn có số lớn hơn được phát thường hơn.")]
        [SerializeField, Range(0, 1)] protected float chance = 1f;

        public AudioClip Clip => clip;
        public Float Volume => volume;
        public Float Pitch => pitch;
        public Float Chance => chance;

        public virtual void Apply(AudioSource source, float pitchMultiplier)
        {
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch * pitchMultiplier;
        }
    }

    public enum AudioDataType
    {
        [InspectorName("Single · Một đoạn")] Single = 0,
        [InspectorName("Multi · Chọn ngẫu nhiên nhiều đoạn")] Multi = 1,
    }

    public enum AudioGroup
    {
        [InspectorName("Gameplay · Trong trận")] Gameplay = 0,
        [InspectorName("UI · Giao diện")] UI = 1,
        [InspectorName("Music · Nhạc nền")] Music = 2,
    }
}