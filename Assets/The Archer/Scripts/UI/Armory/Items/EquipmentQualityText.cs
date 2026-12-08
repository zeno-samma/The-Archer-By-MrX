using System.Text;
using MrX.Armory;
using UnityEngine;

namespace MrX.UI
{
    internal static class EquipmentQualityText
    {
        internal static string ColorName(ItemData item, string name)
        {
            var quality = item.QualityDisplay;
            return quality.TotalStars > 0 ? $"<color=#{ColorUtility.ToHtmlStringRGBA(quality.NameColor)}>{name}</color>" : name;
        }

        internal static string WithStars(ItemData item, string detail)
        {
            var quality = item.QualityDisplay;
            if (quality.TotalStars == 0) return detail;

            var text = new StringBuilder();
            string color = ColorUtility.ToHtmlStringRGBA(quality.StarColor);
            for (int i = 0; i < quality.TotalStars; i++)
            {
                int spriteIndex = i < quality.FilledStars ? 0 : 1;
                text.Append($"<sprite=\"Equipment Quality Stars\" index={spriteIndex} color=#{color}>");
            }
            return text.Append("  ·  ").Append(detail).ToString();
        }
    }
}
