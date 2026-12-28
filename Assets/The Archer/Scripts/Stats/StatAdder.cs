using UnityEngine.Events;

namespace MrX
{
    public class StatAdder
    {
        protected int value;

        /// <summary>Timed or conditional effect. Combat uses it, stat previews leave it out.</summary>
        public bool IsTemporary { get; private set; }

        public int Value
        {
            get => value;
            set
            {
                this.value = value;
                onAdderChanged?.Invoke(this);
            }
        }

        public UnityAction<StatAdder> onAdderChanged;

        public static StatAdder Temporary(int value = 0) => new StatAdder() { Value = value, IsTemporary = true };

        public static implicit operator int(StatAdder adder) => adder.Value;
        public static implicit operator StatAdder(int value) => new StatAdder() { Value = value };
    }
}