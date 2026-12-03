using MrX.Armory;
using UnityEngine;

namespace MrX.Development
{
    [CreateAssetMenu(menuName = "MrX Studio/Developer Tools Settings")]
    public sealed class DeveloperToolsSettings : ScriptableObject
    {
        public bool toolsEnabled = true;
        [Tooltip("Enable Developer Tools in alpha builds and save play as official progression, including stages opened by DEV.")]
        public bool alphaTest;
        public bool allowInDevelopmentBuilds = true;
        public bool allowInReleaseBuilds;
        public ArmoryDatabase armory;
        public HeroShardDefinition heroShard;
        public int[] currencyAmounts = { 100, 1000, 10, 1, 5, 25, 50, 10000, 100000 };
        public event System.Action Changed;
        public bool Allows(bool editor, bool developmentBuild) => toolsEnabled &&
            (editor || alphaTest || (developmentBuild ? allowInDevelopmentBuilds : allowInReleaseBuilds));
        public bool IsAvailable => Allows(Application.isEditor, Debug.isDebugBuild);
        private void OnValidate() => Changed?.Invoke();
    }
}
