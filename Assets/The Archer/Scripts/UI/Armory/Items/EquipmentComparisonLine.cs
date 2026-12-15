using TMPro;
using UnityEngine;

namespace MrX.UI
{
    // The three styles of delta are authored in the prefab.
    public sealed class EquipmentComparisonLine : MonoBehaviour
    {
        [SerializeField] private TMP_Text label, previous, next, gain, loss, equal;
        public void Bind(string name, string from, string to, string change, float improvement)
        {
            gameObject.SetActive(true);
            label.text = name;
            previous.text = from;
            next.text = to;
            gain.gameObject.SetActive(improvement > 0);
            loss.gameObject.SetActive(improvement < 0);
            equal.gameObject.SetActive(improvement == 0);
            (improvement > 0 ? gain : improvement < 0 ? loss : equal).text = change;
        }
    }
}
