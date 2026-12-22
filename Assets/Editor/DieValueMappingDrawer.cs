using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(DieValueMapping))]
public class DieValueMappingDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        if (!property.isExpanded)
            return line;

        bool isRange = property.FindPropertyRelative("isRange").boolValue;
        int lines = isRange ? 5 : 4; // foldout + isRange + dieValue + (maxDieValue) + resultValue
        return line * lines + spacing * (lines - 1);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        float line = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        SerializedProperty isRangeProp = property.FindPropertyRelative("isRange");
        SerializedProperty dieValueProp = property.FindPropertyRelative("dieValue");
        SerializedProperty maxDieValueProp = property.FindPropertyRelative("maxDieValue");
        SerializedProperty resultValueProp = property.FindPropertyRelative("resultValue");

        // Dynamic summary in the header, e.g. "Element 0  (1-2 -> 1)"
        string rangeText = isRangeProp.boolValue
            ? $"{dieValueProp.intValue}-{maxDieValueProp.intValue}"
            : $"{dieValueProp.intValue}";
        GUIContent customLabel = new GUIContent($"{label.text}  ({rangeText} -> {resultValueProp.intValue})");

        Rect rect = new Rect(position.x, position.y, position.width, line);
        property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, customLabel, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            float y = rect.yMax + spacing;

            DrawLine(ref y, position, line, spacing, isRangeProp, new GUIContent("Is Range"));

            if (isRangeProp.boolValue)
            {
                DrawLine(ref y, position, line, spacing, dieValueProp, new GUIContent("Min Die Value"));
                DrawLine(ref y, position, line, spacing, maxDieValueProp, new GUIContent("Max Die Value"));
            }
            else
            {
                DrawLine(ref y, position, line, spacing, dieValueProp, new GUIContent("Die Value"));
            }

            DrawLine(ref y, position, line, spacing, resultValueProp, new GUIContent("Result Value"));

            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private void DrawLine(ref float y, Rect position, float line, float spacing, SerializedProperty prop, GUIContent label)
    {
        Rect r = new Rect(position.x, y, position.width, line);
        EditorGUI.PropertyField(r, prop, label);
        y += line + spacing;
    }
}