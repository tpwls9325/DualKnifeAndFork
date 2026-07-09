using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MonsterSpawnPoolData))]
public class MonsterSpawnPoolDataEditor : Editor
{
    private SerializedProperty _monsterGroups;

    private GUIStyle _boxStyle;
    private GUIStyle _headerStyle;

    private void OnEnable()
    {
        _monsterGroups = serializedObject.FindProperty("monsterGroups");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        InitStyles();

        DrawMonsterGroups();

        serializedObject.ApplyModifiedProperties();
    }

    private void InitStyles()
    {
        if (_boxStyle == null)
        {
            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.padding = new RectOffset(10, 10, 8, 8);
            _boxStyle.margin = new RectOffset(0, 0, 6, 6);
        }

        if (_headerStyle == null)
        {
            _headerStyle = new GUIStyle(EditorStyles.boldLabel);
            _headerStyle.fontSize = 13;
        }
    }

    private void DrawMonsterGroups()
    {
        EditorGUILayout.BeginVertical(_boxStyle);

        if (_monsterGroups == null)
        {
            EditorGUILayout.HelpBox("monsterGroups 필드를 찾을 수 없습니다.", MessageType.Error);
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField("몬스터 그룹 목록", _headerStyle);
        GUILayout.Label($"총 {_monsterGroups.arraySize}개", GUILayout.Width(60));

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("그룹 추가", GUILayout.Height(24)))
        {
            AddMonsterGroup();
        }

        if (GUILayout.Button("전체 펼치기", GUILayout.Height(24)))
        {
            SetAllGroupsExpanded(true);
        }

        if (GUILayout.Button("전체 접기", GUILayout.Height(24)))
        {
            SetAllGroupsExpanded(false);
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);

        if (_monsterGroups.arraySize == 0)
        {
            EditorGUILayout.HelpBox("몬스터 그룹이 없습니다. 최소 하나 이상의 그룹을 만들어야 몬스터를 스폰할 수 있습니다.", MessageType.Warning);
        }

        for (int i = 0; i < _monsterGroups.arraySize; i++)
        {
            SerializedProperty groupProperty = _monsterGroups.GetArrayElementAtIndex(i);
            DrawMonsterGroup(groupProperty, i);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawMonsterGroup(SerializedProperty groupProperty, int groupIndex)
    {
        if (groupProperty == null)
            return;

        MonsterSpawnPoolData poolData = (MonsterSpawnPoolData)target;

        SerializedProperty groupMonsterPoolProperty = groupProperty.FindPropertyRelative("monsterPool");

        int monsterCount = groupMonsterPoolProperty != null ? groupMonsterPoolProperty.arraySize : 0;
        string groupName = poolData.GetGroupName(groupIndex);

        EditorGUILayout.BeginVertical(_boxStyle);

        groupProperty.isExpanded = EditorGUILayout.Foldout(
            groupProperty.isExpanded,
            $"{groupName} | 몬스터 {monsterCount}개",
            true
        );

        EditorGUILayout.BeginHorizontal();

        GUILayout.FlexibleSpace();

        GUI.enabled = groupIndex > 0;
        if (GUILayout.Button("▲", GUILayout.Width(32)))
        {
            _monsterGroups.MoveArrayElement(groupIndex, groupIndex - 1);
        }

        GUI.enabled = groupIndex < _monsterGroups.arraySize - 1;
        if (GUILayout.Button("▼", GUILayout.Width(32)))
        {
            _monsterGroups.MoveArrayElement(groupIndex, groupIndex + 1);
        }

        GUI.enabled = true;

        if (GUILayout.Button("삭제", GUILayout.Width(56)))
        {
            _monsterGroups.DeleteArrayElementAtIndex(groupIndex);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.EndHorizontal();

        if (groupProperty.isExpanded)
        {
            EditorGUILayout.Space(4);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("몬스터 추가", GUILayout.Height(22)))
            {
                AddMonsterData(groupMonsterPoolProperty);
            }

            if (GUILayout.Button("전체 펼치기", GUILayout.Height(22)))
            {
                SetAllMonsterDataExpanded(groupMonsterPoolProperty, true);
            }

            if (GUILayout.Button("전체 접기", GUILayout.Height(22)))
            {
                SetAllMonsterDataExpanded(groupMonsterPoolProperty, false);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4);

            if (groupMonsterPoolProperty == null)
            {
                EditorGUILayout.HelpBox("그룹 몬스터 풀 필드를 찾을 수 없습니다.", MessageType.Error);
            }
            else
            {
                if (groupMonsterPoolProperty.arraySize == 0)
                {
                    EditorGUILayout.HelpBox("이 그룹의 몬스터 풀이 비어 있습니다. 비어 있으면 이 그룹에서는 몬스터를 뽑을 수 없습니다.", MessageType.Warning);
                }

                for (int i = 0; i < groupMonsterPoolProperty.arraySize; i++)
                {
                    SerializedProperty monsterDataProperty = groupMonsterPoolProperty.GetArrayElementAtIndex(i);
                    DrawMonsterData(groupMonsterPoolProperty, monsterDataProperty, i);
                }
            }
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawMonsterData(SerializedProperty poolProperty, SerializedProperty monsterDataProperty, int monsterIndex)
    {
        if (poolProperty == null || monsterDataProperty == null)
            return;

        SerializedProperty monsterPrefabProperty = monsterDataProperty.FindPropertyRelative("monsterPrefab");
        SerializedProperty costProperty = monsterDataProperty.FindPropertyRelative("cost");

        string prefabName = GetObjectName(monsterPrefabProperty);
        int cost = costProperty != null ? costProperty.intValue : 0;

        EditorGUILayout.BeginVertical(_boxStyle);

        monsterDataProperty.isExpanded = EditorGUILayout.Foldout(
            monsterDataProperty.isExpanded,
            $"Monster {monsterIndex} | {prefabName} | Cost {cost}",
            true
        );

        EditorGUILayout.BeginHorizontal();

        GUILayout.FlexibleSpace();

        GUI.enabled = monsterIndex > 0;
        if (GUILayout.Button("▲", GUILayout.Width(32)))
        {
            poolProperty.MoveArrayElement(monsterIndex, monsterIndex - 1);
        }

        GUI.enabled = monsterIndex < poolProperty.arraySize - 1;
        if (GUILayout.Button("▼", GUILayout.Width(32)))
        {
            poolProperty.MoveArrayElement(monsterIndex, monsterIndex + 1);
        }

        GUI.enabled = true;

        if (GUILayout.Button("삭제", GUILayout.Width(56)))
        {
            poolProperty.DeleteArrayElementAtIndex(monsterIndex);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.EndHorizontal();

        if (monsterDataProperty.isExpanded)
        {
            EditorGUILayout.Space(4);

            EditorGUILayout.PropertyField(monsterPrefabProperty, new GUIContent("몬스터 프리팹"));
            EditorGUILayout.PropertyField(costProperty, new GUIContent("코스트"));

            if (monsterPrefabProperty == null || monsterPrefabProperty.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox("몬스터 프리팹이 비어 있습니다.", MessageType.Warning);
            }

            if (costProperty != null && costProperty.intValue <= 0)
            {
                EditorGUILayout.HelpBox("코스트가 0 이하입니다. 보통 1 이상을 사용하세요.", MessageType.Warning);
            }
        }

        EditorGUILayout.EndVertical();
    }

    private void AddMonsterGroup()
    {
        int newIndex = _monsterGroups.arraySize;
        _monsterGroups.InsertArrayElementAtIndex(newIndex);

        SerializedProperty newGroup = _monsterGroups.GetArrayElementAtIndex(newIndex);
        SerializedProperty groupMonsterPoolProperty = newGroup.FindPropertyRelative("monsterPool");

        if (groupMonsterPoolProperty != null)
            groupMonsterPoolProperty.arraySize = 0;

        newGroup.isExpanded = true;
    }

    private void AddMonsterData(SerializedProperty poolProperty)
    {
        if (poolProperty == null)
            return;

        int newIndex = poolProperty.arraySize;
        poolProperty.InsertArrayElementAtIndex(newIndex);

        SerializedProperty newMonsterData = poolProperty.GetArrayElementAtIndex(newIndex);

        SerializedProperty monsterPrefabProperty = newMonsterData.FindPropertyRelative("monsterPrefab");
        SerializedProperty costProperty = newMonsterData.FindPropertyRelative("cost");

        if (monsterPrefabProperty != null)
            monsterPrefabProperty.objectReferenceValue = null;

        if (costProperty != null)
            costProperty.intValue = 1;

        newMonsterData.isExpanded = true;
    }

    private void SetAllGroupsExpanded(bool expanded)
    {
        if (_monsterGroups == null)
            return;

        for (int i = 0; i < _monsterGroups.arraySize; i++)
        {
            SerializedProperty groupProperty = _monsterGroups.GetArrayElementAtIndex(i);
            groupProperty.isExpanded = expanded;

            SerializedProperty groupMonsterPoolProperty = groupProperty.FindPropertyRelative("monsterPool");

            if (groupMonsterPoolProperty != null)
            {
                SetAllMonsterDataExpanded(groupMonsterPoolProperty, expanded);
            }
        }
    }

    private void SetAllMonsterDataExpanded(SerializedProperty poolProperty, bool expanded)
    {
        if (poolProperty == null)
            return;

        for (int i = 0; i < poolProperty.arraySize; i++)
        {
            SerializedProperty monsterDataProperty = poolProperty.GetArrayElementAtIndex(i);
            monsterDataProperty.isExpanded = expanded;
        }
    }

    private string GetObjectName(SerializedProperty objectProperty)
    {
        if (objectProperty == null)
            return "None";

        if (objectProperty.objectReferenceValue == null)
            return "None";

        return objectProperty.objectReferenceValue.name;
    }
}
