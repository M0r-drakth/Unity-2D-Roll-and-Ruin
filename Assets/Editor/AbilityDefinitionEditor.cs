using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AbilityDefinition))]
public class AbilityDefinitionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Identity
        EditorGUILayout.PropertyField(serializedObject.FindProperty("displayName"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("isCoreAction"));
        var singleUseProp = serializedObject.FindProperty("isSingleUse");
        EditorGUILayout.PropertyField(singleUseProp);

        // Visuals
        EditorGUILayout.PropertyField(serializedObject.FindProperty("displayColor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("icon"));

        // SFX
        EditorGUILayout.PropertyField(serializedObject.FindProperty("castSfx"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("hitSfx"));

        // VFX
        EditorGUILayout.PropertyField(serializedObject.FindProperty("castVfxPrefab"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("hitVfxPrefab"));

        var projectileProp = serializedObject.FindProperty("projectilePrefab");
        EditorGUILayout.PropertyField(projectileProp);
        if (projectileProp.objectReferenceValue != null)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("projectileSpeed"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("projectileArc"));
        }

        EditorGUILayout.Space(8f);

        // Dice Requirements
        var diceReqProp = serializedObject.FindProperty("diceRequirement");
        EditorGUILayout.PropertyField(diceReqProp, new GUIContent("Dice Requirement"));

        var reqType = (DiceRequirementType)diceReqProp.enumValueIndex;
        if (reqType == DiceRequirementType.Range)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("minDieValue"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maxDieValue"));
        }
        else if (reqType == DiceRequirementType.SpecificValues)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("allowedValues"), true);
        }

        // Multi-Use Scaling
        if (!singleUseProp.boolValue)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maxDiceCount"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("multiDiceCalculation"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("comboBonuses"), true);
        }

        EditorGUILayout.Space(8f);

        // Effects
        EditorGUILayout.PropertyField(serializedObject.FindProperty("effects"), new GUIContent("Effects"), true);

        EditorGUILayout.Space(8f);

        // Description
        EditorGUILayout.PropertyField(serializedObject.FindProperty("tooltipDescription"), new GUIContent("Description"));

        serializedObject.ApplyModifiedProperties();
    }
}