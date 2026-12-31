using System;
using MrX.Save;
using UnityEngine;

namespace MrX
{
    /// <summary>Remembers whether hero skills cast by themselves. Off until the player turns it on.</summary>
    public static class AutoSkillSettings
    {
        private const string SaveKey = "Auto Skills";
        private static ISaveManager saves;
        private static Preference preference;

        public static bool IsOn => preference?.IsOn ?? false;

        internal static void Initialize(ISaveManager saveManager)
        {
            saves = saveManager;
            preference = saves?.GetSave<Preference>(SaveKey);
        }

        public static void Set(bool value)
        {
            if (preference == null || preference.IsOn == value) return;
            preference.IsOn = value;
            saves.Save(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            saves = null;
            preference = null;
        }

        [Serializable]
        private sealed class Preference : ISave
        {
            [SerializeField] private bool isOn;

            public bool IsOn
            {
                get => isOn;
                set => isOn = value;
            }

            public void Flush() { }
        }
    }
}
