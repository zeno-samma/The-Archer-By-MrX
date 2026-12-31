using MrX.Armory;
using UnityEngine;

namespace MrX.Development
{
    [CreateAssetMenu(menuName = "MrX Studio/Hero Card")]
    public sealed class HeroShardDefinition : ScriptableObject
    {
        [InspectorName("Hero")]
        [SerializeField] private HeroData hero;
        [InspectorName("Biểu tượng thẻ")]
        [SerializeField] private Sprite icon;
        [InspectorName("Số thẻ mỗi lần cấp bằng công cụ DEV")]
        [SerializeField, Min(1)] private int grantAmount = 5;

        public HeroData Hero => hero;
        public Sprite Icon => icon;
        public int GrantAmount => grantAmount;
    }
}
