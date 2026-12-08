using System;
using MrX.Save;
using UnityEngine;

namespace MrX
{
    public static class GraphicsEffectsSettings
    {
        private const string SaveKey = "Graphics Effects";
        private static ISaveManager saves;
        private static Preference preference;

        public static bool ReduceEffects => preference?.UseLowEffects ?? true;
        public static bool IsHigh => !ReduceEffects;
        public static event Action Changed;

        internal static void Initialize(ISaveManager saveManager)
        {
            bool wasHigh = IsHigh;
            saves = saveManager;
            preference = saves?.GetSave<Preference>(SaveKey);
            if (IsHigh != wasHigh) Changed?.Invoke();
        }

        public static void SetReduceEffects(bool value)
        {
            if (preference == null || preference.UseLowEffects == value) return;
            preference.UseLowEffects = value;
            saves.Save(false);
            Changed?.Invoke();
        }

        public static void PlayEffect(ParticleSystem particle)
        {
            if (IsHigh && particle != null) particle.Play();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            saves = null;
            preference = null;
            Changed = null;
        }

        [Serializable]
        private sealed class Preference : ISave
        {
            [SerializeField] private bool useLowEffects = true;

            public bool UseLowEffects
            {
                get => useLowEffects;
                set => useLowEffects = value;
            }

            public void Flush() { }
        }
    }
}
