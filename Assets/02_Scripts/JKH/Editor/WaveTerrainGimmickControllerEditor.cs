using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WaveTerrainGimmickController))]
public class WaveTerrainGimmickControllerEditor : Editor
{
    private SerializedProperty _terrainPatternKeepWaveCount;
    private SerializedProperty _preShakeDuration;
    private SerializedProperty _preShakeAmount;
    private SerializedProperty _stageSpawnPoolData;
    private SerializedProperty _stageSpawnPoints;
    private SerializedProperty _patterns;

    private GUIStyle _boxStyle;
    private GUIStyle _headerStyle;
    private GUIStyle _subHeaderStyle;

    private void OnEnable()
    {
        _terrainPatternKeepWaveCount = serializedObject.FindProperty("terrainPatternKeepWaveCount");
        _preShakeDuration = serializedObject.FindProperty("preShakeDuration");
        _preShakeAmount = serializedObject.FindProperty("preShakeAmount");
        _stageSpawnPoolData = serializedObject.FindProperty("stageSpawnPoolData");
        _stageSpawnPoints = serializedObject.FindProperty("stageSpawnPoints");
        _patterns = serializedObject.FindProperty("patterns");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        InitStyles();

        AutoCollectStageSpawnPointsFromWaveSpawnManager();
        AutoSyncPatternSpawnGroupIndices();
        AutoSyncPatternActionBindings();

        DrawBasicSettings();
        EditorGUILayout.Space(8);

        DrawStageSpawnSettings();
        EditorGUILayout.Space(8);

        DrawPatternList();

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

        if (_subHeaderStyle == null)
        {
            _subHeaderStyle = new GUIStyle(EditorStyles.boldLabel);
            _subHeaderStyle.fontSize = 11;
        }
    }

    private void DrawBasicSettings()
    {
        EditorGUILayout.BeginVertical(_boxStyle);

        EditorGUILayout.LabelField("기본 설정", _headerStyle);
        EditorGUILayout.Space(4);

        DrawPropertyWithoutLabel(_terrainPatternKeepWaveCount);
        DrawSequentialPatternSummary();

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("지형 변화 전조 흔들림", _subHeaderStyle);

        DrawPropertyWithoutLabel(_preShakeDuration);

        EditorGUILayout.Space(4);

        DrawPropertyWithoutLabel(_preShakeAmount);

        if (_terrainPatternKeepWaveCount != null && _terrainPatternKeepWaveCount.intValue <= 0)
        {
            EditorGUILayout.HelpBox("지형 패턴 유지 웨이브 수가 0 이하이면 의도와 다르게 동작할 수 있습니다. 보통 1 이상을 사용하세요.", MessageType.Warning);
        }

        if (_preShakeDuration != null && _preShakeDuration.floatValue < 0f)
        {
            EditorGUILayout.HelpBox("흔들림 시간은 0 이상이어야 합니다.", MessageType.Warning);
        }

        if (_preShakeAmount != null && _preShakeAmount.floatValue < 0f)
        {
            EditorGUILayout.HelpBox("흔들림 세기는 0 이상이어야 합니다.", MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawSequentialPatternSummary()
    {
        int patternCount = _patterns != null ? _patterns.arraySize : 0;
        int keepWaveCount = _terrainPatternKeepWaveCount != null ? Mathf.Max(1, _terrainPatternKeepWaveCount.intValue) : 1;
        int totalWaveCount = patternCount * keepWaveCount;

        EditorGUILayout.Space(4);
        EditorGUILayout.BeginVertical(GUI.skin.box);

        GUI.enabled = false;
        EditorGUILayout.IntField("지형 패턴 수", patternCount);
        EditorGUILayout.IntField("자동 계산 총 웨이브 수", totalWaveCount);
        GUI.enabled = true;

        EditorGUILayout.HelpBox(
            "패턴은 랜덤이 아니라 목록 순서대로 실행됩니다. 총 웨이브 수는 패턴 수 x 지형 패턴 유지 웨이브 수로 자동 계산됩니다.",
            MessageType.Info
        );

        EditorGUILayout.EndVertical();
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

    private void DrawStageSpawnSettings()
    {
        EditorGUILayout.BeginVertical(_boxStyle);

        EditorGUILayout.LabelField("스테이지 스폰 설정", _headerStyle);
        EditorGUILayout.Space(4);

        DrawStageSpawnPoolDataField();
        EditorGUILayout.Space(8);

        DrawCollectedStageSpawnPointList();

        EditorGUILayout.EndVertical();
    }

    private void DrawStageSpawnPoolDataField()
    {
        if (_stageSpawnPoolData == null)
        {
            EditorGUILayout.HelpBox("stageSpawnPoolData 필드를 찾을 수 없습니다.", MessageType.Error);
            return;
        }

        EditorGUILayout.BeginVertical(GUI.skin.box);

        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.PropertyField(_stageSpawnPoolData, GUIContent.none);

        if (_stageSpawnPoolData.objectReferenceValue != null)
        {
            if (GUILayout.Button("선택", GUILayout.Width(48)))
            {
                Selection.activeObject = _stageSpawnPoolData.objectReferenceValue;
                EditorGUIUtility.PingObject(_stageSpawnPoolData.objectReferenceValue);
            }
        }

        EditorGUILayout.EndHorizontal();

        MonsterSpawnPoolData poolData = _stageSpawnPoolData.objectReferenceValue as MonsterSpawnPoolData;

        if (poolData == null)
        {
            EditorGUILayout.HelpBox("스테이지 공용 MonsterSpawnPoolData가 연결되지 않았습니다.", MessageType.Warning);
        }
        else if (poolData.GroupCount <= 0)
        {
            EditorGUILayout.HelpBox("연결된 SpawnPoolData에 몬스터 그룹이 없습니다.", MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawCollectedStageSpawnPointList()
    {
        if (_stageSpawnPoints == null)
        {
            EditorGUILayout.HelpBox("stageSpawnPoints 필드를 찾을 수 없습니다.", MessageType.Error);
            return;
        }

        EditorGUILayout.BeginVertical(GUI.skin.box);

        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField("자동 수집된 스폰 포인트 목록", _subHeaderStyle);
        GUILayout.Label($"{_stageSpawnPoints.arraySize}개", GUILayout.Width(40));

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        WaveSpawnManager waveSpawnManager = GetWaveSpawnManager();

        if (waveSpawnManager == null)
        {
            EditorGUILayout.HelpBox("부모/상위 오브젝트에서 WaveSpawnManager를 찾지 못했습니다.", MessageType.Warning);
            EditorGUILayout.EndVertical();
            return;
        }

        Transform root = waveSpawnManager.MobSpawnPointsRoot;

        EditorGUILayout.BeginVertical(GUI.skin.box);

        GUI.enabled = false;
        EditorGUILayout.ObjectField("Mob Spawn Points Root", root, typeof(Transform), true);
        GUI.enabled = true;

        EditorGUILayout.EndVertical();

        if (root == null)
        {
            EditorGUILayout.HelpBox("WaveSpawnManager의 Mob Spawn Points Root가 지정되지 않았습니다.", MessageType.Warning);
            EditorGUILayout.EndVertical();
            return;
        }

        if (_stageSpawnPoints.arraySize == 0)
        {
            EditorGUILayout.HelpBox("루트 아래에서 MobSpawnPoint를 찾지 못했습니다.", MessageType.Warning);
        }

        for (int i = 0; i < _stageSpawnPoints.arraySize; i++)
        {
            DrawCollectedStageSpawnPoint(i);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawCollectedStageSpawnPoint(int index)
    {
        SerializedProperty spawnPointProperty = _stageSpawnPoints.GetArrayElementAtIndex(index);

        EditorGUILayout.BeginVertical(_boxStyle);
        EditorGUILayout.BeginHorizontal();

        GUI.enabled = false;
        EditorGUILayout.PropertyField(spawnPointProperty, GUIContent.none);
        GUI.enabled = true;

        EditorGUILayout.EndHorizontal();

        if (spawnPointProperty.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("자동 수집된 스폰 포인트가 비어 있습니다. 루트 구조를 확인하세요.", MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawPatternList()
    {
        EditorGUILayout.BeginVertical(_boxStyle);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("지형 변화 패턴 목록", _headerStyle);

        if (_patterns != null)
        {
            GUILayout.Label($"총 {_patterns.arraySize}개", GUILayout.Width(60));
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("패턴 추가", GUILayout.Height(24)))
        {
            AddPattern();
        }

        if (GUILayout.Button("전체 펼치기", GUILayout.Height(24)))
        {
            SetAllPatternsExpanded(true);
        }

        if (GUILayout.Button("전체 접기", GUILayout.Height(24)))
        {
            SetAllPatternsExpanded(false);
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);

        if (_patterns == null)
        {
            EditorGUILayout.HelpBox("patterns 필드를 찾을 수 없습니다.", MessageType.Error);
            EditorGUILayout.EndVertical();
            return;
        }

        if (_patterns.arraySize == 0)
        {
            EditorGUILayout.HelpBox("지형 변화 패턴이 없습니다. 패턴 추가 버튼으로 새 패턴을 만들어 주세요.", MessageType.Info);
        }

        for (int i = 0; i < _patterns.arraySize; i++)
        {
            SerializedProperty patternProperty = _patterns.GetArrayElementAtIndex(i);
            DrawPattern(patternProperty, i);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawPattern(SerializedProperty patternProperty, int patternIndex)
    {
        if (patternProperty == null)
            return;

        SerializedProperty terrainChangeDataProperty = patternProperty.FindPropertyRelative("terrainChangeData");
        SerializedProperty actionsProperty = patternProperty.FindPropertyRelative("actions");
        SerializedProperty spawnPointGroupIndicesProperty = patternProperty.FindPropertyRelative("spawnPointGroupIndices");

        TerrainChangeData terrainChangeData = terrainChangeDataProperty != null
            ? terrainChangeDataProperty.objectReferenceValue as TerrainChangeData
            : null;

        int actionCount = terrainChangeData != null ? terrainChangeData.ActionCount : 0;
        int spawnPointCount = _stageSpawnPoints != null ? _stageSpawnPoints.arraySize : 0;
        int spawnPointUseCount = terrainChangeData != null ? terrainChangeData.SpawnPointUseCount : 0;
        int effectiveSpawnPointUseCount = GetEffectiveSpawnPointUseCount(terrainChangeData, spawnPointCount);
        string spawnPointUseText = GetSpawnPointUseSummaryText(spawnPointUseCount, effectiveSpawnPointUseCount, spawnPointCount);
        string dataName = terrainChangeData != null ? terrainChangeData.name : "None";

        EditorGUILayout.BeginVertical(_boxStyle);

        patternProperty.isExpanded = EditorGUILayout.Foldout(
            patternProperty.isExpanded,
            $"Pattern {patternIndex + 1} | Data: {dataName} | 액션 {actionCount}개 | 사용 스폰 {spawnPointUseText}",
            true
        );

        EditorGUILayout.BeginHorizontal();

        GUILayout.FlexibleSpace();

        GUI.enabled = patternIndex > 0;
        if (GUILayout.Button("▲", GUILayout.Width(32)))
        {
            _patterns.MoveArrayElement(patternIndex, patternIndex - 1);
        }

        GUI.enabled = patternIndex < _patterns.arraySize - 1;
        if (GUILayout.Button("▼", GUILayout.Width(32)))
        {
            _patterns.MoveArrayElement(patternIndex, patternIndex + 1);
        }

        GUI.enabled = true;

        if (GUILayout.Button("삭제", GUILayout.Width(56)))
        {
            _patterns.DeleteArrayElementAtIndex(patternIndex);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.EndHorizontal();

        if (patternProperty.isExpanded)
        {
            EditorGUILayout.Space(6);

            DrawTerrainChangeDataField(terrainChangeDataProperty);
            DrawSpawnPointUseInfo(terrainChangeData);
            EditorGUILayout.Space(8);

            DrawSceneActionBindings(actionsProperty, terrainChangeData);
            EditorGUILayout.Space(8);

            DrawSpawnPointGroupSettings(spawnPointGroupIndicesProperty, terrainChangeData);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawTerrainChangeDataField(SerializedProperty terrainChangeDataProperty)
    {
        EditorGUILayout.BeginVertical(GUI.skin.box);

        EditorGUILayout.LabelField("지형 변화 데이터", _subHeaderStyle);

        if (terrainChangeDataProperty == null)
        {
            EditorGUILayout.HelpBox("terrainChangeData 필드를 찾을 수 없습니다.", MessageType.Error);
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.BeginHorizontal();

        DrawPropertyWithoutLabel(terrainChangeDataProperty);

        if (terrainChangeDataProperty.objectReferenceValue != null)
        {
            if (GUILayout.Button("선택", GUILayout.Width(48)))
            {
                Selection.activeObject = terrainChangeDataProperty.objectReferenceValue;
                EditorGUIUtility.PingObject(terrainChangeDataProperty.objectReferenceValue);
            }
        }

        EditorGUILayout.EndHorizontal();

        TerrainChangeData terrainChangeData = terrainChangeDataProperty.objectReferenceValue as TerrainChangeData;

        if (terrainChangeData == null)
        {
            EditorGUILayout.HelpBox("TerrainChangeData가 연결되지 않았습니다. 이 패턴은 지형 변화를 실행하지 않습니다.", MessageType.Warning);
        }
        else if (terrainChangeData.ActionCount <= 0)
        {
            EditorGUILayout.HelpBox("연결된 TerrainChangeData에 액션이 없습니다.", MessageType.Info);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawSpawnPointUseInfo(TerrainChangeData terrainChangeData)
    {
        if (terrainChangeData == null)
            return;

        int totalSpawnPointCount = _stageSpawnPoints != null ? _stageSpawnPoints.arraySize : 0;
        int spawnPointUseCount = terrainChangeData.SpawnPointUseCount;
        int effectiveSpawnPointUseCount = GetEffectiveSpawnPointUseCount(terrainChangeData, totalSpawnPointCount);

        EditorGUILayout.BeginVertical(GUI.skin.box);
        EditorGUILayout.LabelField("현재 패턴 사용 스폰 포인트", _subHeaderStyle);

        string useText = spawnPointUseCount <= 0
            ? $"전체 사용 ({totalSpawnPointCount}개)"
            : $"{effectiveSpawnPointUseCount}개 사용 / 전체 {totalSpawnPointCount}개";

        GUI.enabled = false;
        EditorGUILayout.TextField(useText);
        GUI.enabled = true;

        if (spawnPointUseCount <= 0)
        {
            EditorGUILayout.HelpBox("TerrainChangeData의 사용 스폰 포인트 수가 0이므로 전체 스폰 포인트를 사용합니다.", MessageType.None);
        }
        else if (spawnPointUseCount > totalSpawnPointCount)
        {
            EditorGUILayout.HelpBox("사용 스폰 포인트 수가 실제 스폰 포인트 수보다 큽니다. 결과적으로 전체 스폰 포인트를 사용합니다.", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox($"이 패턴에서는 위에서부터 {spawnPointUseCount}개 스폰 포인트만 사용하고, 이후 스폰 포인트는 무시됩니다.", MessageType.None);
        }

        EditorGUILayout.EndVertical();
    }

    private int GetEffectiveSpawnPointUseCount(TerrainChangeData terrainChangeData, int totalSpawnPointCount)
    {
        if (terrainChangeData == null)
            return totalSpawnPointCount;

        int spawnPointUseCount = terrainChangeData.SpawnPointUseCount;

        if (spawnPointUseCount <= 0)
            return totalSpawnPointCount;

        return Mathf.Clamp(spawnPointUseCount, 0, totalSpawnPointCount);
    }

    private string GetSpawnPointUseSummaryText(int spawnPointUseCount, int effectiveSpawnPointUseCount, int totalSpawnPointCount)
    {
        if (spawnPointUseCount <= 0)
            return $"전체 {totalSpawnPointCount}개";

        return $"{effectiveSpawnPointUseCount}/{totalSpawnPointCount}개";
    }

    private void DrawSceneActionBindings(SerializedProperty actionsProperty, TerrainChangeData terrainChangeData)
    {
        EditorGUILayout.BeginVertical(GUI.skin.box);

        EditorGUILayout.LabelField("지형 변화 액션 씬 참조", _subHeaderStyle);

        if (actionsProperty == null)
        {
            EditorGUILayout.HelpBox("actions 필드를 찾을 수 없습니다.", MessageType.Error);
            EditorGUILayout.EndVertical();
            return;
        }

        if (terrainChangeData == null)
        {
            EditorGUILayout.HelpBox("먼저 TerrainChangeData를 연결하세요.", MessageType.Warning);
            EditorGUILayout.EndVertical();
            return;
        }

        int actionCount = terrainChangeData.ActionCount;

        if (actionCount <= 0)
        {
            EditorGUILayout.HelpBox("TerrainChangeData의 액션 수가 0입니다.", MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }

        while (actionsProperty.arraySize < actionCount)
        {
            int newIndex = actionsProperty.arraySize;
            actionsProperty.InsertArrayElementAtIndex(newIndex);

            SerializedProperty newActionProperty = actionsProperty.GetArrayElementAtIndex(newIndex);
            ClearSceneActionBinding(newActionProperty);
        }

        if (actionsProperty.arraySize > actionCount)
        {
            EditorGUILayout.HelpBox("기존 씬 참조 보존을 위해 초과 액션 참조는 숨겨둔 상태로 유지됩니다.", MessageType.None);
        }

        for (int i = 0; i < actionCount; i++)
        {
            SerializedProperty actionProperty = actionsProperty.GetArrayElementAtIndex(i);
            TerrainChangeData.TerrainChangeActionSetting actionSetting = terrainChangeData.GetAction(i);

            DrawSceneActionBinding(actionProperty, actionSetting, i);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawSceneActionBinding(
        SerializedProperty actionProperty,
        TerrainChangeData.TerrainChangeActionSetting actionSetting,
        int actionIndex
    )
    {
        if (actionProperty == null)
            return;

        SerializedProperty targetObjectProperty = actionProperty.FindPropertyRelative("targetObject");
        SerializedProperty moveDestinationProperty = actionProperty.FindPropertyRelative("moveDestination");

        string actionTypeText = GetActionSummaryText(actionSetting);
        string targetName = GetObjectName(targetObjectProperty);
        string destinationName = GetObjectName(moveDestinationProperty);

        EditorGUILayout.BeginVertical(_boxStyle);

        actionProperty.isExpanded = EditorGUILayout.Foldout(
            actionProperty.isExpanded,
            $"Action {actionIndex + 1} | {actionTypeText} | {targetName} → {destinationName}",
            true
        );

        if (actionProperty.isExpanded)
        {
            EditorGUILayout.Space(4);

            DrawPropertyWithoutLabel(targetObjectProperty);
            DrawPropertyWithoutLabel(moveDestinationProperty);

            DrawSceneActionHelpBox(actionSetting, targetObjectProperty, moveDestinationProperty);
        }

        EditorGUILayout.EndVertical();
    }

    private string GetActionSummaryText(TerrainChangeData.TerrainChangeActionSetting actionSetting)
    {
        if (actionSetting == null)
            return "Missing Data";

        return actionSetting.ChangeActive ? "ChangeActive" : "OnlyMove";
    }

    private void DrawSceneActionHelpBox(
        TerrainChangeData.TerrainChangeActionSetting actionSetting,
        SerializedProperty targetObjectProperty,
        SerializedProperty moveDestinationProperty
    )
    {
        if (actionSetting == null)
        {
            EditorGUILayout.HelpBox("TerrainChangeData의 해당 액션 데이터를 읽을 수 없습니다.", MessageType.Warning);
            return;
        }

        if (targetObjectProperty == null || targetObjectProperty.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("대상 오브젝트가 비어 있습니다.", MessageType.Warning);
        }

        if (moveDestinationProperty == null || moveDestinationProperty.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("이동 목적지가 비어 있습니다. 모든 액션은 이동을 전제로 합니다.", MessageType.Warning);
        }

        if (actionSetting.MoveDuration < 0f)
        {
            EditorGUILayout.HelpBox("TerrainChangeData의 이동 시간이 음수입니다. 0 이상으로 설정하세요.", MessageType.Warning);
        }
    }

    private void DrawSpawnPointGroupSettings(SerializedProperty spawnPointGroupIndicesProperty, TerrainChangeData terrainChangeData)
    {
        EditorGUILayout.BeginVertical(GUI.skin.box);

        EditorGUILayout.LabelField("스폰 포인트별 몬스터 그룹 선택", _subHeaderStyle);

        if (spawnPointGroupIndicesProperty == null)
        {
            EditorGUILayout.HelpBox("spawnPointGroupIndices 필드를 찾을 수 없습니다.", MessageType.Error);
            EditorGUILayout.EndVertical();
            return;
        }

        if (_stageSpawnPoints == null || _stageSpawnPoints.arraySize == 0)
        {
            EditorGUILayout.HelpBox("등록된 스폰 포인트가 없습니다. WaveSpawnManager의 Mob Spawn Points Root를 먼저 지정하세요.", MessageType.Warning);
            EditorGUILayout.EndVertical();
            return;
        }

        MonsterSpawnPoolData poolData = _stageSpawnPoolData != null ? _stageSpawnPoolData.objectReferenceValue as MonsterSpawnPoolData : null;

        if (poolData == null)
        {
            EditorGUILayout.HelpBox("스테이지 공용 SpawnPoolData가 없습니다. 그룹 선택을 할 수 없습니다.", MessageType.Warning);
            EditorGUILayout.EndVertical();
            return;
        }

        if (poolData.GroupCount <= 0)
        {
            EditorGUILayout.HelpBox("SpawnPoolData에 몬스터 그룹이 없습니다. 먼저 Group A, Group B 등을 만들어 주세요.", MessageType.Warning);
            EditorGUILayout.EndVertical();
            return;
        }

        string[] groupNames = new string[poolData.GroupCount];

        for (int i = 0; i < groupNames.Length; i++)
        {
            groupNames[i] = poolData.GetGroupName(i);
        }

        for (int i = 0; i < _stageSpawnPoints.arraySize; i++)
        {
            SerializedProperty spawnPointProperty = _stageSpawnPoints.GetArrayElementAtIndex(i);

            if (i >= spawnPointGroupIndicesProperty.arraySize)
                break;

            SerializedProperty groupIndexProperty = spawnPointGroupIndicesProperty.GetArrayElementAtIndex(i);

            if (groupIndexProperty.intValue < 0)
                groupIndexProperty.intValue = 0;

            if (groupIndexProperty.intValue >= poolData.GroupCount)
                groupIndexProperty.intValue = poolData.GroupCount - 1;

            string spawnPointName = GetObjectName(spawnPointProperty);
            bool isUsedSpawnPoint = IsSpawnPointUsedByTerrainData(terrainChangeData, i);

            EditorGUILayout.BeginHorizontal();

            GUI.enabled = isUsedSpawnPoint;
            EditorGUILayout.LabelField(isUsedSpawnPoint ? spawnPointName : $"{spawnPointName} (미사용)", GUILayout.Width(160));
            groupIndexProperty.intValue = EditorGUILayout.Popup(groupIndexProperty.intValue, groupNames);
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();

            if (spawnPointProperty.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox($"Spawn Point {i}가 비어 있습니다.", MessageType.Warning);
            }
        }

        EditorGUILayout.EndVertical();
    }

    private bool IsSpawnPointUsedByTerrainData(TerrainChangeData terrainChangeData, int spawnPointIndex)
    {
        if (terrainChangeData == null)
            return true;

        int spawnPointUseCount = terrainChangeData.SpawnPointUseCount;

        if (spawnPointUseCount <= 0)
            return true;

        return spawnPointIndex < spawnPointUseCount;
    }

    private void AutoCollectStageSpawnPointsFromWaveSpawnManager()
    {
        if (_stageSpawnPoints == null)
            return;

        WaveSpawnManager waveSpawnManager = GetWaveSpawnManager();

        if (waveSpawnManager == null)
        {
            if (_stageSpawnPoints.arraySize > 0)
                _stageSpawnPoints.arraySize = 0;

            return;
        }

        Transform root = waveSpawnManager.MobSpawnPointsRoot;

        if (root == null)
        {
            if (_stageSpawnPoints.arraySize > 0)
                _stageSpawnPoints.arraySize = 0;

            return;
        }

        MobSpawnPoint[] points = root.GetComponentsInChildren<MobSpawnPoint>(true);

        bool isSame = _stageSpawnPoints.arraySize == points.Length;

        if (isSame)
        {
            for (int i = 0; i < points.Length; i++)
            {
                SerializedProperty current = _stageSpawnPoints.GetArrayElementAtIndex(i);

                if (current.objectReferenceValue != points[i])
                {
                    isSame = false;
                    break;
                }
            }
        }

        if (isSame)
            return;

        _stageSpawnPoints.arraySize = points.Length;

        for (int i = 0; i < points.Length; i++)
        {
            SerializedProperty element = _stageSpawnPoints.GetArrayElementAtIndex(i);
            element.objectReferenceValue = points[i];
        }
    }

    private WaveSpawnManager GetWaveSpawnManager()
    {
        WaveTerrainGimmickController controller = (WaveTerrainGimmickController)target;

        if (controller == null)
            return null;

        return controller.GetComponentInParent<WaveSpawnManager>();
    }

    private void AutoSyncPatternSpawnGroupIndices()
    {
        if (_patterns == null || _stageSpawnPoints == null)
            return;

        int spawnPointCount = _stageSpawnPoints.arraySize;

        for (int i = 0; i < _patterns.arraySize; i++)
        {
            SerializedProperty patternProperty = _patterns.GetArrayElementAtIndex(i);
            SerializedProperty spawnPointGroupIndicesProperty = patternProperty.FindPropertyRelative("spawnPointGroupIndices");

            if (spawnPointGroupIndicesProperty == null)
                continue;

            while (spawnPointGroupIndicesProperty.arraySize < spawnPointCount)
            {
                int newIndex = spawnPointGroupIndicesProperty.arraySize;
                spawnPointGroupIndicesProperty.InsertArrayElementAtIndex(newIndex);
                spawnPointGroupIndicesProperty.GetArrayElementAtIndex(newIndex).intValue = 0;
            }

            while (spawnPointGroupIndicesProperty.arraySize > spawnPointCount)
            {
                spawnPointGroupIndicesProperty.DeleteArrayElementAtIndex(spawnPointGroupIndicesProperty.arraySize - 1);
            }
        }
    }

    private void AutoSyncPatternActionBindings()
    {
        if (_patterns == null)
            return;

        for (int i = 0; i < _patterns.arraySize; i++)
        {
            SerializedProperty patternProperty = _patterns.GetArrayElementAtIndex(i);
            SerializedProperty terrainChangeDataProperty = patternProperty.FindPropertyRelative("terrainChangeData");
            SerializedProperty actionsProperty = patternProperty.FindPropertyRelative("actions");

            if (terrainChangeDataProperty == null || actionsProperty == null)
                continue;

            TerrainChangeData terrainChangeData = terrainChangeDataProperty.objectReferenceValue as TerrainChangeData;

            if (terrainChangeData == null)
                continue;

            int requiredCount = terrainChangeData.ActionCount;

            while (actionsProperty.arraySize < requiredCount)
            {
                int newIndex = actionsProperty.arraySize;
                actionsProperty.InsertArrayElementAtIndex(newIndex);

                SerializedProperty newActionProperty = actionsProperty.GetArrayElementAtIndex(newIndex);
                ClearSceneActionBinding(newActionProperty);
            }
        }
    }

    private void ClearSceneActionBinding(SerializedProperty actionProperty)
    {
        if (actionProperty == null)
            return;

        SerializedProperty targetObjectProperty = actionProperty.FindPropertyRelative("targetObject");
        SerializedProperty moveDestinationProperty = actionProperty.FindPropertyRelative("moveDestination");

        if (targetObjectProperty != null)
            targetObjectProperty.objectReferenceValue = null;

        if (moveDestinationProperty != null)
            moveDestinationProperty.objectReferenceValue = null;
    }

    private void AddPattern()
    {
        int newIndex = _patterns.arraySize;
        _patterns.InsertArrayElementAtIndex(newIndex);

        SerializedProperty newPattern = _patterns.GetArrayElementAtIndex(newIndex);

        SerializedProperty terrainChangeDataProperty = newPattern.FindPropertyRelative("terrainChangeData");
        SerializedProperty actionsProperty = newPattern.FindPropertyRelative("actions");
        SerializedProperty spawnPointGroupIndicesProperty = newPattern.FindPropertyRelative("spawnPointGroupIndices");

        if (terrainChangeDataProperty != null)
            terrainChangeDataProperty.objectReferenceValue = null;

        if (actionsProperty != null)
            actionsProperty.arraySize = 0;

        if (spawnPointGroupIndicesProperty != null)
        {
            spawnPointGroupIndicesProperty.arraySize = 0;

            int spawnPointCount = _stageSpawnPoints != null ? _stageSpawnPoints.arraySize : 0;

            for (int i = 0; i < spawnPointCount; i++)
            {
                spawnPointGroupIndicesProperty.InsertArrayElementAtIndex(i);
                spawnPointGroupIndicesProperty.GetArrayElementAtIndex(i).intValue = 0;
            }
        }

        newPattern.isExpanded = true;
    }

    private void SetAllPatternsExpanded(bool expanded)
    {
        if (_patterns == null)
            return;

        for (int i = 0; i < _patterns.arraySize; i++)
        {
            SerializedProperty patternProperty = _patterns.GetArrayElementAtIndex(i);
            patternProperty.isExpanded = expanded;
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
