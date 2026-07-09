using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "[Stage]SpawnPoolData", menuName = "Game Data/Monster Spawn Pool")]
public class MonsterSpawnPoolData : ScriptableObject
{
    [System.Serializable]
    public class MonsterSpawnGroup
    {
        [Header("이 그룹의 몬스터 풀")]
        public List<SpawnableMonsterData> monsterPool = new List<SpawnableMonsterData>();
    }

    [Header("몬스터 그룹 목록")]
    [SerializeField] private List<MonsterSpawnGroup> monsterGroups = new List<MonsterSpawnGroup>();

    public List<MonsterSpawnGroup> MonsterGroups => monsterGroups;

    public int GroupCount
    {
        get
        {
            if (monsterGroups == null)
                return 0;

            return monsterGroups.Count;
        }
    }

    public string GetGroupName(int groupIndex)
    {
        return $"Group {ConvertIndexToAlphabet(groupIndex)}";
    }

    public SpawnableMonsterData GetRandomSpawnableMonsterFromGroup(int groupIndex, int remainingCost)
    {
        if (monsterGroups == null)
            return null;

        if (groupIndex < 0 || groupIndex >= monsterGroups.Count)
            return null;

        MonsterSpawnGroup group = monsterGroups[groupIndex];

        if (group == null)
            return null;

        return GetRandomMonsterFromPool(group.monsterPool, remainingCost);
    }

    private string ConvertIndexToAlphabet(int index)
    {
        if (index < 0)
            return "?";

        string result = "";
        int value = index + 1;

        while (value > 0)
        {
            value--;

            char letter = (char)('A' + (value % 26));
            result = letter + result;

            value /= 26;
        }

        return result;
    }

    private SpawnableMonsterData GetRandomMonsterFromPool(List<SpawnableMonsterData> pool, int remainingCost)
    {
        if (pool == null || pool.Count == 0)
            return null;

        List<SpawnableMonsterData> candidates = new List<SpawnableMonsterData>();

        for (int i = 0; i < pool.Count; i++)
        {
            SpawnableMonsterData monsterData = pool[i];

            if (!IsValidMonsterData(monsterData))
                continue;

            if (monsterData.cost <= remainingCost)
            {
                candidates.Add(monsterData);
            }
        }

        if (candidates.Count == 0)
            return null;

        int randomIndex = Random.Range(0, candidates.Count);
        return candidates[randomIndex];
    }

    private bool IsValidMonsterData(SpawnableMonsterData monsterData)
    {
        if (monsterData == null)
            return false;

        if (monsterData.monsterPrefab == null)
            return false;

        if (monsterData.cost <= 0)
            return false;

        return true;
    }
}
