using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.UI
{
    [CreateAssetMenu(fileName = "Menu Hero Animation Sequence", menuName = "MrX Studio/Armory/Menu Hero Animation Sequence")]
    public sealed class MenuHeroAnimationSequence : ScriptableObject
    {
        [Serializable]
        internal struct Step
        {
            [InspectorName("Hoạt ảnh")]
            [SerializeField] private AnimationClip clip;
            [InspectorName("Thời lượng (giây)"), Tooltip("Nhập 0 để dùng độ dài gốc.")]
            [SerializeField, Min(0f)] private float durationSeconds;
            [InspectorName("Lặp lại")]
            [SerializeField] private bool repeatClip;
            [InspectorName("Chuyển sang bước sau (giây)")]
            [SerializeField, Min(0f)] private float blendSeconds;

            public AnimationClip Clip => clip;
            public float Duration => Mathf.Max(.01f, durationSeconds > 0f ? durationSeconds : clip.length);
            public bool RepeatClip => repeatClip;
            public float BlendSeconds => Mathf.Max(0f, blendSeconds);
        }

        [InspectorName("Các bước hoạt ảnh")]
        [SerializeField] private Step[] steps = Array.Empty<Step>();

        internal IReadOnlyList<Step> Steps => steps;
    }
}
