using UnityEditor;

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

        // Audio & VFX
        EditorGUILayout.PropertyField(serializedObject.FindProperty("castSfx"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("hitSfx"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("hitVfxPrefab"));

        // Dice Requirements
        var diceReqProp = serializedObject.FindProperty("diceRequirement");
        EditorGUILayout.PropertyField(diceReqProp);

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

        // Multi-Effect Steps
        EditorGUILayout.PropertyField(serializedObject.FindProperty("steps"), true);

        // Tooltip Template
        EditorGUILayout.PropertyField(serializedObject.FindProperty("tooltipDescription"));

        serializedObject.ApplyModifiedProperties();
    }
}