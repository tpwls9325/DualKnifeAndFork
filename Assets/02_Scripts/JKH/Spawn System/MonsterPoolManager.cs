using System.Collections.Generic;
using UnityEngine;

public class MonsterPoolManager : MonoBehaviour
{
    private class PoolRuntimeData
    {
        public GameObject prefab;
        public Transform activeContainer;
        public Transform inactiveContainer;
        public readonly List<PooledMonster> allMonsters = new List<PooledMonster>();
        public readonly Queue<PooledMonster> inactiveQueue = new Queue<PooledMonster>();
        public readonly HashSet<PooledMonster> inactiveSet = new HashSet<PooledMonster>();
        public readonly HashSet<PooledMonster> pendingReturnSet = new HashSet<PooledMonster>();
    }

    private static MonsterPoolManager _instance;

    public static MonsterPoolManager Instance
    {
        get
        {
            if (_instance != null)
                return _instance;

            MonsterPoolManager[] foundManagers =
                UnityEngine.Object.FindObjectsByType<MonsterPoolManager>(FindObjectsSortMode.None);

            if (foundManagers != null && foundManagers.Length > 0)
            {
                _instance = foundManagers[0];
                return _instance;
            }

            GameObject poolManagerObject = new GameObject("MonsterPoolManager");
            _instance = poolManagerObject.AddComponent<MonsterPoolManager>();

            return _instance;
        }
    }

    private const bool CreatePoolForUnknownPrefab = true;
    private const bool AllowPoolExpand = true;

    private readonly Dictionary<GameObject, PoolRuntimeData> _poolMap = new Dictionary<GameObject, PoolRuntimeData>();
    private readonly List<PooledMonster> _pendingReturnMonsters = new List<PooledMonster>();

    private Transform _activePoolRoot;
    private Transform _inactivePoolRoot;

    private bool _isInitialized;
    private bool _isQuitting;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        InitializePoolsIfNeeded();
    }

    private void LateUpdate()
    {
        ProcessPendingReturns();
    }

    private void OnApplicationQuit()
    {
        _isQuitting = true;
    }

    public GameObject Spawn(GameObject monsterPrefab, Vector3 position, Quaternion rotation)
    {
        if (monsterPrefab == null)
            return null;

        InitializePoolsIfNeeded();
        ProcessPendingReturns();

        PoolRuntimeData poolData = GetOrCreatePool(monsterPrefab, 0, CreatePoolForUnknownPrefab);

        if (poolData == null)
        {
            return null;
        }

        PooledMonster pooledMonster = GetInactiveMonster(poolData);

        if (pooledMonster == null)
        {
            if (!AllowPoolExpand)
            {
                return null;
            }

            pooledMonster = CreatePooledMonster(poolData);
        }

        if (pooledMonster == null)
            return null;

        if (poolData.pendingReturnSet.Contains(pooledMonster))
        {
            poolData.pendingReturnSet.Remove(pooledMonster);
            _pendingReturnMonsters.Remove(pooledMonster);
        }

        pooledMonster.PrepareForSpawn(poolData.activeContainer, position, rotation);
        return pooledMonster.gameObject;
    }

    public void ReturnToPool(PooledMonster pooledMonster)
    {
        if (_isQuitting)
            return;

        if (pooledMonster == null)
            return;

        GameObject originPrefab = pooledMonster.OriginPrefab;

        if (originPrefab == null)
            return;

        InitializePoolsIfNeeded();

        PoolRuntimeData poolData = GetOrCreatePool(originPrefab, 0, CreatePoolForUnknownPrefab);

        if (poolData == null)
            return;

        if (!poolData.allMonsters.Contains(pooledMonster))
            poolData.allMonsters.Add(pooledMonster);

        if (poolData.inactiveSet.Contains(pooledMonster))
            return;

        if (poolData.pendingReturnSet.Contains(pooledMonster))
            return;

        poolData.pendingReturnSet.Add(pooledMonster);
        _pendingReturnMonsters.Add(pooledMonster);
    }

    public void PrewarmFromSpawnPoolData(
        MonsterSpawnPoolData spawnPoolData,
        int defaultInitialSizePerPrefab
    )
    {
        if (spawnPoolData == null)
            return;

        InitializePoolsIfNeeded();

        HashSet<GameObject> registeredPrefabs = new HashSet<GameObject>();

        List<MonsterSpawnPoolData.MonsterSpawnGroup> groups = spawnPoolData.MonsterGroups;

        if (groups == null)
            return;

        for (int groupIndex = 0; groupIndex < groups.Count; groupIndex++)
        {
            MonsterSpawnPoolData.MonsterSpawnGroup group = groups[groupIndex];

            if (group == null || group.monsterPool == null)
                continue;

            for (int monsterIndex = 0; monsterIndex < group.monsterPool.Count; monsterIndex++)
            {
                SpawnableMonsterData spawnableMonsterData = group.monsterPool[monsterIndex];

                if (spawnableMonsterData == null || spawnableMonsterData.monsterPrefab == null)
                    continue;

                GameObject prefab = spawnableMonsterData.monsterPrefab;

                if (registeredPrefabs.Contains(prefab))
                    continue;

                registeredPrefabs.Add(prefab);
                RegisterPool(prefab, defaultInitialSizePerPrefab);
            }
        }
    }

    public void RegisterPool(GameObject monsterPrefab, int initialSize)
    {
        if (monsterPrefab == null)
            return;

        InitializePoolsIfNeeded();

        PoolRuntimeData poolData = GetOrCreatePool(monsterPrefab, initialSize, true);

        if (poolData == null)
            return;

        PrewarmPool(poolData, Mathf.Max(0, initialSize));
    }

private void InitializePoolsIfNeeded()
    {
        if (_isInitialized)
            return;

        EnsurePoolRoots();
        _isInitialized = true;
    }

    private void EnsurePoolRoots()
    {
        if (_activePoolRoot == null)
        {
            Transform foundActiveRoot = transform.Find("Active Monster Pool");

            if (foundActiveRoot != null)
            {
                _activePoolRoot = foundActiveRoot;
            }
            else
            {
                GameObject activeRootObject = new GameObject("Active Monster Pool");
                activeRootObject.transform.SetParent(transform, false);
                _activePoolRoot = activeRootObject.transform;
            }
        }

        if (_inactivePoolRoot == null)
        {
            Transform foundInactiveRoot = transform.Find("Inactive Monster Pool");

            if (foundInactiveRoot != null)
            {
                _inactivePoolRoot = foundInactiveRoot;
            }
            else
            {
                GameObject inactiveRootObject = new GameObject("Inactive Monster Pool");
                inactiveRootObject.transform.SetParent(transform, false);
                _inactivePoolRoot = inactiveRootObject.transform;
            }
        }
    }

    private PoolRuntimeData GetOrCreatePool(GameObject monsterPrefab, int initialSize, bool allowCreate)
    {
        if (monsterPrefab == null)
            return null;

        if (_poolMap.TryGetValue(monsterPrefab, out PoolRuntimeData existingPoolData))
            return existingPoolData;

        if (!allowCreate)
            return null;

        PoolRuntimeData poolData = new PoolRuntimeData();
        poolData.prefab = monsterPrefab;
        poolData.activeContainer = CreatePoolContainer(monsterPrefab, _activePoolRoot);
        poolData.inactiveContainer = CreatePoolContainer(monsterPrefab, _inactivePoolRoot);

        _poolMap.Add(monsterPrefab, poolData);

        if (initialSize > 0)
            PrewarmPool(poolData, initialSize);

        return poolData;
    }

    private Transform CreatePoolContainer(GameObject monsterPrefab, Transform parentRoot)
    {
        EnsurePoolRoots();

        string containerName = monsterPrefab != null ? monsterPrefab.name : "Unknown Monster";

        Transform foundContainer = parentRoot != null ? parentRoot.Find(containerName) : null;

        if (foundContainer != null)
            return foundContainer;

        GameObject containerObject = new GameObject(containerName);

        if (parentRoot != null)
            containerObject.transform.SetParent(parentRoot, false);

        return containerObject.transform;
    }

    private void PrewarmPool(PoolRuntimeData poolData, int targetCount)
    {
        if (poolData == null || poolData.prefab == null)
            return;

        CleanupNullEntries(poolData);

        while (poolData.allMonsters.Count < targetCount)
        {
            PooledMonster pooledMonster = CreatePooledMonster(poolData);

            if (pooledMonster == null)
                break;

            RegisterInactiveMonster(poolData, pooledMonster);
        }
    }

    private PooledMonster GetInactiveMonster(PoolRuntimeData poolData)
    {
        if (poolData == null)
            return null;

        CleanupNullEntries(poolData);

        while (poolData.inactiveQueue.Count > 0)
        {
            PooledMonster pooledMonster = poolData.inactiveQueue.Dequeue();
            poolData.inactiveSet.Remove(pooledMonster);

            if (pooledMonster == null)
                continue;

            if (pooledMonster.gameObject.activeInHierarchy)
                continue;

            return pooledMonster;
        }

        return null;
    }

    private PooledMonster CreatePooledMonster(PoolRuntimeData poolData)
    {
        if (poolData == null || poolData.prefab == null)
            return null;

        GameObject monsterObject = Instantiate(poolData.prefab, poolData.inactiveContainer);
        monsterObject.name = poolData.prefab.name;

        PooledMonster pooledMonster = monsterObject.GetComponent<PooledMonster>();

        if (pooledMonster == null)
            pooledMonster = monsterObject.AddComponent<PooledMonster>();

        pooledMonster.Initialize(this, poolData.prefab);

        if (!poolData.allMonsters.Contains(pooledMonster))
            poolData.allMonsters.Add(pooledMonster);

        monsterObject.SetActive(false);

        return pooledMonster;
    }

    private void ProcessPendingReturns()
    {
        if (_pendingReturnMonsters.Count == 0)
            return;

        for (int i = _pendingReturnMonsters.Count - 1; i >= 0; i--)
        {
            PooledMonster pooledMonster = _pendingReturnMonsters[i];
            _pendingReturnMonsters.RemoveAt(i);

            if (pooledMonster == null)
                continue;

            GameObject originPrefab = pooledMonster.OriginPrefab;

            if (originPrefab == null)
                continue;

            PoolRuntimeData poolData = GetOrCreatePool(originPrefab, 0, CreatePoolForUnknownPrefab);

            if (poolData == null)
                continue;

            poolData.pendingReturnSet.Remove(pooledMonster);

            if (pooledMonster.gameObject.activeInHierarchy)
                continue;

            RegisterInactiveMonster(poolData, pooledMonster);
        }
    }

    private void RegisterInactiveMonster(PoolRuntimeData poolData, PooledMonster pooledMonster)
    {
        if (poolData == null || pooledMonster == null)
            return;

        if (!poolData.allMonsters.Contains(pooledMonster))
            poolData.allMonsters.Add(pooledMonster);

        if (poolData.inactiveSet.Contains(pooledMonster))
            return;

        pooledMonster.transform.SetParent(poolData.inactiveContainer, true);
        poolData.inactiveQueue.Enqueue(pooledMonster);
        poolData.inactiveSet.Add(pooledMonster);
    }

    private void CleanupNullEntries(PoolRuntimeData poolData)
    {
        if (poolData == null)
            return;

        for (int i = poolData.allMonsters.Count - 1; i >= 0; i--)
        {
            if (poolData.allMonsters[i] == null)
                poolData.allMonsters.RemoveAt(i);
        }

        if (poolData.inactiveSet.Count > 0)
        {
            List<PooledMonster> removeInactiveTargets = null;

            foreach (PooledMonster pooledMonster in poolData.inactiveSet)
            {
                if (pooledMonster != null)
                    continue;

                if (removeInactiveTargets == null)
                    removeInactiveTargets = new List<PooledMonster>();

                removeInactiveTargets.Add(pooledMonster);
            }

            if (removeInactiveTargets != null)
            {
                for (int i = 0; i < removeInactiveTargets.Count; i++)
                {
                    poolData.inactiveSet.Remove(removeInactiveTargets[i]);
                }
            }
        }

        if (poolData.pendingReturnSet.Count > 0)
        {
            List<PooledMonster> removePendingTargets = null;

            foreach (PooledMonster pooledMonster in poolData.pendingReturnSet)
            {
                if (pooledMonster != null)
                    continue;

                if (removePendingTargets == null)
                    removePendingTargets = new List<PooledMonster>();

                removePendingTargets.Add(pooledMonster);
            }

            if (removePendingTargets != null)
            {
                for (int i = 0; i < removePendingTargets.Count; i++)
                {
                    poolData.pendingReturnSet.Remove(removePendingTargets[i]);
                }
            }
        }
    }
}
