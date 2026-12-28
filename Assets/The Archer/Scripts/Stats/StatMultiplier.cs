using UnityEngine.Events;

namespace MrX
{
    public class StatMultiplier
    {
        protected float value;

        /// <summary>Timed or conditional effect. Combat uses it, stat previews leave it out.</summary>
        public bool IsTemporary { get; private set; }

        public float Value
        {
            get => value;

            set
            {
                var prevValue = this.value;
                this.value = value;

                if (prevValue != value)
                {
                    onMultiplierChanged?.Invoke(this);
                }
            }
        }

        public UnityAction<StatMultiplier> onMultiplierChanged;

        public static StatMultiplier Temporary(float value = 1f) => new StatMultiplier() { Value = value, IsTemporary = true };

        public static implicit operator float(StatMultiplier multiplier) => multiplier.Value;
        public static implicit operator StatMultiplier(float value) => new StatMultiplier() { Value = value };
    }
}