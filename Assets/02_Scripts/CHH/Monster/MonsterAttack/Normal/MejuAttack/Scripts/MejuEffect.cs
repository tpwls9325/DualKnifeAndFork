using UnityEngine;

public class MejuEffect : MonoBehaviour
{
    [SerializeField] float _liveTime = 1.5f;
    [SerializeField] float _hitRadius = 3f;

    private Vector3 _spawnPoint;
    private GameObject _parryingEffect;
    private bool _isReflected = false;
    private float _currentLiveTime = 0f;
    private bool _isDamaged = false;
    private bool _hasHitMonster = false; // 몬스터 중복 호출 방지

    public float Damage { get; set; }

    private void Awake()
    {
        _spawnPoint = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 pos = transform.position;
        pos.y = _spawnPoint.y;
        transform.position = pos;
    }

    void Update()
    {
        // CharacterController 포함, 트리거 콜라이더도 감지
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            _hitRadius,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide);

        foreach (var hit in hits)
        {
            if (hit.gameObject == gameObject) continue;
            HandleHit(hit);
        }

        _currentLiveTime += Time.deltaTime;
        if (_currentLiveTime >= _liveTime)
        {
            Destroy(gameObject);
        }
    }

    private void HandleHit(Collider hitCollider)
    {
        // 1. 플레이어 감지
        PlayerBase pb = hitCollider.GetComponentInParent<PlayerBase>();
        if (pb != null)
        {
            if (_isReflected) return;

            if (pb.IsParryWindow)
            {
                _isReflected = true;
                _currentLiveTime = 0f;
                _parryingEffect = EffectPoolManager.Instance.SpawnFromPool(
                    "MonsterParrying", transform.position, Quaternion.identity);
                if (_parryingEffect != null)
                {
                    _parryingEffect.transform.position = transform.position;
                    _parryingEffect.SetActive(true);
                }
            }
            else if (!_isDamaged)
            {
                SoundManager.Instance.PlaySFX("MonsterAttack", 1f);
                pb.OnDamaged(transform.position, Damage);
                _isDamaged = true;
            }
            return;
        }

        // 2. 몬스터 감지 — 반사 상태일 때만, 1회만
        if (_isReflected && !_hasHitMonster)
        {
            MonsterController mc = hitCollider.GetComponentInParent<MonsterController>();
            if (mc != null)
            {
                mc.OnParried();
                _hasHitMonster = true;
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _hitRadius);
    }
}