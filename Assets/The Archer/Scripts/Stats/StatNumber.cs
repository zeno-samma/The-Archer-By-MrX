using System;
using UnityEngine;

namespace MrX
{
    /// <summary>One rounding rule for attack and health, so the lobby, health bar and level-up cards always agree.</summary>
    internal static class StatNumber
    {
        // Preview math can land a hair above a whole number. The health bar rounds up.
        private const float HealthTolerance = 0.001f;

        public static int Attack(float value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
        public static int Health(float value) => Mathf.CeilToInt(value - HealthTolerance);
    }
}
