using UnityEngine;

namespace MrX
{
    [CreateAssetMenu(fileName = "Rim Data", menuName = "MrX Studio/Effects/Rim Data")]
    public class RimData : ScriptableObject
    {
        [InspectorName("Màu viền sáng")]
        [SerializeField] protected Color rimColor;
        public Color RimColor => rimColor;

        [InspectorName("Độ mạnh viền sáng")]
        [SerializeField] protected float rimStrength;
        public float RimStrength => rimStrength;

        [InspectorName("Độ lan của viền sáng")]
        [SerializeField] protected float rimGradient;
        public float RimGradient => rimGradient;

        [InspectorName("Độ lệch theo hướng sáng")]
        [SerializeField] protected float rimDirectional;
        public float RimDirectional => rimDirectional;
    }
}
