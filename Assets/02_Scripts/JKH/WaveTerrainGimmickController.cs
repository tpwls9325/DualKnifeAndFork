using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveTerrainGimmickController : MonoBehaviour
{
    public class ActiveStateRuntimeData
    {
        public GameObject targetObject;
        public bool originalActiveState;
    }

    [System.Serializable]
    public class TerrainChangeAction
    {
        [Header("대상 오브젝트")]
        public Transform targetObject;

        [Header("이동 목적지")]
        public Transform moveDestination;

        [HideInInspector] public bool isCaptured;
        [HideInInspector] public Vector3 originalPosition;
        [HideInInspector] public bool originalActiveState;
        [System.NonSerialized] public List<ActiveStateRuntimeData> originalActiveStates;
    }

    [System.Serializable]
    public class TerrainChangePattern
    {
        [Header("지형 변화 데이터")]
        public TerrainChangeData terrainChangeData;

        [Header("지형 변화 액션 씬 참조 목록")]
        public List<TerrainChangeAction> actions = new List<TerrainChangeAction>();

        [Header("스폰 포인트별 몬스터 그룹 인덱스")]
        public List<int> spawnPointGroupIndices = new List<int>();
    }

    private class MoveRuntimeData
    {
        public Transform target;
        public Vector3 startPosition;
        public Vector3 endPosition;
        public float duration;
    }

    private class ActiveRuntimeData
    {
        public TerrainChangeAction action;
        public bool desiredActiveState;
        public bool restoreOriginalStates;
    }

    private class ColliderActiveRuntimeData
    {
        public Transform target;
        public bool desiredColliderRootState;
    }

    private class ShakeRuntimeData
    {
        public Transform meshTarget;
        public Vector3 originalLocalPosition;
    }

    [Header("하나의 지형 패턴을 유지할 웨이브 수")]
    [SerializeField] private int terrainPatternKeepWaveCount = 3;

    [Header("지형 변화 전조 흔들림 시간")]
    [SerializeField] private float preShakeDuration = 0.5f;

    [Header("지형 변화 전조 흔들림 세기")]
    [SerializeField] private float preShakeAmount = 0.05f;

    [Header("스테이지 공용 몬스터 스폰 풀 데이터")]
    [SerializeField] private MonsterSpawnPoolData stageSpawnPoolData;

    public MonsterSpawnPoolData StageSpawnPoolData => stageSpawnPoolData;

    [SerializeField, HideInInspector] private List<MobSpawnPoint> stageSpawnPoints = new List<MobSpawnPoint>();

    [Header("지형 변화 패턴 목록")]
    [SerializeField] private List<TerrainChangePattern> patterns = new List<TerrainChangePattern>();

    private TerrainChangePattern _activePattern;
    private int _activePatternIndex = -1;
    private int _nextPatternIndex = 0;
    private int _restoreTargetWave = -1;
    private bool _isProcessing;

    private readonly Dictionary<Transform, List<Transform>> _colliderRootCache = new Dictionary<Transform, List<Transform>>();

    public int PatternCount
    {
        get
        {
            if (patterns == null)
                return 0;

            return patterns.Count;
        }
    }

    public int TerrainPatternKeepWaveCount => Mathf.Max(1, terrainPatternKeepWaveCount);

    public int TotalWaveCount => PatternCount * TerrainPatternKeepWaveCount;

    public int ActivePatternIndex => _activePatternIndex;

    public int NextPatternIndex
    {
        get
        {
            if (patterns == null || patterns.Count == 0)
                return -1;

            if (_nextPatternIndex < 0 || _nextPatternIndex >= patterns.Count)
                return -1;

            return _nextPatternIndex;
        }
    }

    public int CurrentSpawnPointUseCount => GetCurrentSpawnPointUseCount();

    public int CurrentEffectiveSpawnPointUseCount
    {
        get
        {
            int totalSpawnPointCount = stageSpawnPoints != null ? stageSpawnPoints.Count : 0;
            int useCount = GetCurrentSpawnPointUseCount();

            if (useCount <= 0)
                return totalSpawnPointCount;

            return Mathf.Min(useCount, totalSpawnPointCount);
        }
    }

    public IEnumerator CoOnWaveStarted(int waveNumber)
    {
        if (_isProcessing)
            yield break;

        if (_activePattern != null)
            yield break;

        int patternIndex = GetNextSequentialPatternIndex();

        if (patternIndex < 0)
            yield break;

        _activePattern = patterns[patternIndex];
        _activePatternIndex = patternIndex;
        _nextPatternIndex = patternIndex + 1;

        EnsurePatternSpawnGroupIndices(_activePattern);
        EnsurePatternActionBindings(_activePattern);

        _restoreTargetWave = waveNumber + TerrainPatternKeepWaveCount - 1;

        _isProcessing = true;

        yield return StartCoroutine(CoPlayPattern(_activePattern, true));

        _isProcessing = false;
    }

    public IEnumerator CoOnWaveCleared(int waveNumber)
    {
        if (_isProcessing)
            yield break;

        if (_activePattern == null)
            yield break;

        if (waveNumber < _restoreTargetWave)
            yield break;

        _isProcessing = true;

        yield return StartCoroutine(CoPlayPattern(_activePattern, false));

        _activePattern = null;
        _activePatternIndex = -1;
        _restoreTargetWave = -1;

        _isProcessing = false;
    }

    public void RefreshStageSpawnPoints(Transform spawnPointsRoot)
    {
        if (stageSpawnPoints == null)
            stageSpawnPoints = new List<MobSpawnPoint>();

        stageSpawnPoints.Clear();

        if (spawnPointsRoot == null)
        {
            EnsureAllPatternSpawnGroupIndices();
            return;
        }

        MobSpawnPoint[] points = spawnPointsRoot.GetComponentsInChildren<MobSpawnPoint>(true);

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
                continue;

            if (stageSpawnPoints.Contains(points[i]))
                continue;

            stageSpawnPoints.Add(points[i]);
        }

        EnsureAllPatternSpawnGroupIndices();
    }

    private void EnsureAllPatternSpawnGroupIndices()
    {
        if (patterns == null)
            return;

        for (int i = 0; i < patterns.Count; i++)
        {
            EnsurePatternSpawnGroupIndices(patterns[i]);
        }
    }

    private int GetNextSequentialPatternIndex()
    {
        if (patterns == null || patterns.Count == 0)
            return -1;

        if (_nextPatternIndex < 0)
            _nextPatternIndex = 0;

        if (_nextPatternIndex >= patterns.Count)
            return -1;

        return _nextPatternIndex;
    }

    public int GetCurrentSpawnPointUseCount()
    {
        if (_activePattern == null)
            return 0;

        if (_activePattern.terrainChangeData == null)
            return 0;

        return _activePattern.terrainChangeData.SpawnPointUseCount;
    }

    public bool IsSpawnPointUsableInCurrentPattern(MobSpawnPoint spawnPoint)
    {
        if (spawnPoint == null)
            return false;

        if (_activePattern == null)
            return true;

        if (_activePattern.terrainChangeData == null)
            return true;

        int spawnPointUseCount = _activePattern.terrainChangeData.SpawnPointUseCount;

        if (spawnPointUseCount <= 0)
            return true;

        if (stageSpawnPoints == null || stageSpawnPoints.Count == 0)
            return true;

        int spawnPointIndex = stageSpawnPoints.IndexOf(spawnPoint);

        if (spawnPointIndex < 0)
            return false;

        return spawnPointIndex < spawnPointUseCount;
    }

    public SpawnableMonsterData GetRandomSpawnableMonster(MobSpawnPoint spawnPoint, int remainingCost)
    {
        if (_activePattern == null)
            return null;

        if (stageSpawnPoolData == null)
            return null;

        if (!IsSpawnPointUsableInCurrentPattern(spawnPoint))
            return null;

        int groupIndex = GetGroupIndexForSpawnPoint(_activePattern, spawnPoint);

        if (groupIndex < 0)
            return null;

        return stageSpawnPoolData.GetRandomSpawnableMonsterFromGroup(groupIndex, remainingCost);
    }

    private int GetGroupIndexForSpawnPoint(TerrainChangePattern pattern, MobSpawnPoint spawnPoint)
    {
        if (pattern == null)
            return -1;

        if (spawnPoint == null)
            return -1;

        if (stageSpawnPoints == null || stageSpawnPoints.Count == 0)
            return -1;

        if (stageSpawnPoolData == null || stageSpawnPoolData.GroupCount <= 0)
            return -1;

        EnsurePatternSpawnGroupIndices(pattern);

        int spawnPointIndex = stageSpawnPoints.IndexOf(spawnPoint);

        if (spawnPointIndex < 0)
            return -1;

        if (pattern.spawnPointGroupIndices == null)
            return -1;

        if (spawnPointIndex >= pattern.spawnPointGroupIndices.Count)
            return -1;

        int groupIndex = pattern.spawnPointGroupIndices[spawnPointIndex];

        return Mathf.Clamp(groupIndex, 0, stageSpawnPoolData.GroupCount - 1);
    }

    private void EnsurePatternSpawnGroupIndices(TerrainChangePattern pattern)
    {
        if (pattern == null)
            return;

        if (pattern.spawnPointGroupIndices == null)
            pattern.spawnPointGroupIndices = new List<int>();

        int spawnPointCount = stageSpawnPoints != null ? stageSpawnPoints.Count : 0;

        while (pattern.spawnPointGroupIndices.Count < spawnPointCount)
        {
            pattern.spawnPointGroupIndices.Add(0);
        }

        while (pattern.spawnPointGroupIndices.Count > spawnPointCount)
        {
            pattern.spawnPointGroupIndices.RemoveAt(pattern.spawnPointGroupIndices.Count - 1);
        }

        if (stageSpawnPoolData == null || stageSpawnPoolData.GroupCount <= 0)
            return;

        for (int i = 0; i < pattern.spawnPointGroupIndices.Count; i++)
        {
            pattern.spawnPointGroupIndices[i] = Mathf.Clamp(
                pattern.spawnPointGroupIndices[i],
                0,
                stageSpawnPoolData.GroupCount - 1
            );
        }
    }

    private void EnsurePatternActionBindings(TerrainChangePattern pattern)
    {
        if (pattern == null)
            return;

        if (pattern.actions == null)
            pattern.actions = new List<TerrainChangeAction>();

        int requiredCount = GetPatternActionCount(pattern);

        while (pattern.actions.Count < requiredCount)
        {
            pattern.actions.Add(new TerrainChangeAction());
        }
    }

    private int GetPatternActionCount(TerrainChangePattern pattern)
    {
        if (pattern == null)
            return 0;

        if (pattern.terrainChangeData == null)
            return 0;

        return pattern.terrainChangeData.ActionCount;
    }

    private IEnumerator CoPlayPattern(TerrainChangePattern pattern, bool apply)
    {
        if (pattern == null)
            yield break;

        if (pattern.terrainChangeData == null)
            yield break;

        EnsurePatternActionBindings(pattern);

        int actionCount = GetPatternActionCount(pattern);

        if (actionCount <= 0)
            yield break;

        List<MoveRuntimeData> moveTargets = new List<MoveRuntimeData>();
        List<ActiveRuntimeData> activeAfterMoveTargets = new List<ActiveRuntimeData>();
        List<ColliderActiveRuntimeData> colliderAfterMoveTargets = new List<ColliderActiveRuntimeData>();

        List<ShakeRuntimeData> shakeTargets = new List<ShakeRuntimeData>();
        HashSet<Transform> registeredShakeTargets = new HashSet<Transform>();

        for (int i = 0; i < actionCount; i++)
        {
            TerrainChangeData.TerrainChangeActionSetting actionSetting = pattern.terrainChangeData.GetAction(i);

            if (actionSetting == null)
                continue;

            if (i >= pattern.actions.Count)
                continue;

            TerrainChangeAction action = pattern.actions[i];

            if (action == null)
                continue;

            if (action.targetObject == null)
                continue;

            if (action.moveDestination == null)
                continue;

            CaptureOriginalState(action);

            if (ShouldHandleActive(actionSetting))
            {
                bool desiredActiveState = GetDesiredActiveState(action, apply);
                bool currentActiveState = action.targetObject.gameObject.activeSelf;

                if (!currentActiveState && desiredActiveState)
                {
                    ApplyActiveStateImmediately(action, apply, desiredActiveState);

                    if (ShouldUseColliderOffset(actionSetting))
                    {
                        SetColliderRootsActive(action.targetObject, false);
                        AddColliderActiveAfterMove(colliderAfterMoveTargets, action.targetObject, true);
                    }
                }
                else if (currentActiveState && !desiredActiveState)
                {
                    if (ShouldUseColliderOffset(actionSetting))
                    {
                        SetColliderRootsActive(action.targetObject, false);
                    }
                }
            }

            RegisterShakeTargets(action, shakeTargets, registeredShakeTargets);
            PrepareMoveAction(action, actionSetting, apply, moveTargets);

            if (ShouldHandleActive(actionSetting))
            {
                bool desiredActiveState = GetDesiredActiveState(action, apply);
                bool currentActiveState = action.targetObject.gameObject.activeSelf;

                if (currentActiveState && !desiredActiveState)
                {
                    ActiveRuntimeData activeData = new ActiveRuntimeData();
                    activeData.action = action;
                    activeData.desiredActiveState = desiredActiveState;
                    activeData.restoreOriginalStates = !apply;
                    activeAfterMoveTargets.Add(activeData);
                }
            }
        }

        if (shakeTargets.Count > 0)
        {
            yield return StartCoroutine(CoShakeMeshTargets(shakeTargets));
        }

        if (moveTargets.Count > 0)
        {
            yield return StartCoroutine(CoMoveTargets(moveTargets));
        }

        ApplyColliderActiveAfterMove(colliderAfterMoveTargets);
        ApplyActiveAfterMove(activeAfterMoveTargets);
    }

    private void RegisterShakeTargets(
        TerrainChangeAction action,
        List<ShakeRuntimeData> shakeTargets,
        HashSet<Transform> registeredShakeTargets
    )
    {
        if (action == null || action.targetObject == null)
            return;

        List<Transform> meshTargets = FindMeshTargets(action.targetObject);

        for (int i = 0; i < meshTargets.Count; i++)
        {
            Transform meshTarget = meshTargets[i];

            if (meshTarget == null)
                continue;

            if (registeredShakeTargets.Contains(meshTarget))
                continue;

            ShakeRuntimeData shakeData = new ShakeRuntimeData();
            shakeData.meshTarget = meshTarget;
            shakeData.originalLocalPosition = meshTarget.localPosition;

            shakeTargets.Add(shakeData);
            registeredShakeTargets.Add(meshTarget);
        }
    }

    private void CaptureOriginalState(TerrainChangeAction action)
    {
        if (action == null)
            return;

        if (action.targetObject == null)
            return;

        if (action.isCaptured && action.originalActiveStates != null && action.originalActiveStates.Count > 0)
            return;

        action.originalPosition = action.targetObject.position;
        action.originalActiveState = action.targetObject.gameObject.activeSelf;
        action.originalActiveStates = CaptureTargetAndChildrenActiveStates(action.targetObject);
        action.isCaptured = true;
    }

    private List<ActiveStateRuntimeData> CaptureTargetAndChildrenActiveStates(Transform targetObject)
    {
        List<ActiveStateRuntimeData> result = new List<ActiveStateRuntimeData>();

        if (targetObject == null)
            return result;

        Transform[] targets = targetObject.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < targets.Length; i++)
        {
            Transform target = targets[i];

            if (target == null)
                continue;

            ActiveStateRuntimeData data = new ActiveStateRuntimeData();
            data.targetObject = target.gameObject;
            data.originalActiveState = target.gameObject.activeSelf;

            result.Add(data);
        }

        return result;
    }

    private void PrepareMoveAction(
        TerrainChangeAction action,
        TerrainChangeData.TerrainChangeActionSetting actionSetting,
        bool apply,
        List<MoveRuntimeData> moveTargets
    )
    {
        if (action == null)
            return;

        if (actionSetting == null)
            return;

        if (action.targetObject == null)
            return;

        if (action.moveDestination == null)
            return;

        Vector3 endPosition = apply ? action.moveDestination.position : action.originalPosition;

        MoveRuntimeData data = new MoveRuntimeData();
        data.target = action.targetObject;
        data.startPosition = action.targetObject.position;
        data.endPosition = endPosition;

        data.duration = apply
            ? Mathf.Max(0f, actionSetting.MoveDuration)
            : 1f;

        moveTargets.Add(data);
    }

    private bool ShouldHandleActive(TerrainChangeData.TerrainChangeActionSetting actionSetting)
    {
        if (actionSetting == null)
            return false;

        return actionSetting.ChangeActive;
    }

    private bool ShouldUseColliderOffset(TerrainChangeData.TerrainChangeActionSetting actionSetting)
    {
        if (actionSetting == null)
            return false;

        return actionSetting.ChangeActive && actionSetting.ColliderOffset;
    }

    private bool GetDesiredActiveState(TerrainChangeAction action, bool apply)
    {
        if (action == null)
            return false;

        if (apply)
        {
            return !action.originalActiveState;
        }

        return action.originalActiveState;
    }

    private void ApplyActiveStateImmediately(
        TerrainChangeAction action,
        bool apply,
        bool desiredActiveState
    )
    {
        if (action == null)
            return;

        if (apply)
        {
            SetTargetAndChildrenActive(action.targetObject, desiredActiveState);
        }
        else
        {
            RestoreTargetAndChildrenOriginalActiveStates(action);
        }
    }

    private void SetTargetAndChildrenActive(Transform targetObject, bool active)
    {
        if (targetObject == null)
            return;

        Transform[] targets = targetObject.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < targets.Length; i++)
        {
            Transform target = targets[i];

            if (target == null)
                continue;

            if (target.gameObject.activeSelf == active)
                continue;

            target.gameObject.SetActive(active);
        }
    }

    private void RestoreTargetAndChildrenOriginalActiveStates(TerrainChangeAction action)
    {
        if (action == null)
            return;

        if (action.originalActiveStates == null || action.originalActiveStates.Count == 0)
        {
            if (action.targetObject != null)
                action.targetObject.gameObject.SetActive(action.originalActiveState);

            return;
        }

        for (int i = action.originalActiveStates.Count - 1; i >= 0; i--)
        {
            ActiveStateRuntimeData data = action.originalActiveStates[i];

            if (data == null || data.targetObject == null)
                continue;

            if (action.targetObject != null && data.targetObject == action.targetObject.gameObject)
                continue;

            if (data.targetObject.activeSelf == data.originalActiveState)
                continue;

            data.targetObject.SetActive(data.originalActiveState);
        }

        if (action.targetObject != null)
        {
            bool targetOriginalActiveState = action.originalActiveState;

            for (int i = 0; i < action.originalActiveStates.Count; i++)
            {
                ActiveStateRuntimeData data = action.originalActiveStates[i];

                if (data == null || data.targetObject == null)
                    continue;

                if (data.targetObject == action.targetObject.gameObject)
                {
                    targetOriginalActiveState = data.originalActiveState;
                    break;
                }
            }

            if (action.targetObject.gameObject.activeSelf != targetOriginalActiveState)
                action.targetObject.gameObject.SetActive(targetOriginalActiveState);
        }
    }

    private void AddColliderActiveAfterMove(
        List<ColliderActiveRuntimeData> colliderAfterMoveTargets,
        Transform target,
        bool desiredColliderRootState
    )
    {
        if (colliderAfterMoveTargets == null)
            return;

        if (target == null)
            return;

        ColliderActiveRuntimeData data = new ColliderActiveRuntimeData();
        data.target = target;
        data.desiredColliderRootState = desiredColliderRootState;

        colliderAfterMoveTargets.Add(data);
    }

    private void ApplyColliderActiveAfterMove(List<ColliderActiveRuntimeData> colliderAfterMoveTargets)
    {
        if (colliderAfterMoveTargets == null)
            return;

        for (int i = 0; i < colliderAfterMoveTargets.Count; i++)
        {
            ColliderActiveRuntimeData data = colliderAfterMoveTargets[i];

            if (data == null || data.target == null)
                continue;

            SetColliderRootsActive(data.target, data.desiredColliderRootState);
        }
    }

    private void SetColliderRootsActive(Transform targetObject, bool active)
    {
        if (targetObject == null)
            return;

        List<Transform> colliderRoots = FindColliderRoots(targetObject);

        for (int i = 0; i < colliderRoots.Count; i++)
        {
            Transform colliderRoot = colliderRoots[i];

            if (colliderRoot == null)
                continue;

            if (colliderRoot.gameObject.activeSelf == active)
                continue;

            colliderRoot.gameObject.SetActive(active);
        }
    }

    private List<Transform> FindColliderRoots(Transform targetObject)
    {
        if (targetObject == null)
            return new List<Transform>();

        if (_colliderRootCache.TryGetValue(targetObject, out List<Transform> cachedRoots))
            return cachedRoots;

        List<Transform> result = new List<Transform>();
        Transform[] children = targetObject.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < children.Length; i++)
        {
            Transform child = children[i];

            if (child == null)
                continue;

            if (child == targetObject)
                continue;

            if (child.name != "Colliders")
                continue;

            if (!result.Contains(child))
                result.Add(child);
        }

        _colliderRootCache.Add(targetObject, result);
        return result;
    }

    private void ApplyActiveAfterMove(List<ActiveRuntimeData> activeAfterMoveTargets)
    {
        if (activeAfterMoveTargets == null)
            return;

        for (int i = 0; i < activeAfterMoveTargets.Count; i++)
        {
            ActiveRuntimeData data = activeAfterMoveTargets[i];

            if (data == null || data.action == null)
                continue;

            if (data.restoreOriginalStates)
            {
                RestoreTargetAndChildrenOriginalActiveStates(data.action);
            }
            else
            {
                SetTargetAndChildrenActive(data.action.targetObject, data.desiredActiveState);
            }
        }
    }

    private List<Transform> FindMeshTargets(Transform targetObject)
    {
        List<Transform> result = new List<Transform>();

        if (targetObject == null)
            return result;

        Renderer[] renderers = targetObject.GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            Transform rendererTransform = renderers[i].transform;

            if (rendererTransform == null)
                continue;

            if (!CanUseAsShakeTarget(rendererTransform))
                continue;

            if (!result.Contains(rendererTransform))
                result.Add(rendererTransform);
        }

        return result;
    }

    private bool CanUseAsShakeTarget(Transform target)
    {
        if (target == null)
            return false;

        Collider[] colliders = target.GetComponentsInChildren<Collider>(true);

        if (colliders != null && colliders.Length > 0)
            return false;

        return true;
    }

    private IEnumerator CoShakeMeshTargets(List<ShakeRuntimeData> shakeTargets)
    {
        if (preShakeDuration <= 0f || preShakeAmount <= 0f)
            yield break;

        float timer = 0f;

        while (timer < preShakeDuration)
        {
            timer += Time.deltaTime;

            for (int i = 0; i < shakeTargets.Count; i++)
            {
                ShakeRuntimeData data = shakeTargets[i];

                if (data == null || data.meshTarget == null)
                    continue;

                Vector3 randomOffset = Random.insideUnitSphere * preShakeAmount;
                randomOffset.z = 0f;

                data.meshTarget.localPosition = data.originalLocalPosition + randomOffset;
            }

            yield return null;
        }

        for (int i = 0; i < shakeTargets.Count; i++)
        {
            ShakeRuntimeData data = shakeTargets[i];

            if (data == null || data.meshTarget == null)
                continue;

            data.meshTarget.localPosition = data.originalLocalPosition;
        }
    }

    private IEnumerator CoMoveTargets(List<MoveRuntimeData> moveTargets)
    {
        float maxDuration = 0f;

        for (int i = 0; i < moveTargets.Count; i++)
        {
            if (moveTargets[i] == null)
                continue;

            if (moveTargets[i].duration > maxDuration)
                maxDuration = moveTargets[i].duration;
        }

        if (maxDuration <= 0f)
        {
            for (int i = 0; i < moveTargets.Count; i++)
            {
                if (moveTargets[i]?.target != null)
                    moveTargets[i].target.position = moveTargets[i].endPosition;
            }

            yield break;
        }

        float timer = 0f;

        while (timer < maxDuration)
        {
            timer += Time.deltaTime;

            for (int i = 0; i < moveTargets.Count; i++)
            {
                MoveRuntimeData data = moveTargets[i];

                if (data == null || data.target == null)
                    continue;

                float t = data.duration <= 0f ? 1f : Mathf.Clamp01(timer / data.duration);
                float easedT = Mathf.SmoothStep(0f, 1f, t);

                data.target.position = Vector3.Lerp(data.startPosition, data.endPosition, easedT);
            }

            yield return null;
        }

        for (int i = 0; i < moveTargets.Count; i++)
        {
            if (moveTargets[i]?.target != null)
                moveTargets[i].target.position = moveTargets[i].endPosition;
        }
    }
}
