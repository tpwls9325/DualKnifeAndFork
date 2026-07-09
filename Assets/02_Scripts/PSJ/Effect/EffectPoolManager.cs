using System.Collections.Generic;
using UnityEngine;

public class EffectPoolManager : MonoBehaviour
{
    public static EffectPoolManager Instance { get; private set; }

    [System.Serializable]
    public class Pool
    {
        public string tag;           // 이펙트 이름 (키값)
        public GameObject prefab;    // 이펙트 프리팹
        public int size;             // 초기 생성 개수
    }

    public List<Pool> pools;
    private Dictionary<string, Queue<GameObject>> _poolDictionary;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 씬이 바뀌어도 파괴하지 않음
        }
        else
        {
            Destroy(gameObject); // 이미 존재한다면 새로 생긴 것은 즉시 파괴
            return;
        }

        InitPool();
    }

    private void InitPool()
    {
        _poolDictionary = new Dictionary<string, Queue<GameObject>>();

        foreach (Pool pool in pools)
        {
            Queue<GameObject> objectPool = new Queue<GameObject>();

            for (int i = 0; i < pool.size; i++)
            {
                GameObject obj = Instantiate(pool.prefab, transform);
                obj.SetActive(false);
                objectPool.Enqueue(obj);
            }

            _poolDictionary.Add(pool.tag, objectPool);
        }
    }

    // 이펙트 꺼내기
    public GameObject SpawnFromPool(string tag, Vector3 position, Quaternion rotation)
    {
        if (!_poolDictionary.ContainsKey(tag))
        {
            Debug.LogWarning($"Pool with tag {tag} doesn't exist.");
            return null;
        }

        GameObject objectToSpawn = _poolDictionary[tag].Dequeue();

        objectToSpawn.SetActive(true);
        objectToSpawn.transform.SetPositionAndRotation(position, rotation);

        // 사용한 오브젝트는 다시 큐의 맨 뒤로 (순환 구조)
        _poolDictionary[tag].Enqueue(objectToSpawn);

        return objectToSpawn;
    }
}