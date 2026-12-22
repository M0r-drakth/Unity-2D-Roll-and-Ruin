using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EnemyDefinition))]
public class EnemyDefinitionEditor : Editor
{
    private SerializedProperty enemyNameProp;
    private SerializedProperty maxHPProp;
    private SerializedProperty portraitProp;
    private SerializedProperty rotationProp;
    private SerializedProperty conditionalRulesProp;

    private void OnEnable()
    {
        enemyNameProp = serializedObject.FindProperty("enemyName");
        maxHPProp = serializedObject.FindProperty("maxHP");
        portraitProp = serializedObject.FindProperty("portrait");
        rotationProp = serializedObject.FindProperty("rotation");
        conditionalRulesProp = serializedObject.FindProperty("conditionalRules");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Identity (header comes from [Header("Identity")] in EnemyDefinition)
        EditorGUILayout.PropertyField(enemyNameProp);
        EditorGUILayout.PropertyField(maxHPProp);
        EditorGUILayout.PropertyField(portraitProp);

        EditorGUILayout.Space();

        // Default Action Sequence (header comes from [Header("Default Action Sequence")] in EnemyDefinition)
        EditorGUILayout.PropertyField(rotationProp, true);

        EditorGUILayout.Space();

        // AI Overrides
        EditorGUILayout.LabelField("AI Overrides", EditorStyles.boldLabel);
        DrawConditionalRulesList();

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawConditionalRulesList()
    {
        EditorGUILayout.BeginHorizontal();
        conditionalRulesProp.isExpanded = EditorGUILayout.Foldout(
            conditionalRulesProp.isExpanded,
            "Conditional Rules",
            true
        );
        int newSize = EditorGUILayout.IntField(conditionalRulesProp.arraySize, GUILayout.Width(48f));
        if (newSize >= 0 && newSize != conditionalRulesProp.arraySize)
        {
            conditionalRulesProp.arraySize = newSize;
        }
        EditorGUILayout.EndHorizontal();

        if (!conditionalRulesProp.isExpanded)
            return;

        EditorGUI.indentLevel++;
        for (int i = 0; i < conditionalRulesProp.arraySize; i++)
        {
            SerializedProperty item = conditionalRulesProp.GetArrayElementAtIndex(i);
            EditorGUILayout.PropertyField(item, new GUIContent($"Rule {i + 1}"));
        }

        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("+", GUILayout.Width(24f)))
        {
            conditionalRulesProp.arraySize++;
        }
        EditorGUI.BeginDisabledGroup(conditionalRulesProp.arraySize == 0);
        if (GUILayout.Button("-", GUILayout.Width(24f)))
        {
            conditionalRulesProp.arraySize--;
        }
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndHorizontal();
        EditorGUI.indentLevel--;
    }
}