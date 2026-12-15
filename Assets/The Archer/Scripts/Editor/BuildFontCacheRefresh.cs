using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MrX.EditorTools
{
    internal sealed class BuildFontCacheRefresh : IPreprocessBuildWithReport
    {
        // TMP_PreBuildProcessor clears dynamic atlases at order 0. Loaded menu
        // fonts can still cache arrows and minus signs from a removed page.
        public int callbackOrder => 1;

        public void OnPreprocessBuild(BuildReport report)
        {
            foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font && AssetDatabase.Contains(font) && HasMissingFallbackPage(font))
                    font.ReadFontAssetDefinition();
            }
        }

        private static bool HasMissingFallbackPage(TMP_FontAsset font)
        {
            foreach (var character in font.characterLookupTable.Values)
            {
                if (character?.glyph == null || !(character.textAsset is TMP_FontAsset fallback) ||
                    !fallback || fallback == font) continue;

                if (character.glyph.atlasIndex >= fallback.atlasTextures.Length) return true;
            }

            return false;
        }
    }
}
