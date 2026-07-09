using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [SerializeField] GameObject _monster;

    public void SpawnMonster()
    {
        Instantiate(_monster, transform.position, Quaternion.identity);
    }

}
