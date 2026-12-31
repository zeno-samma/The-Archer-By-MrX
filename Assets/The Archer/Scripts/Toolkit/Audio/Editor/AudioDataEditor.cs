using MrX.EditorTools;
using UnityEditor;
using UnityEngine;

namespace MrX.Audio
{
    [CustomEditor(typeof(AudioData))]
    public class AudioDataEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            using var labelColumn = BilingualFields.WideLabels();
            var audioGroupProperty = serializedObject.FindProperty("audioGroup");
            BilingualFields.Field(audioGroupProperty);

            var audioDataTypeProperty = serializedObject.FindProperty("audioDataType");
            BilingualFields.Field(audioDataTypeProperty);
            var audioDataType = (AudioDataType)audioDataTypeProperty.intValue;

            var cooldownProperty = serializedObject.FindProperty("cooldown");
            BilingualFields.Field(cooldownProperty);

            EditorGUILayout.Space(5);

            var isPitchCurveActiveProperty = serializedObject.FindProperty("isPitchCurveActive");

            isPitchCurveActiveProperty.boolValue = EditorGUILayout.Toggle(BilingualFields.Label(isPitchCurveActiveProperty), isPitchCurveActiveProperty.boolValue);
            if (isPitchCurveActiveProperty.boolValue)
            {
                var pitchResetCooldownProperty = serializedObject.FindProperty("pitchResetCooldown");
                BilingualFields.Field(pitchResetCooldownProperty);

                var pitchCurveProperty = serializedObject.FindProperty("pitchCurve");
                BilingualFields.Field(pitchCurveProperty);
                //pitchCurveProperty.animationCurveValue = EditorGUILayout.CurveField("Pitch Curve", pitchCurveProperty.animationCurveValue);
            }

            EditorGUILayout.Space(5);

            var vibrateOnPlayProperty = serializedObject.FindProperty("vibrateOnPlay");
            BilingualFields.Field(vibrateOnPlayProperty);

            EditorGUILayout.Space(5);

            var samplesProperty = serializedObject.FindProperty("samples");
            if (samplesProperty.arraySize <= 0) samplesProperty.arraySize = 1;

            if (audioDataType == AudioDataType.Single)
            {
                DrawSingleInspectorGUI(samplesProperty);
            }
            else
            {
                BilingualFields.Field(samplesProperty);
            }

            serializedObject.ApplyModifiedProperties();
        }

        protected virtual void DrawSingleInspectorGUI(SerializedProperty samplesProperty)
        {
            var firstSampleProperty = samplesProperty.GetArrayElementAtIndex(0);

            var clipProperty = firstSampleProperty.FindPropertyRelative("clip");
            var volumeProperty = firstSampleProperty.FindPropertyRelative("volume");
            var pitchProperty = firstSampleProperty.FindPropertyRelative("pitch");

            BilingualFields.Field(clipProperty);
            BilingualFields.Field(volumeProperty);
            BilingualFields.Field(pitchProperty);
        }
    }
}