using System;
using UnityEngine;

namespace MrX.Player
{
    [Serializable]
    internal struct HeroRunResourceSnapshot
    {
        public bool initialized;
        public float mana;
        public float stamina;
        public bool exhausted;
        public float staminaRecoveryDelay;
        public float staminaEquipmentRecoveryElapsed;
    }

    internal sealed class HeroRunResources
    {
        internal const float DefaultMaxMana = 100f;
        internal const float DefaultMaxStamina = 100f;
        internal const float WalkBlend = 0.2f;

        private const float StaminaRecoveryDelay = 0.75f;
        private const float StaminaToRunAgain = 30f;
        private const float EquipmentRecoveryInterval = 5f;

        private HeroRunResourceSnapshot state = new HeroRunResourceSnapshot
        {
            initialized = true,
            mana = DefaultMaxMana,
            stamina = DefaultMaxStamina
        };

        internal float MaxMana { get; private set; } = DefaultMaxMana;
        internal float MaxStamina { get; private set; } = DefaultMaxStamina;
        private float StaminaResumeThreshold => Mathf.Min(StaminaToRunAgain, MaxStamina);
        internal float Mana => state.mana;
        internal float Stamina => state.stamina;
        internal bool IsExhausted => state.exhausted;
        internal HeroRunResourceSnapshot Snapshot => state;

        internal void Initialize(float maxMana, float maxStamina)
        {
            MaxMana = maxMana;
            MaxStamina = maxStamina;
            state.mana = maxMana;
            state.stamina = maxStamina;
            state.staminaEquipmentRecoveryElapsed = 0f;
        }

        internal void Restore(HeroRunResourceSnapshot snapshot)
        {
            if (!snapshot.initialized) return;

            state = snapshot;
            state.mana = Mathf.Clamp(state.mana, 0f, MaxMana);
            state.stamina = Mathf.Clamp(state.stamina, 0f, MaxStamina);
            state.staminaRecoveryDelay = Mathf.Clamp(state.staminaRecoveryDelay, 0f, StaminaRecoveryDelay);
            if (!(state.staminaEquipmentRecoveryElapsed >= 0f && state.staminaEquipmentRecoveryElapsed < EquipmentRecoveryInterval))
                state.staminaEquipmentRecoveryElapsed = 0f;
            state.exhausted = state.stamina < StaminaResumeThreshold && (state.exhausted || state.stamina <= 0f);
        }

        internal bool TrySpendMana(float cost)
        {
            if (float.IsNaN(cost) || cost < 0f || state.mana < cost) return false;

            state.mana -= cost;
            return true;
        }

        internal float DrainStamina(float amount)
        {
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount) || state.stamina <= 0f)
                return 0f;

            float drained = Mathf.Min(amount, state.stamina);
            state.stamina -= drained;
            state.staminaRecoveryDelay = StaminaRecoveryDelay;
            if (state.stamina == 0f) state.exhausted = true;
            return drained;
        }

        internal void Advance(float deltaTime, float manaPerSecond, float staminaPerSecond, float equipmentRecovery = 0f)
        {
            if (deltaTime <= 0f) return;

            state.mana = Mathf.Min(MaxMana, state.mana + manaPerSecond * deltaTime);

            float recoveryTime = Mathf.Max(0f, deltaTime - state.staminaRecoveryDelay);
            state.staminaRecoveryDelay = Mathf.Max(0f, state.staminaRecoveryDelay - deltaTime);
            if (equipmentRecovery > 0f)
            {
                state.staminaEquipmentRecoveryElapsed += deltaTime;
                float ticks = Mathf.Floor(state.staminaEquipmentRecoveryElapsed / EquipmentRecoveryInterval);
                state.staminaEquipmentRecoveryElapsed -= ticks * EquipmentRecoveryInterval;
                state.stamina += ticks * equipmentRecovery;
            }
            else state.staminaEquipmentRecoveryElapsed = 0f;

            state.stamina = Mathf.Min(MaxStamina, state.stamina + staminaPerSecond * recoveryTime);
            if (state.stamina >= StaminaResumeThreshold) state.exhausted = false;
        }
    }
}
