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
            [SerializeField] private AnimationClip clip;
            [SerializeField, Min(0f)] private float durationSeconds;
            [SerializeField] private bool repeatClip;
            [SerializeField, Min(0f)] private float blendSeconds;

            public AnimationClip Clip => clip;
            public float Duration => Mathf.Max(.01f, durationSeconds > 0f ? durationSeconds : clip.length);
            public bool RepeatClip => repeatClip;
            public float BlendSeconds => Mathf.Max(0f, blendSeconds);
        }

        [SerializeField] private Step[] steps = Array.Empty<Step>();

        internal IReadOnlyList<Step> Steps => steps;
    }
}
