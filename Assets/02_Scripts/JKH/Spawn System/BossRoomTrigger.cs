using UnityEngine;

public class BossRoomTrigger : MonoBehaviour
{
    [Header("보스 프리팹")]
    [SerializeField] private GameObject bossMonsterPrefab;

    [Header("보스 스폰 위치")]
    [SerializeField] private Transform bossSpawnPoint;

    [Header("보스 처치 후 활성화할 포탈")]
    [SerializeField] private GameObject clearPortalObject;

    [Header("보스 처치 후 활성화할 보상 상자")]
    [SerializeField] private GameObject rewardChestObject;

    private const float BossDeadTerrainReturnDuration = 0.3f;

    private string targetTag = "Player";
    private GameObject _spawnedBoss;
    private bool _bossSpawned;
    private bool _isStageCleared;
    private bool _bossTerrainGimmickRestored;
    private Collider _triggerCollider;

    private void Awake()
    {
        _triggerCollider = GetComponent<Collider>();

        if (_triggerCollider == null)
        {
            return;
        }

        _triggerCollider.enabled = true;

        SetClearObjectsActive(false);

        _spawnedBoss = null;
        _bossSpawned = false;
        _isStageCleared = false;
        _bossTerrainGimmickRestored = false;
    }

    private void Update()
    {
        if (!_bossSpawned || _isStageCleared)
            return;

        TryRestoreBossTerrainGimmickOnBossDead();

        if (IsSpawnedBossInactiveOrMissing())
        {
            HandleStageClear();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(targetTag))
            return;

        if (_bossSpawned)
            return;

        if (bossMonsterPrefab == null)
        {
            return;
        }

        if (bossSpawnPoint == null)
        {
            return;
        }

        _spawnedBoss = Instantiate(
            bossMonsterPrefab,
            bossSpawnPoint.position,
            bossSpawnPoint.rotation
        );

        _bossSpawned = true;
        _bossTerrainGimmickRestored = false;

        if (_triggerCollider != null)
            _triggerCollider.enabled = false;
    }

    private void TryRestoreBossTerrainGimmickOnBossDead()
    {
        if (_bossTerrainGimmickRestored)
            return;

        if (!IsSpawnedBossDeadOrMissing())
            return;

        int restoredCount = BossTerrainGimmickUtility.ForceReturnAllBossTerrainGimmicks(BossDeadTerrainReturnDuration);

        _bossTerrainGimmickRestored = true;

    }

    private bool IsSpawnedBossDeadOrMissing()
    {
        if (_spawnedBoss == null)
            return true;

        if (!_spawnedBoss.activeInHierarchy)
            return true;

        MonsterController monsterController = _spawnedBoss.GetComponent<MonsterController>();

        if (monsterController == null)
            return false;

        if (monsterController.Data == null)
            return false;

        return monsterController.Data.IsDead;
    }

    private bool IsSpawnedBossInactiveOrMissing()
    {
        if (_spawnedBoss == null)
            return true;

        return !_spawnedBoss.activeInHierarchy;
    }

    private void HandleStageClear()
    {
        _isStageCleared = true;

        if (!_bossTerrainGimmickRestored)
        {
            int restoredCount = BossTerrainGimmickUtility.ForceReturnAllBossTerrainGimmicks(BossDeadTerrainReturnDuration);

            _bossTerrainGimmickRestored = true;

        }

        SetClearObjectsActive(true);

    }

    private void SetClearObjectsActive(bool active)
    {
        if (clearPortalObject != null)
        {
            clearPortalObject.SetActive(active);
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
}
