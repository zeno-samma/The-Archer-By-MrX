using TMPro;
using UnityEngine;

namespace MrX.UI
{
    /// <summary>One wave on the track. Each state is drawn in the prefab. The script only picks one and writes the number.</summary>
    public sealed class WaveNodeView : MonoBehaviour
    {
        [SerializeField, InspectorName("Đã qua")] private GameObject done;
        [SerializeField, InspectorName("Đang đánh")] private GameObject current;
        [SerializeField, InspectorName("Chưa tới")] private GameObject upcoming;
        [SerializeField, InspectorName("Số đợt (mỗi trạng thái một chữ)")] private TMP_Text[] numbers;

        public void Bind(int wave, int currentWave)
        {
            string text = wave.ToString();
            foreach (var number in numbers) number.text = text;
            done.SetActive(wave < currentWave);
            current.SetActive(wave == currentWave);
            upcoming.SetActive(wave > currentWave);
        }
    }
}
