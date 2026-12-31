using MrX.Armory;
using MrX.EditorTools;
using UnityEditor;
using UnityEngine;

namespace MrX
{
    [CustomEditor(typeof(HeroData), true)]
    public class HeroDataEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var hero = (HeroData)target;
            ProgressionCostInspector.DrawHero(hero);
            if (BilingualFields.DrawAll(serializedObject)) Repaint();

            if (hero.Prefab == null) return;

            GUILayout.Space(10f);

            if (GUILayout.Button("Clone Hero", GUILayout.Width(100)))
            {
                CloneHeroWindow.Show(hero);
            }
        }

    }
}
