using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(EnemyActionEntry))]
public class EnemyActionEntryDrawer : PropertyDrawer
{
    private const float VerticalSpacing = 2f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        float height = EditorGUIUtility.singleLineHeight + VerticalSpacing; // Foldout header
        SerializedProperty sourceTypeProp = property.FindPropertyRelative("sourceType");
        height += EditorGUI.GetPropertyHeight(sourceTypeProp) + VerticalSpacing;

        EnemyActionSourceType sourceType = (EnemyActionSourceType)sourceTypeProp.enumValueIndex;

        if (sourceType == EnemyActionSourceType.FromAbility)
        {
            height += GetPropHeight(property, "ability");
            height += GetPropHeight(property, "powerOverride");
            height += GetPropHeight(property, "statusStacksOverride");
        }
        else
        {
            height += GetPropHeight(property, "customName");
            SerializedProperty effectProp = property.FindPropertyRelative("customEffectType");
            height += EditorGUI.GetPropertyHeight(effectProp) + VerticalSpacing;

            if ((AbilityEffectType)effectProp.enumValueIndex == AbilityEffectType.Damage)
            {
                height += GetPropHeight(property, "customDamageType");
            }

            height += GetPropHeight(property, "customPower");
            height += GetPropHeight(property, "customStatuses");
        }

        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        Rect lineRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(lineRect, property.isExpanded, label, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            float y = lineRect.yMax + VerticalSpacing;

            SerializedProperty sourceTypeProp = property.FindPropertyRelative("sourceType");
            y = DrawProp(position, y, sourceTypeProp);

            EnemyActionSourceType sourceType = (EnemyActionSourceType)sourceTypeProp.enumValueIndex;

            if (sourceType == EnemyActionSourceType.FromAbility)
            {
                y = DrawProp(position, y, property.FindPropertyRelative("ability"));
                y = DrawProp(position, y, property.FindPropertyRelative("powerOverride"));
                y = DrawProp(position, y, property.FindPropertyRelative("statusStacksOverride"));
            }
            else
            {
                y = DrawProp(position, y, property.FindPropertyRelative("customName"));
                SerializedProperty effectProp = property.FindPropertyRelative("customEffectType");
                y = DrawProp(position, y, effectProp);

                if ((AbilityEffectType)effectProp.enumValueIndex == AbilityEffectType.Damage)
                {
                    y = DrawProp(position, y, property.FindPropertyRelative("customDamageType"));
                }

                y = DrawProp(position, y, property.FindPropertyRelative("customPower"));
                y = DrawProp(position, y, property.FindPropertyRelative("customStatuses"));
            }

            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private float GetPropHeight(SerializedProperty parent, string name)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        return EditorGUI.GetPropertyHeight(prop, true) + VerticalSpacing;
    }

    private float DrawProp(Rect position, float y, SerializedProperty prop)
    {
        float h = EditorGUI.GetPropertyHeight(prop, true);
        Rect rect = new Rect(position.x, y, position.width, h);
        EditorGUI.PropertyField(rect, prop, true);
        return y + h + VerticalSpacing;
    }
}