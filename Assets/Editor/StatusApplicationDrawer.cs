using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(StatusApplication))]
public class StatusApplicationDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        if (!property.isExpanded)
            return line;

        float height = line; // foldout
        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("status"));
        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("stacks"));
        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("stackByDie"), true);
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        // Turn "Element 0" into "Status 1"
        string customTitle = label.text;
        Match match = Regex.Match(label.text, @"Element (\d+)");
        if (match.Success && int.TryParse(match.Groups[1].Value, out int index))
        {
            customTitle = $"Status {index + 1}";
        }

        float line = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        Rect rect = new Rect(position.x, position.y, position.width, line);
        property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, customTitle, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            float y = rect.yMax + spacing;

            DrawProp(ref y, position, property.FindPropertyRelative("status"), spacing);
            DrawProp(ref y, position, property.FindPropertyRelative("stacks"), spacing);
            DrawProp(ref y, position, property.FindPropertyRelative("stackByDie"), spacing, true);

            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private void DrawProp(ref float y, Rect position, SerializedProperty prop, float spacing, bool includeChildren = false)
    {
        float h = EditorGUI.GetPropertyHeight(prop, includeChildren);
        Rect r = new Rect(position.x, y, position.width, h);
        EditorGUI.PropertyField(r, prop, includeChildren);
        y += h + spacing;
    }
}