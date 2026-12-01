using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Rune Data", menuName = "MrX Studio/Armory/Rune Data")]
    public sealed class RuneData : ScriptableObject
    {
        [SerializeField, HideInInspector] private string id;
        [SerializeField] private string runeName;
        [SerializeField] private Sprite icon;
        [Tooltip("The equipment group this rune can be inserted into.")]
        [SerializeField] private EquipmentSlot targetSlot;

        public string Id => id;
        public string Name => string.IsNullOrEmpty(runeName) ? name : runeName;
        public Sprite Icon => icon;
        public EquipmentSlot TargetSlot => targetSlot;

#if UNITY_EDITOR
        private void OnValidate()
        {
            string assetPath = AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(assetPath)) return;

            string assetId = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(assetId) || id == assetId) return;

            id = assetId;
            EditorUtility.SetDirty(this);
        }
#endif
    }
}
