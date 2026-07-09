using UnityEngine;

public class ChopStickBullet : MonoBehaviour
{
    [SerializeField] float _liveTime = 1.5f;
    [SerializeField] LayerMask _groundLayer;


    private Rigidbody _rb;
    private Vector3 _spawnPoint;
    private GameObject _parryingEffect;

    private bool _isReflected = false;
    private float _currentLiveTime = 0f;

    public float Damage { get; set; }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _spawnPoint = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 pos = transform.position;
        pos.z = _spawnPoint.z;  // 시작 Z값으로 고정
        transform.position = pos;
    }

    private void HandleHit(Collider hitCollider)
    {

        if (hitCollider.gameObject.layer == _groundLayer)
        {
            Destroy(gameObject);
        }

        // 1. 플레이어 감지 (레이어 상관없이 컴포넌트로만 찾음)
        PlayerBase pb = hitCollider.GetComponentInParent<PlayerBase>();
        if (pb != null)
        {

            if (_isReflected) return; // 이미 반사된 총알이면 플레이어와 중복 처리 안 함

            if (pb.IsParryWindow)
            {
                pb.OnParrySuccess();
                _isReflected = true;
                _currentLiveTime = 0f; // 수명 타이머 초기화

                _rb.linearVelocity = Vector3.zero; // 기존에 날아가던 힘 삭제

                _parryingEffect = EffectPoolManager.Instance.SpawnFromPool("MonsterParrying", transform.position, Quaternion.identity);
                if (_parryingEffect != null)
                {
                    _parryingEffect.transform.position = transform.position;
                    _parryingEffect.SetActive(true);
                }

                // 생성지점(몬스터 위치)으로 다시 날아가는 벡터 계산
                Vector3 reflectDir = (_spawnPoint - transform.position).normalized;
                reflectDir.z = 0; // Z축 튀는 현상 방지

                _rb.AddForce(reflectDir * 15f, ForceMode.Impulse);
            }
            else
            {

                SoundManager.Instance.PlaySFX("MonsterAttack", 1f);
                pb.OnDamaged(transform.position, Damage);
                Destroy(gameObject); // 데미지를 입히면 파괴
            }
            return; // 찾았으니 아래 로직 무시
        }

        // 2. 몬스터 감지
        MonsterController mc = hitCollider.GetComponentInParent<MonsterController>();
        if (mc != null)
        {
            if (_isReflected)
            {
                mc.OnDamaged(transform.position, Damage);
                mc.OnParried();
                Destroy(gameObject);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == gameObject) return;
        if (other.gameObject.layer == LayerMask.NameToLayer("Ground") || other.gameObject.CompareTag("Monster"))
        {
            return;
        }

        HandleHit(other);
    }


    //public void OnChildTriggerEnter(Collider childCollider, Collider other)
    //{
    //    HandleHit(other);
    //}


    void Update()
    {
        _currentLiveTime += Time.deltaTime;
        if (_currentLiveTime >= _liveTime)
        {
            Destroy(gameObject);
        }
    }

}
