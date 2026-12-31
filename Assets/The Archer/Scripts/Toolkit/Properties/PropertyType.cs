using UnityEngine;

namespace MrX
{
    public enum PropertyType
    {
        [InspectorName("Constant · Một giá trị cố định")] Constant,
        [InspectorName("RandomBetweenTwoConstants · Ngẫu nhiên giữa hai số")] RandomBetweenTwoConstants,
    }
}