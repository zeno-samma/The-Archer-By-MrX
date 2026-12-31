using MrX.EditorTools;
using UnityEditor;

namespace MrX.Armory
{
    [CustomEditor(typeof(WeaponAnimationsSet))]
    public class WeaponAnimationsSetEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var typeProperty = serializedObject.FindProperty("weaponAnimationsSetType");
            var speedProperty = serializedObject.FindProperty("movementAnimationSpeed");

            BilingualFields.Field(speedProperty);
            BilingualFields.Field(typeProperty);
            
            if(typeProperty.intValue == (int)WeaponAnimationsSetType.Separate_Animations)
            {
                var animationsProperty = serializedObject.FindProperty("animations");
                BilingualFields.Field(animationsProperty);
            } else
            {
                var attackAnimationLengthProperty = serializedObject.FindProperty("attackAnimationLength");
                BilingualFields.Field(attackAnimationLengthProperty);
                if(attackAnimationLengthProperty.floatValue <= 0) attackAnimationLengthProperty.floatValue = 1;

                var animatorProperty = serializedObject.FindProperty("runtimeAnimatorController");
                BilingualFields.Field(animatorProperty);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}