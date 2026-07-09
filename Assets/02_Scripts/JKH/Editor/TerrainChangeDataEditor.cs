using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TerrainChangeData))]
public class TerrainChangeDataEditor : Editor
{
    private SerializedProperty _spawnPointUseCount;
    private SerializedProperty _actions;

    private GUIStyle _boxStyle;
    private GUIStyle _headerStyle;

    private void OnEnable()
    {
        _spawnPointUseCount = serializedObject.FindProperty("spawnPointUseCount");
        _actions = serializedObject.FindProperty("actions");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        InitStyles();
        DrawSpawnPointUseCount();
        DrawActionList();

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

    private void DrawSpawnPointUseCount()
    {
        EditorGUILayout.BeginVertical(_boxStyle);

        EditorGUILayout.LabelField("스폰 포인트 사용 설정", _headerStyle);
        EditorGUILayout.Space(3);

        if (_spawnPointUseCount == null)
        {
            EditorGUILayout.HelpBox("spawnPointUseCount 필드를 찾을 수 없습니다.", MessageType.Error);
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.PropertyField(_spawnPointUseCount, new GUIContent("사용 스폰 포인트 수"));

        if (_spawnPointUseCount.intValue < 0)
            _spawnPointUseCount.intValue = 0;

        if (_spawnPointUseCount.intValue == 0)
        {
            EditorGUILayout.HelpBox("0이면 현재 스테이지의 모든 스폰 포인트를 사용합니다.", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox($"현재 패턴에서는 스폰 포인트 목록의 앞에서부터 {_spawnPointUseCount.intValue}개만 사용합니다.", MessageType.Info);
        }

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(4);
    }

    private void DrawActionList()
    {
        EditorGUILayout.BeginVertical(_boxStyle);

        if (_actions == null)
        {
            EditorGUILayout.HelpBox("actions 필드를 찾을 수 없습니다.", MessageType.Error);
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("지형 변화 액션 목록", _headerStyle);
        GUILayout.Label($"총 {_actions.arraySize}개", GUILayout.Width(60));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("액션 추가", GUILayout.Height(24)))
        {
            AddAction();
        }

        if (GUILayout.Button("전체 펼치기", GUILayout.Height(24)))
        {
            SetAllActionsExpanded(true);
        }

        if (GUILayout.Button("전체 접기", GUILayout.Height(24)))
        {
            SetAllActionsExpanded(false);
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);

        if (_actions.arraySize == 0)
        {
            EditorGUILayout.HelpBox("액션이 없습니다. 이 데이터를 사용하는 패턴은 지형 변화를 실행하지 않습니다.", MessageType.Info);
        }

        for (int i = 0; i < _actions.arraySize; i++)
        {
            SerializedProperty actionProperty = _actions.GetArrayElementAtIndex(i);
            DrawAction(actionProperty, i);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawAction(SerializedProperty actionProperty, int actionIndex)
    {
        if (actionProperty == null)
            return;

        SerializedProperty changeActiveProperty = actionProperty.FindPropertyRelative("changeActive");
        SerializedProperty colliderOffsetProperty = actionProperty.FindPropertyRelative("colliderOffset");
        SerializedProperty moveDurationProperty = actionProperty.FindPropertyRelative("moveDuration");

        string targetObjectName = GetBoundTargetObjectName(actionIndex);

        EditorGUILayout.BeginVertical(_boxStyle);

        actionProperty.isExpanded = EditorGUILayout.Foldout(
            actionProperty.isExpanded,
            $"Action {actionIndex + 1} | {targetObjectName}",
            true
        );

        EditorGUILayout.BeginHorizontal();

        GUILayout.FlexibleSpace();

        GUI.enabled = actionIndex > 0;
        if (GUILayout.Button("▲", GUILayout.Width(32)))
        {
            _actions.MoveArrayElement(actionIndex, actionIndex - 1);
        }

        GUI.enabled = actionIndex < _actions.arraySize - 1;
        if (GUILayout.Button("▼", GUILayout.Width(32)))
        {
            _actions.MoveArrayElement(actionIndex, actionIndex + 1);
        }

        GUI.enabled = true;

        if (GUILayout.Button("삭제", GUILayout.Width(56)))
        {
            _actions.DeleteArrayElementAtIndex(actionIndex);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.EndHorizontal();

        if (actionProperty.isExpanded)
        {
            EditorGUILayout.Space(4);

            DrawPropertyWithoutLabel(changeActiveProperty);
            DrawPropertyWithoutLabel(colliderOffsetProperty);
            DrawPropertyWithoutLabel(moveDurationProperty);

            if (moveDurationProperty != null && moveDurationProperty.floatValue < 0f)
            {
                EditorGUILayout.HelpBox("이동 시간은 0 이상이어야 합니다.", MessageType.Warning);
            }
        }

        EditorGUILayout.EndVertical();
    }

    private string GetBoundTargetObjectName(int actionIndex)
    {
        TerrainChangeData currentTerrainChangeData = target as TerrainChangeData;

        if (currentTerrainChangeData == null)
            return "대상 없음";

        WaveTerrainGimmickController[] controllers = Resources.FindObjectsOfTypeAll<WaveTerrainGimmickController>();

        for (int i = 0; i < controllers.Length; i++)
        {
            WaveTerrainGimmickController controller = controllers[i];

            if (controller == null)
                continue;

            if (!IsSceneObject(controller.gameObject))
                continue;

            string targetObjectName = TryGetTargetObjectNameFromController(
                controller,
                currentTerrainChangeData,
                actionIndex
            );

            if (!string.IsNullOrEmpty(targetObjectName))
                return targetObjectName;
        }

        return "대상 없음";
    }

    private string TryGetTargetObjectNameFromController(
        WaveTerrainGimmickController controller,
        TerrainChangeData currentTerrainChangeData,
        int actionIndex
    )
    {
        if (controller == null)
            return string.Empty;

        SerializedObject controllerSerializedObject = new SerializedObject(controller);
        SerializedProperty patternsProperty = controllerSerializedObject.FindProperty("patterns");

        if (patternsProperty == null)
            return string.Empty;

        for (int patternIndex = 0; patternIndex < patternsProperty.arraySize; patternIndex++)
        {
            SerializedProperty patternProperty = patternsProperty.GetArrayElementAtIndex(patternIndex);

            if (patternProperty == null)
                continue;

            SerializedProperty terrainChangeDataProperty = patternProperty.FindPropertyRelative("terrainChangeData");

            if (terrainChangeDataProperty == null)
                continue;

            if (terrainChangeDataProperty.objectReferenceValue != currentTerrainChangeData)
                continue;

            SerializedProperty actionsProperty = patternProperty.FindPropertyRelative("actions");

            if (actionsProperty == null)
                continue;

            if (actionIndex < 0 || actionIndex >= actionsProperty.arraySize)
                continue;

            SerializedProperty actionProperty = actionsProperty.GetArrayElementAtIndex(actionIndex);

            if (actionProperty == null)
                continue;

            SerializedProperty targetObjectProperty = actionProperty.FindPropertyRelative("targetObject");

            if (targetObjectProperty == null)
                continue;

            if (targetObjectProperty.objectReferenceValue == null)
                continue;

            return targetObjectProperty.objectReferenceValue.name;
        }

        return string.Empty;
    }

    private bool IsSceneObject(GameObject gameObject)
    {
        if (gameObject == null)
            return false;

        if (!gameObject.scene.IsValid())
            return false;

        if (!gameObject.scene.isLoaded)
            return false;

        return true;
    }

    private void DrawPropertyWithoutLabel(SerializedProperty property)
    {
        if (property == null)
            return;

        float previousLabelWidth = EditorGUIUtility.labelWidth;
        EditorGUIUtility.labelWidth = 0f;

        EditorGUILayout.PropertyField(property, GUIContent.none);

        EditorGUIUtility.labelWidth = previousLabelWidth;
    }

    private void AddAction()
    {
        int newIndex = _actions.arraySize;
        _actions.InsertArrayElementAtIndex(newIndex);

        SerializedProperty newAction = _actions.GetArrayElementAtIndex(newIndex);

        SerializedProperty changeActiveProperty = newAction.FindPropertyRelative("changeActive");
        SerializedProperty colliderOffsetProperty = newAction.FindPropertyRelative("colliderOffset");
        SerializedProperty moveDurationProperty = newAction.FindPropertyRelative("moveDuration");

        if (changeActiveProperty != null)
            changeActiveProperty.boolValue = true;

        if (colliderOffsetProperty != null)
            colliderOffsetProperty.boolValue = false;

        if (moveDurationProperty != null)
            moveDurationProperty.floatValue = 1f;

        newAction.isExpanded = true;
    }

    private void SetAllActionsExpanded(bool expanded)
    {
        if (_actions == null)
            return;

        for (int i = 0; i < _actions.arraySize; i++)
        {
            SerializedProperty actionProperty = _actions.GetArrayElementAtIndex(i);
            actionProperty.isExpanded = expanded;
        }
    }
}
