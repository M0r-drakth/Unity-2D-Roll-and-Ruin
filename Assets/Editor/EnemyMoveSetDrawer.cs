using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(EnemyMoveSet))]
public class EnemyMoveSetDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        if (!property.isExpanded)
            return line;

        SerializedProperty actionsProp = property.FindPropertyRelative("actions");
        float height = line; // Sequence foldout + count field

        for (int i = 0; i < actionsProp.arraySize; i++)
        {
            height += spacing + line;
        }

        // Small row for + / - buttons
        height += spacing + line;
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        // Turn "Element 0" into "Sequence 1"
        string customTitle = label.text;
        Match match = Regex.Match(label.text, @"Element (\d+)");
        if (match.Success && int.TryParse(match.Groups[1].Value, out int index))
        {
            customTitle = $"Sequence {index + 1}";
        }

        SerializedProperty actionsProp = property.FindPropertyRelative("actions");

        // Header row: foldout on left, array size on right
        Rect headerRect = new Rect(position.x, position.y, position.width - 52f, line);
        Rect sizeRect = new Rect(position.x + position.width - 48f, position.y, 48f, line);

        property.isExpanded = EditorGUI.Foldout(headerRect, property.isExpanded, customTitle, true);
        int newSize = EditorGUI.IntField(sizeRect, actionsProp.arraySize);
        if (newSize >= 0 && newSize != actionsProp.arraySize)
        {
            actionsProp.arraySize = newSize;
        }

        if (!property.isExpanded)
            return;

        EditorGUI.indentLevel++;
        float y = position.y + line + spacing;

        for (int i = 0; i < actionsProp.arraySize; i++)
        {
            SerializedProperty item = actionsProp.GetArrayElementAtIndex(i);
            Rect itemRect = new Rect(position.x, y, position.width, line);
            EditorGUI.PropertyField(itemRect, item, new GUIContent($"Action {i + 1}"));
            y += line + spacing;
        }

        // + / - buttons at the bottom right
        Rect plusRect = new Rect(position.x + position.width - 52f, y, 24f, line);
        Rect minusRect = new Rect(position.x + position.width - 24f, y, 24f, line);

        if (GUI.Button(plusRect, "+"))
        {
            actionsProp.arraySize++;
        }

        EditorGUI.BeginDisabledGroup(actionsProp.arraySize == 0);
        if (GUI.Button(minusRect, "-"))
        {
            actionsProp.arraySize--;
        }
        EditorGUI.EndDisabledGroup();

        EditorGUI.indentLevel--;
    }
}