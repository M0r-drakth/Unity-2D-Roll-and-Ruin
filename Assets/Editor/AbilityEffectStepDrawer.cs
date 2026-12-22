using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(AbilityEffectStep))]
public class AbilityEffectStepDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
            return EditorGUIUtility.singleLineHeight;

        float height = EditorGUIUtility.singleLineHeight; // foldout
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        SerializedProperty effectType = property.FindPropertyRelative("effectType");
        bool isDamage = (AbilityEffectType)effectType.enumValueIndex == AbilityEffectType.Damage;

        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("stepLabel"));
        height += spacing + EditorGUI.GetPropertyHeight(effectType);

        if (isDamage)
            height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("damageType"));

        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("applyToSelf"));
        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("scalesWithDie"));
        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("flatPower"));
        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("powerByDie"), true);
        height += spacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("statusApplications"), true);

        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        Rect rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, label, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            float spacing = EditorGUIUtility.standardVerticalSpacing;
            float y = rect.yMax + spacing;

            SerializedProperty effectType = property.FindPropertyRelative("effectType");
            bool isDamage = (AbilityEffectType)effectType.enumValueIndex == AbilityEffectType.Damage;

            DrawProp(ref y, position, property.FindPropertyRelative("stepLabel"), spacing);
            DrawProp(ref y, position, effectType, spacing);

            if (isDamage)
                DrawProp(ref y, position, property.FindPropertyRelative("damageType"), spacing);

            DrawProp(ref y, position, property.FindPropertyRelative("applyToSelf"), spacing);
            DrawProp(ref y, position, property.FindPropertyRelative("scalesWithDie"), spacing);
            DrawProp(ref y, position, property.FindPropertyRelative("flatPower"), spacing);
            DrawProp(ref y, position, property.FindPropertyRelative("powerByDie"), spacing, true);
            DrawProp(ref y, position, property.FindPropertyRelative("statusApplications"), spacing, true);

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