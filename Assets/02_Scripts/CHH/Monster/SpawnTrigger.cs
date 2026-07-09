using System.Collections.Generic;
using UnityEngine;

public class SpawnTrigger : MonoBehaviour
{
    [SerializeField] private List<GameObject> _monsterSpawner; // 몬스터 프리팹
    private bool hasSpawned = false; // 몬스터가 이미 생성되었는지 여부

    private void OnTriggerEnter(Collider other)
    {
        if (!hasSpawned && other.CompareTag("Player"))
        {
            foreach (GameObject spawner in _monsterSpawner)
            {
                MonsterSpawner ms = spawner.GetComponent<MonsterSpawner>();
                if (ms != null)
                {
                    ms.SpawnMonster();
                }
            }
            hasSpawned = true; 
        }
    }
}
