using System;
using MrX.Abilities;
using UnityEngine;

namespace MrX.Armory
{
    /// <summary>How a run card looks for a hero whose attack is not an arrow. The numbers stay on the card itself.</summary>
    [Serializable]
    public sealed class HeroAbilityVariant
    {
        [SerializeField, InspectorName("Thẻ")] private AbilityType type;
        [SerializeField, InspectorName("Tên")] private HeroProfileLine title;
        [SerializeField, InspectorName("Mô tả")] private HeroProfileLine description;
        [Tooltip("Để trống thì dùng biểu tượng gốc của thẻ.")]
        [SerializeField, InspectorName("Biểu tượng")] private Sprite icon;

        public AbilityType Type => type;
        public string Title => title?.Text;
        public string Description => description?.Text;
        public Sprite Icon => icon;
    }
}
