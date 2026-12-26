using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EnemyDefinition))]
public class EnemyDefinitionEditor : Editor
{
    private SerializedProperty enemyNameProp;
    private SerializedProperty maxHPProp;
    private SerializedProperty portraitProp;
    private SerializedProperty deathSfxProp;
    private SerializedProperty rotationProp;
    private SerializedProperty conditionalRulesProp;
    private SerializedProperty reactivePassivesProp;

    private void OnEnable()
    {
        enemyNameProp = serializedObject.FindProperty("enemyName");
        maxHPProp = serializedObject.FindProperty("maxHP");
        portraitProp = serializedObject.FindProperty("portrait");
        deathSfxProp = serializedObject.FindProperty("deathSfx");
        rotationProp = serializedObject.FindProperty("rotation");
        conditionalRulesProp = serializedObject.FindProperty("conditionalRules");
        reactivePassivesProp = serializedObject.FindProperty("reactivePassives");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Identity
        EditorGUILayout.PropertyField(enemyNameProp);
        EditorGUILayout.PropertyField(maxHPProp);
        EditorGUILayout.PropertyField(portraitProp);
        EditorGUILayout.PropertyField(deathSfxProp);

        EditorGUILayout.Space();

        // Default Action Sequence
        EditorGUILayout.PropertyField(rotationProp, true);

        EditorGUILayout.Space();

        // AI Overrides
        EditorGUILayout.LabelField("AI Overrides", EditorStyles.boldLabel);
        DrawConditionalRulesList();

        EditorGUILayout.Space();

        // Passive Abilities
        EditorGUILayout.LabelField("Passive Abilities", EditorStyles.boldLabel);
        DrawPassiveAbilitiesList();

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

    private void DrawPassiveAbilitiesList()
    {
        EditorGUILayout.BeginHorizontal();
        reactivePassivesProp.isExpanded = EditorGUILayout.Foldout(
            reactivePassivesProp.isExpanded,
            "Passives",
            true
        );
        int newSize = EditorGUILayout.IntField(reactivePassivesProp.arraySize, GUILayout.Width(48f));
        if (newSize >= 0 && newSize != reactivePassivesProp.arraySize)
        {
            reactivePassivesProp.arraySize = newSize;
        }
        EditorGUILayout.EndHorizontal();

        if (!reactivePassivesProp.isExpanded)
            return;

        EditorGUI.indentLevel++;
        for (int i = 0; i < reactivePassivesProp.arraySize; i++)
        {
            SerializedProperty item = reactivePassivesProp.GetArrayElementAtIndex(i);
            SerializedProperty nameProp = item.FindPropertyRelative("passiveName");
            SerializedProperty triggerTypeProp = item.FindPropertyRelative("triggerType");
            SerializedProperty thresholdProp = item.FindPropertyRelative("hpThresholdPercent");
            SerializedProperty maxUsesProp = item.FindPropertyRelative("maxUses");
            SerializedProperty abilityProp = item.FindPropertyRelative("abilityToTrigger");

            string label = (nameProp != null && !string.IsNullOrEmpty(nameProp.stringValue))
                ? nameProp.stringValue
                : $"Passive {i + 1}";

            item.isExpanded = EditorGUILayout.Foldout(item.isExpanded, label, true);
            if (item.isExpanded)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(nameProp);
                EditorGUILayout.PropertyField(triggerTypeProp);

                if (triggerTypeProp != null && (PassiveTriggerType)triggerTypeProp.enumValueIndex == PassiveTriggerType.BelowHpPercent)
                {
                    EditorGUILayout.PropertyField(thresholdProp);
                }

                EditorGUILayout.PropertyField(maxUsesProp);
                EditorGUILayout.PropertyField(abilityProp);
                EditorGUI.indentLevel--;
            }
        }

        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("+", GUILayout.Width(24f)))
        {
            reactivePassivesProp.arraySize++;
        }
        EditorGUI.BeginDisabledGroup(reactivePassivesProp.arraySize == 0);
        if (GUILayout.Button("-", GUILayout.Width(24f)))
        {
            reactivePassivesProp.arraySize--;
        }
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndHorizontal();
        EditorGUI.indentLevel--;
    }
}