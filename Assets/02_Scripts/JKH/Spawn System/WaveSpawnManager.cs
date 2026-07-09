using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveSpawnManager : MonoBehaviour
{
    [Header("몹 스포너 루트")]
    [SerializeField] private Transform mobSpawnPointsRoot;

    [Header("웨이브 당 적 코스트")]
    [SerializeField] private int waveCost = 3;

    [Header("웨이브 시작 전 카운트")]
    [SerializeField] private float startCount = 3f;

    [Header("웨이브 클리어 후 다음 웨이브까지 대기 시간")]
    [SerializeField] private float waveClearInterval = 3f;

    [Header("몹 스폰 간격")]
    [SerializeField] private float spawnInterval = 1f;

    [Header("모든 웨이브 클리어 후 활성화할 포탈 오브젝트")]
    [SerializeField] private GameObject stageClearPortal;

    [Header("모든 웨이브 클리어 후 활성화할 보상 상자")]
    [SerializeField] private GameObject rewardChestObject;

    [Header("웨이브 연동 지형 변화 관리자")]
    [SerializeField] private WaveTerrainGimmickController terrainGimmickController;

    [Header("몬스터 종류별 기본 프리워밍 개수")]
    [SerializeField, Min(0)] private int monsterPoolPrewarmCountPerPrefab = 2;

    private readonly List<MobSpawnPoint> _allSpawnPoints = new List<MobSpawnPoint>();
    private readonly List<MobSpawnPoint> _availableSpawnPoints = new List<MobSpawnPoint>();
    private readonly List<GameObject> _aliveMonsters = new List<GameObject>();

    private int currentWave = 1;
    private int currentCost = 0;
    private bool _isRunningWaveLoop = false;

    public Transform MobSpawnPointsRoot => mobSpawnPointsRoot;

    public int TotalWaveCount => GetTotalWaveCount();
    public int CurrentWave => currentWave;
    public bool IsRunningWaveLoop => _isRunningWaveLoop;
    public int AliveMonsterCount => _aliveMonsters != null ? _aliveMonsters.Count : 0;

    private void Awake()
    {

        if (terrainGimmickController == null)
            terrainGimmickController = GetComponentInChildren<WaveTerrainGimmickController>(true);

        SetupMonsterPool();

        CollectSpawnPoints();
        SyncTerrainGimmickSpawnPoints();

        SetStageClearObjectsActive(false);
    }

    private void Start()
    {
        StartCoroutine(CoWaveLoop());
    }

    private void SetupMonsterPool()
    {
        if (terrainGimmickController == null)
            return;

        MonsterPoolManager monsterPoolManager = MonsterPoolManager.Instance;

        if (monsterPoolManager == null)
            return;

        monsterPoolManager.PrewarmFromSpawnPoolData(
            terrainGimmickController.StageSpawnPoolData,
            monsterPoolPrewarmCountPerPrefab
        );
    }

    private void Update()
    {
        CleanupDeadMonsters();
    }

    private void CollectSpawnPoints()
    {
        _allSpawnPoints.Clear();
        _availableSpawnPoints.Clear();

        if (mobSpawnPointsRoot == null)
        {
            return;
        }

        MobSpawnPoint[] points = mobSpawnPointsRoot.GetComponentsInChildren<MobSpawnPoint>(true);

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
                continue;

            _allSpawnPoints.Add(points[i]);
        }

        ResetAvailableSpawnPoints();
    }

    private void SyncTerrainGimmickSpawnPoints()
    {
        if (terrainGimmickController == null)
            return;

        terrainGimmickController.RefreshStageSpawnPoints(mobSpawnPointsRoot);
    }

    private IEnumerator CoWaveLoop()
    {
        if (_isRunningWaveLoop)
            yield break;

        _isRunningWaveLoop = true;

        yield return new WaitForSeconds(startCount);

        SyncTerrainGimmickSpawnPoints();

        int totalWaveCount = GetTotalWaveCount();

        if (totalWaveCount <= 0)
        {
            ActivateStageClearPortal();
            _isRunningWaveLoop = false;
            yield break;
        }

        while (currentWave <= totalWaveCount)
        {
            currentCost = 0;

            SyncTerrainGimmickSpawnPoints();

            if (terrainGimmickController != null)
            {
                yield return StartCoroutine(terrainGimmickController.CoOnWaveStarted(currentWave));
            }
            else
            {
            }

            yield return StartCoroutine(CoSpawnWave());

            yield return StartCoroutine(CoWaitUntilAllMonstersDead());

            if (terrainGimmickController != null)
            {
                yield return StartCoroutine(terrainGimmickController.CoOnWaveCleared(currentWave));
            }

            if (currentWave < totalWaveCount)
            {
                yield return StartCoroutine(CoWaitBeforeNextWave());
            }

            currentWave++;
        }

        ActivateStageClearPortal();

        _isRunningWaveLoop = false;
    }

    private int GetTotalWaveCount()
    {
        if (terrainGimmickController == null)
            return 0;

        return terrainGimmickController.TotalWaveCount;
    }

    private IEnumerator CoWaitBeforeNextWave()
    {
        if (waveClearInterval <= 0f)
            yield break;

        yield return new WaitForSeconds(waveClearInterval);
    }

    private IEnumerator CoSpawnWave()
    {
        ResetAvailableSpawnPoints();

        while (currentCost < waveCost)
        {
            int remainingCost = waveCost - currentCost;

            if (terrainGimmickController == null)
            {
                break;
            }

            MobSpawnPoint selectedPoint;
            SpawnableMonsterData selectedMonster;

            bool foundSpawnableTarget = TrySelectSpawnPointAndMonster(
                remainingCost,
                out selectedPoint,
                out selectedMonster
            );

            if (!foundSpawnableTarget)
            {
                ResetAvailableSpawnPoints();

                foundSpawnableTarget = TrySelectSpawnPointAndMonster(
                    remainingCost,
                    out selectedPoint,
                    out selectedMonster
                );
            }

            if (!foundSpawnableTarget)
            {
                break;
            }

            GameObject spawned = null;

            yield return StartCoroutine(selectedPoint.CoSpawnMonsterWithFridge(selectedMonster, result =>
            {
                spawned = result;
            }));

            if (spawned == null)
            {
                break;
            }

            _aliveMonsters.Add(spawned);
            currentCost += selectedMonster.cost;

            yield return new WaitForSeconds(spawnInterval);
        }

    }

    private bool TrySelectSpawnPointAndMonster(
        int remainingCost,
        out MobSpawnPoint selectedPoint,
        out SpawnableMonsterData selectedMonster
    )
    {
        selectedPoint = null;
        selectedMonster = null;

        if (terrainGimmickController == null)
            return false;

        if (_availableSpawnPoints.Count == 0)
        {
            ResetAvailableSpawnPoints();
        }

        List<MobSpawnPoint> cyclePoints = new List<MobSpawnPoint>(_availableSpawnPoints);

        while (cyclePoints.Count > 0)
        {
            int randomIndex = Random.Range(0, cyclePoints.Count);
            MobSpawnPoint candidatePoint = cyclePoints[randomIndex];

            cyclePoints.RemoveAt(randomIndex);
            _availableSpawnPoints.Remove(candidatePoint);

            if (candidatePoint == null)
                continue;

            SpawnableMonsterData candidateMonster = terrainGimmickController.GetRandomSpawnableMonster(
                candidatePoint,
                remainingCost
            );

            if (candidateMonster == null)
                continue;

            selectedPoint = candidatePoint;
            selectedMonster = candidateMonster;
            return true;
        }

        return false;
    }

    private IEnumerator CoWaitUntilAllMonstersDead()
    {
        while (true)
        {
            CleanupDeadMonsters();

            if (_aliveMonsters.Count == 0)
                break;

            yield return null;
        }

    }

    private void ActivateStageClearPortal()
    {
        SetStageClearObjectsActive(true);
    }

    private void SetStageClearObjectsActive(bool active)
    {
        if (stageClearPortal != null)
        {
            stageClearPortal.SetActive(active);
        }
        else if (active)
        {
        }

        SetRewardChestActive(active);
    }

    private void SetRewardChestActive(bool active)
    {
        if (rewardChestObject == null)
        {
            if (active)

            return;
        }

        if (active)
        {
            RewardChest rewardChest = rewardChestObject.GetComponent<RewardChest>();

            if (rewardChest != null)
                rewardChest.ResetChestState();
        }

        rewardChestObject.SetActive(active);
    }

    private void CleanupDeadMonsters()
    {
        for (int i = _aliveMonsters.Count - 1; i >= 0; i--)
        {
            GameObject monster = _aliveMonsters[i];

            if (monster == null || !monster.activeInHierarchy)
            {
                _aliveMonsters.RemoveAt(i);
            }
        }
    }

    private void ResetAvailableSpawnPoints()
    {
        _availableSpawnPoints.Clear();

        for (int i = 0; i < _allSpawnPoints.Count; i++)
        {
            MobSpawnPoint spawnPoint = _allSpawnPoints[i];

            if (spawnPoint == null)
                continue;

            if (terrainGimmickController != null &&
                !terrainGimmickController.IsSpawnPointUsableInCurrentPattern(spawnPoint))
            {
                continue;
            }

            _availableSpawnPoints.Add(spawnPoint);
        }
    }
}
