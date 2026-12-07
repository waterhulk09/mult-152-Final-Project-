#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Quest))]
public class QuestEditor : Editor
{
    private SerializedProperty infoProp;
    private SerializedProperty rewardProp;
    private SerializedProperty goalsProp;
    private SerializedProperty onCompletedProp;

    private Type[] goalTypes;
    private string[] goalTypeNames;
    private int selectedGoalIndex;

    private void OnEnable()
    {
        infoProp = serializedObject.FindProperty(nameof(Quest.information));
        rewardProp = serializedObject.FindProperty(nameof(Quest.reward));
        goalsProp = serializedObject.FindProperty(nameof(Quest.goals));
        onCompletedProp = serializedObject.FindProperty(nameof(Quest.onQuestCompleted));

        goalTypes = TypeCache.GetTypesDerivedFrom<Quest.Goal>()
            .Where(t => !t.IsAbstract && !t.IsGenericType)
            .ToArray();

        goalTypeNames = goalTypes.Select(t => t.Name).ToArray();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(infoProp, true);
        EditorGUILayout.PropertyField(rewardProp, true);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Goals", EditorStyles.boldLabel);

        if (goalTypeNames != null && goalTypeNames.Length > 0)
        {
            EditorGUILayout.BeginHorizontal();
            selectedGoalIndex = EditorGUILayout.Popup("New Goal Type", selectedGoalIndex, goalTypeNames);

            if (GUILayout.Button("Add Goal", GUILayout.Width(90)))
            {
                Type chosenType = goalTypes[selectedGoalIndex];
                object newGoal = Activator.CreateInstance(chosenType);
                int newIndex = goalsProp.arraySize;
                goalsProp.InsertArrayElementAtIndex(newIndex);
                goalsProp.GetArrayElementAtIndex(newIndex).managedReferenceValue = newGoal;
            }
            EditorGUILayout.EndHorizontal();
        }

        int indexToRemove = -1;
        for (int i = 0; i < goalsProp.arraySize; i++)
        {
            SerializedProperty element = goalsProp.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();
            string label = element.managedReferenceValue != null
                ? element.managedReferenceValue.GetType().Name
                : $"Goal {i}";
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

            if (GUILayout.Button("Remove", GUILayout.Width(70)))
            {
                indexToRemove = i;
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.PropertyField(element, true);
            EditorGUILayout.EndVertical();
        }

        if (indexToRemove >= 0)
        {
            goalsProp.DeleteArrayElementAtIndex(indexToRemove);
        }

        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(onCompletedProp, true);

        serializedObject.ApplyModifiedProperties();
    }
}
#endif