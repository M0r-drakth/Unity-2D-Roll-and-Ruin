using UnityEditor;

[CustomEditor(typeof(AbilityDefinition))]
public class AbilityDefinitionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Identity
        EditorGUILayout.PropertyField(serializedObject.FindProperty("id"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("displayName"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("isCoreAction"));
        var singleUseProp = serializedObject.FindProperty("isSingleUse");
        EditorGUILayout.PropertyField(singleUseProp);

        // Visuals
        EditorGUILayout.PropertyField(serializedObject.FindProperty("displayColor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("icon"));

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

        // Effect & Scaling
        var effectProp = serializedObject.FindProperty("effectType");
        EditorGUILayout.PropertyField(effectProp);

        if ((AbilityEffectType)effectProp.enumValueIndex == AbilityEffectType.Damage)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("damageType"));
        }

        EditorGUILayout.PropertyField(serializedObject.FindProperty("scalesWithDie"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("flatPower"));

        if (singleUseProp.boolValue)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("powerByDie"), true);
        }
        else
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maxDiceCount"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("multiDiceCalculation"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("comboBonuses"), true);
        }

        // Status Applications
        EditorGUILayout.PropertyField(serializedObject.FindProperty("statusApplications"), true);

        // Tooltip Template
        EditorGUILayout.PropertyField(serializedObject.FindProperty("tooltipDescription"));

        serializedObject.ApplyModifiedProperties();
    }
}