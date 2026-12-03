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

        public static bool IsHigh => preference?.IsHigh == true;
        public static event Action Changed;

        internal static void Initialize(ISaveManager saveManager)
        {
            bool wasHigh = IsHigh;
            saves = saveManager;
            preference = saves?.GetSave<Preference>(SaveKey);
            if (IsHigh != wasHigh) Changed?.Invoke();
        }

        public static void SetHigh(bool value)
        {
            if (preference == null || preference.IsHigh == value) return;
            preference.IsHigh = value;
            saves.Save(false);
            Changed?.Invoke();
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

            public bool IsHigh
            {
                get => !useLowEffects;
                set => useLowEffects = !value;
            }

            public void Flush() { }
        }
    }
}
