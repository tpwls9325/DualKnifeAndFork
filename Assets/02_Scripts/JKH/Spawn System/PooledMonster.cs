using UnityEngine;

public class PooledMonster : MonoBehaviour
{
    [SerializeField, HideInInspector] private GameObject originPrefab;

    private MonsterPoolManager _ownerPool;
    private bool _isSpawned;

    public GameObject OriginPrefab => originPrefab;

    public void Initialize(MonsterPoolManager ownerPool, GameObject prefab)
    {
        _ownerPool = ownerPool;
        originPrefab = prefab;
        _isSpawned = false;
    }

    public void PrepareForSpawn(Transform activeContainer, Vector3 position, Quaternion rotation)
    {

        _isSpawned = true;

        if (activeContainer != null)
            transform.SetParent(activeContainer, true);

        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
            return;

        if (!_isSpawned)
            return;

        _isSpawned = false;

        if (_ownerPool != null)
            _ownerPool.ReturnToPool(this);
    }
}
