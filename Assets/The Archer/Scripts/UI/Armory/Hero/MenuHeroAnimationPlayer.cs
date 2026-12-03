using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MrX.UI
{
    [DisallowMultipleComponent]
    internal sealed class MenuHeroAnimationPlayer : MonoBehaviour
    {
        private const double EndSampleOffset = .0001d;

        private List<MenuHeroAnimationSequence.Step> steps;
        private AnimationClipPlayable[] clips;
        private AnimationMixerPlayable mixer;
        private PlayableGraph graph;
        private int currentStepIndex;
        private double stepTime;

        internal static bool TryPlay(Animator animator, MenuHeroAnimationSequence sequence)
        {
            if (sequence == null) return false;

            var steps = new List<MenuHeroAnimationSequence.Step>(sequence.Steps.Count);
            foreach (var step in sequence.Steps)
            {
                if (step.Clip != null && !step.Clip.legacy) steps.Add(step);
            }
            if (steps.Count == 0) return false;

            var player = animator.gameObject.AddComponent<MenuHeroAnimationPlayer>();
            player.Initialize(animator, steps);
            return true;
        }

        private void Initialize(Animator animator, List<MenuHeroAnimationSequence.Step> sequenceSteps)
        {
            steps = sequenceSteps;
            clips = new AnimationClipPlayable[steps.Count];
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = null;

            graph = PlayableGraph.Create("Menu Hero Animations");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, steps.Count);
            var output = AnimationPlayableOutput.Create(graph, "Menu Hero", animator);
            output.SetSourcePlayable(mixer);

            for (int i = 0; i < steps.Count; i++)
            {
                clips[i] = AnimationClipPlayable.Create(graph, steps[i].Clip);
                clips[i].SetSpeed(0);
                graph.Connect(clips[i], 0, mixer, i);
            }

            graph.Play();
            SamplePose();
        }

        private float CurrentBlendSeconds => steps.Count > 1 ? steps[currentStepIndex].BlendSeconds : 0f;

        private void LateUpdate()
        {
            if (!graph.IsValid()) return;

            stepTime += Time.deltaTime;
            double stepLength = steps[currentStepIndex].Duration + CurrentBlendSeconds;
            while (stepTime >= stepLength)
            {
                stepTime -= stepLength;
                currentStepIndex = (currentStepIndex + 1) % steps.Count;
                stepLength = steps[currentStepIndex].Duration + CurrentBlendSeconds;
            }
            SamplePose();
        }

        private void SamplePose()
        {
            var step = steps[currentStepIndex];
            double duration = step.Duration;
            double elapsed = Math.Min(stepTime, Math.Max(0d, duration - EndSampleOffset));
            double clipLength = step.Clip.length;
            // Sampling the clip clock directly also allows repetition of non-looping imports.
            if (step.RepeatClip && clipLength > 0d) elapsed %= clipLength;
            clips[currentStepIndex].SetTime(Math.Min(elapsed, Math.Max(0d, clipLength - EndSampleOffset)));

            int nextStepIndex = (currentStepIndex + 1) % steps.Count;
            float blendSeconds = CurrentBlendSeconds;
            float weight = blendSeconds > 0f ? Mathf.SmoothStep(0f, 1f, (float)((stepTime - duration) / blendSeconds)) : 0f;
            for (int i = 0; i < clips.Length; i++) mixer.SetInputWeight(i, 0f);
            mixer.SetInputWeight(currentStepIndex, 1f - weight);
            if (weight > 0f)
            {
                clips[nextStepIndex].SetTime(0d);
                mixer.SetInputWeight(nextStepIndex, weight);
            }
            graph.Evaluate(0f);
        }

        private void OnEnable()
        {
            if (graph.IsValid()) graph.Play();
        }

        private void OnDisable()
        {
            if (graph.IsValid()) graph.Stop();
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
