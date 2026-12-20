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
    private SerializedProperty startsLockedProp;
    private SerializedProperty parentMainQuestProp;
    private SerializedProperty subQuestsProp;
    private SerializedProperty questsToUnlockProp;
    private SerializedProperty goalsProp;
    private SerializedProperty onCompletedProp;

    private Type[] goalTypes;
    private string[] goalTypeNames;
    private int selectedGoalIndex;

    private void OnEnable()
    {
        infoProp = serializedObject.FindProperty(nameof(Quest.information));
        rewardProp = serializedObject.FindProperty(nameof(Quest.reward));
        startsLockedProp = serializedObject.FindProperty(nameof(Quest.startsLocked));
        parentMainQuestProp = serializedObject.FindProperty(nameof(Quest.parentMainQuest));
        subQuestsProp = serializedObject.FindProperty(nameof(Quest.subQuests));
        questsToUnlockProp = serializedObject.FindProperty(nameof(Quest.questsToUnlock));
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
        EditorGUILayout.LabelField("Quest Chaining & Locks", EditorStyles.boldLabel);
        if (startsLockedProp != null) EditorGUILayout.PropertyField(startsLockedProp, true);
        if (parentMainQuestProp != null) EditorGUILayout.PropertyField(parentMainQuestProp, true);
        if (subQuestsProp != null) EditorGUILayout.PropertyField(subQuestsProp, true);
        if (questsToUnlockProp != null) EditorGUILayout.PropertyField(questsToUnlockProp, true);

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
